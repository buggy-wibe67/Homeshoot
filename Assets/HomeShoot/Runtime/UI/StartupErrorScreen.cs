// HomeShoot — écran affiché quand le jeu ne peut pas démarrer sur la plateforme demandée (intégration Quest
// absente ou incomplète). Remplace l'ancien comportement : simulation de secours silencieuse ou écran vide.
using HomeShoot.Core;
using UnityEngine;

namespace HomeShoot.UI
{
    public static class StartupErrorScreen
    {
        public static void Show(string error)
        {
            if (Camera.main == null)
            {
                var camGo = new GameObject("HomeShoot ErrorCamera") { tag = "MainCamera" };
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.transform.position = new Vector3(0f, 1.6f, 0f);
            }
            var panel = FloatingPanel.Create("HomeShoot StartupError");
            panel.Show("Démarrage impossible",
                error + "\n\nLe jeu ne passe pas en simulation sur le casque : cette erreur doit être corrigée dans le build.\n" +
                "Journal : adb logcat -s Unity | grep HomeShoot\nBuild : " + BuildInfo.Commit,
                "");
            panel.SnapInFront();
        }
    }
}
