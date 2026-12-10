// HomeShoot — partie de la machine d'états consacrée au jeu : menu principal, tutoriel, partie,
// pause / reprise / redémarrage, fin de partie. Le combat lui-même est dans Gameplay/GameSession.
using HomeShoot.Core;
using HomeShoot.Gameplay;
using HomeShoot.PlayArea;
using HomeShoot.Player;
using HomeShoot.UI;
using UnityEngine;

namespace HomeShoot.Game
{
    public sealed partial class GameFlow
    {
        GameSession _session;
        FlowState _pausedFrom = FlowState.Playing;
        bool _lastVictory;
        string _menuNotice = "";

        // Journal de performances pendant la partie (sans données personnelles) : utile pour les essais sur casque.
        const float PerfLogPeriod = 30f;
        float _perfAccum, _perfWorst;
        int _perfFrames, _perfSlow;

        public GameSession Session => _session;

        void InitPlay()
        {
            _session = GameSession.Create(transform, _rig);
            _session.Finished += victory =>
            {
                _lastVictory = victory;
                Go(FlowState.GameOver);
            };
            _session.TutorialStepChanged += step =>
            {
                if (State == FlowState.Tutorial) Refresh();
            };
        }

        static bool IsInGame(FlowState s) => s == FlowState.Playing || s == FlowState.Tutorial || s == FlowState.Paused || s == FlowState.GameOver;

        // ================================================================== menu principal
        void BuildMainMenu()
        {
            var m = new Menu();
            m.Add(new MenuItem { Label = "Jouer", OnSelect = StartMatch, Enabled = () => _report != null && _report.CanPlay });
            m.Add(MenuItem.Action(GameSettings.TutorialDone ? "Tutoriel" : "Tutoriel (conseillé, 2 min)", StartTutorial));
            m.Add(MenuItem.Option("Difficulté", () => DifficultyProfile.DisplayName(GameSettings.Difficulty),
                d => GameSettings.Difficulty = (Difficulty)(((int)GameSettings.Difficulty + d + 3) % 3)));
            m.Add(MenuItem.Option("Mode", () => _style == PlayStyle.Stationary ? "sur place" : "déplacements", d =>
            {
                _style = _style == PlayStyle.RoomScale ? PlayStyle.Stationary : PlayStyle.RoomScale;
                GameSettings.PlayStyle = _style;
                RebuildPlayArea();
                _menuHeader = MainMenuHeader();
            }));
            m.Add(MenuItem.Action("Modifier la zone de jeu", () => Go(FlowState.PlayAreaSetup)));
            m.Add(MenuItem.Action("Recharger / changer de pièce", () => Go(FlowState.Loading)));
            m.Add(MenuItem.Action("Arène manuelle", () => Go(FlowState.ArenaSetup)));
            m.Add(MenuItem.Action("Options", () => Go(FlowState.Options)));
            m.Selected = GameSettings.TutorialDone ? 0 : 1;
            ShowMenu("Home Shoot", MainMenuHeader(), m);
            _menuNotice = "";
        }

        string MainMenuHeader()
        {
            var d = GameSettings.Difficulty;
            string s = (_room != null ? _room.Name : "") + $"   Record ({DifficultyProfile.DisplayName(d)}) : {GameSettings.BestScore(d)}";
            if (_report != null && !_report.CanPlay) s += "\n<color=#FF8080>Zone de jeu insuffisante : passez en mode « sur place » ou modifiez la zone.</color>";
            if (!string.IsNullOrEmpty(_menuNotice)) s += "\n<color=#7CFC7C>" + _menuNotice + "</color>";
            if (_platform.IsSimulation) s += "\n<color=#9FE8FF>Simulation : R = pièce fictive suivante.</color>";
            return s;
        }

        void StartMatch()
        {
            RebuildPlayArea(); // ancre « sur place » = position actuelle du joueur
            if (_report == null || !_report.CanPlay) { RenderMenu(); return; }
            _session.BeginMatch(_room, _grid, _planner, GameSettings.Difficulty);
            Go(FlowState.Playing);
        }

        void StartTutorial()
        {
            RebuildPlayArea();
            _session.BeginTutorial(_room, _grid, _planner);
            Go(FlowState.Tutorial);
        }

        // ================================================================== transitions
        void OnEnterPlayState(FlowState s, FlowState prev)
        {
            if (!IsInGame(s))
            {
                // retour au menu, rechargement de pièce, réglage de zone… : la partie en cours est abandonnée
                if (_session.Phase != SessionPhase.Idle) _session.Cleanup();
                Time.timeScale = 1f;
                return;
            }
            switch (s)
            {
                case FlowState.Playing:
                case FlowState.Tutorial:
                    Time.timeScale = 1f;
                    _geometry.SetRenderMode(_platform.PlayRenderMode, false);
                    if (prev == FlowState.Paused) _session.NotifyResumed();
                    break;
                case FlowState.Paused:
                    if (prev == FlowState.Playing || prev == FlowState.Tutorial) _pausedFrom = prev;
                    Time.timeScale = 0f;
                    _session.NotifyPauseOpened();
                    BuildPauseMenu();
                    break;
                case FlowState.GameOver:
                    Time.timeScale = 1f;
                    BuildGameOverMenu();
                    break;
            }
        }

