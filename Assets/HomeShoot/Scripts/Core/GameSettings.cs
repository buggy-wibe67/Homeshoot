// HomeShoot — réglages persistants (stockés localement via PlayerPrefs, rien n'est envoyé).
using UnityEngine;

namespace HomeShoot.Core
{
    public enum PlayStyle
    {
        /// <summary>Déplacements physiques dans la zone validée.</summary>
        RoomScale = 0,
        /// <summary>Jeu sur place pour les petits espaces.</summary>
        Stationary = 1,
    }

    public static class GameSettings
    {
        const string KeyShowLabels = "hs.showLabels";
        const string KeyShowPerfHud = "hs.showPerfHud";
        const string KeyRefreshRate = "hs.refreshRate";
        const string KeyPlayStyle = "hs.playStyle";

        public static bool ShowLabels
        {
            get => PlayerPrefs.GetInt(KeyShowLabels, 1) == 1;
            set { PlayerPrefs.SetInt(KeyShowLabels, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool ShowPerfHud
        {
            get => PlayerPrefs.GetInt(KeyShowPerfHud, 0) == 1;
            set { PlayerPrefs.SetInt(KeyShowPerfHud, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Fréquence cible. 72 Hz par défaut pour le prototype (budget 13,9 ms/image).</summary>
        public static float RefreshRateHz
        {
            get => PlayerPrefs.GetFloat(KeyRefreshRate, 72f);
            set { PlayerPrefs.SetFloat(KeyRefreshRate, value); PlayerPrefs.Save(); }
        }

        public static PlayStyle PlayStyle
        {
            get => (PlayStyle)PlayerPrefs.GetInt(KeyPlayStyle, (int)PlayStyle.RoomScale);
            set { PlayerPrefs.SetInt(KeyPlayStyle, (int)value); PlayerPrefs.Save(); }
        }
    }
}
