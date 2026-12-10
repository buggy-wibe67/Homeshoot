// HomeShoot — une partie (ou le tutoriel) : vagues, apparitions annoncées, arme, vie, score, HUD.
// Pilotée par GameFlow, qui gère les menus et la pause. Ne dépend que du RoomModel et de la grille :
// identique en simulation et sur Quest.
using System;
using System.Collections.Generic;
using HomeShoot.Core;
using HomeShoot.PlayArea;
using HomeShoot.Player;
using HomeShoot.Room;
using HomeShoot.UI;
using UnityEngine;

namespace HomeShoot.Gameplay
{
    public enum SessionPhase { Idle, Announce, Fighting, Cleared, Victory, Defeat, Tutorial }

    public sealed class GameSession : MonoBehaviour
    {
        struct PendingSpawn
        {
            public EnemyKind Kind;
            public Vector3 Position;
            public float Timer;
            public Transform Marker;
            public WallPortalSpot Portal;
        }

        public const float AnnounceSeconds = 2.5f;
        public const float RestSeconds = 3.5f;
        const float SpawnTelegraph = 0.9f;
        const float PortalTelegraph = 1.3f;

        IPlayerRig _rig;
        CombatContext _ctx;
        GameAudio _audio;
        Effects _fx;
        ProjectileSystem _projectiles;
        Blaster _blaster;
        TextMesh _wrist;
        Transform _damageFlash;
        float _damageFlashTimer;
        GameObject _announce;
        float _announceTimer;

        readonly Stack<RobotEnemy> _robotPool = new Stack<RobotEnemy>();
        readonly Stack<DroneEnemy> _dronePool = new Stack<DroneEnemy>();
        readonly List<PendingSpawn> _pending = new List<PendingSpawn>();
        readonly Stack<Transform> _ringMarkers = new Stack<Transform>();
        readonly Stack<Transform> _portalMarkers = new Stack<Transform>();
        readonly List<(Transform t, float timer)> _closingPortals = new List<(Transform, float)>();
        readonly List<TrainingTarget> _targets = new List<TrainingTarget>();

        WaveSpec _wave;
        EnemyKind[] _order;
        int _orderIndex;
        float _spawnTimer;
        float _phaseTimer;
        int _hitsAtWaveStart;
        int _seed = 1;

        public SessionPhase Phase { get; private set; } = SessionPhase.Idle;
        public PlayerHealth Health { get; private set; } = new PlayerHealth(5);
        public ScoreKeeper Score { get; private set; } = new ScoreKeeper(1f);
        public TutorialScript Tutorial { get; private set; }
        public int WaveNumber => _wave.Number;
        public bool IsTutorial => Tutorial != null;
        public bool NewRecord { get; private set; }
        public float StartedAt { get; private set; }
        public int AliveEnemies => _ctx == null ? 0 : AliveCount();
        public int ActiveProjectiles => _projectiles.ActiveCount;

        /// <summary>Partie terminée : true = victoire.</summary>
        public event Action<bool> Finished;
        public event Action<TutorialStep> TutorialStepChanged;

        public static GameSession Create(Transform parent, IPlayerRig rig)
        {
            var go = new GameObject("GameSession");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<GameSession>();
            s.Build(rig);
            return s;
        }

