// HomeShoot — représentation de la pièce, commune à toutes les sources de données
// (Quest via MRUK, pièces simulées, arène manuelle). Le gameplay ne lit QUE ce modèle.
// Coordonnées : repère monde Unity, Y vers le haut. Le plan du sol est exprimé en (x, z).
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace HomeShoot.Room
{
    /// <summary>D'où viennent les données. Affiché au joueur et dans les journaux.</summary>
    public enum RoomOrigin
    {
        /// <summary>Configuration de l'espace du casque, lue par MRUK.</summary>
        QuestDevice,
        /// <summary>Pièce d'exemple fournie par MRUK (outil officiel), chargée dans l'éditeur.</summary>
        MrukSampleRoom,
        /// <summary>Pièce fictive HomeShoot pour la simulation dans l'éditeur.</summary>
        Simulated,
        /// <summary>Arène rectangulaire placée à la main (mode simplifié).</summary>
        ManualArena,
    }

    public enum ObstacleCategory
    {
        Furniture,
        /// <summary>Objet détecté mais non identifié : le joueur doit le confirmer.</summary>
        Unknown,
    }

    public enum OpeningKind
    {
        Door,
        Window,
    }

    /// <summary>Segment de mur vertical posé sur le sol.</summary>
    public struct WallSegment
    {
        public Vector2 A;
        public Vector2 B;
        public float Height;
        /// <summary>Mur « invisible » déclaré par le joueur (pas de mur réel : on ne s'en sert pas pour les portails).</summary>
        public bool IsInvisible;

        public float Length => (B - A).magnitude;
    }

    /// <summary>Obstacle approximé par une boîte orientée (meuble).</summary>
    public struct RoomObstacle
    {
        /// <summary>Centre de la boîte (monde).</summary>
        public Vector3 Center;
        /// <summary>Largeur (x local), hauteur (y), profondeur (z local), en mètres.</summary>
        public Vector3 Size;
        /// <summary>Lacet en degrés autour de Y.</summary>
        public float Yaw;
        public ObstacleCategory Category;
        public string Label;
        public bool NeedsConfirmation;

        public Vector2 FootprintCenter => new Vector2(Center.x, Center.z);
        public Vector2 FootprintSize => new Vector2(Size.x, Size.z);
        public float Top => Center.y + Size.y * 0.5f;
        public float Bottom => Center.y - Size.y * 0.5f;
    }

    /// <summary>Porte ou fenêtre. Une porte reconnue n'est JAMAIS un passage autorisé pour le joueur.</summary>
    public struct RoomOpening
    {
        public Vector3 Center;
        public float Width;
        public float Height;
        public float Yaw;
        public OpeningKind Kind;
    }

    public sealed class RoomModel
    {
        public string Name = "Pièce";
        public RoomOrigin Origin;
        public DateTime LoadedAtUtc = DateTime.UtcNow;

        /// <summary>Hauteur du sol (monde).</summary>
        public float FloorY;
        /// <summary>Hauteur sous plafond (m). 0 = inconnue.</summary>
        public float CeilingHeight;
        /// <summary>Contour du sol dans le plan (x, z).</summary>
        public readonly List<Vector2> FloorPolygon = new List<Vector2>();
        public readonly List<WallSegment> Walls = new List<WallSegment>();
        public readonly List<RoomObstacle> Obstacles = new List<RoomObstacle>();
        public readonly List<RoomOpening> Openings = new List<RoomOpening>();

        /// <summary>Pas de murs réels (arène manuelle) : les portails muraux sont désactivés.</summary>
        public bool HasRealWalls
        {
            get
            {
                foreach (var w in Walls) if (!w.IsInvisible) return true;
                return false;
            }
        }

        public bool HasFloor => FloorPolygon.Count >= 3;
        public float FloorArea => Geometry2D.Area(FloorPolygon);
        public float EffectiveCeiling => CeilingHeight > 0.5f ? CeilingHeight : 2.4f;

        public int CountObstacles(ObstacleCategory c)
        {
            int n = 0;
            foreach (var o in Obstacles) if (o.Category == c) n++;
            return n;
        }

        public int CountOpenings(OpeningKind k)
        {
            int n = 0;
            foreach (var o in Openings) if (o.Kind == k) n++;
            return n;
        }

        public Bounds GetBounds()
        {
            if (!HasFloor) return new Bounds(new Vector3(0, FloorY, 0), Vector3.zero);
            var b = new Bounds(Geometry2D.ToWorld(FloorPolygon[0], FloorY), Vector3.zero);
            foreach (var p in FloorPolygon) b.Encapsulate(Geometry2D.ToWorld(p, FloorY));
            b.Encapsulate(Geometry2D.ToWorld(FloorPolygon[0], FloorY + EffectiveCeiling));
            return b;
        }

        public bool ContainsFloorPoint(Vector2 p) => Geometry2D.PointInPolygon(p, FloorPolygon);

        /// <summary>Le point 3D est-il dans un meuble connu (avec marge) ?</summary>
        public bool IsInsideObstacle(Vector3 p, float margin)
        {
            var p2 = new Vector2(p.x, p.z);
            foreach (var o in Obstacles)
            {
                if (p.y < o.Bottom - margin || p.y > o.Top + margin) continue;
                if (Geometry2D.PointInOrientedRect(p2, o.FootprintCenter, o.FootprintSize, o.Yaw, margin)) return true;
            }
            return false;
        }

        /// <summary>Empreinte stable de la pièce, pour retrouver les zones interdites sauvegardées.</summary>
        public string Fingerprint()
        {
            return $"{Origin}:{Name}:{Mathf.RoundToInt(FloorArea * 10)}:{Walls.Count}:{Obstacles.Count}";
        }

        public string BuildSummary()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Source : {OriginLabel(Origin)} — {Name}");
            sb.AppendLine(HasFloor ? $"Sol : {FloorArea:0.0} m²   Plafond : {(CeilingHeight > 0 ? CeilingHeight.ToString("0.00") + " m" : "inconnu")}" : "Sol : NON TROUVÉ");
            sb.AppendLine($"Murs : {Walls.Count}   Portes : {CountOpenings(OpeningKind.Door)}   Fenêtres : {CountOpenings(OpeningKind.Window)}");
            sb.Append($"Meubles : {CountObstacles(ObstacleCategory.Furniture)}   À confirmer : {CountObstacles(ObstacleCategory.Unknown)}");
            return sb.ToString();
        }

        public List<string> BuildWarnings()
        {
            var w = new List<string>();
            if (!HasFloor) w.Add("Sol non trouvé : utilisez l'arène manuelle.");
            if (!HasRealWalls) w.Add("Aucun mur réel : pas de portails muraux.");
            int unknown = CountObstacles(ObstacleCategory.Unknown);
            if (unknown > 0) w.Add($"{unknown} objet(s) non identifié(s), traités comme obstacles.");
            if (CountOpenings(OpeningKind.Door) > 0) w.Add("Les portes ne sont jamais des passages de jeu : ne les franchissez pas pendant la partie.");
            return w;
        }

        public static string OriginLabel(RoomOrigin o)
        {
            switch (o)
            {
                case RoomOrigin.QuestDevice: return "casque (configuration de l'espace)";
                case RoomOrigin.MrukSampleRoom: return "pièce d'exemple MRUK (éditeur)";
                case RoomOrigin.Simulated: return "simulation";
                case RoomOrigin.ManualArena: return "arène manuelle";
                default: return o.ToString();
            }
        }
    }
}
