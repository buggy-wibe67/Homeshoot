// HomeShoot — affichage des surfaces reconnues pour vérification par le joueur.
// Chaque catégorie a son propre composant EffectMesh (MRUK) filtré par libellés et sa couleur.
// Les EffectMesh créent aussi des colliders, réutilisés plus tard pour les tirs.
#if HOMESHOOT_META
using System.Collections.Generic;
using Meta.XR.MRUtilityKit;
using HomeShoot.UI;
using UnityEngine;
using L = Meta.XR.MRUtilityKit.MRUKAnchor.SceneLabels;

namespace HomeShoot.Room
{
    public sealed class RoomVisualizer : MonoBehaviour
    {
        [Header("EffectMesh par catégorie (renseignés par HomeShoot > Créer la scène)")]
        public EffectMesh floorMesh;
        public EffectMesh wallMesh;
        public EffectMesh ceilingMesh;
        public EffectMesh openingMesh;
        public EffectMesh furnitureMesh;
        public EffectMesh unknownMesh;

        [Header("Étiquettes")]
        public float labelHeightOffset = 0.15f;
        public int labelFontSize = 48;
        public float labelCharacterSize = 0.006f;

        readonly List<GameObject> _labels = new List<GameObject>();
        MRUKRoom _room;
        bool _surfacesVisible = true;

        IEnumerable<EffectMesh> AllMeshes()
        {
            if (floorMesh) yield return floorMesh;
            if (wallMesh) yield return wallMesh;
            if (ceilingMesh) yield return ceilingMesh;
            if (openingMesh) yield return openingMesh;
            if (furnitureMesh) yield return furnitureMesh;
            if (unknownMesh) yield return unknownMesh;
        }

        public void Show(MRUKRoom room, bool withLabels)
        {
            Clear();
            _room = room;
            foreach (var m in AllMeshes()) m.CreateMesh(room);
            SetSurfacesVisible(true);
            if (withLabels) CreateLabels(room);
        }

        public void Clear()
        {
            foreach (var m in AllMeshes())
            {
                if (_room != null) m.DestroyMesh(_room);
            }
            foreach (var go in _labels) Destroy(go);
            _labels.Clear();
            _room = null;
        }

        /// <summary>Masque le rendu mais garde les colliders (utile en jeu).</summary>
        public void SetSurfacesVisible(bool visible)
        {
            _surfacesVisible = visible;
            foreach (var m in AllMeshes()) m.ToggleEffectMeshVisibility(visible);
            foreach (var go in _labels) go.SetActive(visible);
        }

        public bool SurfacesVisible => _surfacesVisible;

        public void SetLabelsVisible(bool visible)
        {
            if (_room == null) return;
            if (visible && _labels.Count == 0) CreateLabels(_room);
            foreach (var go in _labels) go.SetActive(visible && _surfacesVisible);
        }

        void CreateLabels(MRUKRoom room)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach (var a in room.Anchors)
            {
                if (a == null || a.HasAnyLabel(L.GLOBAL_MESH)) continue;

                var go = new GameObject("Label " + a.Label);
                go.transform.SetParent(transform, false);
                var size = a.GetAnchorSize();
                go.transform.position = a.GetAnchorCenter() + Vector3.up * (labelHeightOffset + (a.VolumeBounds.HasValue ? size.y * 0.5f : 0f));

                var tm = go.AddComponent<TextMesh>();
                tm.font = font;
                tm.text = FrenchName(a);
                tm.fontSize = labelFontSize;
                tm.characterSize = labelCharacterSize;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = a.HasAnyLabel(RoomModelBuilder.OpeningLabels) ? new Color(1f, 0.4f, 0.4f) : Color.white;
                go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                go.AddComponent<FaceCamera>();
                _labels.Add(go);
            }
        }

        static string FrenchName(MRUKAnchor a)
        {
            if (a.HasAnyLabel(L.FLOOR)) return "Sol";
            if (a.HasAnyLabel(L.CEILING)) return "Plafond";
            if (a.HasAnyLabel(L.DOOR_FRAME)) return "Porte (ne pas traverser)";
            if (a.HasAnyLabel(L.WINDOW_FRAME)) return "Fenêtre";
            if (a.HasAnyLabel(L.INVISIBLE_WALL_FACE)) return "Mur invisible";
            if (a.HasAnyLabel(RoomModelBuilder.WallLabels)) return "Mur";
            if (a.HasAnyLabel(L.TABLE)) return "Table";
            if (a.HasAnyLabel(L.COUCH)) return "Canapé";
            if (a.HasAnyLabel(L.STORAGE)) return "Rangement";
            if (a.HasAnyLabel(L.BED)) return "Lit";
            if (a.HasAnyLabel(L.SCREEN)) return "Écran";
            if (a.HasAnyLabel(L.LAMP)) return "Lampe";
            if (a.HasAnyLabel(L.PLANT)) return "Plante";
            if (a.HasAnyLabel(L.WALL_ART)) return "Décoration murale";
            if (a.HasAnyLabel(L.UNKNOWN)) return "Objet inconnu (à confirmer)";
            return "Autre objet";
        }
    }
}
#endif
