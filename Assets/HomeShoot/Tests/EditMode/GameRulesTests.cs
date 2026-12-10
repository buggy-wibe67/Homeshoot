// HomeShoot — tests des règles du jeu (logique pure) : difficulté, vagues, arme, vie, score, tutoriel,
// collisions projectile/joueur, sons générés, postes de tir des robots.
using System.Collections.Generic;
using HomeShoot.Core;
using HomeShoot.Gameplay;
using HomeShoot.PlayArea;
using HomeShoot.Room;
using NUnit.Framework;
using UnityEngine;

namespace HomeShoot.Tests
{
    public class DifficultyAndWaveTests
    {
        [Test]
        public void DifficultyIsMonotonic()
        {
            var e = DifficultyProfile.For(Difficulty.Easy);
            var n = DifficultyProfile.For(Difficulty.Normal);
            var h = DifficultyProfile.For(Difficulty.Hard);
            Assert.Greater(e.PlayerHealth, n.PlayerHealth);
            Assert.Greater(n.PlayerHealth, h.PlayerHealth);
            Assert.Less(e.ProjectileSpeed, n.ProjectileSpeed);
            Assert.Less(n.ProjectileSpeed, h.ProjectileSpeed);
            Assert.Greater(e.TelegraphSeconds, h.TelegraphSeconds);
            // confort : projectiles toujours esquivables, avertissement toujours visible
            Assert.LessOrEqual(h.ProjectileSpeed, 4f);
            Assert.GreaterOrEqual(h.TelegraphSeconds, 0.5f);
        }

        [TestCase(Difficulty.Easy)]
        [TestCase(Difficulty.Normal)]
        [TestCase(Difficulty.Hard)]
        public void WavesGrowAndRespectRoomCapacity(Difficulty d)
        {
            var diff = DifficultyProfile.For(d);
            int prevTotal = 0;
            for (int w = 1; w <= WavePlan.TotalWaves; w++)
            {
                foreach (int roomMax in new[] { 2, 5, 8 })
                {
                    var spec = WavePlan.Build(w, diff, roomMax, portalSpots: 3);
                    Assert.GreaterOrEqual(spec.MaxConcurrent, 1);
                    Assert.LessOrEqual(spec.MaxConcurrent, roomMax, "jamais plus d'ennemis simultanés que la pièce ne le permet");
                    Assert.GreaterOrEqual(spec.SpawnInterval, 1f);
                    Assert.GreaterOrEqual(spec.FireCooldown, 1.4f);
                    Assert.GreaterOrEqual(spec.RobotHealth, 1);
                    Assert.GreaterOrEqual(spec.DroneHealth, 1);
                }
                var s = WavePlan.Build(w, diff, 8, 3);
                Assert.GreaterOrEqual(s.Total, prevTotal, "les vagues ne diminuent pas");
                prevTotal = s.Total;
            }
        }

        [Test]
        public void NoPortalsWithoutWallSpotsAndNoDronesEarly()
        {
            var diff = DifficultyProfile.For(Difficulty.Normal);
            for (int w = 1; w <= WavePlan.TotalWaves; w++)
                Assert.AreEqual(0, WavePlan.Build(w, diff, 8, portalSpots: 0).PortalRobots);
            Assert.AreEqual(0, WavePlan.Build(1, diff, 8, 3).Drones);
            Assert.AreEqual(0, WavePlan.Build(2, diff, 8, 3).Drones);
            Assert.Greater(WavePlan.Build(8, diff, 8, 3).PortalRobots, 0);
        }

