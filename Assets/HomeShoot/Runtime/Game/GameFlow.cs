// HomeShoot — machine d'états du jeu : configuration de la pièce, zone jouable, menus (et partie : GameFlow.Play.cs).
// Elle ne parle qu'aux abstractions (IPlatform, IRoomDataSource, IPlayerRig) : la simulation et le Quest
// passent exactement par le même parcours.
using System.Collections.Generic;
using System.Text;
using HomeShoot.Core;
using HomeShoot.Diagnostics;
using HomeShoot.PlayArea;
using HomeShoot.Player;
using HomeShoot.Room;
using HomeShoot.Safety;
using HomeShoot.UI;
using UnityEngine;

namespace HomeShoot.Game
{
    public enum FlowState
    {
        Boot,
        Intro,
        PermissionExplain,
        PermissionPending,
        Loading,
        NoRoomData,
        SpaceSetupRunning,
        LoadFailed,
        RoomReview,
        ArenaSetup,
        PlayAreaSetup,
        MainMenu,
        Options,
        Tutorial,
        Playing,
        Paused,
        GameOver,
    }

    public sealed partial class GameFlow : MonoBehaviour
    {
        HomeShootBootstrap _boot;
        IPlatform _platform;
        IPlayerRig _rig;
        readonly SafetyMonitor _safety = new SafetyMonitor();

        FloatingPanel _panel;
        PerfHud _perf;
        RoomGeometryBuilder _geometry;
        PlayAreaVisualizer _areaVis;
        Transform _floorCursor;

        RoomModel _room;
        PlayAreaGrid _grid;
        SpawnPlanner _planner;
        PlayAreaReport _report;
        readonly List<ForbiddenZone> _zones = new List<ForbiddenZone>();
        PlayStyle _style;
        float _zoneRadius = 0.5f;

        // arène manuelle
        Vector2 _arenaCenter;
        float _arenaYaw;
        float _arenaW = 3f, _arenaD = 3f;

        Menu _menu;
        string _menuTitle = "", _menuHeader = "";
        string _message = "";
        string _pendingNotice = "";
        bool _wasSafetyPaused;
        bool _safetyDirty = true;
        int _loadToken;

        public FlowState State { get; private set; } = FlowState.Boot;
        public RoomModel Room => _room;
        public PlayAreaGrid Grid => _grid;
        public SpawnPlanner Planner => _planner;
        public SafetyMonitor Safety => _safety;

        public void Init(HomeShootBootstrap boot, IPlatform platform)
        {
            _boot = boot;
            _platform = platform;
            _rig = platform.Rig;
            _platform.ApplyDisplaySettings(GameSettings.RefreshRateHz);
            _safety.Attach(platform.SafetySignals);
            _safety.Changed += () => _safetyDirty = true;
            platform.RoomSource.RoomLost += OnRoomLost;
            platform.RoomSource.RoomChanged += OnRoomChanged;

            _panel = FloatingPanel.Create();
            _geometry = RoomGeometryBuilder.Create(transform);
            _areaVis = PlayAreaVisualizer.Create(transform);
            _areaVis.Hide();
            _floorCursor = CreateFloorCursor();
            _perf = PerfHud.Create(transform, _rig.OffHand);
            InitPlay();
            Go(FlowState.Intro);
        }

        void OnApplicationPause(bool paused) => _safety.Set(SafetyReason.AppPaused, paused);

