// HomeShoot — parcours de configuration de l'espace (étape 1 du prototype).
//
//  Intro -> Explication autorisation -> (boîte système) -> Chargement de la pièce
//     -> pas de pièce : proposer la configuration de l'espace du casque, ou le mode simplifié
//     -> succès : affichage des surfaces reconnues + résumé + avertissements -> Valider
//
// Étapes suivantes (non incluses ici) : correction de la zone jouable, zones interdites,
// mode simplifié avec arène manuelle, puis robots et tirs.
#if HOMESHOOT_META
using System;
using System.Text;
using HomeShoot.Core;
using HomeShoot.Diagnostics;
using HomeShoot.Room;
using HomeShoot.Safety;
using HomeShoot.UI;
using Meta.XR.MRUtilityKit;
using UnityEngine;

namespace HomeShoot.Setup
{
    public sealed class SetupFlowController : MonoBehaviour
    {
        public enum State
        {
            Intro,
            PermissionExplain,
            PermissionPending,
            Loading,
            NoRoomData,
            SpaceSetupRunning,
            LoadFailed,
            Review,
            Validated,
            Fallback,
        }

        public RoomVisualizer visualizer;
        public SafetyPauseMonitor safety;
        public PerfHud perfHud;

        public State Current { get; private set; } = State.Intro;
        public RoomModel Model { get; private set; }
        public MRUKRoom Room { get; private set; }

        /// <summary>Déclenché quand le joueur valide l'espace (utilisé par les étapes suivantes).</summary>
        public event Action<RoomModel> SpaceValidated;

        FloatingPanel _panel;
        string _lastError = "";
        bool _wasPaused;
        bool _pauseDirty = true;

        void Start()
        {
            // Fréquence d'affichage cible (Quest 3 : 72/80/90/96/100/120 Hz listés par Meta).
            OVRPlugin.systemDisplayFrequency = GameSettings.RefreshRateHz;

            _panel = FloatingPanel.Create();
            _panel.SnapInFront();

            if (MRUK.Instance != null)
            {
                MRUK.Instance.RoomUpdatedEvent.AddListener(OnRoomUpdated);
            }
            if (safety != null) safety.Changed += () => _pauseDirty = true;
            Go(State.Intro);
        }

        void OnDestroy()
        {
            if (MRUK.Instance != null) MRUK.Instance.RoomUpdatedEvent.RemoveListener(OnRoomUpdated);
        }

        // ---------------------------------------------------------------- entrée manettes
        static bool A => OVRInput.GetDown(OVRInput.Button.One);    // A (manette droite)
        static bool B => OVRInput.GetDown(OVRInput.Button.Two);    // B (manette droite)
        static bool X => OVRInput.GetDown(OVRInput.Button.Three);  // X (manette gauche)
        static bool Y => OVRInput.GetDown(OVRInput.Button.Four);   // Y (manette gauche)

        void Update()
        {
            if (safety != null && safety.IsPaused)
            {
                if (_pauseDirty || !_wasPaused) ShowPause();
                _pauseDirty = false;
                _wasPaused = true;
                if (A)
                {
                    if (safety.CanResume) safety.TryResume();
                    else if (OnlyRoomDataLost()) StartLoad();
                }
                return;
            }
            if (_wasPaused)
            {
                _wasPaused = false;
                Go(Current); // ré-affiche l'écran en cours
            }

            switch (Current)
            {
                case State.Intro:
                    if (A) Go(ScenePermission.IsGranted() ? State.Loading : State.PermissionExplain);
                    break;
                case State.PermissionExplain:
                    if (A) RequestPermission();
                    else if (B) Go(State.Fallback);
                    break;
                case State.NoRoomData:
                    if (A) RunSpaceSetup();
                    else if (B) Go(State.Fallback);
                    break;
                case State.LoadFailed:
                    if (A) Go(State.Loading);
                    else if (B) Go(State.Fallback);
                    break;
                case State.Review:
                    if (A) Validate();
                    else if (B) visualizer.SetSurfacesVisible(!visualizer.SurfacesVisible);
                    else if (Y)
                    {
                        GameSettings.ShowLabels = !GameSettings.ShowLabels;
                        visualizer.SetLabelsVisible(GameSettings.ShowLabels);
                    }
                    else if (X) RunSpaceSetup();
                    break;
                case State.Validated:
                    if (B) visualizer.SetSurfacesVisible(!visualizer.SurfacesVisible);
                    else if (X) RunSpaceSetup(); // changement de pièce
                    break;
                case State.Fallback:
                    if (A) Go(ScenePermission.IsGranted() ? State.Loading : State.PermissionExplain);
                    break;
            }
        }

        bool OnlyRoomDataLost()
        {
            foreach (var r in safety.ActiveReasons)
                if (r != SafetyPauseMonitor.Reason.RoomDataLost) return false;
            return safety.ActiveReasons.Count > 0;
        }

