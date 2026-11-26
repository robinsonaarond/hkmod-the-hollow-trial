using System.Collections.Generic;
using System.Linq;
using Gauntlet.Core;
using HutongGames.PlayMaker;

namespace Gauntlet.Mod
{
    internal sealed class FuryEffects
    {
        private readonly Dictionary<FsmState, FsmStateAction[]> originalChecks = new Dictionary<FsmState, FsmStateAction[]>();
        private readonly Dictionary<FsmState, FsmTransition[]> originalTransitions = new Dictionary<FsmState, FsmTransition[]>();
        private HeroController hero;
        private PlayMakerFSM fury;

        internal void Sync(Run run)
        {
            var knight = HeroController.instance;
            if (!run.IsActive || run.Stack(Upgrade.Fury) == 0 || knight == null)
            {
                Restore();
                return;
            }

            if (fury == null || hero != knight)
            {
                Restore();
                var effects = knight.transform.Find("Charm Effects");
                var nativeFury = effects == null ? null : FSMUtility.LocateFSM(effects.gameObject, "Fury");
                if (nativeFury == null) return;
                Bind(run, knight, nativeFury);
            }

            // The native Idle state only starts a health check on damage.
            // Also start it when a card or charm toggle makes Fury eligible.
            if (fury.ActiveStateName == "Idle" && ShouldActivate(run))
                fury.SetState("Get Ref");
            else if (IsActivatingOrActive(fury.ActiveStateName) && !ShouldActivate(run))
                fury.SetState("Deactivate");
        }

        private void Bind(Run run, HeroController knight, PlayMakerFSM nativeFury)
        {
            hero = knight;
            fury = nativeFury;
            fury.Fsm.InitData();
            ReplaceCheck(run, "Check HP", "FURY", "CANCEL");
            ReplaceCheck(run, "Recheck", "RETURN", "FINISHED");
            ReplaceCheck(run, "Joni Check", "RETURN", "CANCEL");

            // A full heal can still be within the current rank's threshold.
            var recheck = fury.Fsm.GetState("Recheck");
            foreach (string name in new[] { "Activate", "Stay Furied" })
            {
                var state = fury.Fsm.GetState(name);
                originalTransitions.Add(state, state.Transitions);
                state.Transitions = state.Transitions.Select(transition =>
                    transition.EventName == "HERO HEALED FULL" ? new FsmTransition
                    {
                        FsmEvent = transition.FsmEvent,
                        ToState = recheck.Name,
                        ToFsmState = recheck
                    } : transition).ToArray();
            }
        }

        private void ReplaceCheck(Run run, string stateName, string active, string inactive)
        {
            var state = fury.Fsm.GetState(stateName);
            originalChecks.Add(state, state.Actions);
            var check = new MaskCheck(run, active, inactive);
            check.Init(state);
            state.Actions = new FsmStateAction[] { check };
        }

        private static bool ShouldActivate(Run run)
        {
            var player = PlayerData.instance;
            return player != null && player.health > 0 && run.FuryActive(player.health + player.healthBlue);
        }

        private static bool IsActivatingOrActive(string state) =>
            state == "Get Ref" || state == "Activate" || state == "Stay Furied" ||
            state == "HP Pause" || state == "Recheck" || state == "Joni Check";

        internal void Restore()
        {
            if (fury != null && IsActivatingOrActive(fury.ActiveStateName))
                fury.SetState("Deactivate");
            foreach (var entry in originalChecks) entry.Key.Actions = entry.Value;
            foreach (var entry in originalTransitions) entry.Key.Transitions = entry.Value;
            originalChecks.Clear();
            originalTransitions.Clear();
            fury = null;
            hero = null;
        }

        private sealed class MaskCheck : FsmStateAction
        {
            private readonly Run run;
            private readonly FsmEvent active, inactive;

            internal MaskCheck(Run run, string active, string inactive)
            {
                this.run = run;
                this.active = FsmEvent.GetFsmEvent(active);
                this.inactive = FsmEvent.GetFsmEvent(inactive);
            }

            public override void OnEnter()
            {
                Fsm.Event(ShouldActivate(run) ? active : inactive);
                Finish();
            }
        }
    }
}
