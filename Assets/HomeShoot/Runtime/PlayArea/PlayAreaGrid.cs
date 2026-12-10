// HomeShoot — grille d'occupation du sol, construite à partir du RoomModel et des zones interdites.
// Sert à : valider la zone jouable, choisir les points d'apparition, calculer les chemins des robots.
// Logique pure (aucun appel moteur hors maths), testée hors Unity.
using System;
using System.Collections.Generic;
using HomeShoot.Room;
using UnityEngine;

namespace HomeShoot.PlayArea
{
    public enum CellState : byte
    {
        /// <summary>Hors de la pièce ou de l'arène.</summary>
        Outside = 0,
        /// <summary>Sol libre, loin des murs et des meubles.</summary>
        Free = 1,
        /// <summary>Sol libre mais proche d'un mur ou d'un meuble : marchable, pas d'apparition.</summary>
        Margin = 2,
        /// <summary>Sous un meuble connu.</summary>
        Obstacle = 3,
        /// <summary>Zone interdite ajoutée par le joueur.</summary>
        Forbidden = 4,
    }

    /// <summary>Zone interdite circulaire posée au sol par le joueur.</summary>
    [Serializable]
    public struct ForbiddenZone
    {
        public Vector2 Center;
        public float Radius;

        public ForbiddenZone(Vector2 center, float radius)
        {
            Center = center;
            Radius = radius;
        }
    }

    public sealed class PlayAreaGrid
    {
        public readonly float CellSize;
        public readonly Vector2 Origin; // coin (x min, z min)
        public readonly int Width;
        public readonly int Height;
        public readonly float FloorY;
        readonly CellState[] _cells;

        /// <summary>Zones interdites utilisées pour construire la grille (elles excluent aussi les drones).</summary>
        public IReadOnlyList<ForbiddenZone> Zones { get; private set; }
        public bool InForbiddenZone(Vector2 p) => InForbidden(Zones, p);

        public const float DefaultCellSize = 0.25f;
        public const float WallMargin = 0.35f;
        public const float ObstacleMargin = 0.2f;

        PlayAreaGrid(Vector2 origin, int w, int h, float cell, float floorY)
        {
            Origin = origin; Width = w; Height = h; CellSize = cell; FloorY = floorY;
            _cells = new CellState[w * h];
        }

        public static PlayAreaGrid Build(RoomModel room, IReadOnlyList<ForbiddenZone> zones, float cellSize = DefaultCellSize)
        {
            if (room == null || !room.HasFloor) throw new ArgumentException("La pièce n'a pas de sol.");
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            foreach (var p in room.FloorPolygon) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            int w = Math.Max(1, Mathf.CeilToInt((max.x - min.x) / cellSize));
            int h = Math.Max(1, Mathf.CeilToInt((max.y - min.y) / cellSize));
            var g = new PlayAreaGrid(min, w, h, cellSize, room.FloorY);
            g.Zones = zones != null ? new List<ForbiddenZone>(zones) : new List<ForbiddenZone>();

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var c = g.CellCenter(x, y);
                CellState s;
                if (!Geometry2D.PointInPolygon(c, room.FloorPolygon)) s = CellState.Outside;
                else if (IsUnderObstacle(room, c, 0f)) s = CellState.Obstacle;
                else if (InForbidden(zones, c)) s = CellState.Forbidden;
                else if (Geometry2D.DistanceToPolygonEdge(c, room.FloorPolygon) < WallMargin || IsUnderObstacle(room, c, ObstacleMargin)) s = CellState.Margin;
                else s = CellState.Free;
                g._cells[y * w + x] = s;
            }
            return g;
        }

        /// <summary>Seuls les meubles qui touchent presque le sol bloquent le passage (une lampe suspendue non).</summary>
        static bool IsUnderObstacle(RoomModel room, Vector2 p, float margin)
        {
            foreach (var o in room.Obstacles)
            {
                if (o.Bottom - room.FloorY > 0.5f) continue;
                if (Geometry2D.PointInOrientedRect(p, o.FootprintCenter, o.FootprintSize, o.Yaw, margin)) return true;
            }
            return false;
        }

