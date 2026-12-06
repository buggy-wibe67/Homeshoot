// NE PAS copier dans Assets/ : utilisé uniquement par Tools/compile-check/run.sh.
// Stubs minimaux (signatures vérifiées dans la doc Meta/Unity) — UNIQUEMENT pour vérifier la compilation hors Unity.
#pragma warning disable CS0067, CS0626, CS0649, CS0414
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace UnityEngine {
  public struct Vector2 { public float x,y; public Vector2(float x,float y){this.x=x;this.y=y;} public static Vector2 zero, one; }
  public struct Vector3 { public float x,y,z; public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
    public static Vector3 up, forward, one, zero; public float sqrMagnitude=>0; public float magnitude=>0; public Vector3 normalized=>this;
    public static Vector3 operator+(Vector3 a,Vector3 b)=>a; public static Vector3 operator-(Vector3 a,Vector3 b)=>a; public static Vector3 operator*(Vector3 a,float b)=>a; public static Vector3 operator*(float b,Vector3 a)=>a;
    public static Vector3 ProjectOnPlane(Vector3 a,Vector3 n)=>a; public static float Angle(Vector3 a,Vector3 b)=>0; public static Vector3 Lerp(Vector3 a,Vector3 b,float t)=>a; }
  public struct Quaternion { public static Quaternion LookRotation(Vector3 f,Vector3 u)=>default; public static Quaternion Slerp(Quaternion a,Quaternion b,float t)=>a; public static Quaternion Euler(float x,float y,float z)=>default; }
  public struct Color { public Color(float r,float g,float b,float a=1){} public static Color white, clear; }
  public struct Rect {} public struct Bounds { public Vector3 min,max; } public struct Ray {} public struct RaycastHit {} public struct Pose {}
  public static class Mathf { public static float Exp(float f)=>f; }
  public static class Debug { public static void Log(object o){} public static void LogWarning(object o){} public static void LogError(object o){} public static void LogException(Exception e){} }
  public static class Time { public static float timeScale; public static float unscaledDeltaTime; }
  public static class AudioListener { public static bool pause; }
  public static class PlayerPrefs { public static int GetInt(string k,int d)=>d; public static void SetInt(string k,int v){} public static float GetFloat(string k,float d)=>d; public static void SetFloat(string k,float v){} public static void Save(){} }
  public class Object { public string name; public static void Destroy(Object o){} public static implicit operator bool(Object o)=>o!=null; }
  public class Component : Object { public Transform transform; public GameObject gameObject; public T GetComponent<T>()=>default; public T[] GetComponentsInChildren<T>(bool b)=>null; }
  public class Transform : Component { public Vector3 position, forward; public Quaternion rotation; public Vector3 localScale; public void SetParent(Transform p,bool w){} public void SetPositionAndRotation(Vector3 p,Quaternion r){} public Vector3 TransformPoint(Vector3 p)=>p; }
  public class RectTransform : Transform { public Vector2 sizeDelta, anchorMin, anchorMax, offsetMin, offsetMax; }
  public class GameObject : Object { public GameObject(string n){} public GameObject(string n, params Type[] t){} public Transform transform; public T AddComponent<T>() where T:Component=>default; public T GetComponent<T>()=>default; public T[] GetComponentsInChildren<T>(bool b)=>null; public void SetActive(bool b){} public bool activeSelf; }
  public class Behaviour : Component { public bool enabled; } public class MonoBehaviour : Behaviour {}
  public class TooltipAttribute : Attribute { public TooltipAttribute(string s){} } public class HeaderAttribute : Attribute { public HeaderAttribute(string s){} }
  public class Font : Object { public Material material; }
  public static class Resources { public static T GetBuiltinResource<T>(string p) where T:Object=>default; }
  public class Material : Object { public Material(Shader s){} public int renderQueue; public void SetColor(string n,Color c){} public void SetFloat(string n,float f){} public void SetOverrideTag(string a,string b){} public void EnableKeyword(string k){} }
  public class Shader : Object { public static Shader Find(string n)=>null; }
  public class Renderer : Component { public Material sharedMaterial; } public class MeshRenderer : Renderer {}
  public enum TextAnchor { UpperLeft, LowerLeft, MiddleCenter } public enum TextAlignment { Center } public enum FontStyle { Normal, Bold }
  public class TextMesh : Component { public Font font; public string text; public int fontSize; public float characterSize; public TextAnchor anchor; public TextAlignment alignment; public Color color; }
  public enum RenderMode { WorldSpace } public class Canvas : Behaviour { public RenderMode renderMode; }
  public enum CameraClearFlags { SolidColor } public class Camera : Behaviour { public static Camera main; public CameraClearFlags clearFlags; public Color backgroundColor; }
  public enum LightType { Directional } public enum LightShadows { None } public class Light : Behaviour { public LightType type; public LightShadows shadows; }
  public static class RenderSettings { public static Material skybox; public static Rendering.AmbientMode ambientMode; public static Color ambientLight; }
  public enum ColorSpace { Linear }
  namespace Rendering { public enum AmbientMode { Flat } public enum BlendMode { SrcAlpha=5, OneMinusSrcAlpha=10 } public enum RenderQueue { Transparent=3000 } public enum GraphicsDeviceType { Vulkan } public class RenderPipelineAsset : Object {} public static class GraphicsSettings { public static RenderPipelineAsset defaultRenderPipeline; } }
  namespace UI { public class Graphic : Behaviour { public Color color; public RectTransform rectTransform; } public class Image : Graphic {} public enum HorizontalWrapMode { Wrap } public enum VerticalWrapMode { Truncate }
    public class Text : Graphic { public Font font; public int fontSize; public FontStyle fontStyle; public TextAnchor alignment; public HorizontalWrapMode horizontalOverflow; public VerticalWrapMode verticalOverflow; public bool supportRichText; public string text; } }
  namespace Events { public class UnityEvent { } public class UnityEvent<T> { public void AddListener(Action<T> a){} public void RemoveListener(Action<T> a){} } }
  namespace Android { public class PermissionCallbacks { public event Action<string> PermissionGranted; public event Action<string> PermissionDenied; }
    public struct Permission { public static bool HasUserAuthorizedPermission(string p)=>true; public static void RequestUserPermission(string p, PermissionCallbacks c){} } }
}
namespace UnityEngine.SceneManagement { public struct Scene {} }
public class OVRTask<T> { public System.Runtime.CompilerServices.TaskAwaiter<T> GetAwaiter()=>default; }
public static class OVRScene { public static OVRTask<bool> RequestSpaceSetup()=>null; }
public class OVRManager : UnityEngine.MonoBehaviour { public bool isInsightPassthroughEnabled;
  public static event Action TrackingLost, TrackingAcquired, HMDUnmounted, HMDMounted, InputFocusLost, InputFocusAcquired; }
