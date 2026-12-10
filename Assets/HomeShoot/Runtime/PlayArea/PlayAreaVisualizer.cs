// HomeShoot — affichage de la zone jouable : cellules praticables (vert), marges (jaune), zones interdites
// (rouge), emplacements de portails (violet) et cercle « sur place ».
using System.Collections.Generic;
using HomeShoot.Core;
using UnityEngine;

namespace HomeShoot.PlayArea
{
    public sealed class PlayAreaVisualizer : MonoBehaviour
    {
        static readonly Color FreeColor = new Color(0.2f, 1f, 0.35f, 0.35f);
        static readonly Color MarginColor = new Color(1f, 0.85f, 0.2f, 0.3f);
        static readonly Color ForbiddenColor = new Color(1f, 0.15f, 0.15f, 0.5f);
        static readonly Color StationaryColor = new Color(0.3f, 0.8f, 1f, 0.6f);

        MeshFilter _grid;
        readonly List<GameObject> _extras = new List<GameObject>();

        public static PlayAreaVisualizer Create(Transform parent)
        {
            var go = new GameObject("PlayAreaVisualizer");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<PlayAreaVisualizer>();
            var g = new GameObject("Grid");
            g.transform.SetParent(go.transform, false);
            v._grid = g.AddComponent<MeshFilter>();
            g.AddComponent<MeshRenderer>().sharedMaterial = VisualPalette.Resolve(Mat.GridCells);
            return v;
        }

        public void Show(PlayAreaGrid grid, SpawnPlanner planner, IReadOnlyList<ForbiddenZone> zones)
        {
            gameObject.SetActive(true);
            _grid.sharedMesh = BuildGridMesh(grid);
            foreach (var e in _extras) Destroy(e);
            _extras.Clear();

            float y = grid.FloorY + 0.02f;
            foreach (var z in zones) _extras.Add(Disc("Zone interdite", new Vector3(z.Center.x, y + 0.005f, z.Center.y), z.Radius, Mat.ForbiddenZone, ForbiddenColor));
            foreach (var s in planner.PortalSpots)
            {
                var m = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(m.GetComponent<Collider>());
                m.name = "Portail possible";
                m.transform.SetParent(transform, false);
                m.transform.position = s.Position;
                m.transform.rotation = Quaternion.LookRotation(s.Normal, Vector3.up);
                m.transform.localScale = new Vector3(0.25f, 0.25f, 0.02f);
                m.GetComponent<Renderer>().sharedMaterial = VisualPalette.Resolve(Mat.PortalMarker);
                _extras.Add(m);
            }
            if (planner.Style == PlayStyle.Stationary)
                _extras.Add(Ring("Zone sur place", new Vector3(planner.Anchor.x, y + 0.01f, planner.Anchor.y), SpawnPlanner.StationaryRadius, 0.04f, StationaryColor));
        }

        public void Hide() => gameObject.SetActive(false);

        GameObject Disc(string name, Vector3 center, float radius, Mat mat, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = center;
            go.AddComponent<MeshFilter>().sharedMesh = MeshUtil.Disc(radius, 32, color);
            go.AddComponent<MeshRenderer>().sharedMaterial = VisualPalette.Resolve(Mat.GridCells);
            return go;
        }

        GameObject Ring(string name, Vector3 center, float radius, float width, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = center;
            go.AddComponent<MeshFilter>().sharedMesh = MeshUtil.Ring(radius, width, 48, color);
            go.AddComponent<MeshRenderer>().sharedMaterial = VisualPalette.Resolve(Mat.GridCells);
            return go;
        }

        static Mesh BuildGridMesh(PlayAreaGrid g)
        {
            var verts = new List<Vector3>();
            var cols = new List<Color>();
            var tris = new List<int>();
            float y = g.FloorY + 0.015f;
            float inset = g.CellSize * 0.08f;
            for (int cy = 0; cy < g.Height; cy++)
            for (int cx = 0; cx < g.Width; cx++)
            {
                var s = g.Get(cx, cy);
                Color c;
                if (s == CellState.Free) c = FreeColor;
                else if (s == CellState.Margin) c = MarginColor;
                else if (s == CellState.Forbidden) c = ForbiddenColor;
                else continue;
                var o = g.Origin + new Vector2(cx * g.CellSize, cy * g.CellSize);
                int i = verts.Count;
                verts.Add(new Vector3(o.x + inset, y, o.y + inset));
                verts.Add(new Vector3(o.x + inset, y, o.y + g.CellSize - inset));
                verts.Add(new Vector3(o.x + g.CellSize - inset, y, o.y + g.CellSize - inset));
                verts.Add(new Vector3(o.x + g.CellSize - inset, y, o.y + inset));
                for (int k = 0; k < 4; k++) cols.Add(c);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }
            var mesh = new Mesh { name = "PlayAreaGrid" };
            if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>Petits maillages procéduraux (disques, anneaux) à couleur de sommets.</summary>
    public static class MeshUtil
    {
        public static Mesh Disc(float radius, int segments, Color color)
        {
            var verts = new Vector3[segments + 1];
            var cols = new Color[segments + 1];
            var tris = new int[segments * 3];
            cols[0] = color;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                verts[i + 1] = new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius);
                cols[i + 1] = color;
                tris[i * 3] = 0;
                tris[i * 3 + 1] = (i + 1) % segments + 1;
                tris[i * 3 + 2] = i + 1;
            }
            var m = new Mesh { name = "Disc", vertices = verts, colors = cols, triangles = tris };
            m.RecalculateBounds();
            return m;
        }

        public static Mesh Ring(float radius, float width, int segments, Color color)
        {
            var verts = new Vector3[segments * 2];
            var cols = new Color[segments * 2];
            var tris = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                verts[i * 2] = d * (radius - width * 0.5f);
                verts[i * 2 + 1] = d * (radius + width * 0.5f);
                cols[i * 2] = color;
                cols[i * 2 + 1] = color;
                int n = (i + 1) % segments;
                tris[i * 6] = i * 2; tris[i * 6 + 1] = n * 2; tris[i * 6 + 2] = i * 2 + 1;
                tris[i * 6 + 3] = i * 2 + 1; tris[i * 6 + 4] = n * 2; tris[i * 6 + 5] = n * 2 + 1;
            }
            var m = new Mesh { name = "Ring", vertices = verts, colors = cols, triangles = tris };
            m.RecalculateBounds();
            return m;
        }
    }
}
