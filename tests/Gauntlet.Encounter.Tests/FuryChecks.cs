using System;
using System.Linq;
using Gauntlet.Core;
using Gauntlet.Mod;
using HutongGames.PlayMaker;
using UnityEngine;

internal static class FuryChecks
{
    internal static void Verify(Action<bool, string> check)
    {
        var run = new Run(new[] { new Wave(1, "Fury ranks",
            Enumerable.Repeat(new EncounterEnemy(EnemyKind.BrokenVessel), 3500).ToArray()) });
        run.Start(7);
        var hero = HeroController.instance;
        var charmEffects = new GameObject("Charm Effects");
        charmEffects.transform.SetParent(hero.transform, false);
        var native = charmEffects.AddComponent<PlayMakerFSM>();
        native.FsmName = "Fury";
        native.FsmStates = new[] { "Check HP", "Recheck", "Joni Check", "Activate", "Stay Furied", "Deactivate", "Get Ref" }
            .Select(name => new FsmState(native.Fsm) { Name = name, Actions = new[] { new FsmStateAction() } }).ToArray();
        var states = native.FsmStates.ToDictionary(state => state.Name);
        var originalCheck = states["Check HP"].Actions;
        var fullHeal = new FsmTransition { FsmEvent = FsmEvent.GetFsmEvent("HERO HEALED FULL"), ToFsmState = states["Deactivate"] };
        states["Activate"].Transitions = new[] { fullHeal };
        var originalActivation = states["Activate"].Actions;
        var fury = new FuryEffects();
        var player = PlayerData.instance;
        int enemy = 0;
        for (int rank = 1; rank <= 5; rank++)
        {
            while (run.IsActive && run.Stack(Upgrade.Fury) < rank)
            {
                if (run.Phase == RunPhase.Combat) run.EnemyKilled(run.WaveToken, enemy++);
                else if (run.Offer.Any(card => card.Id == Upgrade.Fury)) run.Choose(Upgrade.Fury);
                else run.Skip();
            }
            check(run.Stack(Upgrade.Fury) == rank, "Fury draft did not reach its expected rank");
            for (int masks = 0; masks <= 6; masks++)
                check(run.FuryActive(masks) == (masks > 0 && masks <= rank), "Fury used the wrong remaining-masks threshold");
        }
        check(run.MaximumMasks == 5, "Fury test did not preserve the unupgraded mask count");
        player.health = 5;
        native.ActiveStateName = "Idle";
        fury.Sync(run);
        check(native.ActiveStateName == "Get Ref" && states["Activate"].Actions == originalActivation,
            "Rank five at full beginner health did not enter native Fury activation");
        check(states["Activate"].Transitions.Single().ToFsmState == states["Recheck"], "Full healing bypassed the ranked health check");
        states["Recheck"].Actions.Single().OnEnter();
        check(native.Fsm.SentEvents.Last() == "RETURN", "Rank five shut off at five masks");

        player.healthBlue = 1;
        states["Check HP"].Actions.Single().OnEnter();
        states["Joni Check"].Actions.Single().OnEnter();
        check(native.Fsm.SentEvents.TakeLast(2).All(name => name == "CANCEL"), "Blue masks did not count toward the threshold");
        player.health = 4;
        states["Check HP"].Actions.Single().OnEnter();
        check(native.Fsm.SentEvents.Last() == "FURY", "Mixed mask types failed to trigger Fury at the threshold");
        run.SetCharmEnabled(6, false);
        fury.Sync(run);
        check(native.ActiveStateName == "Deactivate", "Unequipping did not turn off native Fury");

        run.Abandon();
        fury.Sync(run);
        check(states["Check HP"].Actions == originalCheck && states["Activate"].Transitions.Single() == fullHeal,
            "Fury left its trial-only state changes installed");
        player.health = player.healthBlue = 0;
        UnityEngine.Object.Destroy(charmEffects);
    }
}
