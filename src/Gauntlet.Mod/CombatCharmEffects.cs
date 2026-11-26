using System;
using System.Linq;
using Gauntlet.Core;
using HutongGames.PlayMaker.Actions;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using UnityEngine;
using ScaleHook = On.HutongGames.PlayMaker.Actions.SetScale;

namespace Gauntlet.Mod
{
    internal sealed class CombatCharmEffects : IDisposable
    {
        private const float QuickSlashSpeedFactor = 0.75f;
        private readonly Run run;
        private readonly Func<bool> canAutoSwing;
        private Transform attachedSpells;
        private Vector3 attachedSpellsScale;

        internal CombatCharmEffects(Run run, Func<bool> canAutoSwing)
        {
            this.run = run;
            this.canAutoSwing = canAutoSwing;
            On.NailSlash.StartSlash += StartSlash;
            On.HeroController.DoAttack += DoAttack;
            IL.HeroController.LookForQueueInput += HeldAttack;
            ScaleHook.OnEnter += ScaleFireball;
            On.SpellFluke.OnEnable += ScaleFluke;
        }

        private void HeldAttack(ILContext il)
        {
            var cursor = new ILCursor(il);
            cursor.GotoNext(MoveType.After,
                instruction => instruction.Operand is FieldReference field &&
                    field.DeclaringType.Name == nameof(HeroActions) && field.Name == "attack",
                instruction => instruction.Operand is MethodReference method && method.Name == "get_WasPressed");
            // Feed held input into the native attack path, including CanAttack,
            // directional slash selection, and the normal input/scene guards.
            cursor.EmitDelegate<Func<bool, bool>>(pressed => pressed ||
                (InputHandler.Instance?.inputActions?.attack.IsPressed == true && canAutoSwing() && run.QuickSlashRank >= 3));
        }

        private void DoAttack(On.HeroController.orig_DoAttack original, HeroController hero)
        {
            if (hero != HeroController.instance || run.QuickSlashRank < 2)
            {
                original(hero);
                return;
            }
            float cooldown = hero.ATTACK_COOLDOWN_TIME_CH;
            float duration = hero.ATTACK_DURATION_CH;
            hero.ATTACK_COOLDOWN_TIME_CH = cooldown * QuickSlashSpeedFactor;
            hero.ATTACK_DURATION_CH = duration * QuickSlashSpeedFactor;
            try { original(hero); }
            finally
            {
                hero.ATTACK_COOLDOWN_TIME_CH = cooldown;
                hero.ATTACK_DURATION_CH = duration;
            }
        }

        private void StartSlash(On.NailSlash.orig_StartSlash original, NailSlash slash)
        {
            original(slash);
            float multiplier = run.PrideSizeMultiplier;
            if (multiplier != 1f && HeroController.instance != null &&
                slash.transform.IsChildOf(HeroController.instance.transform))
                slash.transform.localScale = Scale(slash.transform.localScale, multiplier);
        }

        internal void UpdateAttachedSpells()
        {
            float multiplier = run.SpellSizeMultiplier;
            if (multiplier == 1f || HeroController.instance == null)
            {
                RestoreAttachedSpells();
                return;
            }

            // The Knight's Spells group contains the native dive and scream
            // effects and their hitboxes. Preserve each variant's native scale.
            var spells = HeroController.instance.transform.Find("Spells");
            if (spells != attachedSpells)
            {
                RestoreAttachedSpells();
                if (spells == null) return;
                attachedSpells = spells;
                attachedSpellsScale = spells.localScale;
            }
            if (attachedSpells != null)
                attachedSpells.localScale = Scale(attachedSpellsScale, multiplier);
        }

        internal void RestoreAttachedSpells()
        {
            if (attachedSpells != null) attachedSpells.localScale = attachedSpellsScale;
            attachedSpells = null;
        }

        private void ScaleFireball(ScaleHook.orig_OnEnter original, SetScale action)
        {
            original(action);
            var state = action.State;
            string machine = action.Fsm.Name;
            if (!(machine == "Fireball Control" && action.Owner.layer == 17 && state.Name == "Set Damage") &&
                !(machine == "Fireball Cast" && (state.Name == "Dung L" || state.Name == "Dung R"))) return;
            float multiplier = run.SpellSizeMultiplier;
            if (multiplier == 1f || state.Actions.OfType<SetScale>().LastOrDefault() != action) return;
            // The pooled projectile's own FSM applies its base/Shaman scale
            // before this multiplier, resetting it on the next spawn.
            var target = action.Fsm.GetOwnerDefaultTarget(action.gameObject);
            if (target != null) target.transform.localScale = Scale(target.transform.localScale, multiplier);
        }

        private void ScaleFluke(On.SpellFluke.orig_OnEnable original, SpellFluke fluke)
        {
            original(fluke);
            float multiplier = run.SpellSizeMultiplier;
            if (multiplier != 1f)
                fluke.transform.localScale = Scale(fluke.transform.localScale, multiplier);
        }

        private static Vector3 Scale(Vector3 original, float multiplier)
            => new Vector3(original.x * multiplier, original.y * multiplier, original.z);

        public void Dispose()
        {
            RestoreAttachedSpells();
            On.NailSlash.StartSlash -= StartSlash;
            On.HeroController.DoAttack -= DoAttack;
            IL.HeroController.LookForQueueInput -= HeldAttack;
            ScaleHook.OnEnter -= ScaleFireball;
            On.SpellFluke.OnEnable -= ScaleFluke;
        }
    }
}
