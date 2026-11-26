// Minimal Unity/FSM boundaries for the actual encounter adapters. These expose
// mutated data and calls, without substituting an alternative AI implementation.
using System;
using System.Collections.Generic;
using System.Linq;
namespace UnityEngine
{
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 up => new Vector2(0, 1);
        public static Vector2 zero => new Vector2(0, 0);
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z = 0) { this.x = x; this.y = y; this.z = z; }
    }
    public struct Quaternion { public static Quaternion identity => default; }
    public static class Mathf
    {
        public static int CeilToInt(float x) => (int)Math.Ceiling(x);
        public static float Abs(float x) => Math.Abs(x);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static float Min(float a, float b) => Math.Min(a, b);
        public static float Clamp01(float value) => Math.Clamp(value, 0f, 1f);
        public static float Lerp(float from, float to, float fraction) => from + (to - from) * fraction;
    }
    public static class Time { public static float time, deltaTime; public static float timeScale = 1; }
    public class Component
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public string name => gameObject.name;
        public bool enabled = true;
        public T GetComponent<T>() where T : Component => gameObject.GetComponent<T>();
        public T[] GetComponents<T>() where T : Component => gameObject.GetComponents<T>();
        public T[] GetComponentsInChildren<T>(bool includeInactive) where T : Component => gameObject.GetComponentsInChildren<T>(includeInactive);
    }
    public class MonoBehaviour : Component { }
    public class Transform : Component
    {
        public Vector3 position;
        public Vector3 localPosition;
        public Vector3 localScale = new Vector3(1, 1, 1);
        public Vector3 lossyScale = new Vector3(1, 1, 1);
        public List<GameObject> Children = new List<GameObject>();
        public Transform Find(string name) => Children.FirstOrDefault(child => child.name == name)?.transform;
        public void SetParent(Transform parent, bool worldPositionStays) => parent.Children.Add(gameObject);
    }
    public class GameObject
    {
        private readonly List<Component> components = new List<Component>();
        public static readonly List<GameObject> All = new List<GameObject>();
        public string name;
        public bool activeSelf = true, Destroyed;
        public int layer;
        public Transform transform;
        public bool activeInHierarchy => activeSelf && !Destroyed;
        public static GameObject Find(string name) => All.FirstOrDefault(go => go.name == name && go.activeInHierarchy);
        public void SetActive(bool value) { activeSelf = value; }
        public GameObject(string name = "Test") { this.name = name; transform = AddComponent<Transform>(); All.Add(this); }
        public T AddComponent<T>() where T : Component, new()
        { var value = new T { gameObject = this }; components.Add(value); return value; }
        public T GetComponent<T>() where T : Component => components.OfType<T>().FirstOrDefault();
        public T[] GetComponents<T>() where T : Component => components.OfType<T>().ToArray();
        public T[] GetComponentsInChildren<T>(bool includeInactive) where T : Component => components.OfType<T>()
            .Concat(transform.Children.SelectMany(child => child.GetComponentsInChildren<T>(includeInactive))).ToArray();
    }
    public static class Object
    {
        public static GameObject Instantiate(GameObject prefab)
        {
            var obj = new GameObject(prefab.name); obj.transform.lossyScale = prefab.transform.lossyScale;
            var source = prefab.GetComponent<BoxCollider2D>();
            if (source != null) { var box = obj.AddComponent<BoxCollider2D>(); box.size = source.size; box.offset = source.offset; }
            return obj;
        }
        public static void Destroy(GameObject obj) { obj.Destroyed = true; obj.SetActive(false); }
        public static void Destroy(Sprite sprite) { }
        public static GameObject Instantiate(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            var clone = Instantiate(prefab);
            clone.transform.position = position;
            if (prefab.GetComponent<HealthManager>() != null)
                clone.AddComponent<HealthManager>().SeedRoomReferences(prefab);
            return clone;
        }
    }
    public struct RaycastHit2D { public Collider2D collider; public Vector2 point, normal; }
    public static class Physics2D
    {
        public static Func<Vector2, Vector2, float, int, RaycastHit2D[]> Rays;
        public static int SyncCount;
        public static RaycastHit2D[] RaycastAll(Vector2 origin, Vector2 direction, float distance, int mask) => Rays(origin, direction, distance, mask);
        public static void SyncTransforms() { SyncCount++; }
    }
    public class Renderer : Component { }
    public struct Color { }
    public struct Rect { public Rect(float x, float y, float width, float height) { } }
    public class Texture2D { public int width = 64, height = 96; }
    public class Sprite
    {
        public Texture2D Texture;
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit)
            => new Sprite { Texture = texture };
    }
    public class SpriteRenderer : Renderer
    {
        public Sprite sprite;
        public object sharedMaterial;
        public int sortingLayerID, sortingOrder;
        public Color color;
    }
    public enum RigidbodyType2D { Dynamic, Kinematic, Static }
    public class Rigidbody2D : Component { public RigidbodyType2D bodyType; public Vector2 velocity; public float angularVelocity; }
    public class Collider2D : Component { public bool isTrigger; public Vector2 offset; }
    public class CircleCollider2D : Collider2D { public float radius; }
    public class BoxCollider2D : Collider2D { public Vector2 size; }
}
namespace HutongGames.PlayMaker
{
    public class FsmStateAction
    {
        protected Fsm Fsm { get; private set; }
        public void Init(FsmState state) { Fsm = state.Fsm; }
        public virtual void OnEnter() { }
        public virtual void OnUpdate() { }
        protected void Finish() { }
    }
    public class FunctionCall { public string FunctionName; }
    public class FsmFloat { public float Value; }
    public class FsmInt { public int Value; }
    public class FsmBool { public bool Value; }
    public class FsmString { public string Name, Value; }
    public class FsmGameObject { public string Name; public UnityEngine.GameObject Value; }
    public class FsmEvent { public string Name; public static FsmEvent GetFsmEvent(string name) => new FsmEvent { Name = name }; }
    public class FsmTransition
    {
        private string eventName;
        public string EventName { get => FsmEvent?.Name ?? eventName; set => eventName = value; }
        public string ToState;
        public FsmState ToFsmState;
        public FsmEvent FsmEvent;
    }
    public class FsmState
    {
        public FsmState() { }
        public FsmState(Fsm fsm) { Fsm = fsm; }
        public Fsm Fsm;
        public FsmTransition[] Transitions = Array.Empty<FsmTransition>();
        public string Name;
        public FsmStateAction[] Actions = Array.Empty<FsmStateAction>();
    }
    public class Fsm
    {
        public Action LoadSerializedActions;
        public FsmState[] States = Array.Empty<FsmState>();
        public FsmState PreviousActiveState;
        public readonly List<string> SentEvents = new List<string>();
        public void Event(FsmEvent fsmEvent) => SentEvents.Add(fsmEvent.Name);
        public FsmState GetState(string name) => States.FirstOrDefault(state => state.Name == name);
        public bool Initialized { get; private set; }
        public void InitData()
        {
            if (Initialized) return;
            Initialized = true;
            LoadSerializedActions?.Invoke();
        }
    }
    public class FsmVariables
    {
        public readonly Dictionary<string, FsmFloat> Floats = new Dictionary<string, FsmFloat>();
        public readonly Dictionary<string, FsmInt> Ints = new Dictionary<string, FsmInt>();
        public readonly Dictionary<string, FsmBool> Bools = new Dictionary<string, FsmBool>();
        public readonly Dictionary<string, FsmGameObject> Objects = new Dictionary<string, FsmGameObject>();
        public readonly Dictionary<string, FsmString> Strings = new Dictionary<string, FsmString>();
        public FsmFloat FindFsmFloat(string name) => Floats.GetValueOrDefault(name);
        public FsmInt FindFsmInt(string name) => Ints.GetValueOrDefault(name);
        public FsmBool FindFsmBool(string name) => Bools.GetValueOrDefault(name);
        public FsmGameObject FindFsmGameObject(string name) => Objects.GetValueOrDefault(name);
        public FsmString FindFsmString(string name) => Strings.GetValueOrDefault(name);
    }
}
namespace HutongGames.PlayMaker.Actions
{
    public class GetPlayerDataInt : HutongGames.PlayMaker.FsmStateAction
    { public HutongGames.PlayMaker.FsmString intName; public HutongGames.PlayMaker.FsmInt storeValue; }
    public class IncrementPlayerDataInt : HutongGames.PlayMaker.FsmStateAction
    { public HutongGames.PlayMaker.FsmString intName; }
    public class SendMessage : HutongGames.PlayMaker.FsmStateAction
    { public HutongGames.PlayMaker.FunctionCall functionCall; }
    public class Wait : HutongGames.PlayMaker.FsmStateAction { public bool realTime; public FsmFloat time; public FsmEvent finishEvent; }
    public class iTweenFsmAction : HutongGames.PlayMaker.FsmStateAction { public HutongGames.PlayMaker.FsmBool realTime; }
    public class FloatCompare : HutongGames.PlayMaker.FsmStateAction { public HutongGames.PlayMaker.FsmFloat float2 = new HutongGames.PlayMaker.FsmFloat(); }
    public class PlayerDataBoolTest : HutongGames.PlayMaker.FsmStateAction { public object isTrue, isFalse; public HutongGames.PlayMaker.FsmString boolName = new HutongGames.PlayMaker.FsmString(); }
    public class SetFsmBool : HutongGames.PlayMaker.FsmStateAction { public HutongGames.PlayMaker.FsmString fsmName = new HutongGames.PlayMaker.FsmString(); }
    public class SetFsmString : HutongGames.PlayMaker.FsmStateAction
    {
        public HutongGames.PlayMaker.FsmString variableName, setValue;
    }
    public class SetFsmGameObject : FsmStateAction { }
    public class GetRandomChild : FsmStateAction { }
    public class IntAdd : FsmStateAction { }
    public class SetPosition : HutongGames.PlayMaker.FsmStateAction { }
    public class SetMeshRenderer : HutongGames.PlayMaker.FsmStateAction { }
    public class SetCollider : HutongGames.PlayMaker.FsmStateAction { }
    public class SetIsKinematic2d : HutongGames.PlayMaker.FsmStateAction { }
    public class SetPlayerDataBool : HutongGames.PlayMaker.FsmStateAction { }
    public class EndGGBossScene : HutongGames.PlayMaker.FsmStateAction { }
    public class CallMethodProper : HutongGames.PlayMaker.FsmStateAction { }
    public class FindGameObject : HutongGames.PlayMaker.FsmStateAction { public HutongGames.PlayMaker.FsmGameObject store = new HutongGames.PlayMaker.FsmGameObject(); public HutongGames.PlayMaker.FsmString objectName = new HutongGames.PlayMaker.FsmString(); }
    public class TransitionToAudioSnapshot : HutongGames.PlayMaker.FsmStateAction { }
    public class SpawnObjectFromGlobalPool : HutongGames.PlayMaker.FsmStateAction
    {
        public FsmGameObject gameObject = new FsmGameObject();
        public FsmGameObject storeObject = new FsmGameObject();
    }
    public class DestroySelf : HutongGames.PlayMaker.FsmStateAction
    { public Action Destroy; public override void OnEnter() => Destroy?.Invoke(); }
    public class ActivateGameObject : HutongGames.PlayMaker.FsmStateAction
    { public Action Activate; public override void OnEnter() => Activate?.Invoke(); }
    public class DestroyObject : HutongGames.PlayMaker.FsmStateAction { }
    public class SendEventByName : HutongGames.PlayMaker.FsmStateAction { public HutongGames.PlayMaker.FsmString sendEvent = new HutongGames.PlayMaker.FsmString(); }
}
public class PlayMakerFSM : UnityEngine.MonoBehaviour
{
    public string FsmName;
    public string ActiveStateName = "Walk";
    public HutongGames.PlayMaker.Fsm Fsm = new HutongGames.PlayMaker.Fsm();
    public HutongGames.PlayMaker.FsmVariables FsmVariables = new HutongGames.PlayMaker.FsmVariables();
    public HutongGames.PlayMaker.FsmState[] FsmStates { get => Fsm.States; set => Fsm.States = value; }
    public readonly List<string> Events = new List<string>();
    public readonly List<string> StateChanges = new List<string>();
    public Action<string> OnState;
    public void SendEvent(string name) { Events.Add(name); }
    public void SetState(string name) { StateChanges.Add(name); ActiveStateName = name; OnState?.Invoke(name); }
}
public class GameCameras
{
    public static GameCameras instance;
    public UnityEngine.GameObject hudCanvas;
}
public class FadeGroup : UnityEngine.Component { public UnityEngine.SpriteRenderer[] spriteRenderers; }
public static class FSMUtility
{
    public static PlayMakerFSM LocateFSM(UnityEngine.GameObject owner, string name)
        => owner.GetComponents<PlayMakerFSM>().FirstOrDefault(fsm => fsm.FsmName == name);
}
namespace Modding
{
    public static class ModHooks
    {
        public static event Func<string, string, string, string> LanguageGetHook;
        public static string Translate(string key) => LanguageGetHook?.Invoke(key, "UI", key) ?? key;
    }
}
public class SetZ : UnityEngine.MonoBehaviour { }
public class BossStatue
{
    public struct Completion
    {
        public bool isUnlocked, hasBeenSeen, usingAltVersion, completedTier1, completedTier2, completedTier3;
        public static Completion None => default;
    }
}
public class tk2dSpriteAnimator : UnityEngine.Component
{
    public string Clip;
    public void Play(string clip) { Clip = clip; }
}
public class Walker : UnityEngine.MonoBehaviour
{
    public bool startInactive = true;
    public int LastGo;
    public void Go(int direction) { LastGo = direction; }
}
public class ConstrainPosition : UnityEngine.MonoBehaviour { public float xMin, xMax, yMin, yMax; }
public class DamageHero : UnityEngine.MonoBehaviour { public int damageDealt; }
public class HealthManager : UnityEngine.MonoBehaviour
{
    private UnityEngine.GameObject battleScene, sendKilledToObject, sendKilledTo;
    private string sendKilledToName;
    private bool notifiedBattleScene;
    public void SeedRoomReferences(UnityEngine.GameObject room)
    { battleScene = sendKilledToObject = sendKilledTo = room; sendKilledToName = "Battle Scene"; notifiedBattleScene = false; }
    public bool HasRoomTargets => battleScene != null || sendKilledToObject != null || sendKilledTo != null || !string.IsNullOrEmpty(sendKilledToName);
    public bool RoomAlreadyNotified => notifiedBattleScene;
    public int hp = 325, GeoSmall = 1, GeoMedium = 2, GeoLarge = 3;
    public bool IsInvincible, isDead;
    public event Action OnDeath;
    public void Die() { isDead = true; OnDeath?.Invoke(); }
    public void SetGeoSmall(int value) => GeoSmall = value;
    public void SetGeoMedium(int value) => GeoMedium = value;
    public void SetGeoLarge(int value) => GeoLarge = value;
}
public class EnemyDeathEffects : UnityEngine.MonoBehaviour
{
    private UnityEngine.GameObject corpsePrefab = new UnityEngine.GameObject("Corpse");
    private UnityEngine.GameObject corpse = new UnityEngine.GameObject("Instantiated corpse");
    private string deathBroadcastEvent = "BOSS DEATH";
    public bool HasCorpse => corpsePrefab != null || corpse != null;
    public UnityEngine.GameObject TestCorpse => corpse;
    public EnemyDeathEffects()
    {
        var fsm = corpsePrefab.AddComponent<PlayMakerFSM>(); fsm.FsmName = "corpse";
        fsm.FsmStates = new[] { new HutongGames.PlayMaker.FsmState { Name = "Init", Actions = new HutongGames.PlayMaker.FsmStateAction[] { new HutongGames.PlayMaker.Actions.SetFsmBool(), new HutongGames.PlayMaker.FsmStateAction() } } }
            .Concat(new[] { "Steam", "Ready", "Blow", "Destroy Self" }.Select(name => new HutongGames.PlayMaker.FsmState { Name = name })).ToArray();
    }
    public void SetCorpseTemplate(string name, params HutongGames.PlayMaker.FsmState[] states)
    { var fsm = corpsePrefab.GetComponent<PlayMakerFSM>(); fsm.FsmName = name; fsm.FsmStates = states; }
    public int PrefabInitActions => corpsePrefab.GetComponent<PlayMakerFSM>().FsmStates[0].Actions.Length;
    public void PreInstantiate()
    {
        var source = corpsePrefab.GetComponent<PlayMakerFSM>(); var fsm = corpse.AddComponent<PlayMakerFSM>(); fsm.FsmName = source.FsmName;
        fsm.FsmStates = source.FsmStates.Select(state => new HutongGames.PlayMaker.FsmState { Name = state.Name, Actions = state.Actions.ToArray() }).ToArray();
        corpse.SetActive(false);
    }
    public string Broadcast => deathBroadcastEvent;
}
public class HeroController : UnityEngine.MonoBehaviour { public static HeroController instance = new UnityEngine.GameObject("Knight").AddComponent<HeroController>(); }
namespace Gauntlet.Mod { public class ArenaController { public Gauntlet.Core.Run Run = new Gauntlet.Core.Run(); public void CallNextWave() { Run.CallNextWave(); } } }

public class PlayerData
{
    public static PlayerData instance = new PlayerData();
    public int health, healthBlue, maxHealth;
    public bool equippedCharm_27;
}
