// NE PAS copier dans Assets/ : utilisé uniquement par Tools/compile-check (vérification hors Unity).
// Signatures relevées dans la référence officielle Meta (Core SDK / MRUK v209) — compile seulement.
#pragma warning disable CS0067, CS0649
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class OVRTask<T> { public System.Runtime.CompilerServices.TaskAwaiter<T> GetAwaiter() => default; public void ContinueWith(Action<T> a) { } }
public static class OVRScene { public static OVRTask<bool> RequestSpaceSetup() => null; }
public class OVRCameraRig : MonoBehaviour { public Transform centerEyeAnchor => null; public Transform leftControllerAnchor => null; public Transform rightControllerAnchor => null; public Transform trackingSpace => null; }
public class OVRProjectConfig : ScriptableObject
{
    public enum FeatureSupport { None = 0, Supported = 1, Required = 2 }
    public enum AnchorSupport { Disabled = 0, Enabled = 1 }
    public FeatureSupport sceneSupport; public AnchorSupport anchorSupport; public FeatureSupport insightPassthroughSupport;
    public static OVRProjectConfig CachedProjectConfig => null;
    public static void CommitProjectConfig(OVRProjectConfig c) { }
}
public class OVRManager : MonoBehaviour
{
    public enum TrackingOrigin { EyeLevel, FloorLevel, Stage, Stationary }
    public TrackingOrigin trackingOriginType { get; set; }
    public bool isInsightPassthroughEnabled;
    public static OVRManager instance => null;
    public static bool IsPassthroughRecommended() => false;
    public static bool IsInsightPassthroughInitialized() => false;
    public static event Action TrackingLost, TrackingAcquired, HMDUnmounted, HMDMounted, InputFocusLost, InputFocusAcquired;
}
public class OVRPassthroughLayer : MonoBehaviour { }
public static class OVRPlugin { public static float systemDisplayFrequency { get; set; } public enum SystemHeadset { None } public static SystemHeadset GetSystemHeadsetType() => default; }
public static class OVRInput
{
    public enum Button { None, One, Two, Three, Four, Start, Back, PrimaryIndexTrigger, PrimaryHandTrigger, PrimaryThumbstick }
    public enum Axis1D { None, PrimaryIndexTrigger, PrimaryHandTrigger }
    public enum Axis2D { None, PrimaryThumbstick }
    public enum Controller { None, LTouch, RTouch, Touch, Active, All }
    public static float Get(Axis1D a, Controller c = Controller.Active) => 0;
    public static Vector2 Get(Axis2D a, Controller c = Controller.Active) => default;
    public static bool GetDown(Button b, Controller c = Controller.Active) => false;
    public static Controller GetConnectedControllers() => Controller.None;
    public static void SetControllerVibration(float frequency, float amplitude, Controller c = Controller.Active) { }
}
namespace Meta.XR.EnvironmentDepth
{
    public enum OcclusionShadersMode { None, HardOcclusion, SoftOcclusion }
    public class EnvironmentDepthManager : MonoBehaviour { public OcclusionShadersMode OcclusionShadersMode { get; set; } public bool IsDepthAvailable => false; }
}
namespace Meta.XR.MRUtilityKit
{
    public class MRUKAnchor : MonoBehaviour
    {
        [Flags] public enum SceneLabels { FLOOR = 1, CEILING = 2, WALL_FACE = 4, TABLE = 8, COUCH = 16, DOOR_FRAME = 32, WINDOW_FRAME = 64, OTHER = 128, STORAGE = 256, BED = 512, SCREEN = 1024, LAMP = 2048, PLANT = 4096, WALL_ART = 8192, GLOBAL_MESH = 16384, INVISIBLE_WALL_FACE = 32768, UNKNOWN = 65536, INNER_WALL_FACE = 131072 }
        public SceneLabels Label => default;
        public Rect? PlaneRect => null;
        public Bounds? VolumeBounds => null;
        public List<Vector2> PlaneBoundary2D => null;
        public bool HasAnyLabel(SceneLabels l) => false;
    }
    public class MRUKRoom : MonoBehaviour
    {
        public MRUKAnchor FloorAnchor => null; public MRUKAnchor CeilingAnchor => null;
        public List<MRUKAnchor> WallAnchors => null; public List<MRUKAnchor> Anchors => null;
    }
    public class MRUK : MonoBehaviour
    {
        public enum SceneDataSource { Device, Prefab, DeviceWithPrefabFallback, Json, DeviceWithJsonFallback }
        public enum LoadDeviceResult { Success, NoScenePermission, NoRoomsFound, DiscoveryOngoing, Failure, StorageAtCapacity, NotInitialized, FailureDataIsInvalid, FailureInsufficientResources, FailureInsufficientView, FailurePermissionInsufficient, FailureRateLimited, FailureTooDark, FailureTooBright }
        public enum SceneModel { V1, V2, V2FallbackV1 }
        [Serializable] public class MRUKSettings { public SceneDataSource DataSource; public bool LoadSceneOnStartup; }
        public bool EnableWorldLock;
        public MRUKSettings SceneSettings;
        public static MRUK Instance => null;
        public List<MRUKRoom> Rooms => null;
        public UnityEngine.Events.UnityEvent<MRUKRoom> RoomUpdatedEvent => null; public UnityEngine.Events.UnityEvent<MRUKRoom> RoomRemovedEvent => null;
        public MRUKRoom GetCurrentRoom() => null;
        public Task<LoadDeviceResult> LoadSceneFromDevice(bool requestSceneCaptureIfNoDataFound = true, bool removeMissingRooms = true, SceneModel sceneModel = SceneModel.V1) => null;
        public Task<LoadDeviceResult> LoadSceneFromPrefab(GameObject scenePrefab, bool clearSceneFirst = true) => null;
    }
}
