// Modus im Control Panel und als Aktion für die Werkzeugleiste.
// Mod-Skripte bekommen dafür keinen fertigen Weg vom Spiel. Der Ablauf (Komponente an das Block-Prefab hängen, Feldliste
// von Hand bauen, Panel-Modell mit sich selbst koppeln, Aktionstyp per TypeResolve finden) folgt dem Orbital Mod und dem
// Aerodynamics Mod von xianson, deren Lizenz die Wiederverwendung in freien Mods erlaubt. Danke!
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
using Keen.Game2.Simulation.GameSystems.Toolbars.Actions;
using Keen.Game2.Simulation.StreamedUI.Terminal.ControlPanel.BlockDetails;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks.Toolbar;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks.Tools;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Definitions;
using Keen.VRage.DCS.Builders;
using Keen.VRage.DCS.Components;
using Keen.VRage.DCS.Definitions;
using Keen.VRage.Library.Collections.Readers;
using Keen.VRage.Library.Definitions;
using Keen.VRage.Library.Serialization;
using Keen.VRage.Library.UI.PropertyInspector;
using Keen.VRage.Library.Utils;

#pragma warning disable CS0649
namespace SE2Grader;

/// Hängt an jedem Schild auf der Serverseite. Panel und Werkzeugleiste legen hier nur den Wunsch ab,
/// umgesetzt wird er im nächsten Durchlauf des Skripts (Grader.ApplyWish).
public class DozerMode : Component
{
    public const int None = 0, Level = 1, Sloped = 2;
    public volatile int Wish;
    public volatile bool Slope;
    internal object Model;   // zuletzt gekoppeltes Panel-Modell

    public bool Shown => Wish switch { Level => false, Sloped => true, _ => Slope };
}

/// Das Feld im Control Panel. Die Knöpfe erscheinen nur in den verfügbaren Aktionen, der Schalter nur im Panel.
[BlockDetailProvider]
[BlockDetailDisplayMode(DisplayMode.Controls)]
[NoSerialize]
public partial class DozerModeBlockDetailModel : BlockDetailModel
{
    [Keen.VRage.DCS.Annotations.Component]
    private DozerMode _mode;

    private static readonly AccessibleTypeInfo Info = PanelSupport.Describe<DozerModeBlockDetailModel>(nameof(Sloped));
    public override AccessibleTypeInfo GetTypeInfo() => Info;

    // Das Spiel setzt _mode, bevor es den Konstruktor aufruft.
    public DozerModeBlockDetailModel() { PanelSupport.Pair(this, _mode); }

    [Label("Mode 2: sloped / Modus 2: schräg")]
    [NoTextKeyValidation]
    public bool Sloped
    {
        get => _mode?.Shown ?? false;
        set { if (_mode != null) _mode.Wish = value ? DozerMode.Sloped : DozerMode.Level; }
    }

    [Button(null)] [ActionIcon("ActionIconButton")] [Label("Switch mode / Modus wechseln")] [NoTextKeyValidation]
    public void SwitchMode()
    {
        if (_mode != null) _mode.Wish = _mode.Shown ? DozerMode.Level : DozerMode.Sloped;
    }

    [Button(null)] [ActionIcon("ActionIconButton")] [Label("Mode 1: level / Modus 1: waagerecht")] [NoTextKeyValidation]
    public void UseLevel() { if (_mode != null) _mode.Wish = DozerMode.Level; }

    [Button(null)] [ActionIcon("ActionIconButton")] [Label("Mode 2: sloped / Modus 2: schräg")] [NoTextKeyValidation]
    public void UseSloped() { if (_mode != null) _mode.Wish = DozerMode.Sloped; }
}

/// Hängt DozerMode beim Laden an die Server-Prefabs der vier Schilde.
[DefinitionPostProcessor(ForceInstantiation = true)]
public class DozerPrefabs : SimpleDefinitionPostProcessor<PrefabDefinition>
{
    private static readonly Guid ComponentId = new("5d3c5b0e-6f7a-4a52-9a0e-2f6c1d0b7e11");
    private static readonly HashSet<Guid> Prefabs = new()
    {
        new("f2623035-06db-5c1b-9b23-a729b8e4d4d7"),   // 5 m
        new("9a04c3f5-7bb5-550f-9c6e-30170a3caa93"),   // 10 m
        new("b5851e14-187f-50c4-90f5-86c1bb4d2c29"),   // Heavy 5 m
        new("b1e66d1f-c64d-5b1a-90c2-ff2e8626e050"),   // Heavy 10 m
    };

