using System.Linq;
using Gauntlet.Core;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace Gauntlet.Mod
{
    internal static class TrialEnemySetup
    {
        internal static bool UsesMossyControl(EnemyKind kind) =>
            kind == EnemyKind.MossCharger || kind == EnemyKind.MassiveMossCharger;

        internal static bool UsesTwisterControl(EnemyKind kind) =>
            kind == EnemyKind.SoulTwister || kind == EnemyKind.VoltTwister;

        internal static bool HasMixedWaveBossCorpse(EnemyKind kind) =>
            kind == EnemyKind.MassiveMossCharger || kind == EnemyKind.BroodingMawlek || kind == EnemyKind.GodTamerBeast;

        internal static void Configure(GameObject enemy, EnemyKind kind, float left, float right, float floor, float roof)
        {
            if (UsesMossyControl(kind))
            {
                var control = FSMUtility.LocateFSM(enemy, "Mossy Control");
                control.Fsm.InitData();
                ConfigureMossCharger(control, left, right, floor, roof);
            }
            else if (UsesTwisterControl(kind))
            {
                var control = FSMUtility.LocateFSM(enemy, kind == EnemyKind.SoulTwister ? "Mage" : "Electric Mage");
                control.Fsm.InitData();
                ConfigureTwister(control, left, right, floor, roof);
            }
            else if (kind == EnemyKind.BroodingMawlek)
            {
                var control = FSMUtility.LocateFSM(enemy, "Mawlek Control");
                control.Fsm.InitData();
                var init = control.Fsm.GetState("Init");
                foreach (var gravity in init.Actions.OfType<SetGravity2dScale>()) gravity.gravityScale.Value = 1f;
                Redirect(control, init, "FINISHED", "Start");
            }
            else if (kind == EnemyKind.GodTamerBeast)
            {
                var control = FSMUtility.LocateFSM(enemy, "Control");
                control.Fsm.InitData();
                Redirect(control, control.Fsm.GetState("Init"), "FINISHED", "Wake");
            }
        }

        private static void ConfigureMossCharger(PlayMakerFSM control, float left, float right, float floor, float roof)
        {
            // The charge controller uses its own range to pick emergence sides.
            // Give the detached trigger arena bounds and keep the native attacks.
            var range = control.transform.Find("Attack Range").GetComponent<BoxCollider2D>();
            range.offset = range.transform.InverseTransformPoint(new Vector3((left + right) * 0.5f, (floor + roof) * 0.5f));
            range.size = new Vector2((right - left) / Mathf.Abs(range.transform.lossyScale.x),
                (roof - floor + 2f) / Mathf.Abs(range.transform.lossyScale.y));

            var init = control.Fsm.GetState("Init");
            init.Actions = init.Actions.Where(action => !(action is GGCheckIfBossScene) && !(action is PlayerDataBoolTest))
                .Concat(new FsmStateAction[]
                {
                    SetFloat(init, "X Min", left + 1.5f), SetFloat(init, "X Max", right - 1.5f)
                }).ToArray();
            Redirect(control, init, "FINISHED", "Hidden");
        }

        private static void ConfigureTwister(PlayMakerFSM control, float left, float right, float floor, float roof)
        {
            // Their source rooms supply tagged teleport planes. Sample an
            // arena rectangle and keep native distance and line-of-sight checks.
            var bounds = control.FsmVariables;
            bounds.FindFsmFloat("X Min").Value = left + 3f;
            bounds.FindFsmFloat("X Max").Value = right - 3f;
            bounds.FindFsmFloat("Y Min").Value = floor + 3f;
            bounds.FindFsmFloat("Y Max").Value = roof - 2f;
            var target = control.Fsm.GetState("Select Target");
            target.Actions = target.Actions.Where(action => !(action is GetRandomObject) && !(action is GetColliderRange)).ToArray();

            // The trial has no source-room roam sensors. Wake directly and
            // continue fighting wherever the Knight moves in this arena.
            Redirect(control, control.Fsm.GetState("Init"), "FINISHED", "Wake");
            foreach (var state in control.FsmStates)
                state.Actions = state.Actions.Where(action => !(action is BoolTest test &&
                    test.boolVariable.Name == "Roam Range")).ToArray();
            foreach (var move in control.Fsm.GetState("Wake").Actions.OfType<RandomFloat>())
            {
                move.min.Value = 0f;
                move.max.Value = 0f;
            }
        }

        private static SetFloatValue SetFloat(FsmState state, string name, float value)
        {
            var action = new SetFloatValue { floatVariable = state.Fsm.Variables.FindFsmFloat(name), floatValue = new FsmFloat { Value = value } };
            action.Init(state);
            return action;
        }

        private static void Redirect(PlayMakerFSM control, FsmState from, string eventName, string toState)
        {
            var to = control.Fsm.GetState(toState);
            var transition = from.Transitions.Single(t => t.EventName == eventName);
            transition.ToState = to.Name;
            transition.ToFsmState = to;
        }
    }
}