        static bool InForbidden(IReadOnlyList<ForbiddenZone> zones, Vector2 p)
        {
            if (zones == null) return false;
            foreach (var z in zones) if ((p - z.Center).sqrMagnitude <= z.Radius * z.Radius) return true;
            return false;
        }

        // ------------------------------------------------------------------ accès
        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
        public CellState Get(int x, int y) => InBounds(x, y) ? _cells[y * Width + x] : CellState.Outside;
        public CellState Get(Vector2Int c) => Get(c.x, c.y);

        public Vector2 CellCenter(int x, int y) => Origin + new Vector2((x + 0.5f) * CellSize, (y + 0.5f) * CellSize);
        public Vector2 CellCenter(Vector2Int c) => CellCenter(c.x, c.y);
        public Vector3 CellCenterWorld(Vector2Int c) => Geometry2D.ToWorld(CellCenter(c), FloorY);

        public Vector2Int WorldToCell(Vector2 p) =>
            new Vector2Int(Mathf.FloorToInt((p.x - Origin.x) / CellSize), Mathf.FloorToInt((p.y - Origin.y) / CellSize));

        public static bool IsWalkable(CellState s) => s == CellState.Free || s == CellState.Margin;
        public bool IsWalkable(Vector2Int c) => IsWalkable(Get(c));
        public bool IsSpawnable(Vector2Int c) => Get(c) == CellState.Free;

        public int Count(CellState s)
        {
            int n = 0;
            foreach (var c in _cells) if (c == s) n++;
            return n;
        }

        public float CellArea => CellSize * CellSize;
        /// <summary>Surface où le joueur et les robots peuvent se déplacer (m²).</summary>
        public float WalkableArea => (Count(CellState.Free) + Count(CellState.Margin)) * CellArea;
        public float FreeArea => Count(CellState.Free) * CellArea;

        /// <summary>Cellule marchable la plus proche (recherche en spirale), pour recaler une position.</summary>
        public bool TryNearestWalkable(Vector2 p, int maxRadius, out Vector2Int result)
        {
            var c = WorldToCell(p);
            for (int r = 0; r <= maxRadius; r++)
            {
                float best = float.MaxValue;
                result = default;
                bool found = false;
                for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                    var n = new Vector2Int(c.x + dx, c.y + dy);
                    if (!IsWalkable(n)) continue;
                    float d = (CellCenter(n) - p).sqrMagnitude;
                    if (d < best) { best = d; result = n; found = true; }
                }
                if (found) return true;
            }
            result = default;
            return false;
        }

        /// <summary>Ensemble des cellules marchables reliées à start (8-voisinage sans couper les coins).</summary>
        public HashSet<Vector2Int> FloodReachable(Vector2Int start)
        {
            var seen = new HashSet<Vector2Int>();
            if (!IsWalkable(start)) return seen;
            var q = new Queue<Vector2Int>();
            q.Enqueue(start);
            seen.Add(start);
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                foreach (var n in Neighbors(c))
                    if (seen.Add(n)) q.Enqueue(n);
            }
            return seen;
        }

        static readonly Vector2Int[] Dirs =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1),
        };

        public IEnumerable<Vector2Int> Neighbors(Vector2Int c)
        {
            foreach (var d in Dirs)
            {
                var n = c + d;
                if (!IsWalkable(n)) continue;
                if (d.x != 0 && d.y != 0)
                {
                    // pas de coin coupé le long d'un meuble ou d'un mur
                    if (!IsWalkable(new Vector2Int(c.x + d.x, c.y)) || !IsWalkable(new Vector2Int(c.x, c.y + d.y))) continue;
                }
                yield return n;
            }
        }

        /// <summary>Ligne droite praticable entre deux points (échantillonnage fin).</summary>
        public bool HasClearLine(Vector2 a, Vector2 b)
        {
            float dist = (b - a).magnitude;
            int steps = Math.Max(1, Mathf.CeilToInt(dist / (CellSize * 0.4f)));
            for (int i = 0; i <= steps; i++)
            {
                var p = Vector2.Lerp(a, b, i / (float)steps);
                if (!IsWalkable(WorldToCell(p))) return false;
            }
            return true;
        }
    }
}
