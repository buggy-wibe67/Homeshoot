// HomeShoot — plateforme Quest 3 réelle. Enregistrée automatiquement au démarrage quand les paquets Meta
// sont compilés (symbole HOMESHOOT_META). Active la racine Quest de la scène (OVRCameraRig, passthrough,
// EnvironmentDepthManager) et relie les événements système à la pause de sécurité.
// Les protections du système (limite de sécurité, passthrough de sécurité) ne sont jamais désactivées.
#if HOMESHOOT_META
using System;
using HomeShoot.Core;
using HomeShoot.Player;
using HomeShoot.Room;
using HomeShoot.Safety;
using Meta.XR.EnvironmentDepth;
using Meta.XR.MRUtilityKit;
using UnityEngine;

namespace HomeShoot.Quest
{
    public sealed class QuestPlatform : IPlatform, ISafetySignals
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            PlatformRegistry.QuestFactory = boot => new QuestPlatform(boot);
            PlatformRegistry.MrukSampleRoomFactory = boot => new MrukSampleRoomSource(boot.mrukSampleRoomPrefab);
        }

        readonly QuestRoomSource _source = new QuestRoomSource();
        readonly QuestPlayerRig _rig;
        readonly EnvironmentDepthManager _depth;

        public QuestPlatform(HomeShootBootstrap boot)
        {
            if (boot.questRigRoot == null) throw new InvalidOperationException("questRigRoot non renseigné : lancez HomeShoot > 2. Créer la scène.");
            boot.questRigRoot.SetActive(true);

            var cameraRig = boot.questRigRoot.GetComponentInChildren<OVRCameraRig>(true);
            var manager = boot.questRigRoot.GetComponentInChildren<OVRManager>(true);
            _depth = boot.questRigRoot.GetComponentInChildren<EnvironmentDepthManager>(true);
            if (manager != null)
            {
                manager.trackingOriginType = OVRManager.TrackingOrigin.FloorLevel; // sol réel à y = 0 sans données de scène
                manager.isInsightPassthroughEnabled = true;
            }
            _rig = QuestPlayerRig.Create(cameraRig);
            if (MRUK.Instance == null) HomeShootLog.Warn("Quest", "MRUK absent de la scène.");

            OVRManager.TrackingLost += OnTrackingLost;
            OVRManager.TrackingAcquired += OnTrackingAcquired;
            OVRManager.HMDUnmounted += OnUnmounted;
            OVRManager.HMDMounted += OnMounted;
            OVRManager.InputFocusLost += OnFocusLost;
            OVRManager.InputFocusAcquired += OnFocusAcquired;

            HomeShootLog.Info("Quest", $"Plateforme Quest prête (profondeur : {(_depth != null ? "composant présent" : "absent")}, passthrough recommandé : {OVRManager.IsPassthroughRecommended()})");
            SetDepthOcclusion(GameSettings.DepthOcclusion);
        }

        public string Name => "Meta Quest";
        public bool IsSimulation => false;
        public IRoomDataSource RoomSource => _source;
        public IPlayerRig Rig => _rig;
        public ISafetySignals SafetySignals => this;
        public RoomRenderMode ReviewRenderMode => RoomRenderMode.PassthroughReview;
        public RoomRenderMode PlayRenderMode => RoomRenderMode.PassthroughOccluders;
        public float DefaultFloorY => 0f;
        public bool DepthOcclusionAvailable => _depth != null;

        public event Action<SafetyReason, bool> Changed;

        void OnTrackingLost() => Changed?.Invoke(SafetyReason.TrackingLost, true);
        void OnTrackingAcquired() => Changed?.Invoke(SafetyReason.TrackingLost, false);
        void OnUnmounted() => Changed?.Invoke(SafetyReason.HeadsetRemoved, true);
        void OnMounted() => Changed?.Invoke(SafetyReason.HeadsetRemoved, false);
        void OnFocusLost() => Changed?.Invoke(SafetyReason.InputFocusLost, true);
        void OnFocusAcquired() => Changed?.Invoke(SafetyReason.InputFocusLost, false);

        public void SetDepthOcclusion(bool enabled)
        {
            if (_depth == null) return;
            _depth.OcclusionShadersMode = enabled ? OcclusionShadersMode.SoftOcclusion : OcclusionShadersMode.None;
            _depth.enabled = enabled; // désactivé = ressources libérées (documentation Depth API)
            HomeShootLog.Info("Quest", "Occultation par la profondeur : " + (enabled ? "activée" : "désactivée"));
        }

        public void ApplyDisplaySettings(float refreshRateHz)
        {
            OVRPlugin.systemDisplayFrequency = refreshRateHz;
            HomeShootLog.Info("Quest", $"Fréquence demandée {refreshRateHz:0} Hz");
        }

        float _nextDepthLog;

        public void Tick()
        {
            if (_depth != null && _depth.enabled && Time.unscaledTime > _nextDepthLog)
            {
                _nextDepthLog = Time.unscaledTime + 30f;
                HomeShootLog.Info("Quest", "Profondeur disponible : " + _depth.IsDepthAvailable);
            }
        }
    }
}
#endif
