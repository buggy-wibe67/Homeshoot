// HomeShoot — construit les objets Unity (colliders + rendus) de la pièce à partir du RoomModel.
// Les MÊMES colliders servent en simulation et sur Quest : tirs, projectiles ennemis et couverture
// derrière les meubles utilisent donc exactement la même géométrie.
using System.Collections.Generic;
using HomeShoot.Core;
using HomeShoot.UI;
using UnityEngine;

namespace HomeShoot.Room
{
    public enum SurfaceKind
    {
        Floor, Ceiling, Wall, InvisibleWall, Furniture, Unknown, Door, Window,
    }

    /// <summary>Marqueur posé sur chaque collider de la pièce (identifie ce qu'un tir a touché).</summary>
    public sealed class RoomSurface : MonoBehaviour
    {
        public SurfaceKind Kind;
        public string Label;
    }

    public sealed class RoomGeometryBuilder : MonoBehaviour
    {
        const float WallThickness = 0.08f;

        RoomModel _room;
        RoomRenderMode _mode;
        bool _labels;
        readonly List<(Renderer r, SurfaceKind k)> _renderers = new List<(Renderer, SurfaceKind)>();
        readonly List<GameObject> _labelObjects = new List<GameObject>();

        public RoomModel Room => _room;

        public static RoomGeometryBuilder Create(Transform parent)
        {
            var go = new GameObject("RoomGeometry");
            go.transform.SetParent(parent, false);
            return go.AddComponent<RoomGeometryBuilder>();
        }

        public void Build(RoomModel room)
        {
            Clear();
            _room = room;
            if (room == null || !room.HasFloor) return;

            var floorMesh = BuildPolygonMesh(room.FloorPolygon, room.FloorY, up: true);
            AddMeshSurface("Sol", floorMesh, SurfaceKind.Floor, collider: true);
            if (room.CeilingHeight > 0.5f)
            {
                var ceil = BuildPolygonMesh(room.FloorPolygon, room.FloorY + room.CeilingHeight, up: false);
                AddMeshSurface("Plafond", ceil, SurfaceKind.Ceiling, collider: true);
            }

            foreach (var w in room.Walls)
            {
                var mid = (w.A + w.B) * 0.5f;
                var dir = w.B - w.A;
                float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg - 90f; // axe x local le long du mur
                var kind = w.IsInvisible ? SurfaceKind.InvisibleWall : SurfaceKind.Wall;
                AddBox(w.IsInvisible ? "Limite d'arène" : "Mur",
                    new Vector3(mid.x, room.FloorY + w.Height * 0.5f, mid.y),
                    new Vector3(w.Length, w.Height, WallThickness), yaw, kind, collider: !w.IsInvisible);
            }

            foreach (var o in room.Obstacles)
            {
                var kind = o.Category == ObstacleCategory.Unknown ? SurfaceKind.Unknown : SurfaceKind.Furniture;
                var go = AddBox(o.Label, o.Center, o.Size, o.Yaw, kind, collider: true);
                AddLabel(go.transform.position + Vector3.up * (o.Size.y * 0.5f + 0.15f), o.NeedsConfirmation ? o.Label + " (à confirmer)" : o.Label, Color.white);
            }

            foreach (var op in room.Openings)
            {
                var kind = op.Kind == OpeningKind.Door ? SurfaceKind.Door : SurfaceKind.Window;
                // Cadre légèrement en avant du mur ; pas de collider : un tir peut passer par une fenêtre ouverte
                // mais c'est le mur réel derrière qui l'arrête.
                AddBox(kind == SurfaceKind.Door ? "Porte" : "Fenêtre", op.Center, new Vector3(op.Width, op.Height, WallThickness + 0.04f), op.Yaw, kind, collider: false);
                AddLabel(op.Center + Vector3.up * (op.Height * 0.5f + 0.15f),
                    kind == SurfaceKind.Door ? "Porte — ne pas traverser" : "Fenêtre", new Color(1f, 0.45f, 0.45f));
            }

            HomeShootLog.Info("Room", $"Géométrie construite : {room.Walls.Count} murs, {room.Obstacles.Count} obstacles, {room.Openings.Count} ouvertures");
            Apply();
        }

        public void Clear()
        {
            for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
            _renderers.Clear();
            _labelObjects.Clear();
            _room = null;
        }

        public void SetRenderMode(RoomRenderMode mode, bool showLabels)
        {
            _mode = mode;
            _labels = showLabels;
            Apply();
        }

