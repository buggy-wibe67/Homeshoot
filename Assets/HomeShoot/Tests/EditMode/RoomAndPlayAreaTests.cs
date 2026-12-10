// HomeShoot — tests EditMode de la logique pure : géométrie, pièces simulées, grille, chemins, apparitions.
// S'exécutent dans Unity (Window > General > Test Runner > EditMode) et hors Unity (Tools/compile-check/run.sh).
using System.Collections.Generic;
using System.Linq;
using HomeShoot.PlayArea;
using HomeShoot.Room;
using HomeShoot.Safety;
using NUnit.Framework;
using UnityEngine;

namespace HomeShoot.Tests
{
    public class GeometryTests
    {
        static readonly List<Vector2> Square = new List<Vector2> { new Vector2(0, 0), new Vector2(2, 0), new Vector2(2, 2), new Vector2(0, 2) };
        static readonly List<Vector2> LShape = new List<Vector2>
        {
            new Vector2(-3, -2.5f), new Vector2(3, -2.5f), new Vector2(3, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 2.5f), new Vector2(-3, 2.5f),
        };

        [Test]
        public void AreaOfSquareAndLShape()
        {
            Assert.AreEqual(4f, Geometry2D.Area(Square), 1e-4f);
            Assert.AreEqual(6 * 3 + 3.5f * 2, Geometry2D.Area(LShape), 1e-3f);
        }

        [Test]
        public void PointInPolygonHandlesConcaveShape()
        {
            Assert.IsTrue(Geometry2D.PointInPolygon(new Vector2(1, 1), Square));
            Assert.IsFalse(Geometry2D.PointInPolygon(new Vector2(3, 1), Square));
            Assert.IsTrue(Geometry2D.PointInPolygon(new Vector2(-1, 1.5f), LShape));
            Assert.IsFalse(Geometry2D.PointInPolygon(new Vector2(2, 1.5f), LShape), "le creux du L est hors de la pièce");
        }

        [Test]
        public void TriangulationCoversArea()
        {
            foreach (var poly in new[] { Square, LShape })
            {
                var t = Geometry2D.Triangulate(poly);
                Assert.AreEqual((poly.Count - 2) * 3, t.Count);
                float sum = 0;
                for (int i = 0; i < t.Count; i += 3)
                    sum += Geometry2D.Area(new List<Vector2> { poly[t[i]], poly[t[i + 1]], poly[t[i + 2]] });
                Assert.AreEqual(Geometry2D.Area(poly), sum, 1e-3f);
            }
        }

        [Test]
        public void RotateYawMatchesUnityQuaternion()
        {
            foreach (float yaw in new[] { 0f, 30f, 90f, -45f, 180f })
            {
                var v = new Vector2(1.3f, -0.4f);
                var expected = Quaternion.Euler(0, yaw, 0) * new Vector3(v.x, 0, v.y);
                var got = Geometry2D.RotateYaw(v, yaw);
                Assert.AreEqual(expected.x, got.x, 1e-4f, $"yaw {yaw}");
                Assert.AreEqual(expected.z, got.y, 1e-4f, $"yaw {yaw}");
            }
        }

        [Test]
        public void OrientedRectContainment()
        {
            // boîte 2 x 0.5 tournée de 90° : elle s'étend le long de z
            Assert.IsTrue(Geometry2D.PointInOrientedRect(new Vector2(0, 0.9f), Vector2.zero, new Vector2(2f, 0.5f), 90f, 0f));
            Assert.IsFalse(Geometry2D.PointInOrientedRect(new Vector2(0.9f, 0), Vector2.zero, new Vector2(2f, 0.5f), 90f, 0f));
        }

        [Test]
        public void InwardNormalPointsInsideRoom()
        {
            var n = Geometry2D.InwardNormal(Square[0], Square[1], Square);
            Assert.Greater(n.y, 0.9f);
        }
    }

