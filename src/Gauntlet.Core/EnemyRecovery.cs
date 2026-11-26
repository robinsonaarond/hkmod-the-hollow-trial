using System;

namespace Gauntlet.Core
{
    public enum EnemyRecoveryAction { None, Respawn, ReturnToHall }

    // A missing object is not a kill. Keep the original roster slot and its
    // last observed health, with a small grace period for native activation.
    public sealed class EnemyRecovery
    {
        public const float GraceSeconds = 0.5f;
        public const int MaximumRespawns = 2;
        public int Health { get; private set; }
        public int Respawns { get; private set; }
        private float missingSeconds;
        public EnemyRecovery(int health) { Health = Math.Max(1, health); }
        public EnemyRecoveryAction Observe(bool present, int health, float elapsed)
        {
            if (present)
            {
                missingSeconds = 0;
                if (health > 0) Health = health;
                return EnemyRecoveryAction.None;
            }
            missingSeconds += Math.Max(0, elapsed);
            if (missingSeconds < GraceSeconds) return EnemyRecoveryAction.None;
            missingSeconds = 0;
            if (Respawns >= MaximumRespawns) return EnemyRecoveryAction.ReturnToHall;
            Respawns++;
            return EnemyRecoveryAction.Respawn;
        }
    }
}
