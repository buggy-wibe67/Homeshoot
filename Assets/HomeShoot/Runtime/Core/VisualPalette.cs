// HomeShoot — matériaux du jeu (formes simples, couleurs arcade). L'asset est généré par
// HomeShoot > 3. Créer les ressources ; il est référencé par la scène pour que les shaders soient inclus
// dans l'APK. Sans asset (tests rapides dans l'éditeur), des matériaux de secours sont créés à la volée.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace HomeShoot.Core
{
    public enum Mat
    {
        // Pièce simulée
        SimFloor, SimWall, SimCeiling, SimFurniture, SimUnknown, SimDoor, SimWindow,
        // Surcouches sur le passthrough (vérification)
        OverlayFloor, OverlayWall, OverlayFurniture, OverlayUnknown, OverlayOpening,
        // Occultation statique : écrit la profondeur, pas la couleur
        DepthOccluder,
        // Zone jouable
        GridCells, ForbiddenZone, PortalMarker,
        // Gameplay
        RobotBody, RobotAccent, DroneBody, EnemyEye, EnemyProjectile, PlayerBeam, Blaster, Portal, SpawnRing, HitFlash, Debris, Target,
    }

    [CreateAssetMenu(menuName = "HomeShoot/Visual Palette")]
    public sealed class VisualPalette : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public Mat id;
            public Material material;
        }

        public List<Entry> entries = new List<Entry>();

        [NonSerialized] Dictionary<Mat, Material> _cache;
        static readonly Dictionary<Mat, Material> Fallbacks = new Dictionary<Mat, Material>();

        public static VisualPalette Current;

        public Material Get(Mat id)
        {
            if (_cache == null)
            {
                _cache = new Dictionary<Mat, Material>();
                foreach (var e in entries) if (e.material != null) _cache[e.id] = e.material;
            }
            return _cache.TryGetValue(id, out var m) ? m : Fallback(id);
        }

        public static Material Resolve(Mat id) => Current != null ? Current.Get(id) : Fallback(id);

        /// <summary>Description des matériaux, partagée avec l'outil éditeur qui crée les assets.</summary>
        public struct Spec
        {
            public string Shader;
            public Color Color;
            public bool Transparent;
            public Color Emission;
            /// <summary>Multiplier par la couleur des sommets (grille, rayon laser).</summary>
            public bool VertexColor;
        }

        public const string ToonShader = "HomeShoot/Toon";
        public const string ToonOccludedShader = "HomeShoot/ToonOccluded";
        public const string VertexColorShader = "HomeShoot/VertexColorUnlit";
        public const string DepthOccluderShader = "HomeShoot/DepthOccluder";

        public static Spec SpecFor(Mat id)
        {
            switch (id)
            {
                case Mat.SimFloor: return S(ToonShader, 0.42f, 0.42f, 0.45f);
                case Mat.SimWall: return S(ToonShader, 0.78f, 0.76f, 0.72f);
                case Mat.SimCeiling: return S(ToonShader, 0.9f, 0.9f, 0.9f);
                case Mat.SimFurniture: return S(ToonShader, 0.55f, 0.38f, 0.25f);
                case Mat.SimUnknown: return S(ToonShader, 0.6f, 0.35f, 0.7f);
                case Mat.SimDoor: return S(ToonShader, 0.35f, 0.22f, 0.15f);
                case Mat.SimWindow: return S(VertexColorShader, 0.55f, 0.8f, 1f, 0.5f);
                case Mat.OverlayFloor: return S(VertexColorShader, 0.3f, 1f, 0.3f, 0.22f);
                case Mat.OverlayWall: return S(VertexColorShader, 0.35f, 0.6f, 1f, 0.16f);
                case Mat.OverlayFurniture: return S(VertexColorShader, 1f, 0.6f, 0.2f, 0.35f);
                case Mat.OverlayUnknown: return S(VertexColorShader, 1f, 0.35f, 1f, 0.35f);
                case Mat.OverlayOpening: return S(VertexColorShader, 1f, 0.25f, 0.25f, 0.4f);
                case Mat.DepthOccluder: return S(DepthOccluderShader, 0, 0, 0, 0);
                case Mat.GridCells: return V(S(VertexColorShader, 1, 1, 1, 0.55f));
                case Mat.ForbiddenZone: return S(VertexColorShader, 1f, 0.15f, 0.15f, 0.45f);
                case Mat.PortalMarker: return S(VertexColorShader, 0.6f, 0.3f, 1f, 0.6f);
                case Mat.RobotBody: return S(ToonOccludedShader, 0.85f, 0.87f, 0.9f);
                case Mat.RobotAccent: return S(ToonOccludedShader, 1f, 0.45f, 0.1f);
                case Mat.DroneBody: return S(ToonOccludedShader, 0.25f, 0.75f, 0.95f);
                case Mat.EnemyEye: return E(ToonOccludedShader, 1f, 0.15f, 0.1f);
                case Mat.EnemyProjectile: return E(ToonOccludedShader, 1f, 0.55f, 0.1f);
                case Mat.PlayerBeam: return V(E(VertexColorShader, 0.3f, 1f, 1f));
                case Mat.Blaster: return S(ToonShader, 0.2f, 0.22f, 0.26f);
                case Mat.Portal: return E(ToonOccludedShader, 0.65f, 0.3f, 1f);
                case Mat.SpawnRing: return E(VertexColorShader, 1f, 0.3f, 0.2f);
                case Mat.HitFlash: return E(ToonOccludedShader, 1f, 1f, 1f);
                case Mat.Debris: return S(ToonOccludedShader, 0.4f, 0.42f, 0.45f);
                case Mat.Target: return E(ToonOccludedShader, 0.2f, 1f, 0.4f);
                default: return S(ToonShader, 1, 0, 1);
            }
        }

        static Spec S(string shader, float r, float g, float b, float a = 1f) =>
            new Spec { Shader = shader, Color = new Color(r, g, b, a), Transparent = a < 0.999f, Emission = Color.black };

        static Spec V(Spec s) { s.VertexColor = true; return s; }

        static Spec E(string shader, float r, float g, float b) =>
            new Spec { Shader = shader, Color = new Color(r, g, b, 1f), Transparent = false, Emission = new Color(r, g, b, 1f) };

        /// <summary>Applique une spécification à un matériau (utilisé aussi par l'outil éditeur).</summary>
        public static void Configure(Material m, Spec s)
        {
            m.SetColor("_Color", s.Color);
            m.SetColor("_EmissionColor", s.Emission);
            m.SetFloat("_VertexColor", s.VertexColor ? 1f : 0f);
        }

        static Material Fallback(Mat id)
        {
            if (Fallbacks.TryGetValue(id, out var m) && m != null) return m;
            var spec = SpecFor(id);
            var shader = Shader.Find(spec.Shader);
            if (shader == null && spec.Shader == ToonOccludedShader) shader = Shader.Find(ToonShader);
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            m = new Material(shader) { name = "HS_" + id };
            Configure(m, spec);
            Fallbacks[id] = m;
            return m;
        }
    }
}