        [Test]
        public void SpawnOrderContainsEverythingAndStartsWithGroundRobot()
        {
            var spec = WavePlan.Build(7, DifficultyProfile.For(Difficulty.Hard), 8, 2);
            for (int seed = 0; seed < 20; seed++)
            {
                var order = WavePlan.SpawnOrder(spec, seed);
                Assert.AreEqual(spec.Total, order.Length);
                Assert.AreEqual(EnemyKind.Robot, order[0]);
                int r = 0, p = 0, d = 0;
                foreach (var k in order) { if (k == EnemyKind.Robot) r++; else if (k == EnemyKind.PortalRobot) p++; else d++; }
                Assert.AreEqual(spec.Robots, r);
                Assert.AreEqual(spec.PortalRobots, p);
                Assert.AreEqual(spec.Drones, d);
            }
        }
    }

    public class BlasterTests
    {
        [Test]
        public void FiresAtFixedRateWhileHeld()
        {
            var b = new BlasterHeat();
            int shots = 0;
            for (int i = 0; i < 100; i++) if (b.Tick(0.01f, true)) shots++; // 1 s
            // 1 s / 0,16 s : 6 ou 7 tirs selon l'arrondi
            Assert.That(shots, Is.InRange(6, 7));
            Assert.IsFalse(b.Overheated);
        }

        [Test]
        public void OverheatsThenRecovers()
        {
            var b = new BlasterHeat();
            int overheats = 0, recovers = 0;
            b.OnOverheat += () => overheats++;
            b.OnRecovered += () => recovers++;
            float t = 0f;
            while (!b.Overheated && t < 10f) { b.Tick(0.02f, true); t += 0.02f; }
            Assert.IsTrue(b.Overheated);
            Assert.AreEqual(1, overheats);
            Assert.That(t, Is.InRange(1.5f, 3f), "surchauffe après environ 2 s de tir continu");
            // en surchauffe : aucun tir, même gâchette tenue
            for (int i = 0; i < 20; i++) Assert.IsFalse(b.Tick(0.02f, true));
            float wait = 0f;
            while (b.Overheated && wait < 5f) { b.Tick(0.02f, true); wait += 0.02f; }
            Assert.IsFalse(b.Overheated);
            Assert.AreEqual(1, recovers);
            Assert.Less(wait, 2f);
        }

        [Test]
        public void CoolsDownWhenReleased()
        {
            var b = new BlasterHeat();
            for (int i = 0; i < 30; i++) b.Tick(0.02f, true);
            float h = b.Heat;
            Assert.Greater(h, 0f);
            for (int i = 0; i < 100; i++) b.Tick(0.02f, false);
            Assert.AreEqual(0f, b.Heat, 1e-4f);
        }
    }

    public class HealthAndScoreTests
    {
        [Test]
        public void InvulnerabilityWindowPreventsBursts()
        {
            var h = new PlayerHealth(5);
            Assert.IsTrue(h.Hit(1, 10f));
            Assert.IsFalse(h.Hit(1, 10.5f));
            Assert.IsTrue(h.Hit(1, 11.1f));
            Assert.AreEqual(3, h.Current);
            h.Heal(5);
            Assert.AreEqual(5, h.Current);
        }

        [Test]
        public void DeathAndInvincibleTutorial()
        {
            var h = new PlayerHealth(2);
            h.Hit(1, 0f); h.Hit(1, 2f);
            Assert.IsTrue(h.IsDead);
            Assert.IsFalse(h.Hit(1, 5f));
            h.Heal(1);
            Assert.IsTrue(h.IsDead, "pas de soin après la mort");

            var t = new PlayerHealth(3) { Invincible = true };
            Assert.IsTrue(t.Hit(1, 0f));
            Assert.AreEqual(3, t.Current);
            Assert.AreEqual(1, t.HitsTaken);
        }

        [Test]
        public void ComboMultiplierAndDecay()
        {
            var s = new ScoreKeeper(1f);
            Assert.AreEqual(100, s.RegisterKill(EnemyKind.Robot, 0f));
            Assert.AreEqual(300, s.RegisterKill(EnemyKind.Drone, 1f));   // x2
            Assert.AreEqual(300, s.RegisterKill(EnemyKind.Robot, 2f));   // x3
            Assert.AreEqual(400, s.RegisterKill(EnemyKind.Robot, 3f));   // x4
            Assert.AreEqual(400, s.RegisterKill(EnemyKind.Robot, 4f));   // plafonné à x4
            Assert.AreEqual(100, s.RegisterKill(EnemyKind.Robot, 10f));  // fenêtre dépassée
            s.Tick(20f);
            Assert.AreEqual(1, s.Combo);
            Assert.AreEqual(5 * 1 + 0, s.Kills - 1);
        }