        void Apply()
        {
            foreach (var (r, k) in _renderers)
            {
                if (r == null) continue;
                var m = MaterialFor(k, _mode);
                r.enabled = m != null;
                if (m != null) r.sharedMaterial = m;
            }
            bool labels = _labels && _mode != RoomRenderMode.PassthroughOccluders;
            foreach (var l in _labelObjects) if (l != null) l.SetActive(labels);
        }

        static Material MaterialFor(SurfaceKind k, RoomRenderMode mode)
        {
            switch (mode)
            {
                case RoomRenderMode.SimulatedSolid:
                    switch (k)
                    {
                        case SurfaceKind.Floor: return VisualPalette.Resolve(Mat.SimFloor);
                        case SurfaceKind.Ceiling: return VisualPalette.Resolve(Mat.SimCeiling);
                        case SurfaceKind.Wall: return VisualPalette.Resolve(Mat.SimWall);
                        case SurfaceKind.InvisibleWall: return VisualPalette.Resolve(Mat.OverlayWall);
                        case SurfaceKind.Furniture: return VisualPalette.Resolve(Mat.SimFurniture);
                        case SurfaceKind.Unknown: return VisualPalette.Resolve(Mat.SimUnknown);
                        case SurfaceKind.Door: return VisualPalette.Resolve(Mat.SimDoor);
                        default: return VisualPalette.Resolve(Mat.SimWindow);
                    }
                case RoomRenderMode.PassthroughReview:
                    switch (k)
                    {
                        case SurfaceKind.Floor: return VisualPalette.Resolve(Mat.OverlayFloor);
                        case SurfaceKind.Ceiling: return null;
                        case SurfaceKind.Wall:
                        case SurfaceKind.InvisibleWall: return VisualPalette.Resolve(Mat.OverlayWall);
                        case SurfaceKind.Furniture: return VisualPalette.Resolve(Mat.OverlayFurniture);
                        case SurfaceKind.Unknown: return VisualPalette.Resolve(Mat.OverlayUnknown);
                        default: return VisualPalette.Resolve(Mat.OverlayOpening);
                    }
                default: // PassthroughOccluders : seules les surfaces RÉELLES masquent le virtuel
                    switch (k)
                    {
                        case SurfaceKind.Floor:
                        case SurfaceKind.Ceiling:
                        case SurfaceKind.Wall:
                        case SurfaceKind.Furniture:
                        case SurfaceKind.Unknown:
                            return VisualPalette.Resolve(Mat.DepthOccluder);
                        default: return null;
                    }
            }
        }

        GameObject AddBox(string name, Vector3 center, Vector3 size, float yaw, SurfaceKind kind, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(center, Quaternion.Euler(0, yaw, 0));
            go.transform.localScale = size;
            if (!collider) Destroy(go.GetComponent<Collider>());
            var s = go.AddComponent<RoomSurface>();
            s.Kind = kind;
            s.Label = name;
            _renderers.Add((go.GetComponent<Renderer>(), kind));
            return go;
        }

        void AddMeshSurface(string name, Mesh mesh, SurfaceKind kind, bool collider)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            var s = go.AddComponent<RoomSurface>();
            s.Kind = kind;
            s.Label = name;
            _renderers.Add((r, kind));
        }

        void AddLabel(Vector3 pos, string text, Color color)
        {
            var go = WorldText.Create(transform, pos, text, color, 0.006f);
            go.AddComponent<FaceCamera>();
            _labelObjects.Add(go);
        }

        /// <summary>Maillage plat d'un polygone (sol ou plafond).</summary>
        public static Mesh BuildPolygonMesh(IReadOnlyList<Vector2> poly, float y, bool up)
        {
            var tris = Geometry2D.Triangulate(poly);
            var verts = new Vector3[poly.Count];
            for (int i = 0; i < poly.Count; i++) verts[i] = new Vector3(poly[i].x, y, poly[i].y);
            // Triangulate renvoie un ordre anti-horaire vu de dessus en (x, z) : pour Unity (sens horaire = face
            // visible), on inverse pour un sol visible du dessus.
            var idx = new int[tris.Count];
            for (int t = 0; t < tris.Count; t += 3)
            {
                if (up) { idx[t] = tris[t]; idx[t + 1] = tris[t + 2]; idx[t + 2] = tris[t + 1]; }
                else { idx[t] = tris[t]; idx[t + 1] = tris[t + 1]; idx[t + 2] = tris[t + 2]; }
            }
            var mesh = new Mesh { name = up ? "Floor" : "Ceiling" };
            mesh.vertices = verts;
            mesh.triangles = idx;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
