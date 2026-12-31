// SE2 Grader: ebnet das Gelände vor dem Block "DozerBlade/Planierschild". Läuft nur, wenn das Spiel mit -loadScripts startet.
// Meldungen im Spiel-Log beginnen mit "[SE2Grader]" (%APPDATA%\SpaceEngineers2\Temp\Logs).
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks.Tools;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.GameSystems.Gravity;
using Keen.VRage.Core.Game.GameSystems.OWT;
using Keen.VRage.DCS.Accessors;
using Keen.VRage.DCS.Annotations;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Diagnostics;
using Keen.VRage.Library.Localization;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Physics.Data;

namespace SE2Grader;

public static partial class Grader
{
    // Server-Fassung des Blocks. Den Client-Block gibt es unter einer anderen Id, er wird hier also nie bearbeitet.
    // Je Schild: halbe Wirkbreite, Abstand Blockmitte bis knapp unter die Unterkante, Abstand bis zur Vorderkante.
    private sealed class Blade
    {
        public readonly float HalfWidth, EdgeHeight, Front;
        public Blade(float halfWidth, float edgeHeight, float front) { HalfWidth = halfWidth; EdgeHeight = edgeHeight; Front = front; }
    }
    private static readonly Dictionary<Guid, Blade> Blades = new()
    {
        [new("e5902022-a6a0-5a8b-9e6b-8decf87b4df3")] = new(3.0f, 0.6f, 0.25f),   // 5 m
        [new("3ea9a103-3b41-5ec0-b259-3ba6ff6f7cbb")] = new(5.5f, 0.6f, 0.25f),   // 10 m
        [new("4f56a2c3-a97b-5f5a-810a-5d59d1786f65")] = new(3.0f, 1.1f, 0.5f),    // Heavy 5 m
        [new("6ade61d3-2fdd-5455-9c23-dc56416dad01")] = new(5.5f, 1.1f, 0.5f),    // Heavy 10 m
    };

    private const float Back = 0.25f, Ahead = 2.5f, CutHeight = 1.5f, FillDepth = 2.5f, MaxSweep = 5f;
    // Das Spiel rundet jeden Quader am Rand etwa 1 m weit ab. Deshalb greift das Schild weit genug vor und schließt
    // die Strecke seit dem letzten Schritt mit ein, sonst bleiben quer zur Fahrt Rillen stehen.
    private const float MinSpeed = 0.5f, MaxSpeed = 10f, MinStep = 0.25f;
    private const long LookEveryMs = 500, StepEveryMs = 100, StuckEveryMs = 500;
    // Modus 1: waagerechte Ebene. Modus 2: die Ebene übernimmt die Neigung, die das Schild beim Losfahren hat.
    // Der Blockname merkt sich den Modus (mit [2] darin gilt Modus 2), so bleibt er auch im Spielstand erhalten.
    private const string SlopeMark = "[2]";
    private const long SwitchMs = 3000;       // zweimal aus und ein in dieser Zeit wechselt den Modus
    private const float MaxTilt = 0.5f;       // Kosinus: steiler als 60 Grad wird nicht geebnet
    private const long SearchEveryMs = 100;
    private const int StuckTries = 6;   // so oft wird im Stand gearbeitet

    private sealed class State
    {
        public Entity Block;
        public Blade Blade;
        public PowerableBlockComponent Power;   // breitestes Schild, auch wenn es aus ist
        public bool WasOn, Slope;
        public long OnAt = long.MinValue / 2;
        public string Name;
        public long LookedAt, SteppedAt;
        public DrillBlockToolComponent Tool;   // ausgewähltes "Control", das dieses Schild steuert
        public bool Active, WasRight;
        public long SearchedAt;
        public Vector3D? Anchor, Last;   // Anchor: Punkt der gemerkten Ebene, mit Rechtsklick festgelegt
        public Vector3 Normal;
        public long WorkedAt;
        public int Stuck;
    }

    private static readonly ConcurrentDictionary<Entity, State> States = new();
    private static readonly ConcurrentDictionary<string, byte> Said = new();
    private static readonly object Gate = new();
    private static volatile int _front;   // Vorderseite der Schilde: 1 = -Z, -1 = +Z, 0 = noch nicht erkannt

    [After(typeof(TransformsFinalized))]
    private class GraderTick : JobGroup
    {
    }

