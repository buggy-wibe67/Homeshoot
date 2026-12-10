// HomeShoot — vérification du projet, choix explicite de la plateforme dans la scène, et construction
// de l'APK de développement (menu ou ligne de commande).
//
// Ligne de commande (Debian, Unity fermé) :
//   <chemin-unity>/Editor/Unity -batchmode -quit -projectPath ~/HomeShoot \
//     -buildTarget Android -executeMethod HomeShoot.EditorTools.HomeShootBuild.BuildDevApkCli -logFile -
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HomeShoot.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HomeShoot.EditorTools
{
    public static class HomeShootBuild
    {
        public const string ApkPath = "Builds/HomeShoot-dev.apk";

        // ------------------------------------------------------------------ plateforme
        [MenuItem("HomeShoot/Plateforme/Auto (Quest sur casque, simulation dans l'éditeur)", priority = 40)]
        static void ModeAuto() => SetPlatformMode(PlatformMode.Auto);

        [MenuItem("HomeShoot/Plateforme/Quest (intégration réelle)", priority = 41)]
        static void ModeQuest() => SetPlatformMode(PlatformMode.Quest);

        [MenuItem("HomeShoot/Plateforme/Simulation (clavier, souris, pièces fictives)", priority = 42)]
        static void ModeSimulation() => SetPlatformMode(PlatformMode.Simulation);

        static void SetPlatformMode(PlatformMode mode)
        {
            var boot = OpenSceneBootstrap();
            if (boot == null) return;
            boot.platformMode = mode;
            EditorUtility.SetDirty(boot);
            var scene = boot.gameObject.scene;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[HomeShoot][Editor] Plateforme de la scène : " + mode);
        }

        static HomeShootBootstrap OpenSceneBootstrap()
        {
            if (!File.Exists(HomeShootSceneBuilder.ScenePath))
            {
                EditorUtility.DisplayDialog("HomeShoot", "Scène absente : lancez d'abord HomeShoot > 2. Créer la scène.", "OK");
                return null;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return null;
            EditorSceneManager.OpenScene(HomeShootSceneBuilder.ScenePath);
            var boot = Object.FindFirstObjectByType<HomeShootBootstrap>();
            if (boot == null) Debug.LogError("[HomeShoot][Editor] HomeShootBootstrap introuvable dans la scène : recréez-la.");
            return boot;
        }

        // ------------------------------------------------------------------ vérification
        public struct Check
        {
            public bool Ok;
            public bool Blocking;
            public string Text;
        }

        [MenuItem("HomeShoot/Diagnostic/Vérifier le projet pour le Quest", priority = 30)]
        static void CheckMenu()
        {
            var checks = RunChecks();
            var text = Format(checks);
            Debug.Log("[HomeShoot][Editor] Vérification du projet :\n" + text);
            EditorUtility.DisplayDialog("HomeShoot — vérification", text, "OK");
        }

        public static List<Check> RunChecks()
        {
            var list = new List<Check>();
            void Add(bool ok, bool blocking, string text) => list.Add(new Check { Ok = ok, Blocking = blocking, Text = text });

            Add(EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android, true,
                "Plateforme de build Android / Meta Quest (actuelle : " + EditorUserBuildSettings.activeBuildTarget + ")");
            Add(HomeShootDefineSync.MetaPackagesInstalled(), true, "Paquets Meta (Core SDK + MR Utility Kit) installés");
            string defines = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android) ?? "";
            Add(defines.Split(';').Contains(HomeShootDefineSync.Define), true, "Symbole " + HomeShootDefineSync.Define + " pour Android (sinon l'APK tournerait en simulation)");
            Add(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) == ScriptingImplementation.IL2CPP, true, "IL2CPP");
            Add((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0, true, "Architecture ARM64");
            Add(File.Exists(HomeShootSceneBuilder.ScenePath), true, "Scène " + HomeShootSceneBuilder.ScenePath);
            Add(EditorBuildSettings.scenes != null && EditorBuildSettings.scenes.Any(s => s.enabled && s.path == HomeShootSceneBuilder.ScenePath), true, "Scène incluse dans le build");
#if HOMESHOOT_META
            var meta = HomeShootSetup.MetaProjectConfig();
            Add(meta != null && meta.sceneSupport != OVRProjectConfig.FeatureSupport.None, true,
                "Meta : données de scène (permission com.oculus.permission.USE_SCENE dans le manifeste)");
            Add(meta != null && meta.insightPassthroughSupport != OVRProjectConfig.FeatureSupport.None, true,
                "Meta : passthrough (com.oculus.feature.PASSTHROUGH dans le manifeste)");
            Add(meta != null && meta.anchorSupport == OVRProjectConfig.AnchorSupport.Enabled, false, "Meta : ancres spatiales (MRUK)");
#endif
            Add(File.Exists(HomeShootAssets.PalettePath), false, "Matériaux générés (" + HomeShootAssets.PalettePath + ")");
            Add(UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline != null, false, "URP actif");
            return list;
        }

        static string Format(List<Check> checks)
        {
            var sb = new StringBuilder();
            foreach (var c in checks) sb.AppendLine((c.Ok ? "[OK] " : c.Blocking ? "[ERREUR] " : "[ATTENTION] ") + c.Text);
            sb.AppendLine();
            sb.AppendLine("Non vérifiable ici : groupe OpenXR « Meta XR », Project Setup Tool sans erreur rouge. Vérifier le manifeste de l'APK (aapt2 dump xmltree).");
            return sb.ToString();
        }

        // ------------------------------------------------------------------ construction
        [MenuItem("HomeShoot/3. Construire l'APK de développement", priority = 3)]
        static void BuildMenu()
        {
            var checks = RunChecks();
            if (checks.Any(c => !c.Ok && c.Blocking))
            {
                EditorUtility.DisplayDialog("HomeShoot — build impossible", Format(checks), "OK");
                return;
            }
            var report = Build(out var message);
            EditorUtility.DisplayDialog("HomeShoot — build", message, "OK");
            if (report != null && report.summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(ApkPath);
        }

        /// <summary>Point d'entrée pour -executeMethod (code de sortie 0 = succès).</summary>
        public static void BuildDevApkCli()
        {
            var checks = RunChecks();
            Debug.Log("[HomeShoot][Build] Vérification :\n" + Format(checks));
            if (checks.Any(c => !c.Ok && c.Blocking))
            {
                Debug.LogError("[HomeShoot][Build] Build annulé : corrigez les erreurs ci-dessus.");
                EditorApplication.Exit(2);
                return;
            }
            var report = Build(out var message);
            Debug.Log("[HomeShoot][Build] " + message);
            EditorApplication.Exit(report != null && report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        static BuildReport Build(out string message)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { HomeShootSceneBuilder.ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            message = s.result == BuildResult.Succeeded
                ? $"APK de développement : {ApkPath} ({s.totalSize / (1024f * 1024f):0.0} Mo, {s.totalTime.TotalMinutes:0.0} min).\nInstallation : adb install -r {ApkPath}"
                : $"Échec du build ({s.result}, {s.totalErrors} erreur(s)). Voir la Console.";
            return report;
        }
    }
}
