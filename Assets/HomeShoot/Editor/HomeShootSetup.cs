// HomeShoot — configuration reproductible du projet (menu ou ligne de commande, sans interaction).
// Remplace les clics manuels de Docs/ETAPE1.md, sections 2 à 4 :
//   • URP : création et affectation d'un Render Pipeline Asset adapté au Quest (MSAA 4x, HDR désactivé) ;
//   • Android / Meta Quest : IL2CPP, ARM64, Vulkan, espace linéaire, API minimale 32 (Android 12L) ;
//   • XR Plug-in Management : chargeur OpenXR sur Android, aucun chargeur XR sur PC (simulation clavier/souris) ;
//   • OpenXR : groupe « Meta XR » + Meta Quest Support + profils de manettes Touch, rendu multiview ;
//   • symbole HOMESHOOT_META et shaders HomeShoot toujours inclus.
// Le Project Setup Tool de Meta est ensuite lancé par RunMetaProjectSetupCli (étape séparée, asynchrone).
//
// Ligne de commande (voir Docs/BUILD.md) :
//   Unity -batchmode -quit -projectPath <dépôt> -buildTarget Android -executeMethod HomeShoot.EditorTools.HomeShootSetup.ConfigureCli
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HomeShoot.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

namespace HomeShoot.EditorTools
{
    public static class HomeShootSetup
    {
        public const string SettingsRoot = "Assets/HomeShoot/Settings";
        public const string UrpAssetPath = SettingsRoot + "/HomeShootURP.asset";
        public const string UrpRendererPath = SettingsRoot + "/HomeShootURP_Renderer.asset";
        public const string XrSettingsPath = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";

        const string OpenXRLoaderType = "UnityEngine.XR.OpenXR.OpenXRLoader";
        const string MetaXRFeatureSetId = "com.meta.openxr.featureset.metaxr";

        /// <summary>Fonctionnalités OpenXR activées sur Android (identifiants publics des paquets Unity et Meta).</summary>
        static readonly string[] AndroidFeatureIds =
        {
            "com.meta.openxr.feature.metaxr",                 // Meta XR Feature (Core SDK) — obligatoire
            "com.meta.openxr.feature.foveation",              // Meta XR Foveation
            "com.meta.openxr.feature.subsampledLayout",       // Meta XR Subsampled Layout
            "com.unity.openxr.feature.metaquest",             // Meta Quest Support (Unity OpenXR)
            "com.unity.openxr.feature.input.oculustouch",     // profil Oculus Touch
            "com.unity.openxr.feature.input.metaquestplus",   // profil Meta Quest Touch Plus (manettes du Quest 3)
            "com.unity.openxr.feature.compositionlayers",     // Composition Layers Support : exigée par la validation OpenXR au build
                                                              // dès que le paquet com.unity.xr.compositionlayers est présent (dépendance Meta)
        };

        static readonly string[] AlwaysIncludedShaders =
        {
            VisualPalette.ToonShader, VisualPalette.ToonOccludedShader, VisualPalette.VertexColorShader, VisualPalette.DepthOccluderShader,
        };

        [MenuItem("HomeShoot/0. Configurer le projet (URP, XR, Android)", priority = 0)]
        static void ConfigureMenu()
        {
            var report = Configure();
            EditorUtility.DisplayDialog("HomeShoot — configuration", report, "OK");
        }

        public static void ConfigureCli()
        {
            var report = Configure();
            Debug.Log("[HomeShoot][Setup]\n" + report);
            EditorApplication.Exit(report.Contains("[ERREUR]") ? 1 : 0);
        }

        public static string Configure()
        {
            var sb = new StringBuilder();
            ConfigureUrp(sb);
            ConfigurePlayer(sb);
            ConfigureXr(sb);
            ConfigureMetaProjectConfig(sb);
            ConfigureShaders(sb);
            HomeShootDefineSync.Sync();
            sb.AppendLine((HomeShootDefineSync.MetaPackagesInstalled() ? "[OK] " : "[ERREUR] ") + "Paquets Meta et symbole " + HomeShootDefineSync.Define);
            AssetDatabase.SaveAssets();
            return sb.ToString();
        }

        // ------------------------------------------------------------------ URP
        static void ConfigureUrp(StringBuilder sb)
        {
            Directory.CreateDirectory(SettingsRoot);
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(UrpRendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, UrpRendererPath);
            }
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urp == null)
            {
                urp = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(urp, UrpAssetPath);
            }
            // Recommandations Meta pour Quest + URP : MSAA 4x ; HDR et textures intermédiaires coûteux désactivés.
            urp.msaaSampleCount = 4;
            urp.supportsHDR = false;
            urp.supportsCameraDepthTexture = false;
            urp.supportsCameraOpaqueTexture = false;
            urp.renderScale = 1f;
            urp.shadowDistance = 0f;
            EditorUtility.SetDirty(urp);

