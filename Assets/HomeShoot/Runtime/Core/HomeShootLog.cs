// HomeShoot — journaux préfixés [HomeShoot][catégorie] pour le diagnostic (adb logcat -s Unity).
// Règle : on journalise des états, des compteurs et des durées, jamais la géométrie détaillée de la pièce.
using UnityEngine;

namespace HomeShoot.Core
{
    public static class HomeShootLog
    {
        public static void Info(string category, string message) => Debug.Log($"[HomeShoot][{category}] {message}");
        public static void Warn(string category, string message) => Debug.LogWarning($"[HomeShoot][{category}] {message}");
        public static void Error(string category, string message) => Debug.LogError($"[HomeShoot][{category}] {message}");
    }
}
