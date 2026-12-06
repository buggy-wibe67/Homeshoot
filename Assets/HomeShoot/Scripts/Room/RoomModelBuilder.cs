// HomeShoot — conversion MRUKRoom -> RoomModel (représentation propre au jeu).
// API MRUK utilisées : MRUKRoom.Anchors, FloorAnchor, GetRoomBounds(), IsPositionInRoom(),
// IsPositionInSceneVolume(); MRUKAnchor.Label, HasAnyLabel(), VolumeBounds, PlaneBoundary2D,
// GetAnchorCenter(), GetAnchorSize().
#if HOMESHOOT_META
using System;
using Meta.XR.MRUtilityKit;
using UnityEngine;
using L = Meta.XR.MRUtilityKit.MRUKAnchor.SceneLabels;

namespace HomeShoot.Room
{
    public static class RoomModelBuilder
    {
        public const L WallLabels = L.WALL_FACE | L.INVISIBLE_WALL_FACE | L.INNER_WALL_FACE;
        public const L OpeningLabels = L.DOOR_FRAME | L.WINDOW_FRAME;
        public const L FurnitureLabels = L.TABLE | L.COUCH | L.STORAGE | L.BED | L.SCREEN | L.LAMP | L.PLANT | L.WALL_ART | L.OTHER;

        /// <summary>Pas de la grille d'échantillonnage du sol pour estimer l'espace libre (m).</summary>
        const float GridStep = 0.2f;

        public static RoomModel Build(MRUKRoom room)
        {
            var model = new RoomModel { LoadedAtUtc = DateTime.UtcNow, Bounds = room.GetRoomBounds() };

            foreach (var anchor in room.Anchors)
            {
                if (anchor == null) continue;
                if (!TryCategorize(anchor, out var category)) continue;

                model.Surfaces.Add(new RoomSurface
                {
                    Id = anchor.name,
                    Category = category,
                    RawLabel = anchor.Label.ToString(),
                    Center = anchor.GetAnchorCenter(),
                    Size = anchor.GetAnchorSize(),
                    Rotation = anchor.transform.rotation,
                    IsVolume = anchor.VolumeBounds.HasValue,
                    Source = SurfaceSource.SceneApi,
                    NeedsConfirmation = category == SurfaceCategory.Unknown,
                });
            }

            var floor = room.FloorAnchor;
            if (floor != null)
            {
                model.FloorAreaM2 = RoomModel.PolygonArea(floor.PlaneBoundary2D);
                model.FreeFloorAreaM2 = EstimateFreeFloorArea(room, floor);
            }
            return model;
        }

        /// <summary>
        /// Priorité : sol > plafond > ouverture > mur > meuble > inconnu.
        /// Le maillage global (GLOBAL_MESH) est ignoré ici : il sert aux collisions, pas au classement.
        /// </summary>
        static bool TryCategorize(MRUKAnchor a, out SurfaceCategory c)
        {
            if (a.HasAnyLabel(L.FLOOR)) { c = SurfaceCategory.Floor; return true; }
            if (a.HasAnyLabel(L.CEILING)) { c = SurfaceCategory.Ceiling; return true; }
            if (a.HasAnyLabel(OpeningLabels)) { c = SurfaceCategory.Opening; return true; }
            if (a.HasAnyLabel(WallLabels)) { c = SurfaceCategory.Wall; return true; }
            if (a.HasAnyLabel(FurnitureLabels)) { c = SurfaceCategory.Furniture; return true; }
            if (a.HasAnyLabel(L.UNKNOWN)) { c = SurfaceCategory.Unknown; return true; }
            c = default;
            return false;
        }

        /// <summary>
        /// Échantillonne le sol sur une grille et compte les points dans la pièce mais hors de tout
        /// volume de meuble connu (testé à 10 cm au-dessus du sol). C'est une ESTIMATION : les objets
        /// non déclarés dans la configuration de l'espace ne sont pas pris en compte.
        /// </summary>
        static float EstimateFreeFloorArea(MRUKRoom room, MRUKAnchor floor)
        {
            var b = room.GetRoomBounds();
            float y = floor.transform.position.y + 0.1f;
            int free = 0;
            for (float x = b.min.x + GridStep * 0.5f; x < b.max.x; x += GridStep)
            {
                for (float z = b.min.z + GridStep * 0.5f; z < b.max.z; z += GridStep)
                {
                    var p = new Vector3(x, y, z);
                    if (!room.IsPositionInRoom(p, false)) continue;
                    if (room.IsPositionInSceneVolume(p, 0.05f)) continue;
                    free++;
                }
            }
            return free * GridStep * GridStep;
        }
    }
}
#endif
