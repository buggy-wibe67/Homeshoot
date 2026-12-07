// HomeShoot — conversion d'une pièce MRUK (MRUKRoom / MRUKAnchor) vers le RoomModel du jeu.
// API MRUK utilisées : MRUKRoom.FloorAnchor, CeilingAnchor, WallAnchors, Anchors ; MRUKAnchor.Label,
// HasAnyLabel, PlaneRect, PlaneBoundary2D, VolumeBounds. Les plans MRUK sont exprimés dans le plan XY local
// de l'ancre ; les volumes dans ses axes locaux (on détecte l'axe vertical au lieu de le supposer).
// À VÉRIFIER SUR CASQUE : alignement des boîtes et des murs avec la pièce réelle.
#if HOMESHOOT_META
using System.Collections.Generic;
using HomeShoot.Core;
using HomeShoot.Room;
using Meta.XR.MRUtilityKit;
using UnityEngine;
using L = Meta.XR.MRUtilityKit.MRUKAnchor.SceneLabels;

namespace HomeShoot.Quest
{
    public static class MrukRoomConverter
    {
        const L FurnitureLabels = L.TABLE | L.COUCH | L.STORAGE | L.BED | L.SCREEN | L.LAMP | L.PLANT | L.WALL_ART | L.OTHER;

        public static RoomModel Convert(MRUKRoom room, RoomOrigin origin)
        {
            var model = new RoomModel { Name = origin == RoomOrigin.QuestDevice ? "Pièce du casque" : room.name, Origin = origin };

            var floor = room.FloorAnchor;
            if (floor != null)
            {
                model.FloorY = floor.transform.position.y;
                var poly = new List<Vector2>();
                foreach (var p in floor.PlaneBoundary2D)
                    poly.Add(Geometry2D.XZ(floor.transform.TransformPoint(new Vector3(p.x, p.y, 0f))));
                model.FloorPolygon.AddRange(poly);
            }
            if (room.CeilingAnchor != null)
                model.CeilingHeight = room.CeilingAnchor.transform.position.y - model.FloorY;

            foreach (var wall in room.WallAnchors)
            {
                if (wall == null || !wall.PlaneRect.HasValue) continue;
                var rect = wall.PlaneRect.Value;
                var a = wall.transform.TransformPoint(new Vector3(rect.xMin, 0f, 0f));
                var b = wall.transform.TransformPoint(new Vector3(rect.xMax, 0f, 0f));
                model.Walls.Add(new WallSegment
                {
                    A = Geometry2D.XZ(a),
                    B = Geometry2D.XZ(b),
                    Height = rect.height,
                    IsInvisible = wall.HasAnyLabel(L.INVISIBLE_WALL_FACE),
                });
            }

            int skipped = 0;
            foreach (var a in room.Anchors)
            {
                if (a == null) continue;
                if (a.HasAnyLabel(L.DOOR_FRAME | L.WINDOW_FRAME) && a.PlaneRect.HasValue)
                {
                    var r = a.PlaneRect.Value;
                    model.Openings.Add(new RoomOpening
                    {
                        Center = a.transform.TransformPoint(new Vector3(r.center.x, r.center.y, 0f)),
                        Width = r.width,
                        Height = r.height,
                        Yaw = YawOfAxis(a.transform.right),
                        Kind = a.HasAnyLabel(L.DOOR_FRAME) ? OpeningKind.Door : OpeningKind.Window,
                    });
                    continue;
                }
                if (!a.VolumeBounds.HasValue) continue;
                bool unknown = a.HasAnyLabel(L.UNKNOWN);
                if (!unknown && !a.HasAnyLabel(FurnitureLabels)) { skipped++; continue; }
                model.Obstacles.Add(ToObstacle(a, a.VolumeBounds.Value, unknown));
            }

            HomeShootLog.Info("MRUK", $"Conversion : sol {(model.HasFloor ? "oui" : "non")}, {model.Walls.Count} murs, {model.Obstacles.Count} volumes, {model.Openings.Count} ouvertures, {skipped} ignorés");
            return model;
        }

        /// <summary>Boîte orientée : on cherche l'axe local le plus vertical plutôt que de supposer la convention.</summary>
        static RoomObstacle ToObstacle(MRUKAnchor a, Bounds local, bool unknown)
        {
            var t = a.transform;
            var axes = new[] { t.right, t.up, t.forward };
            var scale = t.lossyScale;
            var ext = new[] { local.extents.x * Mathf.Abs(scale.x), local.extents.y * Mathf.Abs(scale.y), local.extents.z * Mathf.Abs(scale.z) };
            int up = 0;
            for (int i = 1; i < 3; i++) if (Mathf.Abs(axes[i].y) > Mathf.Abs(axes[up].y)) up = i;
            int u = (up + 1) % 3, v = (up + 2) % 3;
            return new RoomObstacle
            {
                Center = t.TransformPoint(local.center),
                Size = new Vector3(ext[u] * 2f, ext[up] * 2f, ext[v] * 2f),
                Yaw = YawOfAxis(axes[u]),
                Category = unknown ? ObstacleCategory.Unknown : ObstacleCategory.Furniture,
                Label = FrenchLabel(a),
                NeedsConfirmation = unknown,
            };
        }

        /// <summary>Lacet tel que l'axe x local d'une boîte Unity (Quaternion.Euler(0, yaw, 0)) suive cet axe.</summary>
        static float YawOfAxis(Vector3 axis)
        {
            var h = Vector3.ProjectOnPlane(axis, Vector3.up);
            if (h.sqrMagnitude < 1e-6f) return 0f;
            return Mathf.Atan2(h.x, h.z) * Mathf.Rad2Deg - 90f;
        }

        static string FrenchLabel(MRUKAnchor a)
        {
            if (a.HasAnyLabel(L.TABLE)) return "Table";
            if (a.HasAnyLabel(L.COUCH)) return "Canapé";
            if (a.HasAnyLabel(L.STORAGE)) return "Rangement";
            if (a.HasAnyLabel(L.BED)) return "Lit";
            if (a.HasAnyLabel(L.SCREEN)) return "Écran";
            if (a.HasAnyLabel(L.LAMP)) return "Lampe";
            if (a.HasAnyLabel(L.PLANT)) return "Plante";
            if (a.HasAnyLabel(L.WALL_ART)) return "Décoration";
            if (a.HasAnyLabel(L.UNKNOWN)) return "Objet inconnu";
            return "Objet";
        }
    }
}
#endif
