// HomeShoot — choix des emplacements d'apparition : au sol (robots), en l'air (drones), sur les murs (portails).
// Règles : jamais dans un meuble, un mur ou une zone interdite ; toujours atteignable depuis le joueur ;
// à distance raisonnable du joueur ; jamais sur une porte ou une fenêtre. Logique pure, testée.
using System;
using System.Collections.Generic;
using HomeShoot.Room;
using UnityEngine;

namespace HomeShoot.PlayArea
{
    public enum PlayStyle
    {
        /// <summary>Déplacements physiques dans la zone validée.</summary>
        RoomScale = 0,
        /// <summary>Le joueur reste sur place (petits espaces).</summary>
        Stationary = 1,
    }

    public struct WallPortalSpot
    {
        /// <summary>Centre du portail sur le mur (monde).</summary>
        public Vector3 Position;
        /// <summary>Normale du mur vers l'intérieur de la pièce.</summary>
        public Vector3 Normal;
        /// <summary>Point du sol devant le portail, où le robot prend pied.</summary>
        public Vector2 FloorExit;
    }

    public sealed class SpawnPlanner
    {
        public readonly PlayAreaGrid Grid;
        public readonly RoomModel Room;
        public readonly PlayStyle Style;
        /// <summary>Position du joueur au moment de la validation (centre de la zone « sur place »).</summary>
        public readonly Vector2 Anchor;

        public const float StationaryRadius = 0.75f;
        public const float MinSpawnDistance = 1.6f;
        public const float PortalWidth = 0.9f;
        public const float PortalHeight = 1.2f;

        readonly System.Random _rng;
        HashSet<Vector2Int> _reachable;
        List<Vector2Int> _spawnCells;
        List<WallPortalSpot> _portalSpots;

        public SpawnPlanner(PlayAreaGrid grid, RoomModel room, PlayStyle style, Vector2 anchor, int seed = 12345)
        {
            Grid = grid;
            Room = room;
            Style = style;
            Anchor = anchor;
            _rng = new System.Random(seed);
            Recompute();
        }

