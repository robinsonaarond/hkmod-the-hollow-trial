using System;
using System.Collections.Generic;
using System.Linq;
using Gauntlet.Core;
using HutongGames.PlayMaker;
using Modding;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using UnityEngine;
using WaitHooks = IL.HutongGames.PlayMaker.Actions.Wait;
using Wait = HutongGames.PlayMaker.Actions.Wait;

namespace Gauntlet.Mod
{
    internal sealed class RankedUpgradeEffects : IDisposable
    {
        private readonly Run run;
        private readonly Func<bool> canAutoDash;
        private readonly Dictionary<GameObject, (float LastContact, int Roll)> poisonContacts =
            new Dictionary<GameObject, (float, int)>();
        private int airDashesUsed;

        internal RankedUpgradeEffects(Run run, Func<bool> canAutoDash)
        {
            this.run = run;
            this.canAutoDash = canAutoDash;
            WaitHooks.OnUpdate += ModifyWait;
            On.HeroController.Move += Move;
            On.HeroController.Dash += Dash;
            IL.HeroController.CanDash += AllowExtraAirDashes;
            IL.HeroController.HeroDash += StartDash;
            IL.HeroController.LookForQueueInput += HoldDash;
            On.HeroBox.CheckForDamage += CheckPoisonContact;
            ModHooks.HitInstanceHook += ModifyDashHit;
        }

        private int CharmRank(Upgrade upgrade, int charmId)
        {
            int rank = run.Stack(upgrade);
            return rank > 0 && run.IsCharmEnabled(charmId) ? rank : 0;
        }

        private void ModifyWait(ILContext il)
        {
            var cursor = new ILCursor(il);
            cursor.GotoNext(MoveType.After,
                instruction => instruction.MatchLdfld<Wait>("time"),
                instruction => instruction.MatchCallvirt<FsmFloat>("get_Value"));
            cursor.Emit(OpCodes.Ldarg_0);
            cursor.EmitDelegate<Func<float, Wait, float>>(WaitDuration);
        }

        private float WaitDuration(float duration, Wait action)
        {
            if (!run.IsActive || HeroController.instance == null) return duration;
            if (action.Fsm.Name == "Superdash" && action.Owner == HeroController.instance.gameObject &&
                (action.State.Name == "Ground Charge" || action.State.Name == "Wall Charge"))
                return duration * UpgradeEffects.CrystalChargeMultiplier(run.Stack(Upgrade.SuperDash));
            if (action.Fsm.Name == "White Charm" && action.State.Name == "Wait" &&
                action.Owner.transform.IsChildOf(HeroController.instance.transform))
                return duration / Math.Max(1, CharmRank(Upgrade.Kingsoul, 36));
            return duration;
        }

        private void Move(On.HeroController.orig_Move original, HeroController hero, float direction)
        {
            int rank = CharmRank(Upgrade.Sprintmaster, 37);
            if (hero != HeroController.instance || rank < 2)
            {
                original(hero, direction);
                return;
            }
            float sprintSpeed = hero.RUN_SPEED_CH, comboSpeed = hero.RUN_SPEED_CH_COMBO;
            float multiplier = UpgradeEffects.SprintSpeedMultiplier(rank);
            hero.RUN_SPEED_CH = sprintSpeed * multiplier;
            hero.RUN_SPEED_CH_COMBO = comboSpeed * multiplier;
            try { original(hero, direction); }
            finally
            {
                hero.RUN_SPEED_CH = sprintSpeed;
                hero.RUN_SPEED_CH_COMBO = comboSpeed;
            }
        }

        private void Dash(On.HeroController.orig_Dash original, HeroController hero)
        {
            int rank = CharmRank(Upgrade.SharpShadow, 16);
            if (hero != HeroController.instance || !hero.cState.shadowDashing || rank == 0)
            {
                original(hero);
                return;
            }
            float speed = hero.DASH_SPEED_SHARP;
            hero.DASH_SPEED_SHARP = speed * UpgradeEffects.SharpShadowDistanceMultiplier(rank);
            try { original(hero); }
            finally { hero.DASH_SPEED_SHARP = speed; }
        }

        private void AllowExtraAirDashes(ILContext il)
        {
            var cursor = new ILCursor(il);
            cursor.GotoNext(MoveType.After, instruction => instruction.MatchLdfld<HeroController>("airDashed"));
            cursor.Emit(OpCodes.Ldarg_0);
            cursor.EmitDelegate<Func<bool, HeroController, bool>>((used, hero) =>
            {
                if (!used || !run.IsActive || hero != HeroController.instance) return used;
                int rank = CharmRank(Upgrade.Dashmaster, 31);
                return rank < 2 || Math.Max(1, airDashesUsed) >= rank;
            });
        }

        private void StartDash(ILContext il)
        {
            var cursor = new ILCursor(il);
            cursor.GotoNext(MoveType.Before,
                instruction => instruction.MatchLdcI4(1),
                instruction => instruction.MatchStfld<HeroController>("airDashed"));
            var airDashed = (FieldReference)cursor.Next.Next.Operand;
            // All native ground, wall, pogo and hazard resets still clear airDashed.
            cursor.Emit(OpCodes.Ldarg_0);
            cursor.Emit(OpCodes.Ldfld, airDashed);
            cursor.Emit(OpCodes.Ldarg_0);
            cursor.EmitDelegate<Action<bool, HeroController>>((used, hero) =>
            {
                if (run.IsActive && hero == HeroController.instance)
                    airDashesUsed = used && !hero.cState.wallSliding ? Math.Max(1, airDashesUsed) + 1 : 1;
            });
            cursor.GotoNext(MoveType.After,
                instruction => instruction.MatchLdfld<HeroController>(nameof(HeroController.SHADOW_DASH_COOLDOWN)));
            cursor.Emit(OpCodes.Ldarg_0);
            cursor.EmitDelegate<Func<float, HeroController, float>>((seconds, hero) =>
                hero == HeroController.instance ? UpgradeEffects.ShadeRecharge(seconds, run.Stack(Upgrade.ShadowDash)) : seconds);
        }

