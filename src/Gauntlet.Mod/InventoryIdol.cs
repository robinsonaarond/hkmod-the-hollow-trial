using System;
using System.Linq;
using HutongGames.PlayMaker;
using Modding;
using UnityEngine;

namespace Gauntlet.Mod
{
    internal sealed class InventoryIdol : IDisposable
    {
        internal const string ItemName = "Hollow Trial Idol";
        private const string NameKey = "GAUNTLET_IDOL_NAME";
        private const string DescriptionKey = "GAUNTLET_IDOL_DESC";
        private const string Up = "UI UP";
        private static readonly string[] EntryStates =
            { "Heart Pieces", "Equip Item 1", "Equip Item 2", "Equip Item 3", "Equip Item 4" };

        private readonly Func<Texture2D> artwork;
        private readonly Action<string> report;
        private PlayMakerFSM inventory;
        private PlayMakerFSM navigation;
        private FadeGroup fade;
        private Sprite sprite;
        private SpriteRenderer renderer;
        private GameObject icon;
        private FsmState selection;
        private FsmState[] entryStates;

        internal InventoryIdol(Func<Texture2D> artwork, Action<string> report)
        {
            this.artwork = artwork;
            this.report = report;
            ModHooks.LanguageGetHook += Translate;
        }

        internal void Sync(PlayMakerFSM current, bool earned)
        {
            if (!earned || current == null) current = null;
            if (ReferenceEquals(inventory, current)) return;
            Detach();
            if (current == null) return;
            inventory = current;
            var panel = inventory.transform.Find("Inv");
            if (panel == null || !Attach(panel))
                report?.Invoke("Native inventory controls for the Hollow Trial Idol could not be bound.");
        }

        private bool Attach(Transform panel)
        {
            var menu = panel.gameObject;
            var nav = FSMUtility.LocateFSM(menu, "UI Inventory");
            var cursor = FSMUtility.LocateFSM(menu, "Update Cursor");
            var text = FSMUtility.LocateFSM(menu, "Update Text");
            var buttons = FSMUtility.LocateFSM(menu, "Button Control");
            var group = panel.GetComponent<FadeGroup>();
            var equipment = panel.Find("Equipment");
            var tramPass = equipment?.Find("Tram Pass")?.GetComponent<SpriteRenderer>();
            var item = cursor?.FsmVariables.FindFsmGameObject("Item");
            var name = text?.FsmVariables.FindFsmString("Convo Name");
            var description = text?.FsmVariables.FindFsmString("Convo Desc");
            var buttonItem = buttons?.FsmVariables.FindFsmString("Current Item Name");
            if (nav == null || group == null || tramPass == null ||
                item == null || name == null || description == null || buttonItem == null) return false;

            nav.Fsm.InitData();
            var entries = EntryStates.Select(nav.Fsm.GetState).ToArray();
            var otherPane = nav.Fsm.GetState("Other Panes? R");
            if (entries.Any(state => state == null) || otherPane == null) return false;

            navigation = nav;
            fade = group;
            entryStates = entries;
            CreateIcon(panel, tramPass);

            var hearts = entryStates[0];
            selection = new FsmState(nav.Fsm) { Name = ItemName };
            var down = Link("UI DOWN", hearts);
            var select = new SelectItem(() =>
            {
                var from = nav.Fsm.PreviousActiveState ?? hearts;
                down.ToState = from.Name;
                down.ToFsmState = from;
                item.Value = icon;
                name.Value = NameKey;
                description.Value = DescriptionKey;
                buttonItem.Value = "NONE";
                cursor.SendEvent("UPDATE CURSOR");
                buttons.SendEvent("SET BUTTON CONTROL");
            });
            select.Init(selection);
            selection.Actions = new FsmStateAction[] { select };
            selection.Transitions = new[] { down, Link("UI LEFT", hearts), Link("UI RIGHT", otherPane) };
            nav.Fsm.States = nav.FsmStates.Concat(new[] { selection }).ToArray();
            // Up is unused in the native top gear row and on the mask shards.
            // The dedicated slot leaves the full gear grid and all trinkets available.
            foreach (var state in entryStates)
                if (!state.Transitions.Any(transition => transition.EventName == Up))
                    state.Transitions = state.Transitions.Concat(new[] { Link(Up, selection) }).ToArray();
            return true;
        }

        private void CreateIcon(Transform panel, SpriteRenderer reference)
        {
            var art = artwork();
            sprite = Sprite.Create(art, new Rect(0, 0, art.width, art.height), new Vector2(0.5f, 0.5f), art.height / 1.45f);
            icon = new GameObject(ItemName);
            icon.layer = reference.gameObject.layer;
            icon.transform.SetParent(panel, false);
            icon.transform.localPosition = new Vector3(4.22f, -2.03f, reference.transform.localPosition.z);
            renderer = icon.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = reference.sharedMaterial;
            renderer.sortingLayerID = reference.sortingLayerID;
            renderer.sortingOrder = reference.sortingOrder;
            renderer.color = reference.color;
            renderer.enabled = reference.enabled;
            fade.spriteRenderers = fade.spriteRenderers.Concat(new[] { renderer }).ToArray();
            var cursorBounds = icon.AddComponent<BoxCollider2D>();
            cursorBounds.isTrigger = true;
            cursorBounds.size = new Vector2(1.45f, 1.58f);
        }

        private static FsmTransition Link(string input, FsmState target) => new FsmTransition
            { FsmEvent = FsmEvent.GetFsmEvent(input), ToState = target.Name, ToFsmState = target };

        private static string Translate(string key, string sheet, string original)
        {
            switch (key)
            {
                case NameKey: return ItemName;
                case DescriptionKey: return "A stone likeness of the trial statue, awarded for clearing the Hollow Trial on Attuned.";
                default: return original;
            }
        }

        private void Detach()
        {
            if (navigation != null && selection != null)
            {
                if (navigation.ActiveStateName == selection.Name) navigation.SetState("Heart Pieces");
                foreach (var state in entryStates)
                    state.Transitions = state.Transitions.Where(transition => transition.ToFsmState != selection).ToArray();
                navigation.Fsm.States = navigation.FsmStates.Where(state => state != selection).ToArray();
            }
            if (fade != null && renderer != null)
                fade.spriteRenderers = fade.spriteRenderers.Where(candidate => candidate != renderer).ToArray();
            if (icon != null) { icon.SetActive(false); UnityEngine.Object.Destroy(icon); }
            if (sprite != null) UnityEngine.Object.Destroy(sprite);
            inventory = null;
            navigation = null;
            fade = null;
            icon = null;
            sprite = null;
            renderer = null;
            selection = null;
            entryStates = null;
        }

        public void Dispose()
        {
            ModHooks.LanguageGetHook -= Translate;
            Detach();
        }

        private sealed class SelectItem : FsmStateAction
        {
            private readonly Action select;
            internal SelectItem(Action select) { this.select = select; }
            public override void OnEnter() { select(); Finish(); }
        }
    }
}