public class OVRPassthroughLayer : UnityEngine.MonoBehaviour {}
public static class OVRPlugin { public static float systemDisplayFrequency; }
public static class OVRInput { public enum Button { One, Two, Three, Four, PrimaryThumbstick } public static bool GetDown(Button b)=>false; }
namespace Meta.XR.MRUtilityKit {
  using UnityEngine;
  public class MRUKAnchor : MonoBehaviour { [Flags] public enum SceneLabels { FLOOR=1, CEILING=2, WALL_FACE=4, TABLE=8, COUCH=16, DOOR_FRAME=32, WINDOW_FRAME=64, OTHER=128, STORAGE=256, BED=512, SCREEN=1024, LAMP=2048, PLANT=4096, WALL_ART=8192, GLOBAL_MESH=16384, INVISIBLE_WALL_FACE=32768, UNKNOWN=65536, INNER_WALL_FACE=131072 }
    public SceneLabels Label=>default; public Rect? PlaneRect=>null; public Bounds? VolumeBounds=>null; public List<Vector2> PlaneBoundary2D=>null; public MRUKRoom Room=>null;
    public bool HasAnyLabel(SceneLabels l)=>false; public Vector3 GetAnchorCenter()=>default; public Vector3 GetAnchorSize()=>default; }
  public class MRUKRoom : MonoBehaviour { public MRUKAnchor FloorAnchor=>null; public List<MRUKAnchor> Anchors=>null; public Bounds GetRoomBounds()=>default;
    public bool IsPositionInRoom(Vector3 q, bool testVerticalBounds=true)=>false; public bool IsPositionInSceneVolume(Vector3 p, float distanceBuffer=0f)=>false; public bool IsPositionInSceneVolume(Vector3 p, bool t, float distanceBuffer=0f)=>false; }
  public class MRUK : MonoBehaviour { public enum SceneDataSource { Device, Prefab, DeviceWithPrefabFallback, Json, DeviceWithJsonFallback }
    public enum LoadDeviceResult { Success, NoScenePermission, NoRoomsFound, DiscoveryOngoing, Failure, StorageAtCapacity, NotInitialized, FailureDataIsInvalid, FailureInsufficientResources, FailureInsufficientView, FailurePermissionInsufficient, FailureRateLimited, FailureTooDark, FailureTooBright }
    public enum SceneModel { V1, V2, V2FallbackV1 } public enum RoomFilter { None, CurrentRoomOnly, AllRooms }
    [Serializable] public class MRUKSettings { public SceneDataSource DataSource; public bool LoadSceneOnStartup; }
    public MRUKSettings SceneSettings; public static MRUK Instance=>null; public List<MRUKRoom> Rooms=>null;
    public UnityEngine.Events.UnityEvent<MRUKRoom> RoomUpdatedEvent=>null; public UnityEngine.Events.UnityEvent<MRUKRoom> RoomRemovedEvent=>null;
    public MRUKRoom GetCurrentRoom()=>null;
    public Task<LoadDeviceResult> LoadSceneFromDevice(bool requestSceneCaptureIfNoDataFound=true, bool removeMissingRooms=true, SceneModel sceneModel=SceneModel.V1)=>null; }
  public struct LabelFilter {}
  public class EffectMesh : MonoBehaviour { public MRUK.RoomFilter SpawnOnStart; public MRUKAnchor.SceneLabels Labels; public MRUKAnchor.SceneLabels CutHoles; public bool Colliders; public Material MeshMaterial;
    public void CreateMesh(MRUKRoom r){} public void DestroyMesh(MRUKRoom r){} public void ToggleEffectMeshVisibility(bool s, LabelFilter l = new LabelFilter(), Material m=null){} }
}