        private void HoldDash(ILContext il)
        {
            var cursor = new ILCursor(il);
            // Extend the native held-input queue only while airborne. The game
            // checks cooldown, input locks and CanDash before starting a dash.
            cursor.GotoNext(MoveType.After, instruction => instruction.MatchLdfld<HeroController>("dashQueueSteps"));
            cursor.Emit(OpCodes.Ldarg_0);
            cursor.EmitDelegate<Func<int, HeroController, int>>((steps, hero) => CanHoldDash(hero) ? 0 : steps);
            cursor.GotoNext(MoveType.After, instruction => instruction.MatchLdfld<HeroController>("dashQueuing"));
            cursor.Emit(OpCodes.Ldarg_0);
            cursor.EmitDelegate<Func<bool, HeroController, bool>>((queued, hero) => queued || CanHoldDash(hero));
        }

        private bool CanHoldDash(HeroController hero) =>
            hero == HeroController.instance && !hero.cState.onGround && CharmRank(Upgrade.Dashmaster, 31) == 3 && canAutoDash();

        private HitInstance ModifyDashHit(Fsm owner, HitInstance hit)
        {
            if (!run.IsActive || hit.Source == null || hit.Source.layer != 17 || HeroController.instance == null) return hit;
            var hero = HeroController.instance.transform;
            if (hit.AttackType == AttackTypes.SharpShadow && hit.Source.name == "Sharp Shadow" &&
                hit.Source.transform.IsChildOf(hero))
            {
                int rank = CharmRank(Upgrade.SharpShadow, 16);
                hit.DamageDealt = Mathf.RoundToInt(hit.DamageDealt * UpgradeEffects.SharpShadowDamageMultiplier(rank));
            }
            else if (hit.Source.name == "SuperDash Damage" && hit.Source.transform.parent == hero)
            {
                int rank = run.Stack(Upgrade.SuperDash);
                if (rank == 0) return hit;
                var slash = hero.Find("Attacks/Slash");
                var variables = slash == null ? null : FSMUtility.LocateFSM(slash.gameObject, "damages_enemy")?.FsmVariables;
                int baseDamage = variables?.FindFsmInt("damageDealt")?.Value ?? run.BaseNailDamage;
                float multiplier = variables?.FindFsmFloat("Multiplier")?.Value ?? 1f;
                int nailDamage = Mathf.RoundToInt((baseDamage + run.NailBonus(PlayerData.instance.health)) * multiplier);
                hit.DamageDealt = UpgradeEffects.CrystalDashDamage(rank, nailDamage);
                hit.Multiplier = 1f;
            }
            return hit;
        }

        private void CheckPoisonContact(On.HeroBox.orig_CheckForDamage original, HeroBox box, Collider2D collider)
        {
            int rank = run.Stack(Upgrade.AcidArmour);
            if (run.Phase == RunPhase.Combat && rank > 0 &&
                HeroController.instance != null && box.transform.IsChildOf(HeroController.instance.transform))
            {
                var source = PoisonSource(collider.gameObject);
                if (source != null && EvadePoison(source, UpgradeEffects.PoisonAvoidancePercent(rank))) return;
            }
            original(box, collider);
        }

        private static GameObject PoisonSource(GameObject source)
        {
            switch (source.name)
            {
                case "Spitter Shot R":
                case "Spitter Shot R(Clone)":
                case "Vomit Glob NoiseFix":
                case "Vomit Glob NoiseFix(Clone)":
                    return source;
                case "Puddle Box":
                    var parent = source.transform.parent;
                    if (parent != null && (parent.name == "Vomit Glob NoiseFix" || parent.name == "Vomit Glob NoiseFix(Clone)"))
                        return parent.gameObject;
                    break;
            }
            return null;
        }

        private bool EvadePoison(GameObject source, int chance)
        {
            if (chance == 100) return true;
            float now = Time.fixedTime;
            float oldestContact = now - 1.5f * Time.fixedDeltaTime;
            // HeroBox checks stationary overlaps each physics step, so keep
            // one roll for the whole contact, including a glob becoming a puddle.
            if (!poisonContacts.TryGetValue(source, out var contact) || contact.LastContact < oldestContact)
            {
                foreach (var expired in poisonContacts.Where(pair => pair.Key == null || pair.Value.LastContact < oldestContact).ToArray())
                    poisonContacts.Remove(expired.Key);
                contact.Roll = UnityEngine.Random.Range(0, 100);
            }
            poisonContacts[source] = (now, contact.Roll);
            return contact.Roll < chance;
        }

        public void Dispose()
        {
            WaitHooks.OnUpdate -= ModifyWait;
            On.HeroController.Move -= Move;
            On.HeroController.Dash -= Dash;
            IL.HeroController.CanDash -= AllowExtraAirDashes;
            IL.HeroController.HeroDash -= StartDash;
            IL.HeroController.LookForQueueInput -= HoldDash;
            On.HeroBox.CheckForDamage -= CheckPoisonContact;
            ModHooks.HitInstanceHook -= ModifyDashHit;
            poisonContacts.Clear();
        }
    }
}
