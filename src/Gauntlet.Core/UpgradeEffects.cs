using System;

namespace Gauntlet.Core
{
    public static class UpgradeEffects
    {
        public const float FinalShadeRechargeSeconds = 0.05f;

        public static int PoisonAvoidancePercent(int rank) => Math.Min(100, 35 * rank);

        public static float CrystalChargeMultiplier(int rank) => rank switch
        {
            1 => 0.70f,
            2 => 0.45f,
            3 => 0.20f,
            _ => 1f
        };

        public static int CrystalDashDamage(int rank, int nailDamage) =>
            rank == 3 ? nailDamage : Math.Max(2, (rank * nailDamage + 1) / 3);

        public static float SprintSpeedMultiplier(int rank) => 1f + 0.20f * Math.Max(0, rank - 1);
        public static float SharpShadowDistanceMultiplier(int rank) => 1f + 0.15f * rank;
        public static float SharpShadowDamageMultiplier(int rank) => 1f + 0.25f * rank;

        public static int SummonDamagePercent(int rank) => 20 * rank;
        public static int HatchRate(int rank) => Math.Max(1, Math.Min(rank, 3));
        public static bool FreeHatchlings(int rank) => rank >= 4;
        public static int WeaverlingCount(int rank) => 3 + 2 * rank;
        public static int GrimmchildFireRate(int rank) => Math.Max(1, rank);
        public static float CloudRankMultiplier(int rank) => 1f + 0.5f * Math.Max(0, rank - 1);

        public static float ShadeRecharge(float nativeSeconds, int rank) => rank switch
        {
            2 => nativeSeconds * 0.60f,
            3 => nativeSeconds * 0.30f,
            4 => FinalShadeRechargeSeconds,
            _ => nativeSeconds
        };
    }
}
