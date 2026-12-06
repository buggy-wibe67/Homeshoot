// HomeShoot — récupération des données de la pièce via le Mixed Reality Utility Kit (MRUK).
// Seule cette classe (et RoomModelBuilder / RoomVisualizer) parle à MRUK.
// API utilisées (référence MRUK) :
//   MRUK.Instance, MRUK.LoadSceneFromDevice(bool requestSceneCaptureIfNoDataFound, ...),
//   MRUK.LoadDeviceResult, MRUK.GetCurrentRoom(), MRUK.Rooms, OVRScene.RequestSpaceSetup()
// Tout est traité localement : aucune donnée n'est envoyée sur le réseau.
#if HOMESHOOT_META
using System;
using System.Threading.Tasks;
using Meta.XR.MRUtilityKit;
using UnityEngine;

namespace HomeShoot.Room
{
    public enum ScanStatus
    {
        Success,
        PermissionDenied,
        /// <summary>Aucune pièce enregistrée : il faut lancer la configuration de l'espace du casque.</summary>
        NoRoomData,
        Failed,
    }

    public readonly struct ScanResult
    {
        public readonly ScanStatus Status;
        public readonly MRUKRoom Room;
        public readonly string Detail;

        public ScanResult(ScanStatus status, MRUKRoom room, string detail)
        {
            Status = status;
            Room = room;
            Detail = detail;
        }
    }

    public static class RoomScanService
    {
        /// <summary>
        /// Charge la pièce depuis le casque. On ne déclenche PAS automatiquement la capture de scène
        /// (requestSceneCaptureIfNoDataFound = false) : le jeu explique d'abord au joueur ce qui va se passer.
        /// </summary>
        public static async Task<ScanResult> LoadFromDeviceAsync()
        {
            var mruk = MRUK.Instance;
            if (mruk == null) return new ScanResult(ScanStatus.Failed, null, "Composant MRUK absent de la scène.");

            if (!ScenePermission.IsGranted())
                return new ScanResult(ScanStatus.PermissionDenied, null, "Autorisation « données spatiales » non accordée.");

            MRUK.LoadDeviceResult result;
            try
            {
                result = await mruk.LoadSceneFromDevice(requestSceneCaptureIfNoDataFound: false);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return new ScanResult(ScanStatus.Failed, null, e.Message);
            }

            Debug.Log($"[HomeShoot] LoadSceneFromDevice -> {result}");
            switch (result)
            {
                case MRUK.LoadDeviceResult.Success:
                    var room = mruk.GetCurrentRoom();
                    if (room == null && mruk.Rooms.Count > 0) room = mruk.Rooms[0];
                    return room != null
                        ? new ScanResult(ScanStatus.Success, room, mruk.Rooms.Count > 1 ? $"{mruk.Rooms.Count} pièces trouvées, pièce actuelle utilisée." : "")
                        : new ScanResult(ScanStatus.NoRoomData, null, "Aucune pièce ne contient le joueur.");
                case MRUK.LoadDeviceResult.NoScenePermission:
                case MRUK.LoadDeviceResult.FailurePermissionInsufficient:
                    return new ScanResult(ScanStatus.PermissionDenied, null, result.ToString());
                case MRUK.LoadDeviceResult.NoRoomsFound:
                    return new ScanResult(ScanStatus.NoRoomData, null, "Aucune configuration de l'espace enregistrée.");
                case MRUK.LoadDeviceResult.FailureTooDark:
                    return new ScanResult(ScanStatus.Failed, null, "Pièce trop sombre : allumez la lumière puis réessayez.");
                case MRUK.LoadDeviceResult.FailureTooBright:
                    return new ScanResult(ScanStatus.Failed, null, "Pièce trop lumineuse : réduisez l'éclairage direct puis réessayez.");
                default:
                    return new ScanResult(ScanStatus.Failed, null, $"Échec du chargement ({result}).");
            }
        }

        /// <summary>
        /// Ouvre la configuration de l'espace du système (Space Setup). Doit s'exécuter sur le casque
        /// (non disponible via Link d'après la documentation MRUK).
        /// </summary>
        public static async Task<bool> RequestSpaceSetupAsync()
        {
            try
            {
                return await OVRScene.RequestSpaceSetup();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return false;
            }
        }
    }
}
#endif