        // ================================================================== boucle
        void UpdatePlay(PlayerButtons b)
        {
            switch (State)
            {
                case FlowState.Playing:
                case FlowState.Tutorial:
                    if (b.Menu) { Go(FlowState.Paused); return; }
                    _session.Tick(b);
                    LogPerf();
                    if (State == FlowState.Tutorial && _session.Tutorial != null && _session.Tutorial.Step == TutorialStep.Done)
                    {
                        GameSettings.TutorialDone = true;
                        _menuNotice = "Tutoriel terminé. Bonne chance !";
                        HomeShootLog.Info("Game", "Tutoriel terminé");
                        Go(FlowState.MainMenu);
                    }
                    break;
                case FlowState.Paused:
                    if (b.Menu) { Go(_pausedFrom); return; }
                    if (_menu != null && _menu.Handle(b)) RenderMenu();
                    break;
                case FlowState.GameOver:
                    _session.Tick(default); // laisse finir les effets (débris, sons)
                    if (_menu != null && _menu.Handle(b)) RenderMenu();
                    break;
            }
        }

        void LogPerf()
        {
            float dt = Time.unscaledDeltaTime;
            _perfAccum += dt;
            _perfFrames++;
            if (dt > _perfWorst) _perfWorst = dt;
            if (dt > 1.5f / Mathf.Max(30f, GameSettings.RefreshRateHz)) _perfSlow++;
            if (_perfAccum < PerfLogPeriod) return;
            HomeShootLog.Info("Perf", $"{_perfFrames / _perfAccum:0.0} img/s (cible {GameSettings.RefreshRateHz:0}), pire {_perfWorst * 1000f:0.0} ms, " +
                                      $"images lentes {_perfSlow}, ennemis {_session.AliveEnemies}, projectiles {_session.ActiveProjectiles}, vague {_session.WaveNumber}");
            _perfAccum = 0f; _perfFrames = 0; _perfWorst = 0f; _perfSlow = 0;
        }

        void RefreshPlay()
        {
            switch (State)
            {
                case FlowState.Playing:
                    _panel.Hide();
                    break;
                case FlowState.Tutorial:
                    var step = _session.Tutorial != null ? _session.Tutorial.Step : TutorialStep.Done;
                    string extra = step == TutorialStep.ShootTargets ? $"\n\nCibles restantes : {_session.Tutorial.TargetsLeft}" : "";
                    _panel.Show($"Tutoriel — étape {Mathf.Min((int)step + 1, 4)} / 4",
                        TutorialScript.Instruction(step, _rig.Label(PlayerButton.Fire), _rig.Label(PlayerButton.Menu)) + extra,
                        H(PlayerButton.Menu, "Pause"));
                    break;
                case FlowState.Paused:
                case FlowState.GameOver:
                    RenderMenu();
                    break;
            }
        }

        // ================================================================== pause et fin
        void BuildPauseMenu()
        {
            bool tuto = _pausedFrom == FlowState.Tutorial;
            var m = new Menu { OnBack = () => Go(_pausedFrom) };
            m.Add(MenuItem.Action("Reprendre", () => Go(_pausedFrom)));
            m.Add(MenuItem.Action("Recommencer", () => { if (tuto) StartTutorial(); else StartMatch(); }));
            m.Add(MenuItem.Option("Volume", () => $"{Mathf.RoundToInt(GameSettings.Volume * 100)} %", d => { GameSettings.Volume += d * 0.1f; _session.ApplySettings(); }));
            m.Add(MenuItem.Option("Laser de visée", () => OnOff(GameSettings.AimLaser), d => GameSettings.AimLaser = !GameSettings.AimLaser));
            m.Add(MenuItem.Action(tuto ? "Quitter le tutoriel" : "Abandonner (menu principal)", () => Go(FlowState.MainMenu)));
            string header = tuto
                ? "Tutoriel en pause."
                : $"Vague {_session.WaveNumber} / {WavePlan.TotalWaves}    Score {_session.Score.Score}    Vie {_session.Health.Current} / {_session.Health.Max}";
            ShowMenu("Pause", header + "\nVérifiez que la zone autour de vous est toujours dégagée.", m);
        }

        void BuildGameOverMenu()
        {
            var sc = _session.Score;
            string title = _lastVictory ? "Victoire !" : "Défaite";
            string header =
                (_lastVictory ? $"Les {WavePlan.TotalWaves} vagues sont repoussées." : $"Vous êtes tombé à la vague {_session.WaveNumber}.") + "\n" +
                $"Score : <b>{sc.Score}</b>" + (_session.NewRecord ? "  <color=#FFD24A>nouveau record !</color>" : $"   (record {GameSettings.BestScore(GameSettings.Difficulty)})") + "\n" +
                $"Ennemis détruits : {sc.Kills}    Précision : {Mathf.RoundToInt(sc.Accuracy * 100)} %    Difficulté : {DifficultyProfile.DisplayName(GameSettings.Difficulty)}";
            var m = new Menu();
            m.Add(MenuItem.Action("Rejouer", StartMatch));
            m.Add(MenuItem.Action("Menu principal", () => Go(FlowState.MainMenu)));
            ShowMenu(title, header, m);
        }
    }
}