        void Build(IPlayerRig rig)
        {
            _rig = rig;
            _audio = GameAudio.Create(transform, rig.Head);
            _fx = Effects.Create(transform);
            _projectiles = ProjectileSystem.Create(transform, () => _rig.Head.position, _fx, _audio);
            _projectiles.OnPlayerHit += OnPlayerHit;
            _projectiles.OnDestroyedByPlayer += () => { if (!IsTutorial) Score.RegisterProjectileDestroyed(); };
            _blaster = Blaster.Create(transform, rig, _audio, _fx);
            _blaster.Fired += hit => Score.RegisterShot(hit);
            _blaster.Heat.OnOverheat += () =>
            {
                _audio.PlayPlayer(Sfx.Overheat, 0.7f);
                if (GameSettings.Haptics) _rig.Haptic(0.6f, 0.25f);
                Tutorial?.Overheated();
            };
            _blaster.Heat.OnRecovered += () => _audio.PlayPlayer(Sfx.Recovered, 0.5f);
            _blaster.SetVisible(false);

            // HUD de poignet : lisible en tournant le poignet, ne masque jamais la vue.
            var w = WorldText.Create(rig.OffHand, Vector3.zero, "", Color.white, 0.0045f, 48);
            w.name = "WristHud";
            w.transform.localPosition = new Vector3(0f, 0.06f, 0.02f);
            w.transform.localRotation = Quaternion.Euler(50f, 0f, 0f);
            _wrist = w.GetComponent<TextMesh>();
            _wrist.anchor = TextAnchor.LowerCenter;
            w.SetActive(false);

            // Bref voile rouge quand le joueur est touché (0,15 s, faible opacité).
            _damageFlash = Prims.Part(rig.Head, PrimitiveType.Quad, Mat.ForbiddenZone, new Vector3(0, 0, 0.2f), new Vector3(0.9f, 0.6f, 1f));
            _damageFlash.gameObject.SetActive(false);
        }

        public void ApplySettings() => _audio.ApplyVolume();

        public void PlayUi(Sfx s) => _audio.PlayPlayer(s, 0.6f);

        // ================================================================== démarrage
        public void BeginMatch(RoomModel room, PlayAreaGrid grid, SpawnPlanner planner, Difficulty difficulty)
        {
            Prepare(room, grid, planner, difficulty);
            Tutorial = null;
            StartWave(1);
            HomeShootLog.Info("Game", $"Partie : {difficulty}, {planner.Style}, ennemis max (pièce) {planner.MaxConcurrentEnemies()}, portails {planner.PortalSpots.Count}, robots au sol {(planner.GroundSpawnAvailable ? "oui" : "non (drones)")}");
        }

        public void BeginTutorial(RoomModel room, PlayAreaGrid grid, SpawnPlanner planner)
        {
            Prepare(room, grid, planner, Difficulty.Easy);
            Health.Invincible = true;
            Tutorial = new TutorialScript();
            Tutorial.StepChanged += OnTutorialStep;
            Phase = SessionPhase.Tutorial;
            SpawnTargets();
            HomeShootLog.Info("Game", "Tutoriel démarré");
        }

        void Prepare(RoomModel room, PlayAreaGrid grid, SpawnPlanner planner, Difficulty difficulty)
        {
            Cleanup();
            var diff = DifficultyProfile.For(difficulty);
            _ctx = new CombatContext
            {
                Room = room, Grid = grid, Planner = planner, Rig = _rig, Audio = _audio, Fx = _fx,
                Projectiles = _projectiles, Difficulty = diff,
            };
            _fx.SetFloor(room.FloorY);
            Health = new PlayerHealth(diff.PlayerHealth);
            Score = new ScoreKeeper(diff.ScoreMul);
            NewRecord = false;
            StartedAt = Time.time;
            _blaster.ResetState();
            _blaster.SetVisible(true);
            _wrist.gameObject.SetActive(true);
            _audio.ApplyVolume();
        }

        /// <summary>Retire tout (fin de partie, retour au menu, changement de pièce).</summary>
        public void Cleanup()
        {
            DespawnAll(false);
            foreach (var p in _pending) ReleaseMarker(p);
            _pending.Clear();
            foreach (var (t, _) in _closingPortals) { t.gameObject.SetActive(false); _portalMarkers.Push(t); }
            _closingPortals.Clear();
            foreach (var t in _targets) if (t != null) Destroy(t.gameObject);
            _targets.Clear();
            _projectiles.ClearAll();
            _fx.ClearAll();
            if (_announce != null) Destroy(_announce);
            _blaster.SetVisible(false);
            _wrist.gameObject.SetActive(false);
            _damageFlash.gameObject.SetActive(false);
            Phase = SessionPhase.Idle;
            Tutorial = null;
        }