    public override void PostProcess(PrefabDefinition prefab)
    {
        try
        {
            if (!Prefabs.Contains(prefab.Guid) || !PanelSupport.Ready()) return;
            EntityCompositeDefinition old = prefab.Composition;
            if (old.Types.Contains(typeof(DozerMode))) return;
            MethodInfo assign = null;
            FieldInfo entity = typeof(PrefabDefinition).GetField("_entity", PanelSupport.Any);
            for (Type t = old.GetType(); t != null && assign == null; t = t.BaseType)
                assign = t.GetMethods(PanelSupport.Any | BindingFlags.DeclaredOnly).FirstOrDefault(m => m.Name == "Assign"
                    && m.GetParameters() is { Length: 1 } p && Plain(p[0].ParameterType) == typeof(EntityCompositeDefinition.Builder));
            if (assign == null || entity == null) { Grader.Once("prefab", "Modus-Feld nicht möglich: Prefab-Zugriff fehlt."); return; }

            StringId[] tags = EntityBuilder.FixTags(typeof(DozerMode), null);
            EntityCompositeDefinition.Builder more = new()
            {
                ComponentCount = old.ComponentCount + 1,
                Ids = old.Ids.Append(ComponentId).ToArray(),
                Types = old.Types.Append(typeof(DozerMode)).ToArray(),
                Definitions = old.Definitions.Append(null).ToArray(),
                Tags = old.Tags.Append(tags.ToImmutableArray()).ToArray(),
            };
            more.InvalidateTagIndex();
            var builders = prefab.Get();
            builders.ObjectBuilders.Add(ComponentId, null);
            assign.Invoke(old, new object[] { more });
            entity.SetValue(prefab, builders);
            Grader.Say("Modus-Feld angehängt: " + prefab.Guid);
            PanelSupport.OfferControl();
        }
        catch (Exception e) { Grader.Once("prefab", "Modus-Feld nicht angehängt: " + e.GetBaseException()); }
    }

    private static Type Plain(Type t) => t.IsByRef ? t.GetElementType() : t;
}

internal static class PanelSupport
{
    internal const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private const string Slot = "SE2Grader.PanelTypes";
    private static readonly object Gate = new();
    private static readonly Assembly Own = typeof(PanelSupport).Assembly;
    private static bool _tried, _ready;
    private static Type _transport;
    private static PropertyInfo _tracker;
    private static MethodInfo _add, _remove, _has;