        [Test]
        public void DifficultyScalesScoreAndAccuracyIsTracked()
        {
            var hard = new ScoreKeeper(DifficultyProfile.For(Difficulty.Hard).ScoreMul);
            Assert.AreEqual(150, hard.RegisterKill(EnemyKind.Robot, 0f));
            hard.RegisterShot(true); hard.RegisterShot(false); hard.RegisterShot(false); hard.RegisterShot(true);
            Assert.AreEqual(0.5f, hard.Accuracy, 1e-5f);
            int before = hard.Score;
            hard.RegisterWaveCleared(2, noDamage: true);
            Assert.AreEqual(before + Mathf.RoundToInt((500 + 500) * 1.5f), hard.Score);
        }

        [Test]
        public void BestScoreIsSavedLocally()
        {
            const string key = "hs.best.Easy";
            bool had = PlayerPrefs.HasKey(key);
            int old = PlayerPrefs.GetInt(key, 0);
            try
            {
                PlayerPrefs.DeleteKey(key);
                Assert.IsTrue(GameSettings.SubmitScore(Difficulty.Easy, 1200));
                Assert.IsFalse(GameSettings.SubmitScore(Difficulty.Easy, 800));
                Assert.AreEqual(1200, GameSettings.BestScore(Difficulty.Easy));
            }
            finally
            {
                // ne pas effacer le vrai record de l'éditeur
                if (had) PlayerPrefs.SetInt(key, old); else PlayerPrefs.DeleteKey(key);
            }
        }
    }

    public class TutorialTests
    {
        [Test]
        public void StepsAdvanceOnlyOnTheRightEvents()
        {
            var t = new TutorialScript();
            var seen = new List<TutorialStep>();
            t.StepChanged += s => seen.Add(s);
            t.Overheated();            // trop tôt : ignoré
            t.TrainingRobotDestroyed(); // trop tôt : ignoré
            Assert.AreEqual(TutorialStep.ShootTargets, t.Step);
            for (int i = 0; i < TutorialScript.TargetCount; i++) t.TargetDestroyed();
            Assert.AreEqual(TutorialStep.Overheat, t.Step);
            t.Overheated();
            Assert.AreEqual(TutorialStep.DefeatTrainingRobot, t.Step);
            t.TrainingRobotDestroyed();
            Assert.AreEqual(TutorialStep.PauseAndResume, t.Step);
            t.Resumed();               // reprendre sans avoir ouvert la pause : ignoré
            Assert.AreEqual(TutorialStep.PauseAndResume, t.Step);
            t.PauseOpened();
            t.Resumed();
            Assert.AreEqual(TutorialStep.Done, t.Step);
            CollectionAssert.AreEqual(new[] { TutorialStep.Overheat, TutorialStep.DefeatTrainingRobot, TutorialStep.PauseAndResume, TutorialStep.Done }, seen);
            foreach (TutorialStep s in System.Enum.GetValues(typeof(TutorialStep)))
                Assert.IsNotEmpty(TutorialScript.Instruction(s, "gâchette", "Menu"));
        }
    }