            GraphicsSettings.defaultRenderPipeline = urp;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(current, false);
            sb.AppendLine("[OK] URP : " + UrpAssetPath + " (MSAA 4x, HDR désactivé), affecté à Graphics et à tous les niveaux de qualité");
        }

        // ------------------------------------------------------------------ Player
        static void ConfigurePlayer(StringBuilder sb)
        {
            PlayerSettings.companyName = "HomeShoot";
            PlayerSettings.productName = "Home Shoot";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, HomeShootProjectSettings.ApplicationId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetMobileMTRendering(NamedBuildTarget.Android, true);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            // Gestion des entrées « Both » : l'Input System (simulation clavier/souris, tests) et l'ancien
            // Input Manager (encore lu par certains composants Meta). Pris en compte au prochain démarrage de Unity.
            var player = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (player != null)
            {
                var so = new SerializedObject(player);
                var handler = so.FindProperty("activeInputHandler");
                if (handler != null && handler.intValue != 2)
                {
                    handler.intValue = 2;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    sb.AppendLine("[OK] Entrées : Input System + Input Manager (redémarrage de Unity nécessaire)");
                }
            }
            sb.AppendLine("[OK] Android : " + HomeShootProjectSettings.ApplicationId + ", IL2CPP, ARM64, Vulkan, linéaire, API min 32");
        }

        // ------------------------------------------------------------------ XR
        static void ConfigureXr(StringBuilder sb)
        {
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget) || perTarget == null)
            {
                perTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(XrSettingsPath);
                if (perTarget == null)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(XrSettingsPath));
                    perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                    AssetDatabase.CreateAsset(perTarget, XrSettingsPath);
                }
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
            }

            foreach (var group in new[] { BuildTargetGroup.Android, BuildTargetGroup.Standalone })
            {
                if (!perTarget.HasSettingsForBuildTarget(group)) perTarget.CreateDefaultSettingsForBuildTarget(group);
                if (!perTarget.HasManagerSettingsForBuildTarget(group)) perTarget.CreateDefaultManagerSettingsForBuildTarget(group);
            }

            var android = perTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
            android.InitManagerOnStart = true;
            bool assigned = XRPackageMetadataStore.AssignLoader(android.AssignedSettings, OpenXRLoaderType, BuildTargetGroup.Android);
            sb.AppendLine((assigned || HasLoader(android) ? "[OK] " : "[ERREUR] ") + "Chargeur OpenXR sur Android");

            // PC : aucun chargeur, la simulation clavier/souris tourne sans casque.
            var standalone = perTarget.SettingsForBuildTarget(BuildTargetGroup.Standalone);
            standalone.InitManagerOnStart = false;
            foreach (var loader in standalone.AssignedSettings.activeLoaders.ToList())
                XRPackageMetadataStore.RemoveLoader(standalone.AssignedSettings, loader.GetType().FullName, BuildTargetGroup.Standalone);
            EditorUtility.SetDirty(perTarget);

            FeatureHelpers.RefreshFeatures(BuildTargetGroup.Android);
            var featureSet = OpenXRFeatureSetManager.GetFeatureSetWithId(BuildTargetGroup.Android, MetaXRFeatureSetId);
            if (featureSet != null)
            {
                featureSet.isEnabled = true;
                OpenXRFeatureSetManager.SetFeaturesFromEnabledFeatureSets(BuildTargetGroup.Android);
                sb.AppendLine("[OK] Groupe OpenXR « Meta XR »");
            }
            else sb.AppendLine("[ERREUR] Groupe OpenXR « Meta XR » introuvable (Meta XR Core SDK installé ?)");

            foreach (var id in AndroidFeatureIds)
            {
                var feature = FeatureHelpers.GetFeatureWithIdForBuildTarget(BuildTargetGroup.Android, id);
                if (feature == null) { sb.AppendLine("[ERREUR] Fonctionnalité OpenXR absente : " + id); continue; }
                feature.enabled = true;
                EditorUtility.SetDirty(feature);
                sb.AppendLine("[OK] OpenXR : " + feature.name + " (" + id + ")");
            }

            var openxr = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            if (openxr != null)
            {
                openxr.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced; // multiview
                openxr.depthSubmissionMode = OpenXRSettings.DepthSubmissionMode.Depth16Bit;
                EditorUtility.SetDirty(openxr);
                sb.AppendLine("[OK] OpenXR : rendu multiview, profondeur 16 bits soumise au compositeur");
            }
        }

        // ------------------------------------------------------------------ Meta : manifeste Android
        /// <summary>
        /// Réglages Meta qui produisent le manifeste : données de scène (com.oculus.permission.USE_SCENE),
        /// ancres spatiales (USE_ANCHOR_API, utilisées par MRUK) et passthrough (com.oculus.feature.PASSTHROUGH).
        /// Mêmes valeurs que la correction « MRUK » du Project Setup Tool de Meta.
        /// </summary>
        static void ConfigureMetaProjectConfig(StringBuilder sb)
        {
#if HOMESHOOT_META
            var config = MetaProjectConfig();
            if (config == null) { sb.AppendLine("[ERREUR] OVRProjectConfig introuvable (" + MetaProjectConfigPath + ")"); return; }
            config.sceneSupport = OVRProjectConfig.FeatureSupport.Required;
            config.anchorSupport = OVRProjectConfig.AnchorSupport.Enabled;
            config.insightPassthroughSupport = OVRProjectConfig.FeatureSupport.Required;
            OVRProjectConfig.CommitProjectConfig(config);
            sb.AppendLine("[OK] Meta : scène requise (USE_SCENE), ancres activées, passthrough requis");
#else
            sb.AppendLine("[ATTENTION] Meta : paquets absents, OVRProjectConfig non réglé");
#endif
        }

