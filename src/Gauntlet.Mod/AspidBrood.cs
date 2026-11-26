using System;
using System.Collections.Generic;
using System.Linq;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace Gauntlet.Mod
{
    // Keep the native hatching animation and cadence while spawning the
    // actual Hatcher Baby prefab independently of the room's cage and pool.
    internal sealed class AspidBrood : MonoBehaviour
    {
        private readonly List<HealthManager> babies = new List<HealthManager>();
        private HealthManager health;
        private Action<string> report;
        private float floor;

        internal static void Validate(GameObject prefab)
        {
            var fsm = prefab.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Hatcher");
            var fire = fsm?.FsmStates.FirstOrDefault(state => state.Name == "Fire");
            var spawn = fire?.Actions.OfType<SpawnObjectFromGlobalPool>().SingleOrDefault();
            var baby = spawn?.gameObject?.Value;
            if (baby == null || spawn.storeObject == null || baby.GetComponent<HealthManager>() == null ||
                fsm.FsmVariables.FindFsmInt("Spawned") == null ||
                !fsm.FsmStates.Any(state => state.Name == "Hatched Max Check"))
                throw new InvalidOperationException("Aspid Mother requires the native Hatcher Baby prefab and spawn counter.");
        }

        internal void Configure(float arenaFloor, Action<string> log = null)
        {
            var control = GetComponents<PlayMakerFSM>().Single(fsm => fsm.FsmName == "Hatcher");
            control.Fsm.InitData();
            Validate(gameObject);
            floor = arenaFloor;
            report = log;
            health = GetComponent<HealthManager>();
            health.OnDeath += Clear;
            var init = control.FsmStates.Single(state => state.Name == "Initiate");
            init.Actions = init.Actions.Where(action => !(action is FindGameObject find && find.store?.Name == "Cage")).ToArray();

            var fire = control.FsmStates.Single(state => state.Name == "Fire");
            var spawn = fire.Actions.OfType<SpawnObjectFromGlobalPool>().Single();
            var actions = new List<FsmStateAction>();
            foreach (var action in fire.Actions)
            {
                if (action == spawn) actions.Add(new HatchBaby(this, spawn.gameObject.Value, spawn.storeObject));
                else if (!(action is GetRandomChild) && !(action is SetPosition) &&
                    !(action is IntAdd) && !(action is SetFsmBool) &&
                    !(action is SetFsmGameObject) && !(action is SetFsmString)) actions.Add(action);
            }
            fire.Actions = actions.ToArray();
            var cap = control.FsmStates.Single(state => state.Name == "Hatched Max Check");
            var synchronize = new CountBabies(this, control.FsmVariables.FindFsmInt("Spawned"));
            cap.Actions = new FsmStateAction[] { synchronize }.Concat(cap.Actions).ToArray();
        }

        private GameObject Spawn(GameObject prefab)
        {
            var position = transform.position;
            position.y = Mathf.Max(floor + 0.8f, position.y - 0.6f);
            var baby = UnityEngine.Object.Instantiate(prefab, position, Quaternion.identity);
            baby.name = "Gauntlet.AspidHatchling";
            var manager = baby.GetComponent<HealthManager>();
            TrialEnemyOwnership.DetachRoom(manager);
            manager.SetGeoSmall(0); manager.SetGeoMedium(0); manager.SetGeoLarge(0);
            babies.Add(manager);
            report?.Invoke($"Aspid Mother hatched a baby at ({position.x:F1}, {position.y:F1}).");
            return baby;
        }
        private int LivingBabies()
        {
            babies.RemoveAll(baby => baby == null || !baby.gameObject.activeInHierarchy);
            return babies.Count(baby => !baby.isDead);
        }
        private void Clear()
        {
            foreach (var baby in babies)
                if (baby != null) UnityEngine.Object.Destroy(baby.gameObject);
            babies.Clear();
        }
        private void OnDestroy()
        {
            if (health != null) health.OnDeath -= Clear;
            Clear();
        }
        private sealed class HatchBaby : FsmStateAction
        {
            private readonly AspidBrood owner;
            private readonly GameObject prefab;
            private readonly FsmGameObject shot;
            internal HatchBaby(AspidBrood owner, GameObject prefab, FsmGameObject shot)
            { this.owner = owner; this.prefab = prefab; this.shot = shot; }
            public override void OnEnter() { shot.Value = owner.Spawn(prefab); Finish(); }
        }
        private sealed class CountBabies : FsmStateAction
        {
            private readonly AspidBrood owner;
            private readonly FsmInt count;
            internal CountBabies(AspidBrood owner, FsmInt count) { this.owner = owner; this.count = count; }
            public override void OnEnter() { count.Value = owner.LivingBabies(); Finish(); }
        }
    }
}
