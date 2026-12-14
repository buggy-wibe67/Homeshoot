// HomeShoot — éditeur Linux et version ordinateur Linux : neutralise MRUKGlobalContext, qui appelle OVRPlugin à chaque image.
//
// Pourquoi : le SDK Meta ne livre pas la bibliothèque native OVRPlugin pour l'éditeur Linux. Or MRUK
// (com.meta.xr.mrutilitykit 210.0.0) crée tout seul, au lancement du mode Play, un objet caché :
//   • Core/Scripts/MRUKGlobalContext.cs:34-43 — [RuntimeInitializeOnLoadMethod(BeforeSceneLoad)] CreateInstance()
//     crée le GameObject « MRUKGlobalContext » (HideInHierarchy, DontDestroyOnLoad) ;
//   • Core/Scripts/MRUKGlobalContext.cs:45 — Update() appelle MRUK.UpdateGlobalContext() ;
//   • Core/Scripts/MRUK.Shared.cs:170 puis :51 — UpdateGlobalContext() lit OVRPlugin.initialized,
//     ce qui lève DllNotFoundException: OVRPlugin à chaque image sous Linux.
// Correction : juste après le chargement de la scène (avant le premier Update), on désactive ce composant.
// On ne le détruit pas : son OnDestroy (MRUKGlobalContext.cs:47-58) le recréerait aussitôt.
// Le type est interne au paquet : on le retrouve par son nom, sans API inventée.
// Sur Quest, dans les builds Android et dans les éditeurs Windows/macOS, ce fichier ne compile rien.
// La version ordinateur Linux (simulation clavier/souris, HomeShootBuild.BuildPcCli) a le même problème.
#if UNITY_EDITOR_LINUX || (UNITY_STANDALONE_LINUX && !UNITY_EDITOR)
using UnityEngine;

namespace HomeShoot.Quest
{
    static class LinuxEditorMrukGuard
    {
        const string ContextName = "MRUKGlobalContext";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void DisableMrukGlobalContext()
        {
            var go = GameObject.Find(ContextName);
            if (go == null) return;
            if (go.GetComponent(ContextName) is Behaviour context && context.enabled)
            {
                context.enabled = false;
                Debug.Log("[HomeShoot][Boot] Linux : " + ContextName + " désactivé (OVRPlugin absent).");
            }
        }
    }
}
#endif
