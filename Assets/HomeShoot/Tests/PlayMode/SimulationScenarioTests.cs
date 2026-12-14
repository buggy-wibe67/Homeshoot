// HomeShoot — essais AUTOMATISÉS de la simulation dans Unity (mode Play, clavier et souris virtuels de l'Input System).
// Ils jouent le parcours complet dans les trois pièces fictives : chargement, vérification de la pièce, zone de jeu
// (zone interdite + sauvegarde), menus, tutoriel complet (cibles, surchauffe, robot, pause/reprise), partie
// (déplacements, collisions avec les murs, tirs, ennemis, vagues, pause), fin de partie et record.
// Ils ne remplacent ni l'essai à la main dans l'éditeur (rendu, confort, lisibilité) ni l'essai sur Quest 3.
using System.Collections;
using System.Linq;
using System.Reflection;
using HomeShoot.Core;
using HomeShoot.Game;
using HomeShoot.Gameplay;
using HomeShoot.Player;
using HomeShoot.Room;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;

namespace HomeShoot.Tests
{
    public sealed class SimulationScenarioTests : InputTestFixture
    {
        Keyboard _kb;
        Mouse _mouse;
        GameObject _root;
        GameFlow _flow;
        SimulatedPlayerRig _rig;

        public override void Setup()
        {
            base.Setup();
            _kb = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            PlayerPrefs.DeleteAll();
        }

        public override void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                // L'objet caché « MRUKGlobalContext » du paquet MRUK se recrée et journalise une erreur s'il est
                // détruit (MRUKGlobalContext.cs:47-58, com.meta.xr.mrutilitykit 210.0.0) : on le laisse en place.
                if (go != null && go.transform.parent == null && go.scene.IsValid() && go.name != "MRUKGlobalContext")
                    Object.DestroyImmediate(go);
            Time.timeScale = 1f;
            PlayerPrefs.DeleteAll();
            base.TearDown();
        }

        // ------------------------------------------------------------------ outils
        IEnumerator Boot(SimulatedRoomPreset preset, SimulationScenario scenario = SimulationScenario.RoomAvailable)
        {
            _root = new GameObject("HomeShoot");
            _root.SetActive(false);
            var boot = _root.AddComponent<HomeShootBootstrap>();
            boot.platformMode = PlatformMode.Simulation;
            boot.simulatedRoom = preset;
            boot.simulationScenario = scenario;
            _root.SetActive(true); // Awake : choix de la plateforme, création du GameFlow
            _flow = _root.GetComponent<GameFlow>();
            Assert.NotNull(_flow, "GameFlow non créé");
            Assert.IsTrue(boot.Platform.IsSimulation, "La plateforme devrait être la simulation");
            _rig = ((SimulationPlatform)boot.Platform).SimRig;
            yield return null;
            Assert.AreEqual(FlowState.Intro, _flow.State);
        }

        /// <summary>
        /// Valide l'intro puis, comme sur Quest, l'écran d'explication de l'autorisation « données spatiales » :
        /// la source simulée exige l'autorisation (SimulatedRoomSource.RequiresPermission) et ne l'accorde
        /// qu'après RequestPermission, donc l'intro mène d'abord à PermissionExplain.
        /// </summary>
        IEnumerator PassIntroAndGrantPermission()
        {
            yield return Tap(_kb.enterKey);
            if (_flow.State == FlowState.PermissionExplain) yield return Tap(_kb.enterKey);
        }

