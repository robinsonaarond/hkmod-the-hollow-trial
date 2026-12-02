using System;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Gauntlet.Core;
using UnityEngine;
using Actions = On.HutongGames.PlayMaker.Actions;

namespace Gauntlet.Mod
{
    internal sealed class SummonEffects : IDisposable
    {
        private readonly Run run;

        internal SummonEffects(Run run)
        {
            this.run = run;
            On.HealthManager.Hit += BoostSummonHit;
            Actions.IntOperator.OnEnter += BoostSummonFsmDamage;
            Actions.IntCompare.OnEnter += CompareSummonLimit;
            Actions.SendMessage.OnEnter += SpendHatchlingSoul;
            Actions.SpawnObjectFromGlobalPool.OnEnter += SpawnWeaverlings;
            Actions.FloatSubtract.DoFloatSubtract += AdvanceGrimmchildTimer;
            Actions.Tk2dPlayAnimationWithEvents.OnEnter += SpeedGrimmchildAttack;
            Actions.PlayerDataBoolTest.OnEnter += CheckGrimmchildUnlocked;
            Actions.PlayerDataBoolTrueAndFalse.OnEnter += CheckGrimmchildAwakening;
        }

        private bool IsHeroAction(FsmStateAction action, string fsm, string state) =>
            run.IsActive && action.Fsm.Name == fsm && action.State.Name == state &&
            HeroController.instance != null && action.Owner.transform.IsChildOf(HeroController.instance.transform);

        private static bool IsNativeObject(GameObject obj, string name) =>
            obj != null && (obj.name == name || obj.name == name + "(Clone)");

        private static int BoostDamage(int damage, int rank) =>
            Mathf.RoundToInt(damage * (1f + UpgradeEffects.SummonDamagePercent(rank) / 100f));

        private void BoostSummonHit(On.HealthManager.orig_Hit original, HealthManager enemy, HitInstance hit)
        {
            int rank = run.Stack(Upgrade.SummonDamage);
            if (run.IsActive && rank > 0 && hit.Source != null && hit.Source.GetComponentInParent<KnightHatchling>() != null)
                hit.DamageDealt = BoostDamage(hit.DamageDealt, rank);
            original(enemy, hit);
        }

        private void BoostSummonFsmDamage(Actions.IntOperator.orig_OnEnter original, IntOperator action)
        {
            int rank = run.Stack(Upgrade.SummonDamage);
            if (!run.IsActive || rank == 0 || action.Fsm.Name != "Attack" || action.Owner.name != "Enemy Damager" ||
                action.integer2.Name != "Damage")
            {
                original(action);
                return;
            }

            var parent = action.Owner.transform.parent?.gameObject;
            if (!IsNativeObject(parent, "Weaverling") && !IsNativeObject(parent, "Grimmball"))
            {
                original(action);
                return;
            }

            // These summons subtract HP through their native attack FSMs.
            var damage = action.integer2;
            action.integer2 = new FsmInt { Value = BoostDamage(damage.Value, rank) };
            try { original(action); }
            finally { action.integer2 = damage; }
        }

        private bool FreeHatchlings => run.IsCharmEnabled(22) && UpgradeEffects.FreeHatchlings(run.Stack(Upgrade.GlowingWomb));

        private void CompareSummonLimit(Actions.IntCompare.orig_OnEnter original, IntCompare action)
        {
            if (IsHeroAction(action, "Hatchling Spawn", "Can Hatch?") && action.integer2.Name == "Soul Cost" && FreeHatchlings)
            {
                action.Finish();
                return;
            }

            var population = action.integer1;
            if (!IsHeroAction(action, "Weaverling Control", "Charms Allowed?") || population.Name != "Weaverling Count" ||
                population.Value >= UpgradeEffects.WeaverlingCount(run.Stack(Upgrade.Weaversong)))
            {
                original(action);
                return;
            }
            action.integer1 = new FsmInt { Value = 0 };
            try { original(action); }
            finally { action.integer1 = population; }
        }

        private void SpendHatchlingSoul(Actions.SendMessage.orig_OnEnter original, SendMessage action)
        {
            if (IsHeroAction(action, "Hatchling Spawn", "Hatch") && FreeHatchlings) action.Finish();
            else original(action);
        }