    [GraderTick]
    [MustHave(typeof(CubeGridComponent))]
    private static void Tick(Entity entity)
    {
        try
        {
            long now = Stopwatch.GetTimestamp() * 1000 / Stopwatch.Frequency;
            State state = States.GetOrAdd(entity, _ => new State());
            Switch(state, now);
            if (state.LookedAt == 0 || now - state.LookedAt > LookEveryMs)
            {
                state.LookedAt = now;
                Look(entity, state);
            }
            Choose(state, now);
            Height(entity, state);
            if (!Held(state) || now - state.SteppedAt < StepEveryMs)
                return;
            state.SteppedAt = now;
            Drive(entity, state);
        }
        catch (Exception e)
        {
            Once("fehler:" + e.GetType().Name, "Fehler: " + e);
        }
    }

    /// Sucht das in der Leiste ausgewählte "Control" für dieses Schild.
    private static void Choose(State state, long now)
    {
        if (state.Block == null) { state.Tool = null; return; }
        if (state.Tool != null && !Hand.Alive(state.Tool)) state.Tool = null;
        if (now - state.SearchedAt < SearchEveryMs) return;
        state.SearchedAt = now;
        bool had = state.Tool != null;
        state.Tool = Hand.Find(state.Block);
        if (state.Tool != null && !had) Once("gewählt", "Schild in der Leiste ausgewählt.");
    }

    /// Nur solange die linke Maustaste gehalten wird. Ohne festgelegte Höhe gilt die beim ersten Drücken.
    private static bool Held(State state)
    {
        if (state.Tool == null || !Hand.Left(state.Tool))
        {
            if (state.Active) Restart(state);
            state.Active = false;
            return false;
        }
        if (!state.Active)
        {
            state.Active = true;
            Restart(state);
            state.Stuck = 0;
            state.WorkedAt = 0;
            Once("hält", "Linke Maustaste gehalten, das Schild arbeitet.");
        }
        return true;
    }

    /// Zweimal kurz hintereinander: Modus wechseln.
    private static void Switch(State state, long now)
    {
        if (state.Power == null) return;
        bool on = state.Power.Enabled;
        if (on == state.WasOn) return;
        state.WasOn = on;
        Restart(state);
        state.LookedAt = 0;   // gleich neu nachsehen
        if (!on) return;
        if (now - state.OnAt > SwitchMs) { state.OnAt = now; return; }
        state.OnAt = long.MinValue / 2;
        state.Slope = !state.Slope;
        Forget(state);
        Say(state.Slope ? "Modus 2: Neigung des Schilds." : "Modus 1: waagerecht.");
        Rename(state.Power, state.Slope);
        state.Name = NameOf(state.Power);
    }

    private static void Rename(PowerableBlockComponent block, bool slope)
    {
        try
        {
            string name = NameOf(block).Replace(SlopeMark, "").TrimEnd();
            block.DisplayName = new LocalizableText(slope ? name + " " + SlopeMark : name);
        }
        catch (Exception e) { Once("name", "Name nicht geändert: " + e.Message); }
    }

    /// Wunsch aus Control Panel oder Werkzeugleiste in den Blocknamen schreiben. Alles Weitere macht Look über den Namen.
    private static void ApplyWish(PowerableBlockComponent block, DozerMode mode)
    {
        int wish = mode.Wish;
        bool slope = NameOf(block).Contains(SlopeMark);
        if (wish != DozerMode.None)
        {
            bool want = wish == DozerMode.Sloped;
            if (want != slope) Rename(block, want);
            slope = want;
        }
        mode.Slope = slope;
        if (wish != DozerMode.None) System.Threading.Interlocked.CompareExchange(ref mode.Wish, DozerMode.None, wish);
    }

    private static string NameOf(PowerableBlockComponent block)
    {
        string raw = block.DisplayName.RawText;
        return string.IsNullOrEmpty(raw) ? block.DisplayName.ToString() ?? "" : raw;
    }

    /// Bewegung vergessen, die festgelegte Höhe bleibt.
    private static void Restart(State state) { state.Last = null; state.Stuck = StuckTries; }

    private static void Forget(State state) { state.Anchor = null; Restart(state); }

