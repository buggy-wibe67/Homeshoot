// HomeShoot — création automatique de la scène de l'étape 1.
// Menu : HomeShoot > 2. Créer la scène Étape 1
// Crée : OVRCameraRig (passthrough activé), OVRPassthroughLayer, MRUK (chargement manuel),
// un EffectMesh coloré par catégorie de surface, le contrôleur de configuration, la pause
// de sécurité et le HUD de diagnostic. Enregistre la scène et l'ajoute aux scènes du build.
#if HOMESHOOT_META
using System.IO;
using System.Linq;
using HomeShoot.Diagnostics;
using HomeShoot.Room;
using HomeShoot.Safety;
using HomeShoot.Setup;
using Meta.XR.MRUtilityKit;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using L = Meta.XR.MRUtilityKit.MRUKAnchor.SceneLabels;

namespace HomeShoot.EditorTools
{
    public static class HomeShootSceneBuilder
    {
        const string Root = "Assets/HomeShoot";
        const string ScenePath = Root + "/Scenes/Step1_RoomScan.unity";
        const string MaterialDir = Root + "/Materials";

        [MenuItem("HomeShoot/2. Créer la scène Étape 1", priority = 2)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var rigPrefab = FindPrefab("OVRCameraRig");
            if (rigPrefab == null)
            {
                EditorUtility.DisplayDialog("HomeShoot", "Prefab OVRCameraRig introuvable. Le paquet Meta XR Core SDK est-il installé ?", "OK");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null; // le passthrough doit rester visible derrière le contenu virtuel
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.8f, 0.8f, 0.8f);

            // Lumière simple pour les futurs robots.
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.None;
            light.transform.rotation = Quaternion.Euler(50, -30, 0);

            // --- Caméra + passthrough
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab, scene);
            rig.name = "OVRCameraRig";
            var manager = rig.GetComponent<OVRManager>();
            if (manager == null) manager = rig.AddComponent<OVRManager>();
            manager.isInsightPassthroughEnabled = true;
            foreach (var cam in rig.GetComponentsInChildren<Camera>(true))
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.clear; // alpha 0 : le passthrough apparaît derrière
            }

            new GameObject("Passthrough").AddComponent<OVRPassthroughLayer>();
            // Valeur par défaut documentée : placement Underlay (sous le contenu virtuel).

            // --- MRUK : on charge la pièce nous-mêmes après l'explication des autorisations.
            var mrukGo = new GameObject("MRUK");
            var mruk = mrukGo.AddComponent<MRUK>();
            if (mruk.SceneSettings != null)
            {
                mruk.SceneSettings.DataSource = MRUK.SceneDataSource.Device;
                mruk.SceneSettings.LoadSceneOnStartup = false;
            }
            else
            {
                Debug.LogWarning("[HomeShoot] MRUK.SceneSettings est nul : désactivez « Load Scene On Startup » à la main sur le composant MRUK.");
            }

            // --- Visualisation des surfaces
            var visGo = new GameObject("RoomVisualization");
            var vis = visGo.AddComponent<RoomVisualizer>();
            vis.floorMesh = MakeEffectMesh(visGo.transform, "Floor", L.FLOOR, new Color(0.3f, 1f, 0.3f, 0.25f), 0);
            vis.wallMesh = MakeEffectMesh(visGo.transform, "Walls", RoomModelBuilder.WallLabels, new Color(0.35f, 0.6f, 1f, 0.18f), RoomModelBuilder.OpeningLabels);
            vis.ceilingMesh = MakeEffectMesh(visGo.transform, "Ceiling", L.CEILING, new Color(0.8f, 0.8f, 0.8f, 0.08f), 0);
            vis.openingMesh = MakeEffectMesh(visGo.transform, "Openings", RoomModelBuilder.OpeningLabels, new Color(1f, 0.25f, 0.25f, 0.35f), 0);
            vis.furnitureMesh = MakeEffectMesh(visGo.transform, "Furniture", RoomModelBuilder.FurnitureLabels, new Color(1f, 0.6f, 0.2f, 0.35f), 0);
            vis.unknownMesh = MakeEffectMesh(visGo.transform, "Unknown", L.UNKNOWN, new Color(1f, 0.35f, 1f, 0.35f), 0);

            // --- Logique
            var game = new GameObject("HomeShoot");
            var safety = game.AddComponent<SafetyPauseMonitor>();
            var hud = game.AddComponent<PerfHud>();
            var flow = game.AddComponent<SetupFlowController>();
            flow.visualizer = vis;
            flow.safety = safety;
            flow.perfHud = hud;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuild(ScenePath);
            Selection.activeGameObject = rig;

            EditorUtility.DisplayDialog("HomeShoot — scène créée",
                "Scène enregistrée : " + ScenePath + "\n\n" +
                "À vérifier à la main sur OVRCameraRig > OVRManager :\n" +
                "• Quest Features > Passthrough Support = Required\n" +
                "• Quest Features > Scene Support = Required\n" +
                "• Permission Requests On Startup > Scene : DÉCOCHÉ (le jeu la demande après explication)\n" +
                "• Insight Passthrough > Enable Passthrough : coché\n\n" +
                "Puis : Meta > Tools > Update AndroidManifest.xml, et Project Setup Tool.",
                "OK");
        }

        static EffectMesh MakeEffectMesh(Transform parent, string name, L labels, Color color, L cutHoles)
        {
            var go = new GameObject("EffectMesh " + name);
            go.transform.SetParent(parent, false);
            var em = go.AddComponent<EffectMesh>();
            em.SpawnOnStart = MRUK.RoomFilter.None; // créé par RoomVisualizer après chargement
            em.Labels = labels;
            em.CutHoles = cutHoles;
            em.Colliders = true; // servira aux collisions des tirs (étapes 5-6)
            em.MeshMaterial = GetOrCreateMaterial("Surface_" + name, color);
            return em;
        }

        /// <summary>Matériau URP Unlit transparent, double face, sans asset externe.</summary>
        static Material GetOrCreateMaterial(string name, Color color)
        {
            Directory.CreateDirectory(MaterialDir);
            string path = $"{MaterialDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null)
                {
                    Debug.LogError("[HomeShoot] Shader URP Unlit introuvable : le projet utilise-t-il URP ?");
                    shader = Shader.Find("Unlit/Color");
                }
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Surface", 1f);          // Transparent
            mat.SetFloat("_Blend", 0f);            // Alpha
            mat.SetFloat("_Cull", 0f);             // double face
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        static GameObject FindPrefab(string name)
        {
            return AssetDatabase.FindAssets(name + " t:Prefab")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => Path.GetFileNameWithoutExtension(p) == name)
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
                .FirstOrDefault(g => g != null);
        }

        static void AddToBuild(string path)
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
#endif