        // ================================================================== boucle (appelée par GameFlow)
        public void Tick(PlayerButtons b)
        {
            float dt = Time.deltaTime;
            _blaster.Tick(dt, b.FireHeld);
            if (_damageFlashTimer > 0f)
            {
                _damageFlashTimer -= dt;
                if (_damageFlashTimer <= 0f) _damageFlash.gameObject.SetActive(false);
            }
            UpdateAnnounce(dt);
            UpdatePortals(dt);
            UpdatePending(dt);
            Score.Tick(Time.time);

            switch (Phase)
            {
                case SessionPhase.Announce:
                    _phaseTimer -= dt;
                    if (_phaseTimer <= 0f) Phase = SessionPhase.Fighting;
                    break;
                case SessionPhase.Fighting:
                    UpdateSpawning(dt);
                    if (_orderIndex >= _order.Length && _pending.Count == 0 && AliveCount() == 0) WaveCleared();
                    break;
                case SessionPhase.Cleared:
                    _phaseTimer -= dt;
                    if (_phaseTimer <= 0f) StartWave(_wave.Number + 1);
                    break;
            }
            UpdateWrist();
        }

        // ================================================================== vagues
        void StartWave(int n)
        {
            _wave = WavePlan.Build(n, _ctx.Difficulty, _ctx.Planner.MaxConcurrentEnemies(), _ctx.Planner.PortalSpots.Count, _ctx.Planner.GroundSpawnAvailable);
            _order = WavePlan.SpawnOrder(_wave, _seed++);
            _orderIndex = 0;
            _spawnTimer = 0.5f;
            _ctx.FireCooldown = _wave.FireCooldown;
            _hitsAtWaveStart = Health.HitsTaken;
            Phase = SessionPhase.Announce;
            _phaseTimer = AnnounceSeconds;
            Announce(n == WavePlan.TotalWaves ? $"Dernière vague !" : $"Vague {n} / {WavePlan.TotalWaves}", new Color(1f, 0.85f, 0.3f));
            _audio.PlayPlayer(Sfx.WaveStart, 0.6f);
            HomeShootLog.Info("Game", $"Vague {n} : robots {_wave.Robots}, portails {_wave.PortalRobots}, drones {_wave.Drones}, simultanés {_wave.MaxConcurrent}");
        }

        void WaveCleared()
        {
            bool noDamage = Health.HitsTaken == _hitsAtWaveStart;
            int pts = Score.RegisterWaveCleared(_wave.Number, noDamage);
            _projectiles.ClearAll();
            if (_wave.Number >= WavePlan.TotalWaves)
            {
                Score.RegisterVictory(Health.Current);
                Finish(true);
                return;
            }
            Health.Heal(1);
            Phase = SessionPhase.Cleared;
            _phaseTimer = RestSeconds;
            Announce($"Vague terminée  +{pts}" + (noDamage ? "\nSans dégâts !" : ""), new Color(0.4f, 1f, 0.5f));
            _audio.PlayPlayer(Sfx.WaveCleared, 0.6f);
        }

        void Finish(bool victory)
        {
            Phase = victory ? SessionPhase.Victory : SessionPhase.Defeat;
            NewRecord = GameSettings.SubmitScore(_ctx.Difficulty.Level, Score.Score);
            _audio.PlayPlayer(victory ? Sfx.Victory : Sfx.Defeat, 0.7f);
            HomeShootLog.Info("Game", $"Fin : {(victory ? "victoire" : "défaite")}, vague {_wave.Number}, score {Score.Score}, précision {Score.Accuracy:P0}, durée {Time.time - StartedAt:0} s");
            DespawnAll(true);
            foreach (var p in _pending) ReleaseMarker(p);
            _pending.Clear();
            _projectiles.ClearAll();
            _blaster.SetVisible(false);
            Finished?.Invoke(victory);
        }