    public class CombatMathTests
    {
        [Test]
        public void ProjectileHitsTorsoButNotLegsOrNearMiss()
        {
            var head = new Vector3(0, 1.6f, 0);
            // vers le buste
            Assert.IsTrue(CombatMath.HitsPlayer(new Vector3(-0.1f, 1.3f, 0), new Vector3(0.1f, 1.3f, 0), head, 0.07f));
            // à 40 cm sur le côté : manqué
            Assert.IsFalse(CombatMath.HitsPlayer(new Vector3(-1f, 1.3f, 0.4f), new Vector3(1f, 1.3f, 0.4f), head, 0.07f));
            // au niveau des genoux : pas compté
            Assert.IsFalse(CombatMath.HitsPlayer(new Vector3(-1f, 0.4f, 0), new Vector3(1f, 0.4f, 0), head, 0.07f));
            Assert.AreEqual(1f, CombatMath.DistancePointSegment(new Vector3(0, 1, 0), Vector3.zero, new Vector3(5, 0, 0)), 1e-4f);
            Assert.AreEqual(0f, CombatMath.DistancePointSegment(new Vector3(2, 0, 0), Vector3.zero, new Vector3(5, 0, 0)), 1e-4f);
        }
    }

    public class ProceduralAudioTests
    {
        [Test]
        public void AllSoundsAreValidAndShort()
        {
            foreach (Sfx s in System.Enum.GetValues(typeof(Sfx)))
            {
                var d = ProceduralAudio.Generate(s);
                Assert.Greater(d.Length, 100, s.ToString());
                Assert.LessOrEqual(d.Length, ProceduralAudio.SampleRate * 1.5f, s + " trop long");
                float peak = 0f;
                foreach (var v in d)
                {
                    Assert.IsFalse(float.IsNaN(v), s.ToString());
                    Assert.LessOrEqual(Mathf.Abs(v), 1f, s.ToString());
                    peak = Mathf.Max(peak, Mathf.Abs(v));
                }
                Assert.Greater(peak, 0.05f, s + " silencieux");
                Assert.Less(Mathf.Abs(d[d.Length - 1]), 0.05f, s + " : clic en fin de son");
            }
        }
    }

    public class FiringSpotTests
    {
        [TestCase(SimulatedRoomPreset.LivingRoom, PlayStyle.RoomScale)]
        [TestCase(SimulatedRoomPreset.LivingRoom, PlayStyle.Stationary)]
        [TestCase(SimulatedRoomPreset.IrregularRoom, PlayStyle.RoomScale)]
        public void FiringSpotsAreSafeAndReachable(SimulatedRoomPreset preset, PlayStyle style)
        {
            var room = RoomPresets.Create(preset);
            var g = PlayAreaGrid.Build(room, null);
            Assert.IsTrue(g.TryNearestWalkable(Vector2.zero, 20, out var pc));
            var player = g.CellCenter(pc);
            var planner = new SpawnPlanner(g, room, style, player, seed: 3);
            Assert.IsTrue(planner.TryGroundSpawn(player, null, 0.6f, out var robot));
            int found = 0;
            for (int i = 0; i < 30; i++)
            {
                if (!planner.TryFiringSpot(player, robot, out var spot)) continue;
                found++;
                var c = g.WorldToCell(spot);
                Assert.AreEqual(CellState.Free, g.Get(c));
                Assert.IsTrue(planner.IsReachable(c));
                float d = (spot - player).magnitude;
                Assert.GreaterOrEqual(d, style == PlayStyle.Stationary ? SpawnPlanner.StationaryRadius + 0.9f - 1e-3f : 1.5f - 1e-3f);
                Assert.LessOrEqual(d, 4.5f + 1e-3f);
                Assert.IsFalse(room.IsInsideObstacle(Geometry2D.ToWorld(spot, room.FloorY + 0.1f), 0.05f));
                var path = GridPathfinder.FindPath(g, robot, spot);
                Assert.Greater(path.Count, 0, "le poste de tir doit être atteignable à pied");
                foreach (var p in path) Assert.IsTrue(g.IsWalkable(g.WorldToCell(p)));
                robot = spot;
            }
            Assert.Greater(found, 0);
        }
    }