        // ================================================================== boucle
        void Update()
        {
            if (_platform == null) return;
            _platform.Tick();
            var b = _rig.Read();
            if (b.ToggleHud) _perf.Toggle();

            UpdatePlayAreaExit();

            // Hors partie (menus, configuration, boîte de dialogue système de l'autorisation ou de la configuration de
            // l'espace), la perte de focus est attendue : on reprend seul dès que tous les incidents ont disparu.
            // En partie, la reprise reste une action du joueur.
            if (_safety.CanResume && !IsActiveGameplay(State)) _safety.TryResume();

            if (_safety.IsPaused)
            {
                Time.timeScale = 0f;
                AudioListener.pause = true;
                if (!_wasSafetyPaused || _safetyDirty) ShowSafetyPause();
                _wasSafetyPaused = true;
                _safetyDirty = false;
                if (b.Confirm)
                {
                    if (_safety.CanResume) _safety.TryResume();
                    else if (_safety.OnlyRoomDataLost()) { _safety.Reset(); Go(FlowState.Loading); }
                }
                return;
            }
            if (_wasSafetyPaused)
            {
                _wasSafetyPaused = false;
                AudioListener.pause = false;
                // Le temps ne reprend que si l'état le permet : le menu pause et ses sous-états restent figés.
                Time.timeScale = State == FlowState.Paused ? 0f : 1f;
                if (IsActiveGameplay(State)) Go(FlowState.Paused); // reprise volontaire, par le menu pause
                else Refresh();
            }

            switch (State)
            {
                case FlowState.Intro:
                    if (b.Confirm) StartRoomAcquisition();
                    break;
                case FlowState.PermissionExplain:
                    if (b.Confirm) RequestPermission();
                    else if (b.Back) Go(FlowState.ArenaSetup);
                    break;
                case FlowState.NoRoomData:
                    if (b.Confirm && _platform.RoomSource.SupportsSpaceSetup) RunSpaceSetup();
                    else if (b.Back) Go(FlowState.ArenaSetup);
                    break;
                case FlowState.LoadFailed:
                    if (b.Confirm) Go(FlowState.Loading);
                    else if (b.Back) Go(FlowState.ArenaSetup);
                    break;
                case FlowState.RoomReview:
                    UpdateRoomReview(b);
                    break;
                case FlowState.ArenaSetup:
                    UpdateArenaSetup(b);
                    break;
                case FlowState.PlayAreaSetup:
                    UpdatePlayAreaSetup(b);
                    break;
                case FlowState.MainMenu:
                case FlowState.Options:
                    if (_menu != null && _menu.Handle(b)) RenderMenu();
                    if (State == FlowState.MainMenu && _platform.IsSimulation && SimKeys.Down(SimKey.R)) CycleSimulatedRoom();
                    break;
                default:
                    UpdatePlay(b);
                    break;
            }
        }

        // ================================================================== acquisition de la pièce
        void StartRoomAcquisition()
        {
            var src = _platform.RoomSource;
            if (src.RequiresPermission && !src.IsPermissionGranted()) Go(FlowState.PermissionExplain);
            else Go(FlowState.Loading);
        }

        void RequestPermission()
        {
            Go(FlowState.PermissionPending);
            _platform.RoomSource.RequestPermission(granted =>
            {
                HomeShootLog.Info("Room", "Autorisation données spatiales : " + (granted ? "accordée" : "refusée"));
                if (granted) Go(FlowState.Loading);
                else
                {
                    _message = "Autorisation refusée : le jeu utilisera une arène placée à la main. Vous pourrez l'accorder plus tard dans les paramètres du casque.";
                    Go(FlowState.ArenaSetup);
                }
            });
        }

        async void LoadRoom()
        {
            int token = ++_loadToken;
            var started = Time.realtimeSinceStartup;
            RoomLoadResult r;
            try { r = await _platform.RoomSource.LoadAsync(); }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                r = RoomLoadResult.Fail(RoomLoadStatus.Failed, e.Message);
            }
            if (this == null || token != _loadToken) return;
            HomeShootLog.Info("Room", $"Chargement : {r.Status} en {(Time.realtimeSinceStartup - started) * 1000f:0} ms {r.Detail}");

            switch (r.Status)
            {
                case RoomLoadStatus.Success:
                    _message = string.IsNullOrEmpty(_pendingNotice) ? r.Detail : (_pendingNotice + (string.IsNullOrEmpty(r.Detail) ? "" : "\n" + r.Detail));
                    _pendingNotice = "";
                    SetRoom(r.Room);
                    Go(FlowState.RoomReview);
                    break;
                case RoomLoadStatus.PermissionDenied:
                    Go(FlowState.PermissionExplain);
                    break;
                case RoomLoadStatus.NoRoomData:
                    _message = r.Detail;
                    Go(FlowState.NoRoomData);
                    break;
                default:
                    _message = r.Detail;
                    Go(FlowState.LoadFailed);
                    break;
            }
        }

        async void RunSpaceSetup()
        {
            Go(FlowState.SpaceSetupRunning);
            bool ok = false;
            try { ok = await _platform.RoomSource.RequestSpaceSetupAsync(); }
            catch (System.Exception e) { Debug.LogException(e); }
            if (this == null) return;
            HomeShootLog.Info("Room", "Configuration de l'espace terminée : " + ok);
            Go(FlowState.Loading); // que le joueur ait terminé ou annulé, le chargement dira s'il y a une pièce
        }

