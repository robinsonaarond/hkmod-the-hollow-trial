using System;
using System.Linq;
using System.Reflection;
using Gauntlet.Mod;
using Gauntlet.Core;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

internal static class RosterAdapterChecks
{
    internal static void Verify(Action<bool, string> check)
    {
        var progress = new TrialProgress();
        check(progress.Record(1) && progress.StatueCompletion(true).completedTier2 && !progress.Attuned,
            "An Ascended win did not record independently or unlocked the Attuned trophy");
        check(progress.Record(0) && !progress.Record(0) && progress.Attuned &&
            progress.StatueCompletion(true).completedTier1, "Attuned trophy or repeat-win handling is incorrect");
        check(progress.Record(2) && progress.StatueCompletion(true).completedTier3 &&
            !new TrialProgress().StatueCompletion(true).completedTier3, "Radiant clearance leaked between saves");
        var room = new GameObject("Unloaded Battle Scene");
        var gruzzer = new GameObject("Gruzzer").AddComponent<HealthManager>();
        gruzzer.SeedRoomReferences(room); gruzzer.hp = 8;
        int ownedDeaths = 0; gruzzer.OnDeath += () => ownedDeaths++;
        UnityEngine.Object.Destroy(room);
        TrialEnemyOwnership.DetachRoom(gruzzer);
        check(!gruzzer.HasRoomTargets && gruzzer.RoomAlreadyNotified,
            "Gruzzer death can still look up an unloaded room's battle FSM");
        check(gruzzer.hp == 8, "Detaching source room changed native enemy HP");
        TrialEnemyOwnership.DetachRoom(gruzzer); gruzzer.Die();
        check(ownedDeaths == 1, "Detaching source room removed the trial's death callback");

        var hornet = new GameObject("Hornet");
        var hp = hornet.AddComponent<HealthManager>(); hp.IsInvincible = true;
        var damage = hornet.AddComponent<DamageHero>();
        var bounds = hornet.AddComponent<ConstrainPosition>();
        var renderer = hornet.AddComponent<Renderer>(); renderer.enabled = false;
        var collider = hornet.AddComponent<BoxCollider2D>(); collider.enabled = false;
        var body = hornet.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic;
        var depth = hornet.AddComponent<SetZ>();
        var fsm = hornet.AddComponent<PlayMakerFSM>(); fsm.FsmName = "Control";
        fsm.FsmStates = new[] { "Init", "GG Fall", "GG Land", "GG Reset", "Flourish", "Idle", "A Dash", "Inert", "GG Music" }
            .Select(name => new FsmState { Name = name }).ToArray();
        var init = fsm.FsmStates.Single(state => state.Name == "Init");
        var fall = fsm.FsmStates.Single(state => state.Name == "GG Fall");
        var land = fsm.FsmStates.Single(state => state.Name == "GG Land");
        var reset = fsm.FsmStates.Single(state => state.Name == "GG Reset");
        var flourish = fsm.FsmStates.Single(state => state.Name == "Flourish");
        init.Transitions = new[] { new FsmTransition { EventName = "FINISHED", ToState = "Inert", ToFsmState = fsm.FsmStates[7] } };
        fall.Transitions = new[] { new FsmTransition { EventName = "LAND", ToState = "GG Land", ToFsmState = land } };
        reset.Transitions = new[] { new FsmTransition { EventName = "FINISHED", ToState = "GG Music", ToFsmState = fsm.FsmStates[8] } };
        var collisionCheck = new FsmStateAction();
        fsm.Fsm.LoadSerializedActions = () => fall.Actions = new FsmStateAction[] {
            new SetIsKinematic2d(), new SetCollider(), new SetMeshRenderer(), collisionCheck };
        foreach (string name in new[] { "Floor Y", "Roof Y", "Left X", "Right X", "Wall X Left", "Wall X Right", "Throw X L", "Throw X R" })
            fsm.FsmVariables.Floats[name] = new FsmFloat();
        fsm.FsmVariables.Floats["Floor Y"].Value = 27.55f;
        fsm.FsmVariables.Floats["Min Dstab Height"] = new FsmFloat { Value = 33.31f };
        var death = hornet.AddComponent<EnemyDeathEffects>();
        var animation = new FsmStateAction();
        death.SetCorpseTemplate("Control", new FsmState { Name = "Blow", Actions = new FsmStateAction[] {
            animation, new SendEventByName { sendEvent = new FsmString { Value = "HORNET KILLED" } },
            new FindGameObject(), new DestroyObject(), new EndGGBossScene(), new SetPlayerDataBool(),
            new SendMessage(), new TransitionToAudioSnapshot()
        } }, new FsmState { Name = "Land" });
        HornetProtector.Configure(hornet, 3, 37, 28, 38);
        check(hp.hp == 325 && !hp.IsInvincible && damage.damageDealt == 1, "Hornet HP or combat readiness changed");
        check(fsm.FsmVariables.Floats["Floor Y"].Value == 28.55f && fsm.FsmVariables.Floats["Roof Y"].Value == 36.5f,
            "Hornet dive bounds remain tied to original scene");
        check(Math.Abs(fsm.FsmVariables.Floats["Min Dstab Height"].Value - 34.31f) < 0.001f, "Hornet attack-relative height lost");
        check(bounds.xMin == 4 && bounds.xMax == 36 && bounds.yMin == 28.55f && bounds.yMax == 36.5f,
            "Hornet constraint can teleport her out of the trial");
        check(init.Transitions[0].ToState == fall.Name && init.Transitions[0].ToFsmState == fall &&
            reset.Transitions[0].ToState == flourish.Name && reset.Transitions[0].ToFsmState == flourish,
            "Hornet still enters the original room's intro or music state");
        check(fall.Transitions[0].ToFsmState == land && HornetProtector.ArrivalHeight == 5f,
            "Hornet lost her native landing transition or airborne arrival height");
        check(!depth.enabled && hornet.transform.position.z < 0, "Hornet inherited the source room's delayed depth change");
        fsm.Fsm.InitData(); // Simulate Unity's first activation.
        check(fall.Actions.Length == 2 && fall.Actions[1] == collisionCheck, "Hornet's fall edits were lost on activation or removed collision checks");
        fall.Actions[0].OnEnter();
        check(renderer.enabled && collider.enabled && body.bodyType == RigidbodyType2D.Dynamic,
            "Hornet can play her opening sound without being visible and collidable");
        var woundedBody = death.TestCorpse.AddComponent<Rigidbody2D>();
        var woundedRenderer = death.TestCorpse.AddComponent<Renderer>();
        var woundedCollider = death.TestCorpse.AddComponent<BoxCollider2D>();
        var escape = new GameObject("Leave Anim");
        var escapeAnimator = escape.AddComponent<tk2dSpriteAnimator>();
        escape.SetActive(false);
        death.TestCorpse.transform.Children.Add(escape);
        var corpse = NativeBoss.PrepareHornetCorpse(hornet, 3, 37);
        check(death.Broadcast == "" && corpse.GetComponent<PlayMakerFSM>().FsmStates[0].Actions.SequenceEqual(new[] { animation }),
            "Hornet corpse retains room completion or changes global music/control");
        check(death.PrefabInitActions == 8, "Hornet's shared corpse template was mutated");
        corpse.SetActive(true); var corpseFsm = corpse.GetComponent<PlayMakerFSM>(); corpseFsm.ActiveStateName = "Blow";
        check(!NativeBoss.DeathFinished(corpse), "Hornet death ended before landing");
        corpseFsm.ActiveStateName = "Land";
        var landed = corpseFsm.FsmStates.Single(state => state.Name == "Land");
        var pause = landed.Actions.OfType<Wait>().Single();
        var transition = landed.Transitions.Single();
        check(pause.finishEvent == transition.FsmEvent && !pause.realTime && !NativeBoss.DeathFinished(corpse),
            "Hornet can skip or stall her wounded pose");
        var leave = transition.ToFsmState;
        check(leave.Name == transition.ToState && corpseFsm.FsmStates.Contains(leave), "Hornet has no usable leave state");
        var departure = leave.Actions.Single();
        corpse.transform.position = new Vector3(12, 28);
        departure.OnEnter();
        check(escape.activeInHierarchy && escapeAnimator.Clip == "Jump Full" && !woundedRenderer.enabled &&
            !woundedCollider.enabled && woundedBody.bodyType == RigidbodyType2D.Kinematic,
            "Hornet did not switch to her escape animation and disable collision");
        Time.deltaTime = 0.25f;
        departure.OnUpdate();
        check(escapeAnimator.Clip == "Harpoon Side" && corpse.transform.position.x < 12 && !corpse.Destroyed,
            "Hornet missed her escape animation or disappeared before crossing the arena");
        Time.deltaTime = 2f;
        departure.OnUpdate();
        Time.deltaTime = 0f;
        check(corpse.transform.position.x < 3 && corpse.Destroyed && NativeBoss.DeathFinished(corpse),
            "Hornet left a corpse or failed to exit beyond the arena wall");

        var beast = new GameObject("God Tamer's Beast").AddComponent<EnemyDeathEffects>();
        beast.SetCorpseTemplate("Death", new FsmState { Name = "Blow", Actions = new FsmStateAction[]
        {
            animation, new EndGGBossScene(), new SetPlayerDataBool(), new TransitionToAudioSnapshot(),
            new SendEventByName { sendEvent = new FsmString { Value = "BATTLE END" } },
            new SendEventByName { sendEvent = new FsmString { Value = "LOBSTER KILLED" } }
        } });
        var beastCorpse = NativeBoss.PrepareArenaCorpse(beast.gameObject);
        check(beast.Broadcast == "" && beast.PrefabInitActions == 6 &&
            beastCorpse.GetComponent<PlayMakerFSM>().FsmStates[0].Actions.SequenceEqual(new[] { animation }),
            "A mixed-wave boss corpse can send room events, alter the save, or end the trial");

        var mother = new GameObject("Mother"); var motherHp = mother.AddComponent<HealthManager>();
        mother.transform.position = new Vector3(8, 33);
        var hatch = mother.AddComponent<PlayMakerFSM>(); hatch.FsmName = "Hatcher";
        var babyPrefab = new GameObject("Hatcher Baby");
        babyPrefab.AddComponent<HealthManager>();
        var spawn = new SpawnObjectFromGlobalPool { gameObject = new FsmGameObject { Value = babyPrefab } };
        var keep = new FsmStateAction();
        var fire = new FsmState { Name = "Fire" };
        var hatchInit = new FsmState { Name = "Initiate", Actions = new FsmStateAction[] { new FindGameObject {
            store = new FsmGameObject { Name = "Cage" } }, keep } };
        var cap = new FsmState { Name = "Hatched Max Check", Actions = new[] { keep } };
        hatch.FsmStates = new[] { fire, hatchInit, cap };
        hatch.FsmVariables.Ints["Spawned"] = new FsmInt();
        hatch.Fsm.LoadSerializedActions = () => fire.Actions = new FsmStateAction[] {
            keep, spawn, new GetRandomChild(), new SetPosition(), new IntAdd(), new SetFsmBool(), keep };
        var brood = mother.AddComponent<AspidBrood>(); brood.Configure(28);
        hatch.Fsm.InitData(); // The first activation must retain the replacement spawn action.
        check(hatchInit.Actions.SequenceEqual(new[] { keep }) && fire.Actions.Length == 3 &&
            fire.Actions[0] == keep && fire.Actions[2] == keep, "Cage logic survived or removed native hatch effects");
        foreach (var action in fire.Actions) action.OnEnter();
        var baby = spawn.storeObject.Value;
        var babyHp = baby.GetComponent<HealthManager>();
        check(baby != babyPrefab && baby.activeInHierarchy && baby.transform.position.x == 8 &&
            baby.transform.position.y < 33, "Hatch did not create an active native baby at the mother");
        check(babyHp.GeoSmall == 0 && babyHp.GeoMedium == 0 && babyHp.GeoLarge == 0 && !babyHp.HasRoomTargets,
            "Summons can award Geo or still notify an unloaded room");
        cap.Actions[0].OnEnter();
        check(hatch.FsmVariables.Ints["Spawned"].Value == 1, "Live hatchling was omitted from the cap");
        babyHp.Die();
        cap.Actions[0].OnEnter();
        check(hatch.FsmVariables.Ints["Spawned"].Value == 0, "Dead hatchling kept its mother's spawn slot occupied");
        foreach (var action in fire.Actions) action.OnEnter();
        var second = spawn.storeObject.Value;
        check(second != baby, "A new hatch reused the dead instance");
        motherHp.Die();
        check(second.Destroyed && !babyPrefab.Destroyed, "Mother death left offspring behind or modified the shared prefab");
        foreach (var action in fire.Actions) action.OnEnter();
        var third = spawn.storeObject.Value;
        typeof(AspidBrood).GetMethod("OnDestroy", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(brood, null);
        check(third.Destroyed, "Trial cleanup left summoned offspring alive");

        foreach (string resolvedValue in new[] { "crossroadsInfected", "", null })
        {
            var vagabond = new GameObject("Vagabond");
            var deletion = vagabond.AddComponent<PlayMakerFSM>();
            var attack = vagabond.AddComponent<PlayMakerFSM>(); attack.FsmName = "Attack";
            attack.FsmVariables.Bools["Praying"] = new FsmBool { Value = true };
            attack.FsmStates = new[] { new FsmState { Name = "Init", Actions = new[] { keep } } };
            deletion.FsmStates = new[] {
                new FsmState { Name = "Pause", Actions = new[] { keep } },
                new FsmState { Name = "Check", Actions = new FsmStateAction[] {
                    new PlayerDataBoolTest { boolName = new FsmString { Name = "playerData bool", Value = resolvedValue } } } },
                new FsmState { Name = "Destroy", Actions = new FsmStateAction[] {
                    new DestroySelf { Destroy = () => UnityEngine.Object.Destroy(vagabond) },
                    new ActivateGameObject { Activate = () => vagabond.SetActive(false) } },
                    Transitions = new[] { new FsmTransition { EventName = "FINISHED", ToState = "Pause" } } } };
            var engagement = vagabond.AddComponent<EnemyEngagement>();
            engagement.Configure(new ArenaController(), EnemyKind.MossyVagabond, 34);
            check(engagement.NeutralizedRoomMachines == 1, "Expected exactly one room-deletion machine to be neutralized");
            check(!deletion.enabled, "Vagabond's room deletion FSM survived unresolved playerData bool binding");
            // Native FSMActivator caches and re-enables all FSMs. Exercise the
            // failure missed by the previous enabled-flag-only regression test.
            for (int activation = 0; activation < 3; activation++)
            {
                foreach (var machine in vagabond.GetComponents<PlayMakerFSM>()) machine.enabled = true;
                foreach (var state in deletion.FsmStates)
                    foreach (var action in state.Actions) action.OnEnter();
                check(vagabond.activeInHierarchy && !vagabond.Destroyed,
                    "Native reactivation can still destroy/deactivate the Vagabond");
                check(deletion.FsmStates.All(state => state.Actions.Length == 0 && state.Transitions.Length == 0),
                    "Room deletion actions/transitions survived neutralization");
            }
            check(attack.enabled && !attack.FsmVariables.Bools["Praying"].Value && attack.FsmStates[0].Actions.Single() == keep,
                "Disabling room deletion damaged native Vagabond combat");
        }
    }
}