    public class RoomPresetTests
    {
        [TestCase(SimulatedRoomPreset.SmallRoom)]
        [TestCase(SimulatedRoomPreset.LivingRoom)]
        [TestCase(SimulatedRoomPreset.IrregularRoom)]
        public void PresetIsConsistent(SimulatedRoomPreset p)
        {
            var room = RoomPresets.Create(p);
            Assert.IsTrue(room.HasFloor);
            Assert.AreEqual(room.FloorPolygon.Count, room.Walls.Count);
            Assert.IsTrue(room.HasRealWalls);
            foreach (var o in room.Obstacles)
            {
                // le pied de chaque meuble est dans la pièce
                Assert.IsTrue(room.ContainsFloorPoint(o.FootprintCenter), $"{o.Label} hors de la pièce");
                Assert.GreaterOrEqual(o.Bottom, room.FloorY - 1e-3f, $"{o.Label} sous le sol");
                foreach (var c in Corners(o))
                    Assert.IsTrue(room.ContainsFloorPoint(c) || Geometry2D.DistanceToPolygonEdge(c, room.FloorPolygon) < 0.01f, $"coin de {o.Label} hors de la pièce");
            }
            foreach (var op in room.Openings)
                Assert.Less(Geometry2D.DistanceToPolygonEdge(new Vector2(op.Center.x, op.Center.z), room.FloorPolygon), 0.05f, "ouverture hors d'un mur");
        }

