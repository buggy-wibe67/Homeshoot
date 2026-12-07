// HomeShoot — autorisation "données spatiales" (com.oculus.permission.USE_SCENE).
// Demandée par l'application APRÈS une explication à l'écran (et non au démarrage via OVRManager),
// comme le permet l'API Android de Unity documentée par Meta :
// https://developers.meta.com/horizon/documentation/unity/unity-spatial-data-perm/
using System;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace HomeShoot.Quest
{
    public static class ScenePermission
    {
        public const string Id = "com.oculus.permission.USE_SCENE";

        public static bool IsGranted()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return Permission.HasUserAuthorizedPermission(Id);
#else
            return true; // Éditeur / PC : pas de permission Android.
#endif
        }

        /// <summary>Affiche la boîte système. onResult(true) si accordée.</summary>
        public static void Request(Action<bool> onResult)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Permission.HasUserAuthorizedPermission(Id)) { onResult(true); return; }
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => onResult(true);
            // Meta déconseille PermissionDeniedAndDontAskAgain (peu fiable) : PermissionDenied suffit.
            callbacks.PermissionDenied += _ => onResult(false);
            Permission.RequestUserPermission(Id, callbacks);
#else
            onResult(true);
#endif
        }
    }
}
