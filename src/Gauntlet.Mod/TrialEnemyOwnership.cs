using System;
using System.Reflection;

namespace Gauntlet.Mod
{
    internal static class TrialEnemyOwnership
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        private static FieldInfo Required(string name) => typeof(HealthManager).GetField(name, Fields)
            ?? throw new InvalidOperationException("Unsupported HealthManager room ownership field: " + name);
        private static readonly FieldInfo BattleScene = Required("battleScene");
        private static readonly FieldInfo NotifiedBattleScene = Required("notifiedBattleScene");
        private static readonly FieldInfo KilledObject = Required("sendKilledToObject");
        private static readonly FieldInfo KilledName = Required("sendKilledToName");
        private static readonly FieldInfo KilledTarget = Required("sendKilledTo");

        internal static void DetachRoom(HealthManager health)
        {
            // Preloaded encounter enemies can retain an unloaded room's Battle
            // Scene. Native Die() dereferences it through LocateFSM; the v77
            // repacked Gruzzer reference crashed Unity here on a killing hit.
            // Clear without examining the old Unity object. The trial's OnDeath
            // callback owns wave completion, not the source room's battle FSM.
            BattleScene.SetValue(health, null);
            NotifiedBattleScene.SetValue(health, true);
            // Start() resolves these serialized KILLED targets. Clear the cached
            // target too in case initialization already ran before preloading.
            KilledObject.SetValue(health, null);
            KilledName.SetValue(health, "");
            KilledTarget.SetValue(health, null);
        }
    }
}
