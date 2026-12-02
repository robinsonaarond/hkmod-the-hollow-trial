using System;
using System.Linq;
using System.Reflection;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace Gauntlet.Mod
{
    internal static class NativeBoss
    {
        private const string HornetLeaveState = "Gauntlet Leave";
        private static readonly FieldInfo CorpsePrefab = typeof(EnemyDeathEffects).GetField("corpsePrefab", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo Corpse = typeof(EnemyDeathEffects).GetField("corpse", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo DeathBroadcast = typeof(EnemyDeathEffects).GetField("deathBroadcastEvent", BindingFlags.Instance | BindingFlags.NonPublic);

        internal static void Validate(GameObject boss)
        {
            var control = boss.GetComponents<PlayMakerFSM>().FirstOrDefault(fsm => fsm.FsmName == "Big Fly Control");
            if (control == null || !new[] { "Init", "GG Boss Wake", "Wake", "Buzz" }.All(name => control.FsmStates.Any(state => state.Name == name))
                || boss.GetComponent<HealthManager>() == null || boss.GetComponent<EnemyDeathEffects>() == null
                || CorpsePrefab == null || Corpse == null || DeathBroadcast == null)
                throw new InvalidOperationException("Gruz Mother prefab does not match the supported native boss layout.");
            var death = boss.GetComponent<EnemyDeathEffects>();
            var prefab = CorpsePrefab.GetValue(death) as GameObject;
            var animation = prefab != null ? prefab.GetComponents<PlayMakerFSM>().FirstOrDefault(fsm => fsm.FsmName == "corpse") : null;
            if (animation == null || !new[] { "Init", "Steam", "Ready", "Blow", "Destroy Self" }.All(name => animation.FsmStates.Any(state => state.Name == name)))
                throw new InvalidOperationException("Gruz Mother's native death animation prefab is missing or unsupported.");
        }
        internal static GameObject Prepare(GameObject boss)
        {
            Validate(boss);
            var control = boss.GetComponents<PlayMakerFSM>().Single(fsm => fsm.FsmName == "Big Fly Control");
            var wake = control.FsmStates.Single(state => state.Name == "Wake");
            // Keep the native title's Visited flag and Area Event = BIGFLY.
            // Without them, the shared Godhome title displays placeholder text.
            // Only remove dependencies on the original room's battle controller.
            wake.Actions = wake.Actions.Where(action => !(action is DestroyObject)
                && !(action is SendEventByName send && send.sendEvent.Value == "START")).ToArray();
            // Keep the normal Godhome corpse animation, blood, sound and shake.
            // PreInstantiate creates an owned copy, so editing it never changes
            // the shared corpse prefab used by ordinary Gruz Mother fights.
            var death = boss.GetComponent<EnemyDeathEffects>();
            death.PreInstantiate();
            var corpse = Corpse.GetValue(death) as GameObject;
            var corpseControl = corpse != null ? corpse.GetComponents<PlayMakerFSM>().FirstOrDefault(fsm => fsm.FsmName == "corpse") : null;
            if (corpseControl == null) throw new InvalidOperationException("The native Gruz Mother death sequence is unavailable.");
            var init = corpseControl.FsmStates.FirstOrDefault(state => state.Name == "Init");
            if (init == null) throw new InvalidOperationException("The native Gruz Mother corpse initialization is unavailable.");
            // Only this action addresses the old room's absent Battle Scene.
            // Its Godhome branch already skips the normal-room baby encounter.
            init.Actions = init.Actions.Where(action => !(action is SetFsmBool)).ToArray();
            DeathBroadcast.SetValue(death, "");
            return corpse;
        }
        internal static void SuppressCompletion(GameObject boss)
        {
            var death = boss.GetComponent<EnemyDeathEffects>();
            if (death != null) DeathBroadcast.SetValue(death, "");
        }
        internal static GameObject PrepareVesselCorpse(GameObject boss)
        {
            SuppressCompletion(boss);
            var death = boss.GetComponent<EnemyDeathEffects>();
            death.PreInstantiate();
            var corpse = Corpse.GetValue(death) as GameObject;
            if (corpse == null) throw new InvalidOperationException("Broken Vessel death prefab missing.");
            foreach (var fsm in corpse.GetComponentsInChildren<PlayMakerFSM>(true))
                foreach (var state in fsm.FsmStates)
                    state.Actions = state.Actions.Where(a => !(a is SetPlayerDataBool)
                        && !(a is EndGGBossScene) && !(a is CallMethodProper)
                        && !(a is SetFsmBool set && set.fsmName.Value == "Battle Control")
                        && !(a is FindGameObject find && find.objectName.Value == "Battle Scene")
                        && !(a is SendEventByName send && (send.sendEvent.Value == "IK GATE OPEN" || send.sendEvent.Value == "STOP SPAWN"))).ToArray();
            return corpse;
        }
        internal static GameObject PrepareArenaCorpse(GameObject boss)
        {
            var death = boss.GetComponent<EnemyDeathEffects>();
            if (death == null) return null;
            SuppressCompletion(boss);
            death.PreInstantiate();
            var corpse = Corpse.GetValue(death) as GameObject;
            if (corpse == null) return null;
            foreach (var fsm in corpse.GetComponentsInChildren<PlayMakerFSM>(true))
            {
                fsm.Fsm.InitData();
                foreach (var state in fsm.FsmStates)
                    state.Actions = state.Actions.Where(action => !(action is SetPlayerDataBool) && !(action is EndGGBossScene) &&
                        !(action is TransitionToAudioSnapshot) && !(action is SendEventByName send &&
                            (send.sendEvent.Value == "BOSS DEATH" || send.sendEvent.Value == "BG OPEN" || send.sendEvent.Value == "DREAM RETURN" ||
                             send.sendEvent.Value == "BATTLE END" || send.sendEvent.Value == "LOBSTER KILLED" ||
                             send.sendEvent.Value == "CROWD STILL" || send.sendEvent.Value == "MUSIC SILENT"))).ToArray();
            }
            return corpse;
        }
        internal static GameObject PrepareHornetCorpse(GameObject boss, float left, float right)
        {
            SuppressCompletion(boss);
            var death = boss.GetComponent<EnemyDeathEffects>();
            death.PreInstantiate();
            var corpse = Corpse.GetValue(death) as GameObject;
            var control = corpse != null ? corpse.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Control") : null;
            if (control == null || !control.FsmStates.Any(s => s.Name == "Land"))
                throw new InvalidOperationException("Hornet Protector death prefab missing.");
            control.Fsm.InitData();
            foreach (var state in control.FsmStates)
                state.Actions = state.Actions.Where(a => !(a is SetPlayerDataBool) && !(a is EndGGBossScene)
                    && !(a is FindGameObject) && !(a is DestroyObject) && !(a is SendMessage)
                    && !(a is TransitionToAudioSnapshot)
                    && !(a is SendEventByName send && send.sendEvent.Value == "HORNET KILLED")).ToArray();
            var departure = corpse.transform.Find("Leave Anim")?.GetComponent<tk2dSpriteAnimator>();
            var body = corpse.GetComponent<Rigidbody2D>();
            var renderer = corpse.GetComponent<Renderer>();
            if (departure == null || body == null || renderer == null)
                throw new InvalidOperationException("Hornet Protector escape animation or body missing.");
            var leave = new FsmState(control.Fsm) { Name = HornetLeaveState };
            var action = new HornetDeparture(body, renderer, departure, left, right);
            action.Init(leave);
            leave.Actions = new FsmStateAction[] { action };
            control.Fsm.States = control.FsmStates.Concat(new[] { leave }).ToArray();
            var land = control.FsmStates.Single(s => s.Name == "Land");
            var leaveEvent = FsmEvent.GetFsmEvent("GAUNTLET HORNET DEPART");
            var woundedPause = new Wait { time = new FsmFloat { Value = 0.55f }, finishEvent = leaveEvent };
            woundedPause.Init(land);
            land.Actions = land.Actions.Concat(new FsmStateAction[] { woundedPause }).ToArray();
            land.Transitions = new[] {
                new FsmTransition { FsmEvent = leaveEvent, ToState = leave.Name, ToFsmState = leave }
            };
            return corpse;
        }

        private sealed class HornetDeparture : FsmStateAction
        {
            private const float JumpSeconds = 0.18f;
            private readonly Rigidbody2D body;
            private readonly Renderer wounded;
            private readonly tk2dSpriteAnimator departure;
            private readonly float left, right;
            private Vector3 start;
            private float endX, travelSeconds, elapsed;
            private bool pulled;

            internal HornetDeparture(Rigidbody2D body, Renderer wounded, tk2dSpriteAnimator departure, float left, float right)
            {
                this.body = body;
                this.wounded = wounded;
                this.departure = departure;
                this.left = left;
                this.right = right;
            }

            public override void OnEnter()
            {
                start = body.transform.position;
                bool exitLeft = start.x < (left + right) * 0.5f;
                endX = exitLeft ? left - 5f : right + 5f;
                travelSeconds = Mathf.Max(0.45f, Mathf.Abs(endX - start.x) / 19f);
                body.velocity = Vector2.zero;
                body.angularVelocity = 0f;
                body.bodyType = RigidbodyType2D.Kinematic;
                foreach (var collider in body.GetComponentsInChildren<Collider2D>(true))
                    collider.enabled = false;
                wounded.enabled = false;
                var scale = body.transform.localScale;
                scale.x = (exitLeft ? 1f : -1f) * Mathf.Abs(scale.x);
                body.transform.localScale = scale;
                departure.gameObject.SetActive(true);
                departure.Play("Jump Full");
                elapsed = 0f;
                pulled = false;
            }

            public override void OnUpdate()
            {
                elapsed += Time.deltaTime;
                if (!pulled && elapsed >= JumpSeconds)
                {
                    pulled = true;
                    departure.Play("Harpoon Side");
                }
                float progress = Mathf.Clamp01(elapsed / travelSeconds);
                body.transform.position = new Vector3(Mathf.Lerp(start.x, endX, progress),
                    start.y + 3f * progress + 6f * progress * (1f - progress), start.z);
                if (progress < 1f) return;
                Finish();
                UnityEngine.Object.Destroy(body.gameObject);
            }
        }

        internal static bool DeathFinished(GameObject corpse) => corpse == null || !corpse.activeInHierarchy ||
            corpse.GetComponents<PlayMakerFSM>().Any(f => f.FsmName == "corpse" && f.ActiveStateName == "BG Open" ||
                f.FsmName == "Control" && f.ActiveStateName == "Land" && !f.FsmStates.Any(s => s.Name == HornetLeaveState));
        internal static void StopDeathEffects()
        {
            var camera = GameObject.Find("CameraParent");
            if (camera == null) return;
            var shake = camera.GetComponents<PlayMakerFSM>().FirstOrDefault(fsm => fsm.FsmName == "CameraShake");
            if (shake == null) return;
            var rumble = shake.FsmVariables.FindFsmBool("RumblingMed");
            if (rumble != null) rumble.Value = false;
            shake.SendEvent("StopRumble");
        }
    }
}
