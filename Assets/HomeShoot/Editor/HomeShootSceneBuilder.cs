// HomeShoot — création automatique de la scène unique du jeu (simulation + Quest).
// Menu : HomeShoot > 2. Créer la scène
//   HomeShoot              HomeShootBootstrap (choix explicite Auto / Quest / Simulation)
//   QuestRig (inactif)     OVRCameraRig + passthrough + EnvironmentDepthManager — activé seulement en mode Quest
//   MRUK                   chargement des pièces (casque ou pièce d'exemple), sans chargement automatique
using System.IO;
using System.Linq;
using HomeShoot.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
#if HOMESHOOT_META
using Meta.XR.EnvironmentDepth;
using Meta.XR.MRUtilityKit;
#endif

namespace HomeShoot.EditorTools
{
    public static class HomeShootSceneBuilder
    {
        public const string ScenePath = "Assets/HomeShoot/Scenes/HomeShoot.unity";

        [MenuItem("HomeShoot/2. Créer la scène", priority = 2)]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var report = Build();
            EditorUtility.DisplayDialog("HomeShoot — scène créée", report, "OK");
        }

        /// <summary>
        /// Point d'entrée pour -executeMethod :
        ///   Unity -batchmode -quit -projectPath &lt;dépôt&gt; -buildTarget Android -executeMethod HomeShoot.EditorTools.HomeShootSceneBuilder.BuildCli
        /// </summary>
        public static void BuildCli()
        {
            Debug.Log("[HomeShoot][Scene]\n" + Build());
            AssetDatabase.SaveAssets();
        }

        /// <summary>Construit la scène ; renvoie un compte rendu. Utilisable en ligne de commande.</summary>
        public static string Build()
        {
            var palette = HomeShootAssets.CreateOrUpdate();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null; // indispensable pour voir le passthrough derrière le contenu virtuel
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.75f, 0.75f, 0.78f);

            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.None;
            light.intensity = 1.1f;
            light.transform.rotation = Quaternion.Euler(55, -35, 0);

            var bootGo = new GameObject("HomeShoot");
            var boot = bootGo.AddComponent<HomeShootBootstrap>();
            boot.palette = palette;
            boot.platformMode = PlatformMode.Auto;

            string report = "Scène : " + ScenePath + "\nMode : Auto (Quest sur casque, simulation dans l'éditeur).\n";
#if HOMESHOOT_META
            report += BuildQuestPart(boot);
#else
            report += "\nPaquets Meta absents : seule la simulation est disponible. Installez-les puis relancez ce menu.\n";
#endif
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Selection.activeGameObject = bootGo;
            Debug.Log("[HomeShoot][Editor] " + report.Replace("\n", " | "));
            return report;
        }

#if HOMESHOOT_META
        static string BuildQuestPart(HomeShootBootstrap boot)
        {
            var rigPrefab = FindPrefab("OVRCameraRig");
            if (rigPrefab == null) return "\nERREUR : prefab OVRCameraRig introuvable (Meta XR Core SDK installé ?).\n";

            var root = new GameObject("QuestRig");
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
            rig.transform.SetParent(root.transform, false);
            rig.name = "OVRCameraRig";
            var manager = rig.GetComponent<OVRManager>();
            if (manager == null) manager = rig.AddComponent<OVRManager>();
            manager.isInsightPassthroughEnabled = true;
            manager.trackingOriginType = OVRManager.TrackingOrigin.FloorLevel;
            foreach (var cam in rig.GetComponentsInChildren<Camera>(true))
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.clear; // alpha 0 : le passthrough apparaît derrière
                cam.nearClipPlane = 0.05f;
            }

            var pt = new GameObject("Passthrough");
            pt.transform.SetParent(root.transform, false);
            pt.AddComponent<OVRPassthroughLayer>(); // placement par défaut : Underlay

            var depth = new GameObject("EnvironmentDepth");
            depth.transform.SetParent(root.transform, false);
            depth.AddComponent<EnvironmentDepthManager>();

            root.SetActive(false); // activé par QuestPlatform uniquement en mode Quest
            boot.questRigRoot = root;

            var mrukGo = new GameObject("MRUK");
            var mruk = mrukGo.AddComponent<MRUK>();
            // SceneSettings est null juste après AddComponent dans l'éditeur (Unity ne le crée qu'à la sérialisation) :
            // sans cette création, le réglage était ignoré et la scène gardait LoadSceneOnStartup = true, donc MRUK
            // demandait l'autorisation « données spatiales » dès le lancement, avant l'écran d'explication du jeu.
            if (mruk.SceneSettings == null) mruk.SceneSettings = new MRUK.MRUKSettings();
            mruk.SceneSettings.DataSource = MRUK.SceneDataSource.Device;
            mruk.SceneSettings.LoadSceneOnStartup = false;
            EditorUtility.SetDirty(mruk);

            var sample = AssetDatabase.FindAssets("t:Prefab", new[] { "Packages/com.meta.xr.mrutilitykit" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => p.Contains("/Rooms/") || Path.GetFileName(p).StartsWith("Bedroom") || Path.GetFileName(p).StartsWith("LivingRoom"));
            if (sample != null) boot.mrukSampleRoomPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(sample);

            return "\nRacine Quest créée (inactive en simulation).\n" +
                   (sample != null ? "Pièce d'exemple MRUK : " + Path.GetFileName(sample) + "\n" : "Aucune pièce d'exemple MRUK trouvée : glissez un prefab de pièce dans HomeShootBootstrap si besoin.\n") +
                   "\nÀ vérifier sur OVRCameraRig > OVRManager :\n" +
                   "• Passthrough Support = Required, Scene Support = Required\n" +
                   "• Permission Requests On Startup > Scene : DÉCOCHÉ\n" +
                   "Puis Meta > Tools > Update AndroidManifest.xml et le Project Setup Tool.\n";
        }

        static GameObject FindPrefab(string name)
        {
            return AssetDatabase.FindAssets(name + " t:Prefab")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => Path.GetFileNameWithoutExtension(p) == name)
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
                .FirstOrDefault(g => g != null);
        }
#endif
    }
}
