// HomeShoot — source de pièce simulée (éditeur). Permet aussi de reproduire les cas d'erreur
// du casque : aucune donnée, autorisation refusée, perte des données en cours de partie.
using System;
using System.Threading.Tasks;
using HomeShoot.Core;

namespace HomeShoot.Room
{
    public enum SimulationScenario
    {
        /// <summary>Une pièce fictive est disponible.</summary>
        RoomAvailable = 0,
        /// <summary>Le casque n'a pas de configuration de l'espace.</summary>
        NoRoomData = 1,
        /// <summary>Le joueur refuse l'autorisation « données spatiales ».</summary>
        PermissionDenied = 2,
    }

    public sealed class SimulatedRoomSource : IRoomDataSource
    {
        public SimulatedRoomPreset Preset;
        public SimulationScenario Scenario;
        /// <summary>Délai artificiel de chargement, pour voir les écrans d'attente.</summary>
        public int LoadDelayMs = 400;

        bool _permissionGranted;
        bool _spaceSetupDone;

        public SimulatedRoomSource(SimulatedRoomPreset preset, SimulationScenario scenario)
        {
            Preset = preset;
            Scenario = scenario;
        }

        public string DisplayName => "Simulation : " + RoomPresets.DisplayName(Preset);
        public bool RequiresPermission => true;
        public bool SupportsSpaceSetup => true;

        public event Action RoomChanged;
        public event Action RoomLost;

        public bool IsPermissionGranted() => _permissionGranted;

        public void RequestPermission(Action<bool> onResult)
        {
            _permissionGranted = Scenario != SimulationScenario.PermissionDenied;
            HomeShootLog.Info("Sim", $"Autorisation simulée : {(_permissionGranted ? "accordée" : "refusée")}");
            onResult(_permissionGranted);
        }

        public async Task<bool> RequestSpaceSetupAsync()
        {
            await Task.Delay(LoadDelayMs);
            _spaceSetupDone = true; // la « configuration de l'espace » simulée crée la pièce
            HomeShootLog.Info("Sim", "Configuration de l'espace simulée terminée");
            return true;
        }

        public async Task<RoomLoadResult> LoadAsync()
        {
            await Task.Delay(LoadDelayMs);
            if (!_permissionGranted) return RoomLoadResult.Fail(RoomLoadStatus.PermissionDenied, "Autorisation « données spatiales » refusée (simulation).");
            if (Scenario == SimulationScenario.NoRoomData && !_spaceSetupDone)
                return RoomLoadResult.Fail(RoomLoadStatus.NoRoomData, "Aucune configuration de l'espace (simulation).");
            var room = RoomPresets.Create(Preset);
            HomeShootLog.Info("Sim", $"Pièce simulée chargée : {room.Name}, {room.Obstacles.Count} meubles");
            return RoomLoadResult.Ok(room);
        }

        /// <summary>Simule la disparition des données de la pièce (touche dédiée dans l'éditeur).</summary>
        public void SimulateRoomLost() => RoomLost?.Invoke();

        /// <summary>Simule une mise à jour de la configuration de l'espace.</summary>
        public void SimulateRoomChanged() => RoomChanged?.Invoke();
    }
}
