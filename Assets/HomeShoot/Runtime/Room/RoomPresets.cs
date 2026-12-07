// HomeShoot — pièces fictives pour la simulation dans l'éditeur, et construction de l'arène manuelle.
// Elles produisent exactement le même RoomModel que les données du casque.
using System.Collections.Generic;
using UnityEngine;

namespace HomeShoot.Room
{
    public enum SimulatedRoomPreset
    {
        SmallRoom = 0,
        LivingRoom = 1,
        IrregularRoom = 2,
    }

    public static class RoomPresets
    {
        public static RoomModel Create(SimulatedRoomPreset preset)
        {
            switch (preset)
            {
                case SimulatedRoomPreset.SmallRoom: return SmallRoom();
                case SimulatedRoomPreset.IrregularRoom: return IrregularRoom();
                default: return LivingRoom();
            }
        }

        public static string DisplayName(SimulatedRoomPreset p)
        {
            switch (p)
            {
                case SimulatedRoomPreset.SmallRoom: return "Petite chambre (3,2 × 2,9 m)";
                case SimulatedRoomPreset.IrregularRoom: return "Pièce irrégulière en L";
                default: return "Salon avec meubles (5,5 × 4,2 m)";
            }
        }

        /// <summary>Petite chambre : lit et bureau, peu d'espace libre (mode sur place attendu).</summary>
        public static RoomModel SmallRoom()
        {
            var r = NewRoom("Petite pièce", 2.45f);
            Rect(r, 3.2f, 2.9f); // ~9 m², une petite chambre courante
            Furniture(r, "Lit", new Vector3(-1.05f, 0.25f, 0.4f), new Vector3(1.0f, 0.5f, 2.0f), 0);
            Furniture(r, "Bureau", new Vector3(1.1f, 0.37f, 1.1f), new Vector3(0.9f, 0.74f, 0.6f), 0);
            Furniture(r, "Armoire", new Vector3(1.3f, 1.0f, -0.6f), new Vector3(0.55f, 2.0f, 1.0f), 0);
            Door(r, new Vector3(0.5f, 1.0f, -1.45f), 0.8f, 2.0f, 0);
            return r;
        }

        /// <summary>Salon : canapé, table basse, meuble TV, lampe, plante, objet inconnu, porte et fenêtre.</summary>
        public static RoomModel LivingRoom()
        {
            var r = NewRoom("Salon avec meubles", 2.5f);
            Rect(r, 5.5f, 4.2f);
            Furniture(r, "Canapé", new Vector3(0f, 0.425f, 1.55f), new Vector3(2.2f, 0.85f, 0.9f), 0);
            Furniture(r, "Table basse", new Vector3(0f, 0.225f, 0.45f), new Vector3(1.1f, 0.45f, 0.6f), 0);
            Furniture(r, "Meuble TV", new Vector3(0f, 0.275f, -1.85f), new Vector3(1.8f, 0.55f, 0.45f), 0);
            Furniture(r, "Écran", new Vector3(0f, 0.85f, -1.95f), new Vector3(1.2f, 0.65f, 0.08f), 0);
            Furniture(r, "Rangement", new Vector3(2.5f, 0.9f, 0.6f), new Vector3(1.0f, 1.8f, 0.45f), 90);
            Furniture(r, "Lampe", new Vector3(-2.4f, 0.8f, 1.7f), new Vector3(0.35f, 1.6f, 0.35f), 0);
            Furniture(r, "Plante", new Vector3(2.4f, 0.5f, -1.7f), new Vector3(0.45f, 1.0f, 0.45f), 0);
            Unknown(r, new Vector3(-1.9f, 0.3f, -1.4f), new Vector3(0.6f, 0.6f, 0.5f), 20);
            Door(r, new Vector3(-2.75f, 1.0f, -0.6f), 0.85f, 2.0f, 90);
            Window(r, new Vector3(1.2f, 1.45f, 2.1f), 1.4f, 1.1f, 0);
            return r;
        }

