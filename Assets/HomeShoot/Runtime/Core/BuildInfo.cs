// HomeShoot — identité du build (commit git), écrite par HomeShootBuild juste avant la construction
// dans Resources/HomeShootBuildInfo.txt (fichier temporaire, retiré après le build).
// Elle apparaît dans le premier journal [HomeShoot][Boot] : chaque essai sur casque est relié à son commit.
using UnityEngine;

namespace HomeShoot.Core
{
    public static class BuildInfo
    {
        public const string ResourceName = "HomeShootBuildInfo";
        static string _commit;

        /// <summary>Commit du build (ex. « 61fc90a » ou « 61fc90a-modifié ») ; « éditeur » dans l'éditeur.</summary>
        public static string Commit
        {
            get
            {
                if (_commit != null) return _commit;
                if (Application.isEditor) return _commit = "éditeur";
                var asset = Resources.Load<TextAsset>(ResourceName);
                _commit = asset != null ? asset.text.Trim() : "inconnu";
                return _commit;
            }
        }
    }
}
