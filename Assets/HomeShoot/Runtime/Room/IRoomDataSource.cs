// HomeShoot — contrat commun des sources de données spatiales.
// Implémentations : QuestRoomSource (MRUK, casque), MrukSampleRoomSource (pièces d'exemple MRUK dans
// l'éditeur), SimulatedRoomSource (pièces fictives et scénarios d'erreur).
using System;
using System.Threading.Tasks;

namespace HomeShoot.Room
{
    public enum RoomLoadStatus
    {
        Success,
        PermissionDenied,
        /// <summary>Aucune configuration de l'espace : proposer la configuration système ou l'arène manuelle.</summary>
        NoRoomData,
        Failed,
    }

    public readonly struct RoomLoadResult
    {
        public readonly RoomLoadStatus Status;
        public readonly RoomModel Room;
        public readonly string Detail;

        public RoomLoadResult(RoomLoadStatus status, RoomModel room, string detail)
        {
            Status = status;
            Room = room;
            Detail = detail ?? "";
        }

        public static RoomLoadResult Ok(RoomModel room, string detail = "") => new RoomLoadResult(RoomLoadStatus.Success, room, detail);
        public static RoomLoadResult Fail(RoomLoadStatus s, string detail) => new RoomLoadResult(s, null, detail);
    }

    public interface IRoomDataSource
    {
        string DisplayName { get; }

        /// <summary>La source a-t-elle besoin de l'autorisation « données spatiales » ?</summary>
        bool RequiresPermission { get; }
        bool IsPermissionGranted();
        void RequestPermission(Action<bool> onResult);

        /// <summary>La source peut-elle ouvrir la configuration de l'espace du système ?</summary>
        bool SupportsSpaceSetup { get; }
        Task<bool> RequestSpaceSetupAsync();

        Task<RoomLoadResult> LoadAsync();

        /// <summary>La pièce a été modifiée (nouvelle configuration de l'espace…) : il faut recharger.</summary>
        event Action RoomChanged;
        /// <summary>Les données de la pièce ne sont plus disponibles : mettre la partie en pause.</summary>
        event Action RoomLost;
    }
}
