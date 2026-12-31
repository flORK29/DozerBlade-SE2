// Steuerung mit dem echten "Control" des Spiels, wie beim Bohrer: in der Leiste auswählen, dann linke und rechte Maustaste.
// Das Werkzeug des Bohrers beachtet nur Blöcke mit Bohrkopf. Ein Schild lässt es in Ruhe, merkt sich aber die Tasten.
using System;
using System.Reflection;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks.Tools;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;

namespace SE2Grader;

internal static class Hand
{
    private static readonly FieldInfo Primary = typeof(DrillBlockToolComponent).GetField("_primaryActive", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo Secondary = typeof(DrillBlockToolComponent).GetField("_secondaryActive", BindingFlags.Instance | BindingFlags.NonPublic);

    /// Das in einer Leiste ausgewählte Werkzeug, das diesen Block steuert, sonst null.
    public static DrillBlockToolComponent Find(Entity block)
    {
        if (Primary == null || Secondary == null)
        {
            Grader.Once("tasten", "Die Tasten des Werkzeugs sind nicht lesbar, das Schild lässt sich nicht steuern.");
            return null;
        }
        Session session = block?.GetSession();
        if (session == null) return null;
        foreach (Entity entity in session.GetEntitiesOfType<DrillBlockToolComponent>())
        {
            if (entity?.Scene == null) continue;
            BlockToolTargetsComponent targets = entity.TryGet<BlockToolTargetsComponent>();
            if (targets?.Tile == null || targets.Holder == null) continue;
            bool mine = false;
            targets.EnumerateBlocks(b => mine |= b == block);
            if (mine) return entity.TryGet<DrillBlockToolComponent>();
        }
        return null;
    }

    public static bool Alive(DrillBlockToolComponent tool) => tool?.Entity?.Scene != null;
    public static bool Left(DrillBlockToolComponent tool) => (bool)Primary.GetValue(tool);
    public static bool Right(DrillBlockToolComponent tool) => (bool)Secondary.GetValue(tool);
}