    private static void Look(Entity grid, State state)
    {
        foreach (var key in States.Keys)   // Fahrzeuge, die es nicht mehr gibt
            if (key.Scene == null) States.TryRemove(key, out _);

        PanelSupport.OfferControl();
        Entity found = null;
        Blade blade = null, widest = null;
        PowerableBlockComponent power = null;
        bool chosen = false;
        grid.TryGet<CubeGridComponent>()?.VisitAllBlocksWithComponent<CubeBlockComponent>(b =>
        {
            if (b.Entity.GetComposition()?.Guid is not { } id || !Blades.TryGetValue(id, out Blade kind)) return;
            // Ausgeschaltet ruht das Schild.
            PowerableBlockComponent own = null;
            DozerMode mode = null;
            foreach (var c in b.Entity.Components)
                if (c is PowerableBlockComponent p) own = p;
                else if (c is DozerMode m) mode = m;
            if (own != null && mode != null) ApplyWish(own, mode);
            // Zuerst das in der Leiste ausgewählte Schild, dann eingeschaltete, dann das breiteste.
            bool on = own is not { Enabled: false }, wasOn = power is not { Enabled: false };
            bool picked = Hand.Find(b.Entity) != null;
            bool better = widest == null || (picked != chosen ? picked : on != wasOn ? on : kind.HalfWidth > widest.HalfWidth);
            if (!better) return;
            widest = kind;
            power = own;
            chosen = picked;
            found = on ? b.Entity : null;
            blade = on ? kind : null;
        }, false);

        if (found == null) Restart(state);
        else if (state.Block == null) Say("Schild gefunden.");
        if (blade != null && state.Blade != null && state.Blade != blade) Forget(state);   // anderes Schild
        if (state.Power != power)
        {
            state.Power = power;
            state.WasOn = power is { Enabled: true };
            state.OnAt = long.MinValue / 2;
            state.Name = null;
        }
        if (power != null && NameOf(power) is { } name && name != state.Name)   // neu oder umbenannt
        {
            state.Name = name;
            bool slope = name.Contains(SlopeMark);
            if (slope != state.Slope) { state.Slope = slope; Forget(state); Say(slope ? "Modus 2 (Name)." : "Modus 1 (Name)."); }
        }
        if (state.Block != found) state.Tool = null;
        state.Block = found;
        if (blade != null) state.Blade = blade;   // auch ausgeschaltet bleibt die Höhe gemerkt
    }

    private static Vector3D Centre(in WorldTransform blockAt) =>
        blockAt.Position + Vector3.Transform(new Vector3(0.125f, 0.125f, 0.125f), blockAt.Orientation);

    private static bool TryLevel(Entity grid, out Vector3 level)
    {
        Vector3 gravity = grid.Data.TryGet<GravityEffectData>(out GravityEffectData ge) ? ge.GravitySum : Vector3.Zero;
        float g = gravity.Length();
        level = g >= 0.5f ? gravity * (-1f / g) : Vector3.Zero;
        return g >= 0.5f;
    }

    /// Modus 1 auf Planeten: gegen die Schwerkraft. Modus 2 oder ohne Schwerkraft: Oberseite des Schilds.
    private static bool TryUp(Entity grid, State state, in WorldTransform blockAt, out Vector3 up)
    {
        up = Vector3.Transform(Vector3.UnitY, blockAt.Orientation);
        if (!TryLevel(grid, out Vector3 level)) return true;
        if (state.Slope) return Vector3.Dot(up, level) >= MaxTilt;
        up = level;
        return true;
    }

    /// Rechtsklick legt die Ebene an der Unterkante des Schilds fest. Sie gilt bis zum nächsten Rechtsklick.
    private static void Height(Entity grid, State state)
    {
        if (state.Block == null) { state.WasRight = false; return; }
        WorldTransform blockAt = state.Block.Data.GetWorldTransform();
        bool right = state.Tool != null && Hand.Right(state.Tool), click = right && !state.WasRight;
        state.WasRight = right;
        if (click && TryUp(grid, state, blockAt, out Vector3 up))
        {
            Restart(state);
            state.Stuck = 0;
            state.Anchor = Centre(blockAt) + up * -state.Blade.EdgeHeight;
            state.Normal = up;
            Say("Höhe mit Rechtsklick festgelegt.");
        }
        // Modus 1: die Ebene folgt der Krümmung des Planeten, sonst stimmt die gemerkte Höhe weiter weg nicht mehr.
        else if (!state.Slope && state.Anchor is { } anchor && TryLevel(grid, out Vector3 level))
        {
            Vector3D at = Centre(blockAt);
            state.Anchor = at + state.Normal * Vector3.Dot((Vector3)(anchor - at), state.Normal);
            state.Normal = level;
        }
    }

