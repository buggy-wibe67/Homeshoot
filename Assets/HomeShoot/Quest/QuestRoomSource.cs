// HomeShoot — source de pièce réelle : configuration de l'espace du Quest lue par MRUK.
//   MRUK.LoadSceneFromDevice(requestSceneCaptureIfNoDataFound: false) -> LoadDeviceResult
//   OVRScene.RequestSpaceSetup() pour lancer la configuration système de l'espace
// Tout reste sur l'appareil.
#if HOMESHOOT_META
using System;
using System.Threading.Tasks;
using HomeShoot.Core;
using HomeShoot.Room;
using Meta.XR.MRUtilityKit;

namespace HomeShoot.Quest
{
    public sealed class QuestRoomSource : IRoomDataSource
    {
        MRUKRoom _room;
        bool _subscribed;

        public string DisplayName => "Configuration de l'espace du casque";
        public bool RequiresPermission => true;
        public bool SupportsSpaceSetup => true;

        public event Action RoomChanged;
        public event Action RoomLost;

        public bool IsPermissionGranted() => ScenePermission.IsGranted();
        public void RequestPermission(Action<bool> onResult) => ScenePermission.Request(onResult);

        public async Task<bool> RequestSpaceSetupAsync() => await OVRScene.RequestSpaceSetup();

        public async Task<RoomLoadResult> LoadAsync()
        {
            var mruk = MRUK.Instance;
            if (mruk == null) return RoomLoadResult.Fail(RoomLoadStatus.Failed, "Composant MRUK absent de la scène.");
            Subscribe(mruk);
            if (!ScenePermission.IsGranted()) return RoomLoadResult.Fail(RoomLoadStatus.PermissionDenied, "Autorisation non accordée.");

            // Pendant notre propre rechargement, MRUK signale les pièces mises à jour ou retirées : ce ne sont pas
            // des changements subis par la partie. On oublie la pièce courante jusqu'à la fin du chargement.
            _room = null;
            var result = await mruk.LoadSceneFromDevice(requestSceneCaptureIfNoDataFound: false);
            HomeShootLog.Info("MRUK", "LoadSceneFromDevice -> " + result);
            switch (result)
            {
                case MRUK.LoadDeviceResult.Success:
                    _room = mruk.GetCurrentRoom();
                    if (_room == null && mruk.Rooms.Count > 0) _room = mruk.Rooms[0];
                    if (_room == null) return RoomLoadResult.Fail(RoomLoadStatus.NoRoomData, "Aucune pièce ne vous contient.");
                    var model = MrukRoomConverter.Convert(_room, RoomOrigin.QuestDevice);
                    if (!model.HasFloor) return RoomLoadResult.Fail(RoomLoadStatus.Failed, "La pièce n'a pas de sol utilisable.");
                    return RoomLoadResult.Ok(model, mruk.Rooms.Count > 1 ? $"{mruk.Rooms.Count} pièces enregistrées : pièce actuelle utilisée." : "");
                case MRUK.LoadDeviceResult.NoScenePermission:
                case MRUK.LoadDeviceResult.FailurePermissionInsufficient:
                    return RoomLoadResult.Fail(RoomLoadStatus.PermissionDenied, result.ToString());
                case MRUK.LoadDeviceResult.NoRoomsFound:
                    return RoomLoadResult.Fail(RoomLoadStatus.NoRoomData, "Aucune configuration de l'espace enregistrée.");
                case MRUK.LoadDeviceResult.FailureTooDark:
                    return RoomLoadResult.Fail(RoomLoadStatus.Failed, "Pièce trop sombre : allumez la lumière puis réessayez.");
                case MRUK.LoadDeviceResult.FailureTooBright:
                    return RoomLoadResult.Fail(RoomLoadStatus.Failed, "Pièce trop lumineuse : réduisez l'éclairage direct puis réessayez.");
                default:
                    return RoomLoadResult.Fail(RoomLoadStatus.Failed, $"Échec du chargement ({result}).");
            }
        }

        void Subscribe(MRUK mruk)
        {
            if (_subscribed) return;
            _subscribed = true;
            mruk.RoomUpdatedEvent.AddListener(r =>
            {
                if (r == null || r != _room) return;
                HomeShootLog.Info("MRUK", "Pièce mise à jour par le système");
                RoomChanged?.Invoke();
            });
            mruk.RoomRemovedEvent.AddListener(r =>
            {
                if (r == null || r != _room) return;
                HomeShootLog.Warn("MRUK", "Pièce retirée par le système");
                _room = null;
                RoomLost?.Invoke();
            });
        }
    }

    /// <summary>
    /// Pièce d'exemple MRUK (prefab fourni avec le kit, outil officiel Meta) chargée par
    /// MRUK.LoadSceneFromPrefab : permet de tester la conversion MRUK -> RoomModel dans l'éditeur, sans casque.
    /// </summary>
    public sealed class MrukSampleRoomSource : IRoomDataSource
    {
        readonly UnityEngine.GameObject _prefab;

        public MrukSampleRoomSource(UnityEngine.GameObject prefab) { _prefab = prefab; }

        public string DisplayName => "Pièce d'exemple MRUK : " + (_prefab != null ? _prefab.name : "aucune");
        public bool RequiresPermission => false;
        public bool SupportsSpaceSetup => false;
        public event Action RoomChanged { add { } remove { } }
        public event Action RoomLost { add { } remove { } }
        public bool IsPermissionGranted() => true;
        public void RequestPermission(Action<bool> onResult) => onResult(true);
        public Task<bool> RequestSpaceSetupAsync() => Task.FromResult(false);

        public async Task<RoomLoadResult> LoadAsync()
        {
            var mruk = MRUK.Instance;
            if (mruk == null) return RoomLoadResult.Fail(RoomLoadStatus.Failed, "Composant MRUK absent (racine Quest de la scène).");
            if (_prefab == null) return RoomLoadResult.Fail(RoomLoadStatus.NoRoomData, "Aucun prefab de pièce MRUK choisi dans HomeShootBootstrap.");
            mruk.EnableWorldLock = false; // pas de caméra Quest en simulation
            var result = await mruk.LoadSceneFromPrefab(_prefab);
            HomeShootLog.Info("MRUK", "LoadSceneFromPrefab -> " + result);
            if (result != MRUK.LoadDeviceResult.Success || mruk.Rooms.Count == 0)
                return RoomLoadResult.Fail(RoomLoadStatus.Failed, "Échec du chargement du prefab : " + result);
            var model = MrukRoomConverter.Convert(mruk.Rooms[0], RoomOrigin.MrukSampleRoom);
            return model.HasFloor ? RoomLoadResult.Ok(model) : RoomLoadResult.Fail(RoomLoadStatus.Failed, "Prefab sans sol.");
        }
    }
}
#endif