        static bool IsActiveGameplay(FlowState s) => s == FlowState.Playing || s == FlowState.Tutorial;

        /// <summary>
        /// Les événements de la source ne concernent que la pièce reconnue en cours d'utilisation. Ils sont ignorés
        /// pendant un chargement ou une configuration de l'espace (notre propre rechargement les déclenche) et en arène
        /// manuelle (la pièce reconnue n'est plus utilisée).
        /// </summary>
        bool RoomEventsApply(string what)
        {
            bool apply = _room != null && _room.Origin != RoomOrigin.ManualArena
                         && State != FlowState.Loading && State != FlowState.SpaceSetupRunning && State != FlowState.PermissionPending;
            if (!apply) HomeShootLog.Info("Room", $"{what} ignoré (état {State}, pièce {(_room == null ? "aucune" : _room.Origin.ToString())})");
            return apply;
        }

        void OnRoomLost()
        {
            if (!RoomEventsApply("Perte des données de la pièce")) return;
            HomeShootLog.Warn("Room", "Données de la pièce perdues");
            _safety.Set(SafetyReason.RoomDataLost, true);
        }

        void OnRoomChanged()
        {
            if (!RoomEventsApply("Changement de pièce")) return;
            HomeShootLog.Info("Room", "La configuration de la pièce a changé");
            _pendingNotice = IsInGame(State)
                ? "La pièce a changé : la partie en cours a été arrêtée. Vérifiez la nouvelle pièce."
                : "La pièce a changé : vérifiez la nouvelle pièce.";
            Go(FlowState.Loading);
        }

        void SetRoom(RoomModel room)
        {
            _room = room;
            _geometry.Build(room);
            _zones.Clear();
            _zones.AddRange(GameSettings.LoadForbiddenZones(room.Fingerprint()));
            _style = GameSettings.PlayStyle;
            RebuildPlayArea();
            if (_platform is SimulationPlatform sim) PlaceSimulatedPlayer(sim.SimRig);
        }

        void PlaceSimulatedPlayer(SimulatedPlayerRig rig)
        {
            var centroid = Vector2.zero;
            foreach (var p in _room.FloorPolygon) centroid += p;
            centroid /= _room.FloorPolygon.Count;
            var g = PlayAreaGrid.Build(_room, null);
            var pos = g.TryNearestWalkable(centroid, 40, out var c) ? g.CellCenter(c) : centroid;
            // Le centre de la case « praticable » peut rester dans la marge de 0,15 m d'un meuble (salon simulé :
            // table basse) : le filtre de déplacement ci-dessous refusait alors tout pas et le joueur était bloqué.
            // On cherche le point le plus proche où l'on peut réellement se tenir.
            if (!CanStandSimulated(pos))
            {
                bool found = false;
                for (float r = 0.1f; r <= 2f && !found; r += 0.1f)
                    for (int i = 0; i < 24 && !found; i++)
                    {
                        float a = i * Mathf.PI * 2f / 24f;
                        var q = pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                        if (CanStandSimulated(q)) { pos = q; found = true; }
                    }
            }
            rig.Teleport(Geometry2D.ToWorld(pos, _room.FloorY), 0f);
            rig.MoveFilter = (from, to) => CanStandSimulated(new Vector2(to.x, to.z)) ? to : from;
        }

        bool CanStandSimulated(Vector2 p2)
        {
            if (!_room.ContainsFloorPoint(p2)) return false;
            if (Geometry2D.DistanceToPolygonEdge(p2, _room.FloorPolygon) < 0.15f) return false;
            return !_room.IsInsideObstacle(new Vector3(p2.x, _room.FloorY + 0.3f, p2.y), 0.15f);
        }

        void CycleSimulatedRoom()
        {
            if (!(_platform.RoomSource is SimulatedRoomSource sim)) return;
            sim.Preset = (SimulatedRoomPreset)(((int)sim.Preset + 1) % 3);
            HomeShootLog.Info("Sim", "Pièce suivante : " + RoomPresets.DisplayName(sim.Preset));
            Go(FlowState.Loading);
        }