    private static void Drive(Entity grid, State state)
    {
        if (!grid.Data.TryGet<RigidBodyData>(out RigidBodyData body)) return;
        Vector3 velocity = body.LinearVelocity;
        Vector3 com = grid.Data.TryGet<RigidBodyMassProperties>(out RigidBodyMassProperties mp) ? mp.CenterOfMass : Vector3.Zero;
        WorldTransform gridAt = grid.Data.GetWorldTransform();
        WorldTransform blockAt = state.Block.Data.GetWorldTransform();
        Vector3D centre = Centre(blockAt);

        Vector3 up = state.Normal;
        if (state.Anchor == null && !TryUp(grid, state, blockAt, out up)) return;
        Vector3D edge = centre + up * -state.Blade.EdgeHeight;
        // Zu weit über oder unter der gemerkten Höhe: ruhen, sonst entstünde ein Tunnel oder ein Klotz.
        float offset = state.Anchor is { } plane ? Vector3.Dot((Vector3)(plane - edge), up) : 0f;
        if (offset < -CutHeight || offset > FillDepth)
        {
            Restart(state);
            Once("weit", "Zu weit von der festgelegten Höhe entfernt, das Schild ruht.");
            return;
        }

        Vector3 flat = velocity - up * Vector3.Dot(velocity, up);
        float speed = flat.Length();
        Vector3 toEdge = (Vector3)(edge - (gridAt.Position + Vector3.Transform(com, gridAt.Orientation)));
        Vector3 forward;
        long now = Stopwatch.GetTimestamp() * 1000 / Stopwatch.Frequency;
        if (speed >= MinSpeed)
        {
            if (speed > MaxSpeed || Vector3.Dot(toEdge, flat) <= 0)   // nur vorwärts
            {
                state.Stuck = StuckTries;
                return;
            }
            if (state.Last is { } last && (edge - last).Length() < MinStep) return;
            forward = flat * (1f / speed);
            float facing = Vector3.Dot(Vector3.Transform(-Vector3.UnitZ, blockAt.Orientation), forward);
            if (Math.Abs(facing) > 0.7f) _front = facing > 0 ? 1 : -1;
            state.Stuck = 0;
        }
        else
        {
            // Im Stand oder am Hügel hängen geblieben: vor dem Schild arbeiten.
            if (_front == 0 || state.Stuck >= StuckTries || now - state.WorkedAt < StuckEveryMs) return;
            forward = Vector3.Transform(Vector3.UnitZ * -_front, blockAt.Orientation);
            forward -= up * Vector3.Dot(forward, up);
            if (forward.Length() < 0.5f) return;
            forward *= 1f / forward.Length();
            state.Stuck++;
        }
        float swept = state.Last is { } before ? Math.Clamp(Vector3.Dot((Vector3)(edge - before), forward), 0f, MaxSweep) : 0f;
        float back = Back + swept;
        state.Last = edge;
        state.WorkedAt = now;

        if (state.Anchor is not { } anchor)
        {
            state.Anchor = anchor = edge;
            state.Normal = up;
            Say("Höhe beim ersten Drücken festgelegt.");
        }
        float reach = state.Blade.Front + Ahead;
        Vector3D onPlane = edge + up * Vector3.Dot((Vector3)(anchor - edge), up) + forward * ((reach - back) / 2);
        lock (Gate)
        {
            if (Voxels.Level(grid.GetSession(), onPlane, Quaternion.CreateFromForwardUp(forward, up), up,
                    new Vector3(state.Blade.HalfWidth, 0, (back + reach) / 2), CutHeight, FillDepth))
                Once("ebnet", "Gelände wird geebnet.");
        }
    }

    internal static void Say(string text) => Log.Default?.WriteLine("[SE2Grader] " + text);

    internal static void Once(string key, string text)
    {
        if (Said.TryAdd(key, 0)) Say(text);
    }
}