        IEnumerator Tap(KeyControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        IEnumerator Click()
        {
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
        }

        IEnumerator WaitFor(System.Func<bool> condition, float seconds, string what)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail($"Délai dépassé ({seconds} s) : {what}. État : {_flow.State}");
                yield return null;
            }
        }

        static readonly FieldInfo ZonesField = typeof(GameFlow).GetField("_zones", BindingFlags.NonPublic | BindingFlags.Instance);
        int ZoneCount() => ((System.Collections.ICollection)ZonesField.GetValue(_flow)).Count;

        static readonly FieldInfo YawField = typeof(SimulatedPlayerRig).GetField("_yaw", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly FieldInfo PitchField = typeof(SimulatedPlayerRig).GetField("_pitch", BindingFlags.NonPublic | BindingFlags.Instance);

        /// <summary>Oriente la tête du joueur simulé vers un point (équivaut à viser à la souris).</summary>
        void LookAt(Vector3 point)
        {
            var d = point - _rig.Head.position;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            YawField.SetValue(_rig, yaw);
            PitchField.SetValue(_rig, pitch);
        }

        IEnumerator ReachMainMenu(SimulatedRoomPreset preset)
        {
            yield return Boot(preset);
            yield return PassIntroAndGrantPermission();
            yield return WaitFor(() => _flow.State == FlowState.RoomReview, 10f, "pièce chargée et affichée");
            Assert.IsTrue(_flow.Room.HasFloor, "La pièce simulée doit avoir un sol");
            Assert.Greater(_flow.Room.Walls.Count, 3, "La pièce simulée doit avoir des murs");

            yield return Tap(_kb.enterKey);
            Assert.AreEqual(FlowState.PlayAreaSetup, _flow.State);
            yield return Tap(_kb.enterKey);
            if (_flow.State != FlowState.MainMenu)
            {
                // Pièce trop encombrée pour le mode « pièce » : on passe en mode « sur place » (Y) comme le propose le jeu.
                yield return Tap(_kb.yKey);
                yield return Tap(_kb.enterKey);
            }
            Assert.AreEqual(FlowState.MainMenu, _flow.State, "La zone de jeu doit pouvoir être validée");
        }

        IEnumerator SelectMainMenuItem(int index)
        {
            // Le menu principal sélectionne le tutoriel (1) tant qu'il n'est pas fait, sinon « Jouer » (0).
            int current = GameSettings.TutorialDone ? 0 : 1;
            for (; current < index; current++) yield return Tap(_kb.downArrowKey);
            for (; current > index; current--) yield return Tap(_kb.upArrowKey);
            yield return Tap(_kb.enterKey);
        }

        IEnumerator ShootUntil(System.Func<bool> done, System.Func<Transform> target, float seconds, string what)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done())
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail($"Délai dépassé ({seconds} s) : {what}");
                var t = target();
                if (t != null)
                {
                    var c = t.GetComponentInChildren<Collider>();
                    LookAt(c != null ? c.bounds.center : t.position);
                    yield return null;
                    yield return Click();
                }
                else yield return null;
                yield return new WaitForSecondsRealtime(0.12f); // laisse l'arme refroidir
            }
        }

        // ------------------------------------------------------------------ essais
        [UnityTest, Timeout(120000)]
        public IEnumerator ThreeRooms_LoadReviewAndValidatePlayArea([Values] SimulatedRoomPreset preset)
        {
            yield return ReachMainMenu(preset);
            Assert.NotNull(_flow.Grid);
            Assert.NotNull(_flow.Planner);
            HomeShootLog.Info("Test", $"{preset} : menu principal atteint");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator NoRoomData_And_PermissionDenied_LeadToFallbacks()
        {
            yield return Boot(SimulatedRoomPreset.LivingRoom, SimulationScenario.NoRoomData);
            yield return PassIntroAndGrantPermission();
            yield return WaitFor(() => _flow.State == FlowState.NoRoomData, 10f, "écran « aucune pièce »");
            yield return Tap(_kb.backspaceKey);
            Assert.AreEqual(FlowState.ArenaSetup, _flow.State, "B doit proposer l'arène manuelle");
            yield return Tap(_kb.enterKey);
            Assert.AreEqual(FlowState.PlayAreaSetup, _flow.State);
            Object.DestroyImmediate(_root);

            yield return Boot(SimulatedRoomPreset.LivingRoom, SimulationScenario.PermissionDenied);
            yield return Tap(_kb.enterKey);
            yield return WaitFor(() => _flow.State == FlowState.PermissionExplain, 10f, "explication de l'autorisation");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Movement_IsBlockedByWalls_AndForbiddenZoneIsSaved()
        {
            yield return Boot(SimulatedRoomPreset.LivingRoom);
            yield return PassIntroAndGrantPermission();
            yield return WaitFor(() => _flow.State == FlowState.RoomReview, 10f, "pièce chargée");
            yield return Tap(_kb.enterKey);
            Assert.AreEqual(FlowState.PlayAreaSetup, _flow.State);

            // Zone interdite : viser un point du sol dégagé et cliquer. Dans le salon simulé, la table basse est juste
            // devant le point de départ : on cherche autour du joueur une direction où la main qui vise touche le sol
            // en premier (comme le ferait un joueur qui regarde un coin libre).
            bool aimedAtFloor = false;
            var head = _rig.Head;
            var feet = new Vector3(head.position.x, _flow.Room.FloorY, head.position.z);
            for (int i = 0; i < 16 && !aimedAtFloor; i++)
            {
                var dir = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward;
                foreach (float dist in new[] { 1.2f, 0.8f, 1.6f })
                {
                    LookAt(feet + dir * dist);
                    yield return null; // applique la pose (la main suit la tête)
                    var aim = _rig.AimHand;
                    if (Physics.Raycast(new Ray(aim.position, aim.forward), out var h, 10f, ~0, QueryTriggerInteraction.Ignore)
                        && h.collider.GetComponent<RoomSurface>() is RoomSurface surf && surf.Kind == SurfaceKind.Floor)
                    {
                        // Le jeu retient la surface de pièce la plus proche (GameFlow.RaycastFloor), qui peut différer du
                        // premier collider touché ici : on clique, et on ne s'arrête que si la zone a réellement été ajoutée.
                        yield return Click();
                        if (ZoneCount() > 0) { aimedAtFloor = true; break; }
                    }
                }
            }
            Assert.IsTrue(aimedAtFloor, "Aucun point du sol dégagé n'a permis d'ajouter une zone interdite");
            yield return Tap(_kb.enterKey);
            if (_flow.State != FlowState.MainMenu) { yield return Tap(_kb.yKey); yield return Tap(_kb.enterKey); }
            Assert.AreEqual(FlowState.MainMenu, _flow.State);
            var saved = GameSettings.LoadForbiddenZones(_flow.Room.Fingerprint());
            Assert.AreEqual(1, saved.Count, "La zone interdite doit être sauvegardée pour cette pièce");

            // Déplacements : marcher longtemps vers l'avant ne doit jamais faire sortir de la pièce.
            yield return SelectMainMenuItem(0);
            Assert.AreEqual(FlowState.Playing, _flow.State);
            // Se tourner vers un passage libre : au départ du salon simulé, la table basse est collée au joueur
            // (marge de 0,15 m de GameFlow.MoveFilter), et la visée de la zone interdite a pu laisser le regard vers elle.
            var start = _rig.transform.position;
            bool freeWay = false;
            for (int i = 0; i < 16 && !freeWay; i++)
            {
                float yaw = i * 22.5f;
                var dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                freeWay = true;
                for (float d = 0.1f; d <= 0.6f && freeWay; d += 0.1f)
                {
                    var q = start + dir * d;
                    var q2 = new Vector2(q.x, q.z);
                    freeWay = _flow.Room.ContainsFloorPoint(q2)
                              && Geometry2D.DistanceToPolygonEdge(q2, _flow.Room.FloorPolygon) >= 0.15f
                              && !_flow.Room.IsInsideObstacle(new Vector3(q.x, _flow.Room.FloorY + 0.3f, q.z), 0.15f);
                }
                if (freeWay) { YawField.SetValue(_rig, yaw); PitchField.SetValue(_rig, 0f); }
            }
            Assert.IsTrue(freeWay, "Aucun passage libre autour du joueur");
            yield return null;
            Press(_kb.wKey);
            yield return new WaitForSeconds(4f);
            Release(_kb.wKey);
            var end = _rig.transform.position;
            Assert.Greater(Vector3.Distance(start, end), 0.2f, "Le joueur doit avancer avec W");
            Assert.IsTrue(_flow.Room.ContainsFloorPoint(new Vector2(end.x, end.z)), "Le joueur ne doit pas traverser les murs");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Tutorial_CompletesAllSteps()
        {
            yield return ReachMainMenu(SimulatedRoomPreset.LivingRoom);
            yield return SelectMainMenuItem(1);
            Assert.AreEqual(FlowState.Tutorial, _flow.State);
            var tuto = _flow.Session.Tutorial;

            // 1. Cibles
            yield return ShootUntil(() => tuto.Step != TutorialStep.ShootTargets,
                () => Object.FindObjectsByType<TrainingTarget>(FindObjectsSortMode.None).FirstOrDefault()?.transform, 60f, "3 cibles détruites");

            // 2. Surchauffe : tir maintenu
            Press(_mouse.leftButton);
            yield return WaitFor(() => tuto.Step != TutorialStep.Overheat, 20f, "surchauffe");
            Release(_mouse.leftButton);
            yield return new WaitForSeconds(2.5f);

            // 3. Robot d'entraînement
            yield return ShootUntil(() => tuto.Step != TutorialStep.DefeatTrainingRobot,
                () => Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).FirstOrDefault(e => e.Alive)?.transform, 90f, "robot d'entraînement détruit");

            // 4. Pause puis « Reprendre »
            yield return Tap(_kb.escapeKey);
            Assert.AreEqual(FlowState.Paused, _flow.State);
            Assert.AreEqual(0f, Time.timeScale, "Le jeu doit être figé en pause");
            yield return Tap(_kb.enterKey);
            yield return WaitFor(() => _flow.State == FlowState.MainMenu, 10f, "retour au menu après le tutoriel");
            Assert.IsTrue(GameSettings.TutorialDone, "Fin du tutoriel sauvegardée");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Match_EnemiesWavesShootingPauseAndGameOver()
        {
            // Tutoriel déjà fait AVANT de construire le menu : sinon le menu présélectionne encore le tutoriel.
            GameSettings.TutorialDone = true;
            yield return ReachMainMenu(SimulatedRoomPreset.LivingRoom);
            yield return SelectMainMenuItem(0);
            Assert.AreEqual(FlowState.Playing, _flow.State);
            var s = _flow.Session;

            // Ennemis : la première vague apparaît.
            yield return WaitFor(() => s.AliveEnemies > 0, 30f, "apparition des premiers ennemis");
            foreach (var e in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).Where(e => e.Alive))
            {
                var p = e.transform.position;
                Assert.IsTrue(_flow.Room.ContainsFloorPoint(new Vector2(p.x, p.z)) || e is DroneEnemy, $"Ennemi hors de la pièce : {p}");
            }

            // Pause : figée, puis reprise.
            yield return Tap(_kb.escapeKey);
            Assert.AreEqual(FlowState.Paused, _flow.State);
            Assert.AreEqual(0f, Time.timeScale);
            yield return Tap(_kb.escapeKey);
            Assert.AreEqual(FlowState.Playing, _flow.State);
            Assert.AreEqual(1f, Time.timeScale);

            // Tirs et collisions : détruire la vague 1 et voir arriver la vague 2.
            yield return ShootUntil(() => s.WaveNumber >= 2 || _flow.State == FlowState.GameOver,
                () => Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).FirstOrDefault(e => e.Alive)?.transform, 150f, "vague 1 terminée");
            Assert.Greater(s.Score.ShotsFired, 0, "Des tirs doivent être comptés");
            Assert.Greater(s.Score.Kills, 0, "Au moins un ennemi détruit par les tirs (raycast + colliders)");
            Assert.Greater(s.Score.Score, 0);

            // Fin de partie : on laisse les ennemis gagner, puis on vérifie le record sauvegardé.
            Time.timeScale = 4f;
            yield return WaitFor(() => _flow.State == FlowState.GameOver, 150f, "fin de partie");
            Assert.AreEqual(s.Score.Score, GameSettings.BestScore(GameSettings.Difficulty), "Record sauvegardé");
            yield return Tap(_kb.downArrowKey);
            yield return Tap(_kb.enterKey);
            Assert.AreEqual(FlowState.MainMenu, _flow.State);
        }

        // ------------------------------------------------------------------ transitions (stabilisation v1)
        static readonly MethodInfo FinishMethod = typeof(GameSession).GetMethod("Finish", BindingFlags.NonPublic | BindingFlags.Instance);

        SimulatedRoomSource SimSource => (SimulatedRoomSource)_root.GetComponent<HomeShootBootstrap>().Platform.RoomSource;

        IEnumerator StartMatchFromMenu()
        {
            yield return SelectMainMenuItem(0);
            Assert.AreEqual(FlowState.Playing, _flow.State);
            yield return WaitFor(() => _flow.Session.AliveEnemies > 0, 30f, "apparition des premiers ennemis");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Pause_SafetyIncidentInPauseMenu_StaysFrozen_AndRestartReusesEnemies()
        {
            GameSettings.TutorialDone = true;
            yield return ReachMainMenu(SimulatedRoomPreset.LivingRoom);
            yield return StartMatchFromMenu();

            // Menu pause, puis incident (suivi perdu puis retrouvé) pendant le menu pause.
            yield return Tap(_kb.escapeKey);
            Assert.AreEqual(FlowState.Paused, _flow.State);
            yield return Tap(_kb.tKey);
            Assert.IsTrue(_flow.Safety.IsPaused, "Suivi perdu : pause de sécurité");
            yield return Tap(_kb.tKey);
            yield return null;
            Assert.IsFalse(_flow.Safety.IsPaused, "Hors partie active, la pause de sécurité se lève seule");
            Assert.AreEqual(FlowState.Paused, _flow.State, "Le menu pause reste affiché");
            Assert.AreEqual(0f, Time.timeScale, "Régression : le jeu tournait derrière le menu pause après un incident");

            // Recommencer plusieurs fois : les ennemis viennent du pool, aucun objet ne s'accumule.
            var s = _flow.Session;
            int createdAfterFirst = s.CreatedEnemies;
            for (int i = 0; i < 3; i++)
            {
                if (_flow.State != FlowState.Paused) { yield return Tap(_kb.escapeKey); }
                Assert.AreEqual(FlowState.Paused, _flow.State);
                yield return Tap(_kb.downArrowKey); // « Recommencer »
                yield return Tap(_kb.enterKey);
                Assert.AreEqual(FlowState.Playing, _flow.State);
                Assert.AreEqual(1f, Time.timeScale);
                Assert.AreEqual(1, s.WaveNumber, "Recommencer repart de la vague 1");
                Assert.AreEqual(s.Health.Max, s.Health.Current, "Recommencer rend toute la vie");
                yield return WaitFor(() => s.AliveEnemies > 0, 30f, "ennemis de la nouvelle partie");
            }
            Assert.LessOrEqual(s.CreatedEnemies, createdAfterFirst + 2, "Les ennemis doivent être réutilisés (pool) après Recommencer");
            int inScene = Object.FindObjectsByType<EnemyBase>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            Assert.AreEqual(s.CreatedEnemies, inScene, "Aucun ennemi orphelin dans la scène");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Defeat_ThenReplay_StartsACleanMatch()
        {
            GameSettings.TutorialDone = true;
            yield return ReachMainMenu(SimulatedRoomPreset.IrregularRoom);
            yield return StartMatchFromMenu();
            var s = _flow.Session;

            FinishMethod.Invoke(s, new object[] { false }); // même chemin que la mort du joueur (GameSession.OnPlayerHit)
            yield return null;
            Assert.AreEqual(FlowState.GameOver, _flow.State);
            Assert.AreEqual(0, s.AliveEnemies, "Plus d'ennemi actif après la défaite");
            Assert.AreEqual(0, s.ActiveProjectiles, "Plus de projectile après la défaite");
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(FlowState.GameOver, _flow.State, "L'écran de fin reste affiché");

            yield return Tap(_kb.enterKey); // « Rejouer »
            Assert.AreEqual(FlowState.Playing, _flow.State);
            Assert.AreEqual(1, s.WaveNumber);
            Assert.AreEqual(s.Health.Max, s.Health.Current);
            Assert.AreEqual(0, s.Score.Score);
            yield return WaitFor(() => s.AliveEnemies > 0, 30f, "ennemis après Rejouer");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator RoomChangedOrLost_DuringMatch_StopsMatchAndReloads()
        {
            GameSettings.TutorialDone = true;
            yield return ReachMainMenu(SimulatedRoomPreset.LivingRoom);
            yield return StartMatchFromMenu();
            var s = _flow.Session;

            // Changement de pièce subi pendant la partie : partie arrêtée, nouvelle vérification.
            SimSource.Preset = SimulatedRoomPreset.SmallRoom;
            SimSource.SimulateRoomChanged();
            Assert.AreEqual(FlowState.Loading, _flow.State);
            Assert.AreEqual(SessionPhase.Idle, s.Phase, "La partie doit être arrêtée");
            Assert.AreEqual(0, s.AliveEnemies);
            Assert.AreEqual(1f, Time.timeScale);
            yield return WaitFor(() => _flow.State == FlowState.RoomReview, 10f, "nouvelle pièce affichée");
            Assert.AreEqual(RoomPresets.Create(SimulatedRoomPreset.SmallRoom).Name, _flow.Room.Name, "La nouvelle pièce doit être chargée");

            // Retour en partie puis perte des données (touche L) : pause de sécurité, rechargement sur confirmation.
            yield return Tap(_kb.enterKey);
            yield return Tap(_kb.enterKey);
            if (_flow.State != FlowState.MainMenu) { yield return Tap(_kb.yKey); yield return Tap(_kb.enterKey); }
            Assert.AreEqual(FlowState.MainMenu, _flow.State);
            yield return StartMatchFromMenu();
            yield return Tap(_kb.lKey);
            Assert.IsTrue(_flow.Safety.Has(Safety.SafetyReason.RoomDataLost));
            yield return null;
            Assert.AreEqual(0f, Time.timeScale, "Jeu figé pendant la pause de sécurité");
            yield return Tap(_kb.enterKey); // « Recharger la pièce »
            yield return WaitFor(() => _flow.State == FlowState.RoomReview, 10f, "pièce rechargée");
            Assert.IsFalse(_flow.Safety.IsPaused);
            Assert.AreEqual(SessionPhase.Idle, s.Phase);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator NoRoomData_SpaceSetupThenArena_IgnoresRoomEventsInArena()
        {
            // Pas de données spatiales : la configuration de l'espace (simulée) crée la pièce.
            yield return Boot(SimulatedRoomPreset.LivingRoom, SimulationScenario.NoRoomData);
            yield return PassIntroAndGrantPermission();
            yield return WaitFor(() => _flow.State == FlowState.NoRoomData, 10f, "écran « aucune pièce »");
            yield return Tap(_kb.enterKey);
            yield return WaitFor(() => _flow.State == FlowState.RoomReview, 10f, "pièce créée par la configuration de l'espace");

            // Arène manuelle : la pièce reconnue n'est plus utilisée, ses événements ne doivent plus rien déclencher.
            yield return Tap(_kb.yKey);
            Assert.AreEqual(FlowState.ArenaSetup, _flow.State);
            yield return Tap(_kb.enterKey);
            Assert.AreEqual(FlowState.PlayAreaSetup, _flow.State);
            Assert.AreEqual(RoomOrigin.ManualArena, _flow.Room.Origin);
            yield return Tap(_kb.lKey);
            SimSource.SimulateRoomChanged();
            yield return null;
            Assert.IsFalse(_flow.Safety.IsPaused, "Perte de la pièce reconnue ignorée en arène manuelle");
            Assert.AreEqual(FlowState.PlayAreaSetup, _flow.State, "Changement de pièce ignoré en arène manuelle");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator SafetyIncidents_OutsideMatch_ResumeByThemselves_InMatch_NeedConfirmation()
        {
            GameSettings.TutorialDone = true;
            yield return ReachMainMenu(SimulatedRoomPreset.LivingRoom);
            yield return Tap(_kb.fKey); // menu système ouvert (comme la fenêtre d'autorisation sur le casque)
            Assert.IsTrue(_flow.Safety.IsPaused);
            yield return Tap(_kb.fKey);
            yield return null;
            Assert.IsFalse(_flow.Safety.IsPaused, "Au menu, la pause se lève seule quand l'incident disparaît");
            Assert.AreEqual(FlowState.MainMenu, _flow.State);

            yield return StartMatchFromMenu();
            yield return Tap(_kb.hKey); // casque retiré
            yield return Tap(_kb.hKey); // casque remis
            yield return null;
            Assert.IsTrue(_flow.Safety.IsPaused, "En partie, la reprise demande une confirmation");
            Assert.AreEqual(0f, Time.timeScale);
            yield return Tap(_kb.enterKey);
            yield return null;
            Assert.AreEqual(FlowState.Paused, _flow.State, "Après confirmation : menu pause, pas de reprise brutale");
            Assert.AreEqual(0f, Time.timeScale);
            yield return Tap(_kb.enterKey); // « Reprendre »
            Assert.AreEqual(FlowState.Playing, _flow.State);
            Assert.AreEqual(1f, Time.timeScale);
        }
    }
}