        // ================================================================== vérification de la pièce
        void UpdateRoomReview(PlayerButtons b)
        {
            if (b.Confirm)
            {
                if (_room.HasFloor) Go(FlowState.PlayAreaSetup);
            }
            else if (b.Back)
            {
                GameSettings.ShowLabels = !GameSettings.ShowLabels;
                _geometry.SetRenderMode(_platform.ReviewRenderMode, GameSettings.ShowLabels);
            }
            else if (b.AltX && _platform.RoomSource.SupportsSpaceSetup) RunSpaceSetup();
            else if (b.AltY) Go(FlowState.ArenaSetup);
        }

        // ================================================================== arène manuelle (mode simplifié)
        void BeginArenaSetup()
        {
            var head = _rig.Head;
            _arenaCenter = Geometry2D.XZ(head.position);
            var f = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            _arenaYaw = f.sqrMagnitude > 1e-4f ? Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg : 0f;
            PreviewArena();
        }

        void UpdateArenaSetup(PlayerButtons b)
        {
            if (b.Stick.sqrMagnitude > 0.04f)
            {
                _arenaW = Mathf.Clamp(_arenaW + b.Stick.x * Time.unscaledDeltaTime * 0.8f, 1.5f, 6f);
                _arenaD = Mathf.Clamp(_arenaD + b.Stick.y * Time.unscaledDeltaTime * 0.8f, 1.5f, 6f);
                PreviewArena();
                Refresh();
            }
            if (b.AltX) { BeginArenaSetup(); Refresh(); }
            if (b.Confirm)
            {
                _room = _geometry.Room;
                _zones.Clear();
                _style = _arenaW * _arenaD >= PlayAreaValidator.MinRoomScaleArea ? GameSettings.PlayStyle : PlayStyle.Stationary;
                RebuildPlayArea();
                Go(FlowState.PlayAreaSetup);
            }
            else if (b.Back && _room != null && _room.Origin != RoomOrigin.ManualArena)
            {
                _geometry.Build(_room); // on revient à la pièce reconnue
                Go(FlowState.RoomReview);
            }
        }

        void PreviewArena()
        {
            var arena = RoomPresets.ManualArena(_arenaCenter, _arenaYaw, _arenaW, _arenaD, _platform.DefaultFloorY);
            _geometry.Build(arena);
            _geometry.SetRenderMode(_platform.ReviewRenderMode, false);
        }

        // ================================================================== zone jouable
        void RebuildPlayArea()
        {
            if (_room == null || !_room.HasFloor) return;
            _grid = PlayAreaGrid.Build(_room, _zones);
            _planner = new SpawnPlanner(_grid, _room, _style, PlayerFloorPos());
            _report = PlayAreaValidator.Validate(_room, _grid, _planner, PlayerFloorPos());
        }

        Vector2 PlayerFloorPos() => Geometry2D.XZ(_rig.Head.position);

        void UpdatePlayAreaSetup(PlayerButtons b)
        {
            // Visée du sol avec la main : curseur + ajout de zone interdite à la gâchette.
            var aim = _rig.AimHand;
            bool hitFloor = RaycastFloor(new Ray(aim.position, aim.forward), out var hit);
            _floorCursor.gameObject.SetActive(hitFloor);
            if (hitFloor)
            {
                _floorCursor.position = hit + Vector3.up * 0.02f;
                _floorCursor.localScale = Vector3.one * (_zoneRadius / 0.5f);
            }

            bool changed = false;
            if (b.FireDown && hitFloor)
            {
                _zones.Add(new ForbiddenZone(Geometry2D.XZ(hit), _zoneRadius));
                HomeShootLog.Info("PlayArea", $"Zone interdite ajoutée (total {_zones.Count})");
                changed = true;
            }
            else if (b.Back && _zones.Count > 0)
            {
                _zones.RemoveAt(_zones.Count - 1);
                changed = true;
            }
            else if (b.AltX)
            {
                _zoneRadius = _zoneRadius < 0.4f ? 0.5f : _zoneRadius < 0.7f ? 0.8f : 0.3f;
                changed = true;
            }
            else if (b.AltY)
            {
                _style = _style == PlayStyle.RoomScale ? PlayStyle.Stationary : PlayStyle.RoomScale;
                changed = true;
            }
            else if (b.Confirm)
            {
                RebuildPlayArea(); // l'ancre « sur place » = position actuelle du joueur
                if (_report.CanPlay)
                {
                    GameSettings.PlayStyle = _style;
                    if (_room.Origin != RoomOrigin.ManualArena) GameSettings.SaveForbiddenZones(_room.Fingerprint(), _zones);
                    HomeShootLog.Info("PlayArea", $"Zone validée : {_style}, praticable {_report.WalkableArea:0.0} m², apparition {_report.SpawnArea:0.0} m², portails {_report.PortalSpots}, ennemis max {_report.MaxEnemies}");
                    Go(FlowState.MainMenu);
                    return;
                }
                changed = true;
            }
            if (changed)
            {
                RebuildPlayArea();
                _areaVis.Show(_grid, _planner, _zones);
                Refresh();
            }
        }

