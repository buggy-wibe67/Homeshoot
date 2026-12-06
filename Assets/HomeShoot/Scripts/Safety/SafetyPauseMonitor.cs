// HomeShoot — mise en pause automatique quand le suivi ou les données indispensables disparaissent.
// Événements OVRManager documentés (cycle de vie) : TrackingLost/Acquired, HMDUnmounted/Mounted,
// InputFocusLost/Acquired. https://developers.meta.com/horizon/documentation/unity/unity-lifecycle/
// La pause ne remplace PAS la limite de sécurité du système (Guardian/limite), qui reste active.
#if HOMESHOOT_META
using System;
using System.Collections.Generic;
using Meta.XR.MRUtilityKit;
using UnityEngine;

namespace HomeShoot.Safety
{
    public sealed class SafetyPauseMonitor : MonoBehaviour
    {
        public enum Reason
        {
            TrackingLost,
            HeadsetRemoved,
            InputFocusLost,
            RoomDataLost,
            AppPaused,
        }

        readonly HashSet<Reason> _active = new HashSet<Reason>();
        bool _waitingForPlayer;

        /// <summary>Vrai tant qu'une cause est active OU que le joueur n'a pas confirmé la reprise.</summary>
        public bool IsPaused => _active.Count > 0 || _waitingForPlayer;
        public bool CanResume => _active.Count == 0 && _waitingForPlayer;
        public IReadOnlyCollection<Reason> ActiveReasons => _active;

        public event Action Changed;

        void OnEnable()
        {
            OVRManager.TrackingLost += OnTrackingLost;
            OVRManager.TrackingAcquired += OnTrackingAcquired;
            OVRManager.HMDUnmounted += OnUnmounted;
            OVRManager.HMDMounted += OnMounted;
            OVRManager.InputFocusLost += OnFocusLost;
            OVRManager.InputFocusAcquired += OnFocusAcquired;
        }

        void OnDisable()
        {
            OVRManager.TrackingLost -= OnTrackingLost;
            OVRManager.TrackingAcquired -= OnTrackingAcquired;
            OVRManager.HMDUnmounted -= OnUnmounted;
            OVRManager.HMDMounted -= OnMounted;
            OVRManager.InputFocusLost -= OnFocusLost;
            OVRManager.InputFocusAcquired -= OnFocusAcquired;
            if (MRUK.Instance != null) MRUK.Instance.RoomRemovedEvent.RemoveListener(OnRoomRemoved);
        }

        void Start()
        {
            if (MRUK.Instance != null) MRUK.Instance.RoomRemovedEvent.AddListener(OnRoomRemoved);
        }

        void OnTrackingLost() => Set(Reason.TrackingLost, true);
        void OnTrackingAcquired() => Set(Reason.TrackingLost, false);
        void OnUnmounted() => Set(Reason.HeadsetRemoved, true);
        void OnMounted() => Set(Reason.HeadsetRemoved, false);
        void OnFocusLost() => Set(Reason.InputFocusLost, true);
        void OnFocusAcquired() => Set(Reason.InputFocusLost, false);
        void OnRoomRemoved(MRUKRoom _) => Set(Reason.RoomDataLost, true);
        void OnApplicationPause(bool paused) => Set(Reason.AppPaused, paused);

        /// <summary>Appelé par le flux de configuration une fois la pièce rechargée.</summary>
        public void ClearRoomDataLost() => Set(Reason.RoomDataLost, false);

        public void Set(Reason reason, bool active)
        {
            bool changed = active ? _active.Add(reason) : _active.Remove(reason);
            if (!changed) return;
            if (active) _waitingForPlayer = true; // la reprise demande toujours une action du joueur
            Debug.Log($"[HomeShoot] Pause {(active ? "+" : "-")}{reason} (actives : {_active.Count})");
            Apply();
        }

        /// <summary>Le joueur confirme la reprise (bouton A), seulement si plus aucune cause n'est active.</summary>
        public bool TryResume()
        {
            if (!CanResume) return false;
            _waitingForPlayer = false;
            Apply();
            return true;
        }

        void Apply()
        {
            Time.timeScale = IsPaused ? 0f : 1f;
            AudioListener.pause = IsPaused;
            Changed?.Invoke();
        }

        public string Describe()
        {
            if (_active.Count == 0) return "Le suivi est revenu. Vérifiez que la zone autour de vous est dégagée.";
            var parts = new List<string>();
            foreach (var r in _active)
            {
                switch (r)
                {
                    case Reason.TrackingLost: parts.Add("Suivi du casque perdu (éclairage, capteurs masqués ?)."); break;
                    case Reason.HeadsetRemoved: parts.Add("Casque retiré."); break;
                    case Reason.InputFocusLost: parts.Add("Menu système ouvert."); break;
                    case Reason.RoomDataLost: parts.Add("Données de la pièce indisponibles : il faudra recharger la pièce."); break;
                    case Reason.AppPaused: parts.Add("Application en arrière-plan."); break;
                }
            }
            return string.Join("\n", parts);
        }
    }
}
#endif
