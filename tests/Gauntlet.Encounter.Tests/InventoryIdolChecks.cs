using System;
using System.Linq;
using Gauntlet.Mod;
using HutongGames.PlayMaker;
using UnityEngine;

internal static class InventoryIdolChecks
{
    internal static void Verify(Action<bool, string> check)
    {
        var root = new GameObject("Inventory").AddComponent<PlayMakerFSM>();
        var panel = AddChild(root.gameObject, "Inv");
        var equipment = AddChild(panel, "Equipment");
        var tram = AddChild(equipment, "Tram Pass").AddComponent<SpriteRenderer>();
        var fade = panel.AddComponent<FadeGroup>();
        fade.spriteRenderers = new[] { tram };
        var navigation = AddFsm(panel, "UI Inventory");
        var cursor = AddFsm(panel, "Update Cursor");
        var text = AddFsm(panel, "Update Text");
        var buttons = AddFsm(panel, "Button Control");
        var cursorItem = cursor.FsmVariables.Objects["Item"] = new FsmGameObject();
        var title = text.FsmVariables.Strings["Convo Name"] = new FsmString();
        var description = text.FsmVariables.Strings["Convo Desc"] = new FsmString();
        var buttonItem = buttons.FsmVariables.Strings["Current Item Name"] = new FsmString { Value = "GODFINDER" };
        var vanilla = new[] { "Heart Pieces", "Other Panes? R" }.Concat(Enumerable.Range(1, 16).Select(i => $"Equip Item {i}"))
            .Select(name => new FsmState { Name = name }).ToArray();
        navigation.FsmStates = vanilla;
        var fourth = navigation.Fsm.GetState("Equip Item 4");
        var goRight = new FsmTransition { EventName = "UI RIGHT", ToState = "Other Panes? R" };
        fourth.Transitions = new[] { goRight };

        var art = new Texture2D();
        using (var idol = new InventoryIdol(() => art, report => throw new Exception(report)))
        {
            idol.Sync(root, false);
            check(navigation.FsmStates.SequenceEqual(vanilla) && fade.spriteRenderers.Length == 1,
                "An unearned idol altered the inventory");
            idol.Sync(root, true);
            idol.Sync(root, true);
            var selection = navigation.Fsm.GetState(InventoryIdol.ItemName);
            var up = fourth.Transitions.Single(transition => transition.EventName == "UI UP");
            check(up.ToFsmState == selection && fourth.Transitions.Contains(goRight), "The idol displaced native gear navigation");
            check(navigation.FsmStates.Length == vanilla.Length + 1 && fade.spriteRenderers.Length == 2,
                "The idol replaced a full gear slot or installed twice");

            navigation.Fsm.PreviousActiveState = fourth;
            navigation.ActiveStateName = selection.Name;
            selection.Actions.Single().OnEnter();
            check(cursorItem.Value.GetComponent<SpriteRenderer>().sprite.Texture == art &&
                cursorItem.Value.GetComponent<BoxCollider2D>() != null && cursor.Events.Last() == "UPDATE CURSOR",
                "The native cursor did not receive the statue artwork and item bounds");
            check(Modding.ModHooks.Translate(title.Value) == InventoryIdol.ItemName &&
                Modding.ModHooks.Translate(description.Value).Contains("Attuned") && buttonItem.Value == "NONE",
                "Selecting the idol did not populate native item text");
            check(selection.Transitions.Single(transition => transition.EventName == "UI DOWN").ToFsmState == fourth,
                "Down did not return to the previously selected gear item");

            var icon = cursorItem.Value;
            idol.Sync(root, false);
            check(icon.Destroyed && navigation.ActiveStateName == "Heart Pieces" && navigation.FsmStates.SequenceEqual(vanilla) &&
                fourth.Transitions.SequenceEqual(new[] { goRight }) && fade.spriteRenderers.SequenceEqual(new[] { tram }),
                "Switching to an unearned save left an idol or custom input behind");
        }
        check(Modding.ModHooks.Translate(title.Value) == title.Value, "Unloading left the idol's language hook installed");
    }

    private static GameObject AddChild(GameObject parent, string name)
    {
        var child = new GameObject(name);
        child.transform.SetParent(parent.transform, false);
        return child;
    }

    private static PlayMakerFSM AddFsm(GameObject owner, string name)
    {
        var fsm = owner.AddComponent<PlayMakerFSM>();
        fsm.FsmName = name;
        return fsm;
    }
}