        /// <summary>
        /// Retire les ennemis encore présents et les rend au pool. Sans ce retour, chaque « Recommencer » ou
        /// « Rejouer » créait de nouveaux objets et laissait les anciens inactifs dans la scène.
        /// </summary>
        void DespawnAll(bool explode)
        {
            if (_ctx == null) return;
            foreach (var e in _ctx.Enemies)
            {
                if (e == null) continue;
                if (explode && e.Alive) _fx.Explosion(e.transform.position + Vector3.up * 0.4f, 6);
                e.Despawn();
                ReturnToPool(e);
            }
            _ctx.Enemies.Clear();
        }

        void ReturnToPool(EnemyBase e)
        {
            if (e is RobotEnemy r) { if (!_robotPool.Contains(r)) _robotPool.Push(r); }
            else if (e is DroneEnemy d) { if (!_dronePool.Contains(d)) _dronePool.Push(d); }
        }

        /// <summary>Nombre total d'ennemis créés (pool compris) : sert aux tests de non-fuite.</summary>
        public int CreatedEnemies { get; private set; }

        int AliveCount()
        {
            int n = 0;
            foreach (var e in _ctx.Enemies) if (e.Alive) n++;
            return n;
        }

        void UpdateSpawning(float dt)
        {
            _spawnTimer -= dt;
            if (_orderIndex >= _order.Length || _spawnTimer > 0f) return;
            if (AliveCount() + _pending.Count >= _wave.MaxConcurrent) return;
            if (TryQueueSpawn(_order[_orderIndex]))
            {
                _orderIndex++;
                _spawnTimer = _wave.SpawnInterval;
            }
            else _spawnTimer = 0.5f; // pas de place libre pour l'instant : on réessaie
        }

        List<Vector2> OccupiedFloor()
        {
            var list = new List<Vector2>();
            foreach (var e in _ctx.Enemies) if (e.Alive) list.Add(Geometry2D.XZ(e.transform.position));
            foreach (var p in _pending) list.Add(Geometry2D.XZ(p.Position));
            return list;
        }

        bool TryQueueSpawn(EnemyKind kind)
        {
            var player = _ctx.PlayerFloor;
            var others = OccupiedFloor();
            var spawn = new PendingSpawn { Kind = kind };
            if (kind == EnemyKind.PortalRobot && _ctx.Planner.TryPortalSpot(player, out var spot))
            {
                spawn.Portal = spot;
                spawn.Position = Geometry2D.ToWorld(spot.FloorExit, _ctx.FloorY);
                spawn.Timer = PortalTelegraph;
                spawn.Marker = GetPortalMarker();
                spawn.Marker.position = spot.Position + spot.Normal * 0.03f; // devant le mur (et devant son occulteur)
                spawn.Marker.rotation = Quaternion.LookRotation(spot.Normal, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);
                _audio.PlayAt(Sfx.Portal, spot.Position);
            }
            else if (kind == EnemyKind.Drone)
            {
                if (!_ctx.Planner.TryAirSpawn(player, others, out var air)) return false;
                spawn.Position = air;
                spawn.Timer = SpawnTelegraph;
                _fx.Flash(air, 0.35f, SpawnTelegraph);
                _audio.PlayAt(Sfx.Spawn, air, 0.7f);
            }
            else
            {
                if (kind == EnemyKind.PortalRobot) spawn.Kind = EnemyKind.Robot; // pas de mur utilisable : apparition au sol
                if (!_ctx.Planner.TryGroundSpawn(player, others, 0.7f, out var g))
                {
                    // pièce trop encombrée pour un robot (ex. robot d'entraînement) : un drone le remplace
                    return !_ctx.Planner.GroundSpawnAvailable && TryQueueSpawn(EnemyKind.Drone);
                }
                spawn.Position = Geometry2D.ToWorld(g, _ctx.FloorY);
                spawn.Timer = SpawnTelegraph;
                spawn.Marker = GetRingMarker();
                spawn.Marker.position = spawn.Position + Vector3.up * 0.015f;
                _audio.PlayAt(Sfx.Spawn, spawn.Position, 0.7f);
            }
            _pending.Add(spawn);
            return true;
        }