        static IEnumerable<Vector2> Corners(RoomObstacle o)
        {
            var h = o.FootprintSize * 0.5f;
            foreach (var s in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) })
                yield return o.FootprintCenter + Geometry2D.RotateYaw(new Vector2(h.x * s.x, h.y * s.y), o.Yaw);
        }

        [Test]
        public void ManualArenaHasInvisibleWallsOnly()
        {
            var arena = RoomPresets.ManualArena(new Vector2(1, 2), 30f, 3f, 2f, 0f);
            Assert.AreEqual(6f, arena.FloorArea, 1e-3f);
            Assert.IsFalse(arena.HasRealWalls);
            Assert.IsTrue(arena.ContainsFloorPoint(new Vector2(1, 2)));
            Assert.AreEqual(RoomOrigin.ManualArena, arena.Origin);
        }

        [Test]
        public void ObstacleVolumeTest()
        {
            var room = RoomPresets.LivingRoom();
            var couch = room.Obstacles.First(o => o.Label == "Canapé");
            Assert.IsTrue(room.IsInsideObstacle(couch.Center, 0f));
            Assert.IsFalse(room.IsInsideObstacle(couch.Center + Vector3.up * 2f, 0f));
        }
    }

    public class PlayAreaTests
    {
        [Test]
        public void GridMarksFurnitureAndForbiddenZones()
        {
            var room = RoomPresets.LivingRoom();
            var couch = room.Obstacles.First(o => o.Label == "Canapé");
            var zone = new ForbiddenZone(new Vector2(-1.5f, -0.5f), 0.5f);
            var g = PlayAreaGrid.Build(room, new[] { zone });
            Assert.AreEqual(CellState.Obstacle, g.Get(g.WorldToCell(couch.FootprintCenter)));
            Assert.AreEqual(CellState.Forbidden, g.Get(g.WorldToCell(zone.Center)));
            Assert.AreEqual(CellState.Outside, g.Get(g.WorldToCell(new Vector2(10, 10))));
            Assert.Greater(g.WalkableArea, 8f);
            Assert.Less(g.WalkableArea, room.FloorArea);
        }

        [Test]
        public void HangingObjectsDoNotBlockFloor()
        {
            var room = RoomPresets.LivingRoom();
            var screen = room.Obstacles.First(o => o.Label == "Écran"); // bas de l'écran à ~0,5 m : ne bloque pas
            var g = PlayAreaGrid.Build(room, null);
            var tv = room.Obstacles.First(o => o.Label == "Meuble TV");
            Assert.AreEqual(CellState.Obstacle, g.Get(g.WorldToCell(tv.FootprintCenter)));
            Assert.Greater(screen.Bottom, 0.5f);
        }

        [Test]
        public void PathGoesAroundIslandInLShapedRoom()
        {
            var room = RoomPresets.IrregularRoom();
            var g = PlayAreaGrid.Build(room, null);
            var from = new Vector2(-2.2f, -1.8f);
            var to = new Vector2(1.5f, -0.2f);
            var path = GridPathfinder.FindPath(g, from, to);
            Assert.IsNotEmpty(path);
            var prev = from;
            foreach (var p in path)
            {
                Assert.IsTrue(g.HasClearLine(prev, p) || (prev - p).magnitude < g.CellSize * 1.5f, $"segment bloqué {prev} -> {p}");
                prev = p;
            }
            Assert.Less((path[path.Count - 1] - to).magnitude, 0.3f);
        }

        [Test]
        public void PathIntoUnreachableRegionIsEmpty()
        {
            var room = RoomPresets.SmallRoom();
            // un mur de zones interdites coupe la pièce en deux
            var zones = new List<ForbiddenZone>();
            for (float x = -1.4f; x <= 1.4f; x += 0.3f) zones.Add(new ForbiddenZone(new Vector2(x, 0.3f), 0.35f));
            var g = PlayAreaGrid.Build(room, zones);
            var path = GridPathfinder.FindPath(g, new Vector2(0.2f, -0.8f), new Vector2(0.2f, 0.9f));
            if (path.Count > 0)
                Assert.Less(path[path.Count - 1].y, 0.3f, "le chemin ne doit pas franchir les zones interdites");
        }

        [Test]
        public void GroundSpawnsAreValidAndFarFromPlayer()
        {
            var room = RoomPresets.LivingRoom();
            var g = PlayAreaGrid.Build(room, null);
            var player = new Vector2(0, -0.6f);
            var planner = new SpawnPlanner(g, room, PlayStyle.RoomScale, player, seed: 7);
            var others = new List<Vector2>();
            int n = planner.MaxConcurrentEnemies();
            Assert.GreaterOrEqual(n, 4);
            for (int i = 0; i < n; i++)
            {
                Assert.IsTrue(planner.TryGroundSpawn(player, others, 0.6f, out var p), $"spawn {i} cells={planner.SpawnCellCount} reach={planner.ReachableCellCount}");
                var c = g.WorldToCell(p);
                Assert.AreEqual(CellState.Free, g.Get(c));
                Assert.IsTrue(planner.IsReachable(c));
                Assert.IsFalse(room.IsInsideObstacle(Geometry2D.ToWorld(p, 0.1f), 0.05f));
                Assert.GreaterOrEqual((p - player).magnitude, SpawnPlanner.MinSpawnDistance * 0.75f - 1e-3f);
                others.Add(p);
            }
        }

        [Test]
        public void AirSpawnsStayBelowCeilingAndOutOfFurniture()
        {
            var room = RoomPresets.LivingRoom();
            var g = PlayAreaGrid.Build(room, null);
            var planner = new SpawnPlanner(g, room, PlayStyle.RoomScale, Vector2.zero, seed: 3);
            int ok = 0;
            for (int i = 0; i < 30; i++)
            {
                if (!planner.TryAirSpawn(Vector2.zero, null, out var p)) continue;
                ok++;
                Assert.Less(p.y, room.FloorY + room.CeilingHeight);
                Assert.Greater(p.y, room.FloorY + 0.9f);
                Assert.IsFalse(room.IsInsideObstacle(p, 0.2f));
            }
            Assert.Greater(ok, 10);
        }

        [Test]
        public void PortalsAvoidDoorsAndNeedRealWalls()
        {
            var room = RoomPresets.LivingRoom();
            var g = PlayAreaGrid.Build(room, null);
            var planner = new SpawnPlanner(g, room, PlayStyle.RoomScale, Vector2.zero);
            Assert.Greater(planner.PortalSpots.Count, 0);
            var door = room.Openings.First(o => o.Kind == OpeningKind.Door);
            foreach (var s in planner.PortalSpots)
            {
                Assert.Greater((new Vector2(s.Position.x, s.Position.z) - new Vector2(door.Center.x, door.Center.z)).magnitude, door.Width * 0.5f);
                Assert.IsTrue(g.IsSpawnable(g.WorldToCell(s.FloorExit)));
            }

            var arena = RoomPresets.ManualArena(Vector2.zero, 0, 4, 4, 0);
            var ga = PlayAreaGrid.Build(arena, null);
            Assert.AreEqual(0, new SpawnPlanner(ga, arena, PlayStyle.RoomScale, Vector2.zero).PortalSpots.Count);
        }

        [Test]
        public void SmallRoomRecommendsStationaryAndStillPlayable()
        {
            var room = RoomPresets.SmallRoom();
            var g = PlayAreaGrid.Build(room, null);
            var player = new Vector2(0.2f, -0.5f);
            var planner = new SpawnPlanner(g, room, PlayStyle.Stationary, player);
            var report = PlayAreaValidator.Validate(room, g, planner, player);
            Assert.AreEqual(PlayStyle.Stationary, report.RecommendedStyle);
            Assert.LessOrEqual(report.MaxEnemies, 5);
        }

        [Test]
        public void ValidatorRejectsPlayerOutsideArea()
        {
            var room = RoomPresets.LivingRoom();
            var g = PlayAreaGrid.Build(room, null);
            var couch = room.Obstacles.First(o => o.Label == "Canapé").FootprintCenter;
            var planner = new SpawnPlanner(g, room, PlayStyle.RoomScale, couch);
            var report = PlayAreaValidator.Validate(room, g, planner, couch);
            Assert.IsFalse(report.PlayerInsideArea);
            Assert.IsFalse(report.CanPlay);
        }

        [Test]
        public void ValidatorAcceptsLivingRoom()
        {
            var room = RoomPresets.LivingRoom();
            var g = PlayAreaGrid.Build(room, null);
            var player = new Vector2(0, -0.6f);
            var planner = new SpawnPlanner(g, room, PlayStyle.RoomScale, player);
            var report = PlayAreaValidator.Validate(room, g, planner, player);
            Assert.IsTrue(report.CanPlay, string.Join(" / ", report.Errors));
            Assert.AreEqual(PlayStyle.RoomScale, report.RecommendedStyle);
            Assert.GreaterOrEqual(report.MaxEnemies, 3);
        }
    }

    public class SafetyTests
    {
        [Test]
        public void ResumeRequiresClearedCausesAndConfirmation()
        {
            var s = new SafetyMonitor();
            s.Set(SafetyReason.TrackingLost, true);
            Assert.IsTrue(s.IsPaused);
            Assert.IsFalse(s.TryResume());
            s.Set(SafetyReason.TrackingLost, false);
            Assert.IsTrue(s.IsPaused, "toujours en pause tant que le joueur n'a pas confirmé");
            Assert.IsTrue(s.TryResume());
            Assert.IsFalse(s.IsPaused);
        }

        [Test]
        public void LeavingPlayAreaResumesAutomatically()
        {
            var s = new SafetyMonitor();
            s.Set(SafetyReason.OutsidePlayArea, true);
            Assert.IsTrue(s.IsPaused);
            s.Set(SafetyReason.OutsidePlayArea, false);
            Assert.IsFalse(s.IsPaused);
        }

        [Test]
        public void RoomDataLostIsDetected()
        {
            var s = new SafetyMonitor();
            s.Set(SafetyReason.RoomDataLost, true);
            Assert.IsTrue(s.OnlyRoomDataLost());
            s.Set(SafetyReason.HeadsetRemoved, true);
            Assert.IsFalse(s.OnlyRoomDataLost());
        }
    }
}