        /// <summary>Pièce en L avec îlot central : teste les polygones non convexes et le contournement.</summary>
        public static RoomModel IrregularRoom()
        {
            var r = NewRoom("Pièce irrégulière en L", 2.6f);
            var poly = new List<Vector2>
            {
                new Vector2(-3f, -2.5f), new Vector2(3f, -2.5f), new Vector2(3f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 2.5f), new Vector2(-3f, 2.5f),
            };
            SetPolygon(r, poly);
            Furniture(r, "Îlot (table)", new Vector3(-0.6f, 0.45f, -0.6f), new Vector3(1.6f, 0.9f, 0.8f), 15);
            Furniture(r, "Rangement", new Vector3(2.7f, 1.0f, -1.2f), new Vector3(0.5f, 2.0f, 1.2f), 0);
            Furniture(r, "Canapé", new Vector3(-2.5f, 0.425f, 1.4f), new Vector3(0.9f, 0.85f, 1.9f), 0);
            Furniture(r, "Table", new Vector3(-1.2f, 0.37f, 1.8f), new Vector3(0.8f, 0.74f, 0.8f), 0);
            Door(r, new Vector3(1.8f, 1.0f, 0.5f), 0.85f, 2.0f, 0);
            Window(r, new Vector3(-3f, 1.4f, -1.2f), 1.2f, 1.0f, 90);
            return r;
        }

        /// <summary>
        /// Arène rectangulaire centrée sur le joueur, orientée selon son regard (mode simplifié, sans données de scène).
        /// Les bords sont des murs invisibles : ils limitent les ennemis mais ne portent pas de portails.
        /// </summary>
        public static RoomModel ManualArena(Vector2 center, float yawDegrees, float width, float depth, float floorY)
        {
            var r = new RoomModel { Name = $"Arène {width:0.0} × {depth:0.0} m", Origin = RoomOrigin.ManualArena, FloorY = floorY, CeilingHeight = 0f };
            var half = new Vector2(width * 0.5f, depth * 0.5f);
            var corners = new[]
            {
                new Vector2(-half.x, -half.y), new Vector2(half.x, -half.y),
                new Vector2(half.x, half.y), new Vector2(-half.x, half.y),
            };
            var poly = new List<Vector2>();
            foreach (var c in corners) poly.Add(center + Geometry2D.RotateYaw(c, yawDegrees));
            SetPolygon(r, poly, invisibleWalls: true);
            return r;
        }

        // ------------------------------------------------------------------ helpers
        static RoomModel NewRoom(string name, float ceiling) =>
            new RoomModel { Name = name, Origin = RoomOrigin.Simulated, FloorY = 0f, CeilingHeight = ceiling };

        static void Rect(RoomModel r, float w, float d)
        {
            float x = w * 0.5f, z = d * 0.5f;
            SetPolygon(r, new List<Vector2> { new Vector2(-x, -z), new Vector2(x, -z), new Vector2(x, z), new Vector2(-x, z) });
        }

        public static void SetPolygon(RoomModel r, List<Vector2> poly, bool invisibleWalls = false)
        {
            r.FloorPolygon.Clear();
            r.FloorPolygon.AddRange(poly);
            r.Walls.Clear();
            float h = r.CeilingHeight > 0 ? r.CeilingHeight : 2.4f;
            for (int i = 0; i < poly.Count; i++)
                r.Walls.Add(new WallSegment { A = poly[i], B = poly[(i + 1) % poly.Count], Height = h, IsInvisible = invisibleWalls });
        }

        static void Furniture(RoomModel r, string label, Vector3 center, Vector3 size, float yaw) =>
            r.Obstacles.Add(new RoomObstacle { Center = center, Size = size, Yaw = yaw, Category = ObstacleCategory.Furniture, Label = label });

        static void Unknown(RoomModel r, Vector3 center, Vector3 size, float yaw) =>
            r.Obstacles.Add(new RoomObstacle { Center = center, Size = size, Yaw = yaw, Category = ObstacleCategory.Unknown, Label = "Objet inconnu", NeedsConfirmation = true });

        static void Door(RoomModel r, Vector3 c, float w, float h, float yaw) =>
            r.Openings.Add(new RoomOpening { Center = c, Width = w, Height = h, Yaw = yaw, Kind = OpeningKind.Door });

        static void Window(RoomModel r, Vector3 c, float w, float h, float yaw) =>
            r.Openings.Add(new RoomOpening { Center = c, Width = w, Height = h, Yaw = yaw, Kind = OpeningKind.Window });
    }
}