    public class SmallRoomTests
    {
        [TestCase(PlayStyle.Stationary)]
        [TestCase(PlayStyle.RoomScale)]
        public void SmallRoomIsPlayableWithDrones(PlayStyle style)
        {
            var room = CrampedBedroom();
            var g = PlayAreaGrid.Build(room, null);
            Assert.IsTrue(g.TryNearestWalkable(Vector2.zero, 20, out var pc));
            var player = g.CellCenter(pc);
            var planner = new SpawnPlanner(g, room, style, player, seed: 5);
            var report = PlayAreaValidator.Validate(room, g, planner, player);
            Assert.IsFalse(planner.GroundSpawnAvailable, $"chambre encombrée : pas assez de sol libre (sol {planner.GroundSpawnArea} m², air {planner.AirSpawnArea} m²)");
            Assert.IsTrue(report.CanPlay, string.Join(" | ", report.Errors));
            Assert.GreaterOrEqual(planner.MaxConcurrentEnemies(), 2);

            var spec = WavePlan.Build(5, DifficultyProfile.For(Difficulty.Normal), planner.MaxConcurrentEnemies(), planner.PortalSpots.Count, planner.GroundSpawnAvailable);
            Assert.AreEqual(0, spec.Robots + spec.PortalRobots);
            Assert.Greater(spec.Drones, 0);

            var head = Geometry2D.ToWorld(player, room.FloorY + 1.6f);
            var others = new List<Vector2>();
            for (int i = 0; i < planner.MaxConcurrentEnemies(); i++)
            {
                Assert.IsTrue(planner.TryAirSpawn(player, others, out var p), $"drone {i}");
                Assert.IsTrue(planner.IsValidAirPosition(p));
                Assert.IsFalse(room.IsInsideObstacle(p, 0.3f));
                Assert.GreaterOrEqual((Geometry2D.XZ(p) - player).magnitude, SpawnPlanner.MinAirDistance - 1e-3f);
                Assert.Greater((p - head).magnitude, 1.0f);
                others.Add(Geometry2D.XZ(p));
            }
        }

        /// <summary>Petite chambre où des coffres et cartons bas occupent presque tout le sol libre.</summary>
        static RoomModel CrampedBedroom()
        {
            var room = RoomPresets.SmallRoom();
            room.Obstacles.Add(new RoomObstacle { Center = new Vector3(0.25f, 0.2f, 0.75f), Size = new Vector3(1.1f, 0.4f, 0.9f), Category = ObstacleCategory.Furniture, Label = "Coffre" });
            room.Obstacles.Add(new RoomObstacle { Center = new Vector3(-0.1f, 0.2f, -1.05f), Size = new Vector3(1.2f, 0.4f, 0.6f), Category = ObstacleCategory.Furniture, Label = "Cartons" });
            room.Obstacles.Add(new RoomObstacle { Center = new Vector3(0.75f, 0.2f, -0.1f), Size = new Vector3(0.5f, 0.4f, 0.8f), Category = ObstacleCategory.Furniture, Label = "Panier" });
            return room;
        }

        [Test]
        public void ForbiddenZonesExcludeAirSpawns()
        {
            var room = RoomPresets.SmallRoom();
            var zones = new List<ForbiddenZone>();
            for (float x = -1.6f; x <= 1.6f; x += 0.4f)
                for (float z = -1.45f; z <= 1.45f; z += 0.4f)
                    if (Mathf.Abs(x) + Mathf.Abs(z) > 0.6f) zones.Add(new ForbiddenZone(new Vector2(x, z), 0.4f));
            var g = PlayAreaGrid.Build(room, zones);
            g.TryNearestWalkable(Vector2.zero, 20, out var pc);
            var planner = new SpawnPlanner(g, room, PlayStyle.Stationary, g.CellCenter(pc));
            var report = PlayAreaValidator.Validate(room, g, planner, g.CellCenter(pc));
            Assert.IsFalse(report.CanPlay, "pièce entièrement interdite : la partie doit être refusée");
        }
    }
}
