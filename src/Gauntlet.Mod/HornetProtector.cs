using System;
using System.Linq;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace Gauntlet.Mod
{
    internal static class HornetProtector
    {
        internal const float ArrivalHeight = 5f;

        internal static void Validate(GameObject prefab)
        {
            var control = prefab.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Control");
            if (control == null || prefab.GetComponent<HealthManager>() == null ||
                !new[] { "Init", "GG Fall", "GG Land", "GG Reset", "Flourish", "Idle", "A Dash" }
                    .All(n => control.FsmStates.Any(s => s.Name == n)) ||
                !new[] { "Floor Y", "Roof Y", "Left X", "Right X", "Wall X Left", "Wall X Right", "Throw X L", "Throw X R" }
                    .All(n => control.FsmVariables.FindFsmFloat(n) != null))
                throw new InvalidOperationException("Unsupported Hornet Protector control layout.");
        }

        internal static void Configure(GameObject boss, float left, float right, float floor, float ceiling, Action<string> report = null)
        {
            Validate(boss);
            var control = boss.GetComponents<PlayMakerFSM>().Single(f => f.FsmName == "Control");
            // First activation loads serialized actions unless InitData has run.
            control.Fsm.InitData();
            var renderer = boss.GetComponent<Renderer>();
            var collider = boss.GetComponent<BoxCollider2D>();
            var body = boss.GetComponent<Rigidbody2D>();
            if (renderer == null || collider == null || body == null)
                throw new InvalidOperationException("Hornet Protector is missing her renderer, collider or rigidbody.");

            // Put Hornet slightly in front of the arena's scenery at spawn.
            // The source room's SetZ would overwrite this after its delay.
            var depth = boss.GetComponent<SetZ>();
            if (depth != null) depth.enabled = false;
            var position = boss.transform.position;
            position.z = -0.1f;
            boss.transform.position = position;

            // Godhome Hornet's original floor is y=27. Her dive lands 0.55 above it.
            float oldFloor = control.FsmVariables.FindFsmFloat("Floor Y").Value;
            foreach (string name in new[] { "Floor Y", "Min Dstab Height" })
            {
                var value = control.FsmVariables.FindFsmFloat(name);
                if (value != null) value.Value += floor + 0.55f - oldFloor;
            }
            control.FsmVariables.FindFsmFloat("Roof Y").Value = ceiling - 1.5f;
            control.FsmVariables.FindFsmFloat("Left X").Value = left + 2;
            control.FsmVariables.FindFsmFloat("Right X").Value = right - 2;
            control.FsmVariables.FindFsmFloat("Wall X Left").Value = left + 1;
            control.FsmVariables.FindFsmFloat("Wall X Right").Value = right - 1;
            control.FsmVariables.FindFsmFloat("Throw X L").Value = left + 8;
            control.FsmVariables.FindFsmFloat("Throw X R").Value = right - 8;
            var constraint = boss.GetComponent<ConstrainPosition>();
            if (constraint != null)
            {
                constraint.xMin = left + 1; constraint.xMax = right - 1;
                constraint.yMin = floor + 0.55f; constraint.yMax = ceiling - 1.5f;
            }
            // Spawn height replaces GG Intro 1's room-specific translation.
            // Keep native fall/landing, flourish and attacks. Skip the music cue.
            var fall = control.FsmStates.Single(s => s.Name == "GG Fall");
            RedirectFinished(control.FsmStates.Single(s => s.Name == "Init"), fall);
            RedirectFinished(control.FsmStates.Single(s => s.Name == "GG Reset"),
                control.FsmStates.Single(s => s.Name == "Flourish"));
            fall.Actions = new FsmStateAction[] { new BeginFall(renderer, collider, body, report) }
                .Concat(fall.Actions.Where(action => !(action is SetMeshRenderer) &&
                    !(action is SetCollider) && !(action is SetIsKinematic2d))).ToArray();
            boss.GetComponent<HealthManager>().IsInvincible = false;
            boss.GetComponent<DamageHero>().damageDealt = 1; // Native GG Reset value.
            NativeBoss.SuppressCompletion(boss);
        }

        private static void RedirectFinished(FsmState source, FsmState target)
        {
            var transition = source.Transitions.Single(item => item.EventName == "FINISHED");
            transition.ToState = target.Name;
            transition.ToFsmState = target;
        }

        private sealed class BeginFall : FsmStateAction
        {
            private readonly Renderer renderer;
            private readonly BoxCollider2D collider;
            private readonly Rigidbody2D body;
            private readonly Action<string> report;

            internal BeginFall(Renderer renderer, BoxCollider2D collider, Rigidbody2D body, Action<string> report)
            {
                this.renderer = renderer;
                this.collider = collider;
                this.body = body;
                this.report = report;
            }

            public override void OnEnter()
            {
                renderer.enabled = true;
                collider.enabled = true;
                body.bodyType = RigidbodyType2D.Dynamic;
                var position = body.transform.position;
                report?.Invoke($"Hornet Protector began her native fall with renderer and collider enabled at ({position.x:F2}, {position.y:F2}, {position.z:F2}).");
                Finish();
            }
        }
    }
}