        private void SpawnWeaverlings(Actions.SpawnObjectFromGlobalPool.orig_OnEnter original, SpawnObjectFromGlobalPool action)
        {
            if (!IsHeroAction(action, "Weaverling Control", "Spawn") || !run.IsCharmEnabled(39))
            {
                original(action);
                return;
            }

            int target = UpgradeEffects.WeaverlingCount(run.Stack(Upgrade.Weaversong));
            int count = GameObject.FindGameObjectsWithTag("Weaverling").Length;
            if (count >= target)
            {
                action.storeObject.Value = null;
                action.Finish();
                return;
            }

            // Preserve the three native spawn and voice pairs. Use the final
            // pair's prefab, transform and voice for any remaining slots.
            var actions = action.State.Actions;
            int index = Array.IndexOf(actions, action);
            original(action);
            var spawned = action.storeObject.Value;
            if (spawned != null && index == actions.Length - 2 && actions[index + 1] is SetAudioClip voice)
            {
                var spawn = spawned.transform;
                for (; count < target - 1; count++)
                {
                    var extra = action.gameObject.Value.Spawn(spawn.position, spawn.rotation).GetComponent<AudioSource>();
                    if (extra != null) extra.clip = voice.audioClip.Value as AudioClip;
                }
            }
        }

        private int GrimmchildRate(FsmStateAction action) => action.Fsm.Name == "Control" &&
            IsNativeObject(action.Owner, "Grimmchild") && run.IsCharmEnabled(40) ? UpgradeEffects.GrimmchildFireRate(run.Stack(Upgrade.Grimmchild)) : 1;

        private void AdvanceGrimmchildTimer(Actions.FloatSubtract.orig_DoFloatSubtract original, FloatSubtract action)
        {
            int rate = GrimmchildRate(action);
            if (rate == 1 || action.State.Name != "Follow" || action.floatVariable.Name != "Attack Timer")
            {
                original(action);
                return;
            }
            float previous = action.floatVariable.Value;
            original(action);
            action.floatVariable.Value = previous + (action.floatVariable.Value - previous) * rate;
        }

        private void SpeedGrimmchildAttack(Actions.Tk2dPlayAnimationWithEvents.orig_OnEnter original, Tk2dPlayAnimationWithEvents action)
        {
            bool attacking = action.State.Name == "Antic" || action.State.Name == "Shoot";
            int rate = attacking ? GrimmchildRate(action) : 1;
            original(action);
            if (rate == 1) return;
            var animator = action.Owner.GetComponent<tk2dSpriteAnimator>();
            if (animator != null && animator.CurrentClip != null) animator.ClipFps = animator.CurrentClip.fps * rate;
        }

        private void CheckGrimmchildUnlocked(Actions.PlayerDataBoolTest.orig_OnEnter original, PlayerDataBoolTest action)
        {
            if (IsHeroAction(action, "Spawn Grimmchild", "Check") &&
                action.boolName.Value == "destroyedNightmareLantern" && run.IsCharmEnabled(40)) action.Finish();
            else original(action);
        }

        private void CheckGrimmchildAwakening(Actions.PlayerDataBoolTrueAndFalse.orig_OnEnter original, PlayerDataBoolTrueAndFalse action)
        {
            if (action.Fsm.Name == "Control" && action.State.Name == "Pause" &&
                IsNativeObject(action.Owner, "Grimmchild") && run.IsCharmEnabled(40)) action.Finish();
            else original(action);
        }

        public void Dispose()
        {
            On.HealthManager.Hit -= BoostSummonHit;
            Actions.IntOperator.OnEnter -= BoostSummonFsmDamage;
            Actions.IntCompare.OnEnter -= CompareSummonLimit;
            Actions.SendMessage.OnEnter -= SpendHatchlingSoul;
            Actions.SpawnObjectFromGlobalPool.OnEnter -= SpawnWeaverlings;
            Actions.FloatSubtract.DoFloatSubtract -= AdvanceGrimmchildTimer;
            Actions.Tk2dPlayAnimationWithEvents.OnEnter -= SpeedGrimmchildAttack;
            Actions.PlayerDataBoolTest.OnEnter -= CheckGrimmchildUnlocked;
            Actions.PlayerDataBoolTrueAndFalse.OnEnter -= CheckGrimmchildAwakening;
        }
    }
}
