// HomeShoot — réglages Android de base pour Quest 3.
// Le Project Setup Tool de Meta reste la référence :
// lancez-le APRÈS ce menu et appliquez "Fix All" / "Apply All".
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace HomeShoot.EditorTools
{
    public static class HomeShootProjectSettings
    {
        public const string ApplicationId = "com.homeshoot.mrshooter";

        [MenuItem("HomeShoot/1. Appliquer les réglages Android (Quest 3)", priority = 1)]
        public static void Apply()
        {
            PlayerSettings.productName = "Home Shoot";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ApplicationId);

            // Exigences Meta pour Quest : IL2CPP + ARM64, Vulkan (requis aussi par l'API de profondeur).
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.colorSpace = ColorSpace.Linear;

            string urp = GraphicsSettings.defaultRenderPipeline != null
                ? "URP actif : " + GraphicsSettings.defaultRenderPipeline.name
                : "ATTENTION : aucun Render Pipeline (URP) actif. Créez le projet depuis le modèle « Universal 3D ».";

            HomeShootDefineSync.Sync();
            bool meta = HomeShootDefineSync.MetaPackagesInstalled();

            EditorUtility.DisplayDialog("HomeShoot — réglages appliqués",
                "IL2CPP, ARM64, Vulkan, espace colorimétrique linéaire, identifiant " + ApplicationId + ".\n\n" +
                urp + "\n" +
                (meta ? "Paquets Meta : OK." : "Paquets Meta : MANQUANTS (voir Docs/ETAPE1.md).") + "\n\n" +
                "Ensuite :\n" +
                "1. Edit > Project Settings > XR Plug-in Management > onglet Android : cocher OpenXR, groupe « Meta XR ».\n" +
                "2. Project Setup Tool de Meta (menu Meta > Tools, ou Window > Meta selon la version) : Fix All puis Apply All.\n" +
                "3. HomeShoot > 2. Créer la scène Étape 1.",
                "OK");
        }
    }
}