        /// <summary>Recalcule les cellules atteignables (à appeler si les zones interdites changent).</summary>
        public void Recompute()
        {
            _reachable = Grid.TryNearestWalkable(Anchor, 8, out var start) ? Grid.FloodReachable(start) : new HashSet<Vector2Int>();
            _spawnCells = new List<Vector2Int>();
            foreach (var c in _reachable)
            {
                if (!Grid.IsSpawnable(c)) continue;
                if (Style == PlayStyle.Stationary && (Grid.CellCenter(c) - Anchor).magnitude < StationaryRadius + 0.5f) continue;
                _spawnCells.Add(c);
            }
            _spawnCells.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x)); // ordre déterministe
            _portalSpots = ComputePortalSpots();
        }

        public int ReachableCellCount => _reachable.Count;
        public int SpawnCellCount => _spawnCells.Count;
        public IReadOnlyList<WallPortalSpot> PortalSpots => _portalSpots;
        public bool IsReachable(Vector2Int c) => _reachable.Contains(c);

        /// <summary>Nombre maximal d'ennemis simultanés selon l'espace réellement utilisable.</summary>
        public int MaxConcurrentEnemies()
        {
            float area = SpawnCellCount * Grid.CellArea;
            int n = Mathf.RoundToInt(area / 2.5f);
            return Style == PlayStyle.Stationary ? Mathf.Clamp(n, 2, 5) : Mathf.Clamp(n, 2, 8);
        }

        /// <summary>Point d'apparition au sol, à distance du joueur et des autres ennemis.</summary>
        public bool TryGroundSpawn(Vector2 player, IReadOnlyList<Vector2> others, float minSeparation, out Vector2 pos)
        {
            pos = default;
            if (_spawnCells.Count == 0) return false;
            float minDist = Style == PlayStyle.Stationary ? StationaryRadius + 0.9f : MinSpawnDistance;
            for (int attempt = 0; attempt < 40; attempt++)
            {
                var c = _spawnCells[_rng.Next(_spawnCells.Count)];
                var p = Grid.CellCenter(c);
                // dans une petite pièce, on relâche progressivement la distance minimale
                float required = attempt < 25 ? minDist : minDist * 0.75f;
                if ((p - player).magnitude < required) continue;
                if (!FarFromOthers(p, others, minSeparation)) continue;
                pos = p;
                return true;
            }
            // repli déterministe : balayage complet depuis un index aléatoire (pièces encombrées)
            int start = _rng.Next(_spawnCells.Count);
            for (int k = 0; k < _spawnCells.Count; k++)
            {
                var p = Grid.CellCenter(_spawnCells[(start + k) % _spawnCells.Count]);
                if ((p - player).magnitude < minDist * 0.75f) continue;
                if (!FarFromOthers(p, others, minSeparation)) continue;
                pos = p;
                return true;
            }
            return false;
        }

        /// <summary>Position de vol pour un drone : dans la pièce, hors meubles, sous le plafond.</summary>
        public bool TryAirSpawn(Vector2 player, IReadOnlyList<Vector2> others, out Vector3 pos)
        {
            pos = default;
            if (!TryGroundSpawn(player, others, 0.8f, out var ground)) return false;
            float top = Room.FloorY + Room.EffectiveCeiling - 0.45f;
            float h = Mathf.Clamp(Room.FloorY + 1.3f + (float)_rng.NextDouble() * 0.7f, Room.FloorY + 1.0f, top);
            pos = Geometry2D.ToWorld(ground, h);
            return !Room.IsInsideObstacle(pos, 0.3f);
        }

        /// <summary>Une position de vol valide (utilisée aussi pour les déplacements des drones).</summary>
        public bool IsValidAirPosition(Vector3 p)
        {
            if (!Room.ContainsFloorPoint(new Vector2(p.x, p.z))) return false;
            if (Geometry2D.DistanceToPolygonEdge(new Vector2(p.x, p.z), Room.FloorPolygon) < 0.35f) return false;
            if (p.y < Room.FloorY + 0.8f || p.y > Room.FloorY + Room.EffectiveCeiling - 0.35f) return false;
            return !Room.IsInsideObstacle(p, 0.3f);
        }

        public bool TryPortalSpot(Vector2 player, out WallPortalSpot spot)
        {
            spot = default;
            if (_portalSpots.Count == 0) return false;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                var s = _portalSpots[_rng.Next(_portalSpots.Count)];
                if ((s.FloorExit - player).magnitude < MinSpawnDistance) continue;
                spot = s;
                return true;
            }
            return false;
        }

        static bool FarFromOthers(Vector2 p, IReadOnlyList<Vector2> others, float sep)
        {
            if (others == null) return true;
            foreach (var o in others) if ((o - p).sqrMagnitude < sep * sep) return false;
            return true;
        }

        /// <summary>Emplacements de portail : murs réels assez grands, loin des portes/fenêtres, sol libre devant.</summary>
        List<WallPortalSpot> ComputePortalSpots()
        {
            var spots = new List<WallPortalSpot>();
            foreach (var w in Room.Walls)
            {
                if (w.IsInvisible || w.Height < PortalHeight + 0.6f || w.Length < PortalWidth + 0.6f) continue;
                var dir = (w.B - w.A).normalized;
                var inward = Geometry2D.InwardNormal(w.A, w.B, Room.FloorPolygon);
                for (float t = 0.3f + PortalWidth * 0.5f; t <= w.Length - 0.3f - PortalWidth * 0.5f; t += 0.5f)
                {
                    var onWall = w.A + dir * t;
                    if (NearOpening(onWall)) continue;
                    var exit = onWall + inward * 0.6f;
                    var cell = Grid.WorldToCell(exit);
                    if (!_reachable.Contains(cell) || !Grid.IsSpawnable(cell)) continue;
                    if (Style == PlayStyle.Stationary && (exit - Anchor).magnitude < StationaryRadius + 0.9f) continue;
                    spots.Add(new WallPortalSpot
                    {
                        Position = Geometry2D.ToWorld(onWall, Room.FloorY + 0.75f) + Geometry2D.ToWorld(inward, 0) * 0.03f,
                        Normal = Geometry2D.ToWorld(inward, 0),
                        FloorExit = exit,
                    });
                }
            }
            return spots;
        }

        bool NearOpening(Vector2 p)
        {
            foreach (var o in Room.Openings)
            {
                var c = new Vector2(o.Center.x, o.Center.z);
                if ((p - c).magnitude < o.Width * 0.5f + PortalWidth * 0.5f + 0.2f) return true;
            }
            return false;
        }
    }
}
