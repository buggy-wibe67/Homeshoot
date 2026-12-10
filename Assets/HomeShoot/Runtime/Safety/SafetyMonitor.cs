// HomeShoot — pause de sécurité. Agrège les signaux de la plateforme (suivi, casque retiré, menu système,
// données de pièce perdues) et ceux du jeu (joueur hors zone). La reprise après un incident demande une
// action du joueur ; la sortie de zone reprend automatiquement au retour dans la zone.
// Cette pause NE remplace PAS la limite de sécurité du système du casque, qui reste active.
using System;
using System.Collections.Generic;
using HomeShoot.Core;

namespace HomeShoot.Safety
{
    public enum SafetyReason
    {
        TrackingLost,
        HeadsetRemoved,
        InputFocusLost,
        RoomDataLost,
        AppPaused,
        OutsidePlayArea,
    }

    /// <summary>Signaux fournis par la plateforme (Quest : événements OVRManager ; simulation : touches).</summary>
    public interface ISafetySignals
    {
        event Action<SafetyReason, bool> Changed;
    }

    public sealed class SafetyMonitor
    {
        readonly HashSet<SafetyReason> _active = new HashSet<SafetyReason>();
        bool _waitingForPlayer;

        public event Action Changed;

        public bool IsPaused => _active.Count > 0 || _waitingForPlayer;
        public bool CanResume => _active.Count == 0 && _waitingForPlayer;
        public IReadOnlyCollection<SafetyReason> Active => _active;
        public bool Has(SafetyReason r) => _active.Contains(r);

        public void Attach(ISafetySignals signals)
        {
            if (signals != null) signals.Changed += Set;
        }

        public void Set(SafetyReason reason, bool active)
        {
            bool changed = active ? _active.Add(reason) : _active.Remove(reason);
            if (!changed) return;
            if (active && reason != SafetyReason.OutsidePlayArea) _waitingForPlayer = true;
            HomeShootLog.Info("Safety", $"{(active ? "+" : "-")}{reason} (actives : {_active.Count})");
            Changed?.Invoke();
        }

        public bool TryResume()
        {
            if (!CanResume) return false;
            _waitingForPlayer = false;
            HomeShootLog.Info("Safety", "Reprise confirmée par le joueur");
            Changed?.Invoke();
            return true;
        }

        /// <summary>Réinitialise tout (changement de pièce, retour au menu).</summary>
        public void Reset()
        {
            _active.Clear();
            _waitingForPlayer = false;
            Changed?.Invoke();
        }

        public bool OnlyRoomDataLost()
        {
            if (_active.Count == 0) return false;
            foreach (var r in _active) if (r != SafetyReason.RoomDataLost) return false;
            return true;
        }

        public string Describe()
        {
            if (_active.Count == 0) return "Tout est revenu à la normale. Vérifiez que la zone autour de vous est dégagée avant de reprendre.";
            var parts = new List<string>();
            foreach (var r in _active)
            {
                switch (r)
                {
                    case SafetyReason.TrackingLost: parts.Add("Suivi du casque perdu (lumière insuffisante ou caméras masquées ?)."); break;
                    case SafetyReason.HeadsetRemoved: parts.Add("Casque retiré."); break;
                    case SafetyReason.InputFocusLost: parts.Add("Menu du système ouvert."); break;
                    case SafetyReason.RoomDataLost: parts.Add("Données de la pièce indisponibles : rechargez la pièce."); break;
                    case SafetyReason.AppPaused: parts.Add("Application en arrière-plan."); break;
                    case SafetyReason.OutsidePlayArea: parts.Add("Vous êtes sorti de la zone de jeu : revenez dans la zone dégagée."); break;
                }
            }
            return string.Join("\n", parts);
        }
    }
}
