// HomeShoot — point d'entrée de la scène. Choix EXPLICITE de la plateforme dans l'inspecteur :
//   Auto       : Quest sur le casque, simulation dans l'éditeur
//   Quest      : intégration réelle (passthrough, MRUK, manettes)
//   Simulation : clavier/souris + pièce fictive (ou pièce d'exemple MRUK)
using HomeShoot.Game;
using HomeShoot.Room;
using UnityEngine;

namespace HomeShoot.Core
{
    [DefaultExecutionOrder(-500)]
    public sealed class HomeShootBootstrap : MonoBehaviour
    {
        [Header("Plateforme")]
        public PlatformMode platformMode = PlatformMode.Auto;

        [Header("Simulation (éditeur)")]
        public SimulatedRoomPreset simulatedRoom = SimulatedRoomPreset.LivingRoom;
        public SimulationScenario simulationScenario = SimulationScenario.RoomAvailable;
        [Tooltip("Utiliser une pièce d'exemple fournie par MRUK (outil officiel Meta) au lieu des pièces HomeShoot.")]
        public bool useMrukSampleRoom;
        [Tooltip("Prefab de pièce MRUK à charger quand useMrukSampleRoom est coché.")]
        public GameObject mrukSampleRoomPrefab;

        [Header("Quest (renseigné par HomeShoot > 2. Créer la scène)")]
        [Tooltip("Racine inactive contenant OVRCameraRig, passthrough, MRUK et EnvironmentDepthManager.")]
        public GameObject questRigRoot;

        [Header("Ressources")]
        public VisualPalette palette;

        public IPlatform Platform { get; private set; }
        public PlatformMode ResolvedMode { get; private set; }

        void Awake()
        {
            VisualPalette.Current = palette;
            ResolvedMode = PlatformRegistry.Resolve(platformMode);
            HomeShootLog.Info("Boot", $"Plateforme demandée {platformMode}, utilisée {ResolvedMode} (Quest disponible : {PlatformRegistry.QuestAvailable}), Unity {Application.unityVersion}, {Application.platform}");

            if (ResolvedMode == PlatformMode.Quest)
            {
                Platform = PlatformRegistry.QuestFactory(this);
            }
            else
            {
                if (questRigRoot != null) questRigRoot.SetActive(false);
                Platform = new SimulationPlatform(this);
            }

            var flow = gameObject.AddComponent<GameFlow>();
            flow.Init(this, Platform);
        }
    }
}