    /// Nur wenn alles gefunden wird, bekommen die Blöcke das Feld. Sonst bleiben der Blockname und zweimal Aus/Ein.
    internal static bool Ready()
    {
        lock (Gate)
        {
            if (_tried) return _ready;
            _tried = true;
            try
            {
                Assembly net = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "VRage.Multiplayer");
                _transport = net?.GetType("Keen.VRage.Multiplayer.Transport.InProcess.InProcessServerPeerTransportSessionComponent");
                _tracker = _transport?.GetProperty("Tracker", Any);
                MethodInfo[] methods = _tracker?.PropertyType.GetMethods(Any) ?? Array.Empty<MethodInfo>();
                _add = methods.FirstOrDefault(m => m.Name == "AddManualPair" && m.IsGenericMethodDefinition && m.GetParameters().Length == 2)?.MakeGenericMethod(typeof(object));
                _remove = methods.FirstOrDefault(m => m.Name == "RemoveManualPair" && m.IsGenericMethodDefinition && m.GetParameters().Length == 1)?.MakeGenericMethod(typeof(object));
                _has = methods.FirstOrDefault(m => m.Name == "TryGetObjectPairing" && m.GetParameters().Length == 2 && !m.IsGenericMethodDefinition);
                _ready = _add != null && _remove != null && _has != null;
                if (_ready)
                {
                    AppDomain.CurrentDomain.SetData(Slot, Own);
                    AppDomain.CurrentDomain.TypeResolve += FindType;
                }
                Grader.Say(_ready ? "Modus-Feld bereit." : "Modus-Feld nicht möglich: Kopplung nicht gefunden"
                    + $" (Assembly {net != null}, Transport {_transport != null}, Tracker {_tracker != null}, {_add != null}/{_remove != null}/{_has != null}).");
            }
            catch (Exception e) { _ready = false; Grader.Say("Modus-Feld nicht möglich: " + e.Message); }
            return _ready;
        }
    }

    /// Die Werkzeugleiste sucht das Panel-Modell nur nach Namen. Es antwortet immer die zuletzt geladene Fassung der Mod.
    private static Assembly FindType(object sender, ResolveEventArgs e)
    {
        if (e.Name != typeof(DozerModeBlockDetailModel).FullName) return null;
        return ReferenceEquals(AppDomain.CurrentDomain.GetData(Slot), Own) ? Own : null;
    }

    /// Im Einzelspieler bekommt die Oberfläche dasselbe Objekt wie der Server. Ohne diese Kopplung käme das Panel nicht an.
    internal static void Pair(object model, DozerMode anchor)
    {
        try
        {
            var session = anchor?.Entity?.GetSession()?.SessionComponents;
            if (session == null || !Ready()) return;
            lock (Gate)
            {
                foreach (Component c in session.Components)
                {
                    if (c == null || c.GetType() != _transport || _tracker.GetValue(c) is not { } tracker) continue;
                    if (anchor.Model != null && Has(tracker, anchor.Model)) _remove.Invoke(tracker, new[] { anchor.Model });
                    if (!Has(tracker, model)) _add.Invoke(tracker, new[] { model, model });
                }
                anchor.Model = model;
            }
        }
        catch (Exception e) { Grader.Once("kopplung", "Modus-Feld: Kopplung fehlgeschlagen: " + e.GetBaseException().Message); }
    }

    private static bool Has(object tracker, object model) => (bool)_has.Invoke(tracker, new[] { model, null });

    private static long _offeredAt;

    /// Setzt das "Control" des Bohrers an den Anfang der verfügbaren Aktionen unserer Schilde.
    /// Gespeichert wird in der Leiste nur diese Aktion des Spiels, die Welt hängt also nicht an der Mod.
    internal static void OfferControl()
    {
        long now = Environment.TickCount64;
        if (_offeredAt != 0 && now - _offeredAt < 2000) return;
        _offeredAt = now;
        try
        {
            // Das Verzeichnis der Panel-Modelle ist im Spiel intern.
            Type type = typeof(BlockDetailModel).Assembly.GetType("Keen.Game2.Simulation.StreamedUI.Terminal.ControlPanel.BlockDetails.BlockDetailProviderIndexer");
            object index = type?.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy)?.GetValue(null);
            if (index == null) { Grader.Once("verzeichnis", "Aktion Control nicht möglich: Verzeichnis fehlt."); return; }
            var models = (DictionaryReader<Type, BlockDetailViewModelInfo>)type.GetProperty("BlockDetails", Any).GetValue(index);
            if (models.TryGetValue(typeof(DozerModeBlockDetailModel), out BlockDetailViewModelInfo info) && AddControl(info.Actions))
                Grader.Say("Aktion Control angeboten.");
        }
        catch (Exception e) { Grader.Once("control", "Aktion Control nicht möglich: " + e.GetBaseException().Message); }
    }

    internal static bool AddControl(ToolbarActionInfo offered)
    {
        if (offered == null || (offered.Actions.Length > 0 && offered.Actions[0] is DrillBlockToolAction)) return false;
        typeof(ToolbarActionInfo).GetProperty("Actions", Any).SetValue(offered, offered.Actions.Insert(0, new DrillBlockToolAction()));
        return true;
    }

    /// Feldliste für das Panel: die Felder der Basisklasse und unser Schalter.
    internal static AccessibleTypeInfo Describe<TModel>(string property) where TModel : BlockDetailModel
    {
        AccessibleTypeInfo basis = BlockDetailModel.TypeInfoHolder.Value;
        PropertyInfo p = typeof(TModel).GetProperty(property);
        var get = (Func<TModel, bool>)p.GetMethod.CreateDelegate(typeof(Func<TModel, bool>));
        var set = (Action<TModel, bool>)p.SetMethod.CreateDelegate(typeof(Action<TModel, bool>));
        var accessors = new List<(string, IMemberAccessor)>(BlockDetailModel.TypeInfoHolder.RawAccessors)
        {
            (property, new ClassMemberAccessor<TModel, bool>(property, property, SerializerFormatSet.None, p, typeof(bool), null,
                m => get(m), (TModel m, in bool v) => set(m, v), null)),
        };
        int next = basis.MembersDeclarationOrder.Count == 0 ? 0 : basis.MembersDeclarationOrder.Values.Max() + 1;
        ListReader<Attribute> attributes = p.GetCustomAttributes(true).OfType<Attribute>().ToList();
        return new AccessibleTypeInfo(typeof(TModel), "Planierschild: Modus", accessors,
            basis.MembersDeclarationOrder.Add(p, next), basis.MembersDocumentation.Add(p, null), basis.MembersAttributes.Add(p, attributes));
    }
}