        void UpdatePending(float dt)
        {
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                var p = _pending[i];
                p.Timer -= dt;
                if (p.Marker != null)
                {
                    float k = 1f - Mathf.Clamp01(p.Timer / (p.Kind == EnemyKind.PortalRobot ? PortalTelegraph : SpawnTelegraph));
                    p.Marker.localScale = p.Kind == EnemyKind.PortalRobot
                        ? new Vector3(SpawnPlanner.PortalWidth * k, 0.02f, SpawnPlanner.PortalHeight * k)
                        : Vector3.one * Mathf.Lerp(1.4f, 0.6f, k);
                }
                if (p.Timer > 0f) { _pending[i] = p; continue; }
                _pending.RemoveAt(i);
                SpawnEnemy(p.Kind, p.Position);
                if (p.Kind == EnemyKind.PortalRobot && p.Marker != null) _closingPortals.Add((p.Marker, 1.2f));
                else ReleaseMarker(p);
            }
        }

        void UpdatePortals(float dt)
        {
            for (int i = _closingPortals.Count - 1; i >= 0; i--)
            {
                var (t, timer) = _closingPortals[i];
                timer -= dt;
                float k = Mathf.Clamp01(timer / 1.2f);
                t.localScale = new Vector3(SpawnPlanner.PortalWidth * k, 0.02f, SpawnPlanner.PortalHeight * k);
                if (timer <= 0f)
                {
                    t.gameObject.SetActive(false);
                    _portalMarkers.Push(t);
                    _closingPortals.RemoveAt(i);
                }
                else _closingPortals[i] = (t, timer);
            }
        }

        EnemyBase SpawnEnemy(EnemyKind kind, Vector3 pos)
        {
            EnemyBase e;
            int health;
            if (kind == EnemyKind.Drone)
            {
                e = _dronePool.Count > 0 ? _dronePool.Pop() : NewEnemy<DroneEnemy>("Drone");
                health = _wave.DroneHealth;
            }
            else
            {
                e = _robotPool.Count > 0 ? _robotPool.Pop() : NewEnemy<RobotEnemy>("Robot");
                health = IsTutorial ? 3 : _wave.RobotHealth;
            }
            e.Spawn(_ctx, pos, health);
            _ctx.Enemies.Add(e);
            return e;
        }

