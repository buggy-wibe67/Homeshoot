// HomeShoot — active le symbole HOMESHOOT_META quand les paquets Meta sont installés.
// Ainsi le projet s'ouvre sans erreur de compilation AVANT l'installation des SDK Meta,
// et le code Meta se compile automatiquement après.
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace HomeShoot.EditorTools
{
    [InitializeOnLoad]
    public static class HomeShootDefineSync
    {
        public const string Define = "HOMESHOOT_META";
        static readonly string[] RequiredPackages = { "com.meta.xr.sdk.core", "com.meta.xr.mrutilitykit" };
        static readonly NamedBuildTarget[] Targets = { NamedBuildTarget.Android, NamedBuildTarget.Standalone };

        static HomeShootDefineSync()
        {
            UnityEditor.PackageManager.Events.registeredPackages += _ => Sync();
            EditorApplication.delayCall += Sync;
        }

        public static bool MetaPackagesInstalled()
        {
            var names = PackageInfo.GetAllRegisteredPackages().Select(p => p.name).ToHashSet();
            return RequiredPackages.All(names.Contains);
        }

        [MenuItem("HomeShoot/Diagnostic/Resynchroniser HOMESHOOT_META")]
        public static void Sync()
        {
            bool want = MetaPackagesInstalled();
            foreach (var target in Targets)
            {
                var defines = PlayerSettings.GetScriptingDefineSymbols(target)
                    .Split(';').Where(d => !string.IsNullOrWhiteSpace(d)).ToList();
                bool has = defines.Contains(Define);
                if (want == has) continue;
                if (want) defines.Add(Define); else defines.Remove(Define);
                PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", defines));
                UnityEngine.Debug.Log($"[HomeShoot] {(want ? "Ajout" : "Retrait")} de {Define} pour {target.TargetName}.");
            }
            if (!want)
            {
                UnityEngine.Debug.LogWarning("[HomeShoot] Paquets Meta manquants (" + string.Join(", ", RequiredPackages) +
                    "). Installez « Meta XR MR Utility Kit » (il installe aussi Meta XR Core SDK). Voir Docs/ETAPE1.md.");
            }
        }
    }
}