#if HOMESHOOT_META
        public const string MetaProjectConfigPath = "Assets/Oculus/OculusProjectConfig.asset";

        public static OVRProjectConfig MetaProjectConfig() =>
            AssetDatabase.LoadAssetAtPath<OVRProjectConfig>(MetaProjectConfigPath) ?? OVRProjectConfig.CachedProjectConfig;
#endif

        static bool HasLoader(XRGeneralSettings s) =>
            s.AssignedSettings != null && s.AssignedSettings.activeLoaders.Any(l => l != null && l.GetType().FullName == OpenXRLoaderType);

        // ------------------------------------------------------------------ shaders
        static void ConfigureShaders(StringBuilder sb)
        {
            var graphics = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
            var so = new SerializedObject(graphics);
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            var present = new HashSet<Shader>();
            for (int i = 0; i < list.arraySize; i++) present.Add(list.GetArrayElementAtIndex(i).objectReferenceValue as Shader);
            int added = 0;
            foreach (var name in AlwaysIncludedShaders)
            {
                var shader = Shader.Find(name);
                if (shader == null) { sb.AppendLine("[ATTENTION] Shader introuvable : " + name); continue; }
                if (present.Contains(shader)) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
                added++;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            sb.AppendLine($"[OK] Shaders HomeShoot toujours inclus ({added} ajouté(s))");
        }

        // ------------------------------------------------------------------ Project Setup Tool de Meta
        /// <summary>
        /// Lance « Fix All » du Project Setup Tool de Meta pour Android, attend la fin, puis journalise
        /// les tâches encore ouvertes. À lancer SANS -quit : la méthode quitte elle-même Unity.
        /// </summary>
        public static void RunMetaProjectSetupCli()
        {
            Debug.Log("[HomeShoot][Setup] Project Setup Tool de Meta : Fix All (Android)…");
#if HOMESHOOT_META
            Task task = OVRProjectSetup.FixAllAsync(BuildTargetGroup.Android);
#else
            Task task = Task.FromException(new System.InvalidOperationException("Paquets Meta absents (HOMESHOOT_META non défini)."));
#endif
            double deadline = EditorApplication.timeSinceStartup + 600;
            EditorApplication.CallbackFunction poll = null;
            poll = () =>
            {
                if (!task.IsCompleted && EditorApplication.timeSinceStartup < deadline) return;
                EditorApplication.update -= poll;
                if (task.IsFaulted) Debug.LogError("[HomeShoot][Setup] Fix All a échoué : " + task.Exception);
                else if (!task.IsCompleted) Debug.LogError("[HomeShoot][Setup] Fix All : délai dépassé.");
                else Debug.Log("[HomeShoot][Setup] Fix All terminé.");
                // Réapplique nos choix (le Setup Tool peut en modifier certains) puis sauvegarde.
                Debug.Log("[HomeShoot][Setup] Réapplication de la configuration HomeShoot :\n" + Configure());
                AssetDatabase.SaveAssets();
                EditorApplication.Exit(task.IsCompleted && !task.IsFaulted ? 0 : 1);
            };
            EditorApplication.update += poll;
        }

        /// <summary>Construit la scène et la palette en ligne de commande.</summary>
        public static void BuildSceneCli()
        {
            var report = HomeShootSceneBuilder.Build();
            Debug.Log("[HomeShoot][Setup] Scène :\n" + report);
            AssetDatabase.SaveAssets();
            EditorApplication.Exit(report.Contains("ERREUR") ? 1 : 0);
        }
    }
}
