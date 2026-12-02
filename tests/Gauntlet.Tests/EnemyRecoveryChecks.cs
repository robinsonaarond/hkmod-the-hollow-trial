using System;
using System.Linq;
using Gauntlet.Core;

internal static class EnemyRecoveryChecks
{
    internal static void Verify(Action<bool, string> check)
    {
        var recovery = new EnemyRecovery(25);
        check(recovery.Observe(true, 11, 1) == EnemyRecoveryAction.None && recovery.Health == 11,
            "Recovery did not retain damaged enemy health");
        check(recovery.Observe(false, 0, 0.25f) == EnemyRecoveryAction.None, "One inactive frame triggered a respawn");
        check(recovery.Observe(false, 0, 0) == EnemyRecoveryAction.None, "Paused time advanced recovery");
        check(recovery.Observe(true, 11, 0) == EnemyRecoveryAction.None, "Native reactivation failed");
        check(recovery.Observe(false, 0, 0.25f) == EnemyRecoveryAction.None, "Reactivation did not reset the grace period");
        check(recovery.Observe(false, 0, 0.25f) == EnemyRecoveryAction.Respawn && recovery.Health == 11,
            "Missing enemy was not recovered at its previous health");
        check(recovery.Observe(false, 0, 0.5f) == EnemyRecoveryAction.Respawn, "Second recovery missing");
        check(recovery.Observe(false, 0, 0.5f) == EnemyRecoveryAction.ReturnToHall && recovery.Respawns == 2,
            "Repeated disappearance can create an infinite respawn loop");

        var run = new Run(new[] { TrialWaves.Create()[28] }); run.Start(1);
        int rosterSize = run.CurrentWave.EnemyCount;
        long token = run.WaveToken;
        var slot = new EnemyRecovery(25);
        slot.Observe(false, 0, 0.5f);
        check(run.Experience == 0 && run.EnemiesRemaining == rosterSize && run.WaveToken == token,
            "Disappearance must not grant a kill, XP, or a new wave token");
        check(run.EnemyKilled(token, 0) && !run.EnemyKilled(token, 0) && run.EnemiesRemaining == rosterSize - 1,
            "Replacement's original roster slot must award only one kill");
        var guards = TrialWaves.Create().Where(w => w.Enemies.Any(e => e.Kind == EnemyKind.HuskGuard)).ToArray();
        check(guards.Select(w => w.Number).SequenceEqual(new[] { 10, 11, 15, 20 })
            && guards.Select(w => w.Enemies.Count(e => e.Kind == EnemyKind.HuskGuard)).SequenceEqual(new[] { 1, 2, 2, 1 }),
            "Husk Guard replacement changed the requested counts or waves");
    }
}