        T NewEnemy<T>(string name) where T : EnemyBase
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var e = go.AddComponent<T>();
            e.Died += OnEnemyDied;
            CreatedEnemies++;
            return e;
        }

        void OnEnemyDied(EnemyBase e)
        {
            _ctx.Enemies.Remove(e);
            ReturnToPool(e);
            if (GameSettings.Haptics) _rig.Haptic(0.5f, 0.08f);
            if (IsTutorial) { Tutorial.TrainingRobotDestroyed(); return; }
            Score.RegisterKill(e.Kind, Time.time);
        }

        void OnPlayerHit()
        {
            if (Phase == SessionPhase.Victory || Phase == SessionPhase.Defeat || Phase == SessionPhase.Idle) return;
            if (!Health.Hit(1, Time.time)) return;
            _audio.PlayPlayer(Sfx.PlayerHurt, 0.8f);
            if (GameSettings.Haptics) _rig.Haptic(0.9f, 0.2f);
            _damageFlash.gameObject.SetActive(true);
            _damageFlashTimer = 0.15f;
            if (Health.IsDead) Finish(false);
        }

        // ================================================================== tutoriel
        void SpawnTargets()
        {
            var head = _rig.Head;
            var fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();
            float baseYaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
            int placed = 0;
            for (int attempt = 0; attempt < 60 && placed < TutorialScript.TargetCount; attempt++)
            {
                float yaw = baseYaw + (placed - 1) * 30f + UnityEngine.Random.Range(-10f, 10f) + (attempt > 20 ? UnityEngine.Random.Range(-120f, 120f) : 0f);
                float dist = UnityEngine.Random.Range(1.6f, 2.4f);
                var flat = Geometry2D.RotateYaw(new Vector2(0f, dist), yaw);
                var p = new Vector3(head.position.x + flat.x, _ctx.FloorY + UnityEngine.Random.Range(1.1f, 1.6f), head.position.z + flat.y);
                if (!_ctx.Planner.IsValidAirPosition(p) && attempt < 50) continue;
                var t = TrainingTarget.Create(transform, p, _fx, _audio);
                t.Destroyed += OnTargetDestroyed;
                _targets.Add(t);
                placed++;
            }
        }

        void OnTargetDestroyed(TrainingTarget t)
        {
            _targets.Remove(t);
            Tutorial?.TargetDestroyed();
        }

        void OnTutorialStep(TutorialStep s)
        {
            _audio.PlayPlayer(Sfx.WaveCleared, 0.5f);
            if (s == TutorialStep.DefeatTrainingRobot)
            {
                _wave = WavePlan.Build(1, _ctx.Difficulty, 1, 0, _ctx.Planner.GroundSpawnAvailable);
                _ctx.FireCooldown = 3.2f;
                if (!TryQueueSpawn(EnemyKind.Robot))
                {
                    HomeShootLog.Warn("Game", "Aucun point d'apparition pour le robot d'entraînement : étape sautée");
                    Tutorial.TrainingRobotDestroyed();
                }
            }
            TutorialStepChanged?.Invoke(s);
        }

        public void NotifyPauseOpened() => Tutorial?.PauseOpened();
        public void NotifyResumed() => Tutorial?.Resumed();

        // ================================================================== affichage
        void Announce(string text, Color color)
        {
            if (_announce != null) Destroy(_announce);
            var head = _rig.Head;
            var fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            var pos = head.position + fwd.normalized * 2.2f + Vector3.up * 0.25f;
            _announce = WorldText.Create(transform, pos, text, color, 0.02f, 64);
            _announce.AddComponent<FaceCamera>();
            _announceTimer = 2.2f;
        }

        void UpdateAnnounce(float dt)
        {
            if (_announce == null) return;
            _announceTimer -= dt;
            if (_announceTimer <= 0f) { Destroy(_announce); _announce = null; }
        }

        void UpdateWrist()
        {
            if (!_wrist.gameObject.activeSelf) return;
            string hp = new string('#', Health.Current) + new string('-', Health.Max - Health.Current);
            string combo = Score.Combo > 1 ? $"  x{Score.Combo}" : "";
            string wave = IsTutorial ? "Tutoriel" : $"Vague {_wave.Number}/{WavePlan.TotalWaves}  ennemis {AliveCount() + _pending.Count + (_order != null ? _order.Length - _orderIndex : 0)}";
            _wrist.text = $"Vie [{hp}]\nScore {Score.Score}{combo}\n{wave}" + (_blaster.Heat.Overheated ? "\n<color=#FF4040>SURCHAUFFE</color>" : "");
        }

        Transform GetRingMarker()
        {
            if (_ringMarkers.Count > 0) { var t = _ringMarkers.Pop(); t.gameObject.SetActive(true); return t; }
            var go = new GameObject("SpawnRing");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = MeshUtil.Ring(0.35f, 0.05f, 32, Color.white);
            go.AddComponent<MeshRenderer>().sharedMaterial = VisualPalette.Resolve(Mat.SpawnRing);
            return go.transform;
        }

        Transform GetPortalMarker()
        {
            if (_portalMarkers.Count > 0) { var t = _portalMarkers.Pop(); t.gameObject.SetActive(true); return t; }
            var go = new GameObject("Portal");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = Prims.Mesh(PrimitiveType.Cylinder);
            go.AddComponent<MeshRenderer>().sharedMaterial = VisualPalette.Resolve(Mat.Portal);
            go.transform.localScale = Vector3.zero;
            return go.transform;
        }

        void ReleaseMarker(PendingSpawn p)
        {
            if (p.Marker == null) return;
            p.Marker.gameObject.SetActive(false);
            (p.Kind == EnemyKind.PortalRobot ? _portalMarkers : _ringMarkers).Push(p.Marker);
        }
    }
}