        // ---------------------------------------------------------------- transitions
        void Go(State next)
        {
            Current = next;
            switch (next)
            {
                case State.Intro:
                    _panel.Show("Home Shoot — préparation de la pièce",
                        "Votre pièce va servir de terrain de jeu.\n\n" +
                        "Le jeu lit la configuration de l'espace enregistrée par le casque " +
                        "(sol, murs, meubles déclarés). Ces données restent sur le casque : " +
                        "aucune image ni cartographie n'est envoyée.\n\n" +
                        "Dégagez la zone et gardez la limite de sécurité du casque activée.",
                        "[A] Continuer");
                    break;

                case State.PermissionExplain:
                    _panel.Show("Autorisation « données spatiales »",
                        "Le casque va vous demander l'accès aux données spatiales.\n\n" +
                        "Elles permettent de placer les ennemis sur le sol et les murs, " +
                        "et d'éviter les meubles. Sans elles, un mode simplifié " +
                        "(arène placée à la main) sera proposé.",
                        "[A] Demander l'autorisation    [B] Mode simplifié");
                    break;

                case State.PermissionPending:
                    _panel.Show("Autorisation", "Répondez à la fenêtre du système…", "");
                    break;

                case State.Loading:
                    StartLoad();
                    break;

                case State.NoRoomData:
                    _panel.Show("Aucune pièce configurée",
                        "Le casque n'a pas encore de configuration de l'espace pour cette pièce.\n\n" +
                        "Vous allez être guidé par le système pour scanner la pièce " +
                        "et vérifier murs et meubles. Revenez ensuite dans le jeu.",
                        "[A] Configurer l'espace    [B] Mode simplifié");
                    break;

                case State.SpaceSetupRunning:
                    _panel.Show("Configuration de l'espace", "Terminez la configuration dans l'écran du système…", "");
                    break;

                case State.LoadFailed:
                    _panel.Show("Chargement impossible", _lastError, "[A] Réessayer    [B] Mode simplifié");
                    break;

                case State.Review:
                    ShowReview();
                    break;

                case State.Validated:
                    _panel.Show("Espace accepté",
                        "Les surfaces affichées serviront de terrain de jeu.\n\n" +
                        "Prochaine étape du prototype : ajuster la zone jouable, " +
                        "ajouter des zones interdites, puis faire apparaître un robot.\n\n" +
                        "Les objets déplacés après la configuration de l'espace ne sont pas mis à jour " +
                        "automatiquement : refaites-la si la pièce a changé.",
                        "[B] Afficher/masquer surfaces    [X] Changer de pièce");
                    break;

                case State.Fallback:
                    visualizer.Clear();
                    _panel.Show("Mode simplifié",
                        "Sans données de pièce, le jeu utilisera une arène placée à la main " +
                        "autour de vous (disponible à l'étape 3 du prototype).\n\n" +
                        "Vous pouvez aussi réessayer la détection.",
                        "[A] Réessayer la détection");
                    break;
            }
        }

        void RequestPermission()
        {
            Go(State.PermissionPending);
            ScenePermission.Request(granted => Go(granted ? State.Loading : State.Fallback));
        }

        async void StartLoad()
        {
            Current = State.Loading;
            _panel.Show("Chargement de la pièce…", "Lecture de la configuration de l'espace.", "");
            ScanResult r = await RoomScanService.LoadFromDeviceAsync();
            if (this == null) return; // objet détruit pendant l'attente

            switch (r.Status)
            {
                case ScanStatus.Success:
                    Room = r.Room;
                    Model = RoomModelBuilder.Build(Room);
                    visualizer.Show(Room, GameSettings.ShowLabels);
                    if (safety != null) safety.ClearRoomDataLost();
                    _lastError = r.Detail;
                    Go(State.Review);
                    break;
                case ScanStatus.PermissionDenied:
                    Go(State.PermissionExplain);
                    break;
                case ScanStatus.NoRoomData:
                    Go(State.NoRoomData);
                    break;
                default:
                    _lastError = r.Detail;
                    Go(State.LoadFailed);
                    break;
            }
        }

        async void RunSpaceSetup()
        {
            visualizer.Clear();
            Go(State.SpaceSetupRunning);
            bool ok = await RoomScanService.RequestSpaceSetupAsync();
            if (this == null) return;
            Debug.Log($"[HomeShoot] RequestSpaceSetup -> {ok}");
            // Que l'utilisateur ait terminé ou annulé, on recharge : le résultat dira s'il y a une pièce.
            Go(State.Loading);
        }

        void OnRoomUpdated(MRUKRoom room)
        {
            if (room != Room || (Current != State.Review && Current != State.Validated)) return;
            Model = RoomModelBuilder.Build(room);
            visualizer.Show(room, GameSettings.ShowLabels);
            if (Current == State.Review) ShowReview();
        }

        void ShowReview()
        {
            var sb = new StringBuilder();
            sb.Append(Model.BuildSummary());
            sb.AppendLine("<color=#7CFC7C>vert</color> sol  <color=#6FA8FF>bleu</color> murs  <color=#FFA040>orange</color> meubles  <color=#FF6060>rouge</color> portes/fenêtres  <color=#FF60FF>violet</color> à confirmer");
            foreach (var w in Model.BuildWarnings()) sb.AppendLine("! " + w);
            if (!string.IsNullOrEmpty(_lastError)) sb.AppendLine(_lastError);
            sb.Append("Vérifiez que les formes correspondent à la réalité. Les objets non déclarés, les personnes et les animaux ne sont PAS détectés.");
            _panel.Show("Surfaces reconnues", sb.ToString(),
                "[A] Valider  [B] Surfaces  [Y] Étiquettes  [X] Refaire la config.");
            if (perfHud != null) perfHud.SetExtra($"ancres : {Room.Anchors.Count}");
        }

        void Validate()
        {
            if (!Model.HasFloor)
            {
                _lastError = "Impossible de valider sans sol : refaites la configuration de l'espace ou utilisez le mode simplifié.";
                ShowReview();
                return;
            }
            GameSettings.PlayStyle = Model.FreeFloorAreaM2 >= RoomModel.MinFreeAreaForRoomScaleM2 ? PlayStyle.RoomScale : PlayStyle.Stationary;
            Go(State.Validated);
            SpaceValidated?.Invoke(Model);
        }

        void ShowPause()
        {
            string footer = safety.CanResume ? "[A] Reprendre" : (OnlyRoomDataLost() ? "[A] Recharger la pièce" : "");
            _panel.Show("Pause de sécurité", safety.Describe(), footer);
        }
    }
}
#endif
