// HomeShoot — plateforme de simulation (éditeur, clavier/souris).
// Touches de simulation des incidents :
//   T : perte/retour du suivi      H : casque retiré/remis      F : menu système ouvert/fermé
//   L : données de la pièce perdues      R (au menu) : pièce fictive suivante
using System;
using HomeShoot.Player;
using HomeShoot.Room;
using HomeShoot.Safety;
using UnityEngine;

namespace HomeShoot.Core
{
    public sealed class SimulationPlatform : IPlatform, ISafetySignals
    {
        readonly SimulatedPlayerRig _rig;
        readonly IRoomDataSource _source;
        bool _tracking = true, _mounted = true, _focus = true;

        public SimulationPlatform(HomeShootBootstrap boot)
        {
            _rig = SimulatedPlayerRig.Create(boot.transform);
            if (boot.useMrukSampleRoom && PlatformRegistry.MrukSampleRoomFactory != null)
                _source = PlatformRegistry.MrukSampleRoomFactory(boot);
            else
                _source = new SimulatedRoomSource(boot.simulatedRoom, boot.simulationScenario);
            HomeShootLog.Info("Platform", "Simulation : " + _source.DisplayName);
        }

        public string Name => "Simulation (éditeur)";
        public bool IsSimulation => true;
        public IRoomDataSource RoomSource => _source;
        public IPlayerRig Rig => _rig;
        public SimulatedPlayerRig SimRig => _rig;
        public ISafetySignals SafetySignals => this;
        public RoomRenderMode ReviewRenderMode => RoomRenderMode.SimulatedSolid;
        public RoomRenderMode PlayRenderMode => RoomRenderMode.SimulatedSolid;
        public float DefaultFloorY => 0f;
        public bool DepthOcclusionAvailable => false;
        public void SetDepthOcclusion(bool enabled) { }
        public void ApplyDisplaySettings(float refreshRateHz) { }

        public event Action<SafetyReason, bool> Changed;

        public void Tick()
        {
            if (SimKeys.Down(SimKey.T)) { _tracking = !_tracking; Changed?.Invoke(SafetyReason.TrackingLost, !_tracking); }
            if (SimKeys.Down(SimKey.H)) { _mounted = !_mounted; Changed?.Invoke(SafetyReason.HeadsetRemoved, !_mounted); }
            if (SimKeys.Down(SimKey.F)) { _focus = !_focus; Changed?.Invoke(SafetyReason.InputFocusLost, !_focus); }
            if (SimKeys.Down(SimKey.L) && _source is SimulatedRoomSource sim) sim.SimulateRoomLost();
        }
    }
}
