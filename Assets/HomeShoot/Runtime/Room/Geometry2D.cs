// HomeShoot — géométrie 2D sur le plan du sol (X,Z du monde -> x,y d'un Vector2). Logique pure, testée.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace HomeShoot.Room
{
    public static class Geometry2D
    {
        public static Vector2 XZ(Vector3 v) => new Vector2(v.x, v.z);
        public static Vector3 ToWorld(Vector2 p, float y) => new Vector3(p.x, y, p.y);

        /// <summary>Aire signée (positive = sens anti-horaire vu de dessus avec x vers la droite et y vers le haut).</summary>
        public static float SignedArea(IReadOnlyList<Vector2> pts)
        {
            if (pts == null || pts.Count < 3) return 0f;
            double a = 0;
            for (int i = 0; i < pts.Count; i++)
            {
                var p = pts[i];
                var q = pts[(i + 1) % pts.Count];
                a += (double)p.x * q.y - (double)q.x * p.y;
            }
            return (float)(a * 0.5);
        }

        public static float Area(IReadOnlyList<Vector2> pts) => Math.Abs(SignedArea(pts));

        /// <summary>Test point-dans-polygone (règle pair-impair).</summary>
        public static bool PointInPolygon(Vector2 p, IReadOnlyList<Vector2> poly)
        {
            if (poly == null || poly.Count < 3) return false;
            bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                var a = poly[i];
                var b = poly[j];
                if ((a.y > p.y) != (b.y > p.y))
                {
                    float x = (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x;
                    if (p.x < x) inside = !inside;
                }
            }
            return inside;
        }

        public static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float len2 = ab.sqrMagnitude;
            if (len2 < 1e-9f) return (p - a).magnitude;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
            return (p - (a + ab * t)).magnitude;
        }

        public static float DistanceToPolygonEdge(Vector2 p, IReadOnlyList<Vector2> poly)
        {
            float best = float.MaxValue;
            for (int i = 0; i < poly.Count; i++)
                best = Math.Min(best, DistanceToSegment(p, poly[i], poly[(i + 1) % poly.Count]));
            return best;
        }

        /// <summary>Rotation d'un vecteur 2D (plan du sol) d'un angle de lacet en degrés, sens Unity (horaire vu de dessus).</summary>
        public static Vector2 RotateYaw(Vector2 v, float yawDegrees)
        {
            // Une rotation de +yaw autour de Y envoie (x,z) sur (x cos + z sin, -x sin + z cos).
            float r = yawDegrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c + v.y * s, -v.x * s + v.y * c);
        }

        /// <summary>Le point p est-il dans le rectangle orienté (centre, taille x/z, lacet) agrandi de margin ?</summary>
        public static bool PointInOrientedRect(Vector2 p, Vector2 center, Vector2 size, float yawDegrees, float margin)
        {
            var local = RotateYaw(p - center, -yawDegrees);
            return Math.Abs(local.x) <= size.x * 0.5f + margin && Math.Abs(local.y) <= size.y * 0.5f + margin;
        }

        /// <summary>Normale d'un segment de mur orientée vers l'intérieur du polygone.</summary>
        public static Vector2 InwardNormal(Vector2 a, Vector2 b, IReadOnlyList<Vector2> poly)
        {
            var d = (b - a).normalized;
            var n = new Vector2(-d.y, d.x);
            var mid = (a + b) * 0.5f;
            return PointInPolygon(mid + n * 0.05f, poly) ? n : -n;
        }

        /// <summary>
        /// Triangulation par oreilles d'un polygone simple (convexe ou non). Renvoie des indices (triplets)
        /// dans l'ordre anti-horaire vu de dessus (x, y). Utilisée pour le maillage du sol.
        /// </summary>
        public static List<int> Triangulate(IReadOnlyList<Vector2> poly)
        {
            var result = new List<int>();
            int n = poly?.Count ?? 0;
            if (n < 3) return result;

            var idx = new List<int>(n);
            if (SignedArea(poly) > 0) for (int i = 0; i < n; i++) idx.Add(i);
            else for (int i = n - 1; i >= 0; i--) idx.Add(i);

            int guard = 0;
            while (idx.Count > 3 && guard++ < 10000)
            {
                bool clipped = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int i0 = idx[(i + idx.Count - 1) % idx.Count], i1 = idx[i], i2 = idx[(i + 1) % idx.Count];
                    var a = poly[i0]; var b = poly[i1]; var c = poly[i2];
                    if (Cross(b - a, c - b) <= 1e-7f) continue; // sommet réflexe
                    bool contains = false;
                    foreach (var k in idx)
                    {
                        if (k == i0 || k == i1 || k == i2) continue;
                        if (PointInTriangle(poly[k], a, b, c)) { contains = true; break; }
                    }
                    if (contains) continue;
                    result.Add(i0); result.Add(i1); result.Add(i2);
                    idx.RemoveAt(i);
                    clipped = true;
                    break;
                }
                if (!clipped) break; // polygone dégénéré : on s'arrête proprement
            }
            if (idx.Count == 3) { result.Add(idx[0]); result.Add(idx[1]); result.Add(idx[2]); }
            return result;
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(b - a, p - a), d2 = Cross(c - b, p - b), d3 = Cross(a - c, p - c);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0;
            bool pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }
    }
}
