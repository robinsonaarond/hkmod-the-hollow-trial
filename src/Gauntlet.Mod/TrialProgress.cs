namespace Gauntlet.Mod
{
    // Modding API stores this alongside the active Hollow Knight save slot.
    public sealed class TrialProgress
    {
        public bool Attuned;
        public bool Ascended;
        public bool Radiant;

        internal bool Record(int tier)
        {
            switch (tier)
            {
                case 2: if (Radiant) return false; Radiant = true; return true;
                case 1: if (Ascended) return false; Ascended = true; return true;
                default: if (Attuned) return false; Attuned = true; return true;
            }
        }

        internal BossStatue.Completion StatueCompletion(bool selected)
        {
            var state = BossStatue.Completion.None;
            state.isUnlocked = state.hasBeenSeen = true;
            state.usingAltVersion = selected;
            state.completedTier1 = Attuned;
            state.completedTier2 = Ascended;
            state.completedTier3 = Radiant;
            return state;
        }

        internal static string TierName(int tier)
            => tier == 2 ? "Radiant" : tier == 1 ? "Ascended" : "Attuned";
    }
}
