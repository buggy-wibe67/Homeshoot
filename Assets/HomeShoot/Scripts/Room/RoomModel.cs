// HomeShoot — représentation de la pièce indépendante du SDK Meta.
// Le reste du jeu (placement des ennemis, collisions, validation de zone) lira ce modèle
// plutôt que les API MRUK directement, pour pouvoir brancher un mode "arène manuelle"
// sans données de scène.
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace HomeShoot.Room
{
    /// <summary>Catégorie de jeu d'une surface ou d'un volume.</summary>
    public enum SurfaceCategory
    {
        Floor,
        Wall,
        Ceiling,
        /// <summary>Porte ou fenêtre : jamais considérée comme un passage autorisé.</summary>
        Opening,
        Furniture,
        /// <summary>Objet détecté mais non identifié : à confirmer par le joueur.</summary>
        Unknown,
    }

    /// <summary>Origine d'une surface : API de scène du casque, ou placement manuel par le joueur.</summary>
    public enum SurfaceSource
    {
        SceneApi,
        Manual,
    }

    public sealed class RoomSurface
    {
        public string Id;
        public SurfaceCategory Category;
        /// <summary>Libellé brut de l'API (ex. "TABLE"), pour le diagnostic.</summary>
        public string RawLabel;
        public Vector3 Center;
        public Vector3 Size;
        public Quaternion Rotation;
        /// <summary>true = volume 3D (meuble), false = plan (sol, mur…).</summary>
        public bool IsVolume;
        public SurfaceSource Source;
        /// <summary>Le joueur doit confirmer cet élément avant qu'on s'en serve pour le gameplay.</summary>
        public bool NeedsConfirmation;
    }

    public sealed class RoomModel
    {
        public readonly List<RoomSurface> Surfaces = new List<RoomSurface>();

        /// <summary>Surface du polygone du sol (m²), 0 si inconnue.</summary>
        public float FloorAreaM2;

        /// <summary>Estimation de la surface au sol non occupée par des meubles connus (m²).</summary>
        public float FreeFloorAreaM2;

        public Bounds Bounds;
        public DateTime LoadedAtUtc;

        public int Count(SurfaceCategory category)
        {
            int n = 0;
            foreach (var s in Surfaces)
            {
                if (s.Category == category) n++;
            }
            return n;
        }

        public bool HasFloor => Count(SurfaceCategory.Floor) > 0;
        public bool HasWalls => Count(SurfaceCategory.Wall) > 0;

        /// <summary>Seuils de jeu (à ajuster après essais sur casque).</summary>
        public const float MinFreeAreaForRoomScaleM2 = 4f;   // ~2 m x 2 m
        public const float MinFreeAreaForStationaryM2 = 1f;  // ~1 m x 1 m autour du joueur

        public List<string> BuildWarnings()
        {
            var w = new List<string>();
            if (!HasFloor) w.Add("Sol non trouvé : le mode simplifié (arène manuelle) sera nécessaire.");
            if (!HasWalls) w.Add("Aucun mur trouvé : les portails muraux seront désactivés.");
            if (Count(SurfaceCategory.Unknown) > 0)
                w.Add($"{Count(SurfaceCategory.Unknown)} objet(s) non identifié(s) : à confirmer (étape 3).");
            if (HasFloor && FreeFloorAreaM2 < MinFreeAreaForRoomScaleM2)
                w.Add($"Espace libre estimé {FreeFloorAreaM2:0.0} m² : le mode « sur place » est recommandé.");
            if (HasFloor && FreeFloorAreaM2 < MinFreeAreaForStationaryM2)
                w.Add("Espace libre très réduit : dégagez la zone ou refaites la configuration de l'espace.");
            return w;
        }

        public string BuildSummary()
        {
            var sb = new StringBuilder();
            sb.AppendLine(HasFloor ? $"Sol : oui ({FloorAreaM2:0.0} m², libre ≈ {FreeFloorAreaM2:0.0} m²)" : "Sol : NON");
            sb.AppendLine($"Murs : {Count(SurfaceCategory.Wall)}   Plafond : {(Count(SurfaceCategory.Ceiling) > 0 ? "oui" : "non")}");
            sb.AppendLine($"Portes/fenêtres : {Count(SurfaceCategory.Opening)}   Meubles : {Count(SurfaceCategory.Furniture)}   À confirmer : {Count(SurfaceCategory.Unknown)}");
            return sb.ToString();
        }

        /// <summary>Aire d'un polygone 2D (formule du lacet).</summary>
        public static float PolygonArea(IReadOnlyList<Vector2> pts)
        {
            if (pts == null || pts.Count < 3) return 0f;
            double a = 0;
            for (int i = 0; i < pts.Count; i++)
            {
                var p = pts[i];
                var q = pts[(i + 1) % pts.Count];
                a += (double)p.x * q.y - (double)q.x * p.y;
            }
            return (float)Math.Abs(a * 0.5);
        }
    }
}