        bool RaycastFloor(Ray ray, out Vector3 point)
        {
            point = default;
            var hits = Physics.RaycastAll(ray, 10f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            bool found = false;
            foreach (var h in hits)
            {
                var s = h.collider.GetComponent<RoomSurface>();
                if (s == null) continue;
                if (h.distance < best)
                {
                    best = h.distance;
                    found = s.Kind == SurfaceKind.Floor;
                    point = h.point;
                }
            }
            if (!found && _room != null)
            {
                // arène manuelle : pas de collider de mur, on intersecte le plan du sol
                var plane = new Plane(Vector3.up, new Vector3(0, _room.FloorY, 0));
                if (plane.Raycast(ray, out float d) && d < 10f)
                {
                    point = ray.GetPoint(d);
                    found = _room.ContainsFloorPoint(Geometry2D.XZ(point)) && d < best;
                }
            }
            return found;
        }

        Transform CreateFloorCursor()
        {
            var go = new GameObject("FloorCursor");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = MeshUtil.Ring(0.5f, 0.04f, 40, new Color(1f, 0.3f, 0.3f, 0.9f));
            go.AddComponent<MeshRenderer>().sharedMaterial = VisualPalette.Resolve(Mat.GridCells);
            go.SetActive(false);
            return go.transform;
        }

        /// <summary>Sortie de zone pendant la partie : pause automatique tant que le joueur n'est pas revenu.</summary>
        void UpdatePlayAreaExit()
        {
            bool playing = State == FlowState.Playing || State == FlowState.Tutorial;
            bool outside = false;
            if (playing && _grid != null)
            {
                var p = PlayerFloorPos();
                if (_style == PlayStyle.Stationary) outside = (p - _planner.Anchor).magnitude > SpawnPlanner.StationaryRadius + 0.35f;
                else outside = !_grid.IsWalkable(_grid.WorldToCell(p));
            }
            _safety.Set(SafetyReason.OutsidePlayArea, outside);
        }

        // ================================================================== écrans
        void Go(FlowState next)
        {
            var prev = State;
            State = next;
            if (prev != next) HomeShootLog.Info("Flow", $"{prev} -> {next}");
            _floorCursor.gameObject.SetActive(false);
            if (next != FlowState.PlayAreaSetup) _areaVis.Hide();
            OnEnterState(next, prev);
            Refresh();
        }

        void OnEnterState(FlowState s, FlowState prev)
        {
            switch (s)
            {
                case FlowState.Loading:
                    _geometry.Clear();
                    LoadRoom();
                    break;
                case FlowState.RoomReview:
                    _geometry.SetRenderMode(_platform.ReviewRenderMode, GameSettings.ShowLabels);
                    break;
                case FlowState.ArenaSetup:
                    BeginArenaSetup();
                    break;
                case FlowState.PlayAreaSetup:
                    _geometry.SetRenderMode(_platform.ReviewRenderMode, false);
                    RebuildPlayArea();
                    _areaVis.Show(_grid, _planner, _zones);
                    break;
                case FlowState.MainMenu:
                    _geometry.SetRenderMode(_platform.ReviewRenderMode, false);
                    BuildMainMenu();
                    break;
                case FlowState.Options:
                    BuildOptionsMenu();
                    break;
            }
            OnEnterPlayState(s, prev);
        }

        string H(PlayerButton b, string action) => _rig.Hint(b, action);

        void Refresh()
        {
            switch (State)
            {
                case FlowState.Intro:
                    _panel.Show("Home Shoot",
                        "Votre pièce devient le terrain de jeu : des robots et des drones apparaissent autour de vous.\n\n" +
                        "Le jeu lit la configuration de l'espace enregistrée par le casque (sol, murs, meubles déclarés). " +
                        "Ces données restent sur l'appareil : aucune image ni cartographie n'est envoyée.\n\n" +
                        "Dégagez la zone et gardez la limite de sécurité du casque activée." + SimHelp(),
                        H(PlayerButton.Confirm, "Continuer"));
                    break;
                case FlowState.PermissionExplain:
                    _panel.Show("Autorisation « données spatiales »",
                        "Le casque va demander l'accès aux données spatiales.\n\n" +
                        "Elles servent à placer les ennemis sur le sol et les murs, à éviter les meubles et à vous " +
                        "laisser vous abriter derrière eux. Sans elles : arène placée à la main.",
                        H(PlayerButton.Confirm, "Autoriser") + "    " + H(PlayerButton.Back, "Arène manuelle"));
                    break;
                case FlowState.PermissionPending:
                    _panel.Show("Autorisation", "Répondez à la fenêtre du système…", "");
                    break;
                case FlowState.Loading:
                    _panel.Show("Chargement de la pièce…", _platform.RoomSource.DisplayName, "");
                    break;
                case FlowState.NoRoomData:
                    _panel.Show("Aucune pièce configurée",
                        "Le casque n'a pas de configuration de l'espace pour cette pièce.\n\n" +
                        "Le système va vous guider pour scanner la pièce et vérifier murs et meubles, puis vous reviendrez ici.\n\n" + _message,
                        (_platform.RoomSource.SupportsSpaceSetup ? H(PlayerButton.Confirm, "Configurer l'espace") + "    " : "") + H(PlayerButton.Back, "Arène manuelle"));
                    break;
                case FlowState.SpaceSetupRunning:
                    _panel.Show("Configuration de l'espace", "Terminez la configuration dans l'écran du système…", "");
                    break;
                case FlowState.LoadFailed:
                    _panel.Show("Chargement impossible", _message, H(PlayerButton.Confirm, "Réessayer") + "    " + H(PlayerButton.Back, "Arène manuelle"));
                    break;
                case FlowState.RoomReview:
                    RefreshRoomReview();
                    break;
                case FlowState.ArenaSetup:
                    _panel.Show("Arène manuelle",
                        (string.IsNullOrEmpty(_message) ? "" : _message + "\n\n") +
                        $"Une arène rectangulaire est placée autour de vous : {_arenaW:0.0} × {_arenaD:0.0} m.\n" +
                        "Vérifiez qu'elle ne contient aucun obstacle réel : le jeu ne peut pas les voir dans ce mode.\n\n" +
                        "Joystick / flèches : largeur et profondeur.",
                        H(PlayerButton.Confirm, "Valider") + "  " + H(PlayerButton.AltX, "Recentrer sur moi"));
                    break;
                case FlowState.PlayAreaSetup:
                    RefreshPlayAreaSetup();
                    break;
                case FlowState.MainMenu:
                case FlowState.Options:
                    RenderMenu();
                    break;
                default:
                    RefreshPlay();
                    break;
            }
        }

        void RefreshRoomReview()
        {
            var sb = new StringBuilder();
            sb.AppendLine(_room.BuildSummary());
            sb.AppendLine("<color=#7CFC7C>sol</color>  <color=#6FA8FF>murs</color>  <color=#FFA040>meubles</color>  <color=#FF60FF>à confirmer</color>  <color=#FF6060>portes/fenêtres</color>");
            foreach (var w in _room.BuildWarnings()) sb.AppendLine("! " + w);
            if (!string.IsNullOrEmpty(_message)) sb.AppendLine(_message);
            sb.Append("Les formes correspondent-elles à la réalité ? Les objets non déclarés, personnes et animaux ne sont PAS détectés.");
            string footer = H(PlayerButton.Confirm, "Continuer") + "  " + H(PlayerButton.Back, "Étiquettes") + "\n" +
                            (_platform.RoomSource.SupportsSpaceSetup ? H(PlayerButton.AltX, "Refaire la config.") + "  " : "") +
                            H(PlayerButton.AltY, "Arène manuelle");
            _panel.Show("Pièce reconnue", sb.ToString(), footer);
        }

        void RefreshPlayAreaSetup()
        {
            var body = new StringBuilder();
            body.AppendLine($"Mode : <b>{(_style == PlayStyle.Stationary ? "sur place" : "déplacements dans la pièce")}</b>   Zones interdites : {_zones.Count} (rayon {_zoneRadius:0.0} m)");
            body.AppendLine("Visez le sol et appuyez sur " + _rig.Label(PlayerButton.Fire) + " pour interdire une zone (escalier, objet fragile, passage…).");
            body.AppendLine(_report != null ? _report.ToText() : "");
            string footer = H(PlayerButton.Confirm, "Valider la zone") + "  " + H(PlayerButton.Back, "Retirer la dernière") + "\n" +
                            H(PlayerButton.AltX, "Taille de zone") + "  " + H(PlayerButton.AltY, "Sur place / pièce");
            _panel.Show("Zone de jeu", body.ToString(), footer);
        }

        void ShowSafetyPause()
        {
            string footer = _safety.CanResume ? H(PlayerButton.Confirm, "Reprendre") : _safety.OnlyRoomDataLost() ? H(PlayerButton.Confirm, "Recharger la pièce") : "";
            _panel.Show("Pause de sécurité", _safety.Describe(), footer);
            _panel.SnapInFront();
        }

        string SimHelp()
        {
            if (!_platform.IsSimulation) return "";
            return "\n\n<color=#9FE8FF>Simulation : ZQSD/WASD marcher, clic droit + souris regarder, clic gauche tirer, C s'accroupir, " +
                   "Entrée = A, Retour arr. = B, X/Y, Échap = menu/pause, F1 = HUD perf. Incidents : T suivi, H casque, F menu système, L pièce perdue. R (menu) : pièce suivante.</color>";
        }

        // ================================================================== menus
        void ShowMenu(string title, string header, Menu menu)
        {
            _menuTitle = title;
            _menuHeader = header;
            _menu = menu;
            RenderMenu();
        }

        void RenderMenu()
        {
            if (_menu == null) return;
            _panel.Show(_menuTitle, (string.IsNullOrEmpty(_menuHeader) ? "" : _menuHeader + "\n\n") + _menu.Render(),
                "haut/bas : choisir   gauche/droite : régler   " + H(PlayerButton.Confirm, "OK"));
        }

        void BuildOptionsMenu()
        {
            var m = new Menu { OnBack = () => Go(FlowState.MainMenu) };
            m.Add(MenuItem.Option("Volume", () => $"{Mathf.RoundToInt(GameSettings.Volume * 100)} %", d => { GameSettings.Volume += d * 0.1f; _session.ApplySettings(); }));
            m.Add(MenuItem.Option("Laser de visée", () => OnOff(GameSettings.AimLaser), d => GameSettings.AimLaser = !GameSettings.AimLaser));
            m.Add(MenuItem.Option("Gaucher (arme à gauche)", () => OnOff(GameSettings.LeftHanded), d =>
            {
                GameSettings.LeftHanded = !GameSettings.LeftHanded;
                _rig.ApplyHandedness(); // l'arme et le HUD de poignet changent de main tout de suite
            }));
            m.Add(MenuItem.Option("Vibrations", () => OnOff(GameSettings.Haptics), d => GameSettings.Haptics = !GameSettings.Haptics));
            m.Add(new MenuItem
            {
                Label = "Occultation par la profondeur",
                Value = () => _platform.DepthOcclusionAvailable ? OnOff(GameSettings.DepthOcclusion) : "indisponible",
                OnChange = d => { GameSettings.DepthOcclusion = !GameSettings.DepthOcclusion; _platform.SetDepthOcclusion(GameSettings.DepthOcclusion); },
                Enabled = () => _platform.DepthOcclusionAvailable,
            });
            m.Add(MenuItem.Option("Fréquence d'affichage", () => $"{GameSettings.RefreshRateHz:0} Hz", d =>
            {
                GameSettings.RefreshRateHz = Mathf.Approximately(GameSettings.RefreshRateHz, 72f) ? 90f : 72f;
                _platform.ApplyDisplaySettings(GameSettings.RefreshRateHz);
            }));
            m.Add(MenuItem.Option("Diagnostic de performances", () => OnOff(GameSettings.ShowPerfHud), d => _perf.Toggle()));
            m.Add(MenuItem.Action("Revoir le tutoriel au prochain lancement", () => { GameSettings.TutorialDone = false; RenderMenu(); }));
            m.Add(MenuItem.Action("Retour", () => Go(FlowState.MainMenu)));
            ShowMenu("Options", "", m);
        }

        static string OnOff(bool v) => v ? "oui" : "non";
    }
}
