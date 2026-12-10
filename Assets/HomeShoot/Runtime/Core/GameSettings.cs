// HomeShoot — préférences persistantes, stockées localement (PlayerPrefs). Rien n'est envoyé.
using System;
using System.Collections.Generic;
using HomeShoot.PlayArea;
using UnityEngine;

namespace HomeShoot.Core
{
    public enum Difficulty
    {
        Easy = 0,
        Normal = 1,
        Hard = 2,
    }

    public static class GameSettings
    {
        const string P = "hs.";

        static bool GetBool(string k, bool d) => PlayerPrefs.GetInt(P + k, d ? 1 : 0) == 1;
        static void SetBool(string k, bool v) { PlayerPrefs.SetInt(P + k, v ? 1 : 0); PlayerPrefs.Save(); }

        public static bool ShowLabels { get => GetBool("showLabels", true); set => SetBool("showLabels", value); }
        public static bool ShowPerfHud { get => GetBool("showPerfHud", false); set => SetBool("showPerfHud", value); }
        public static bool AimLaser { get => GetBool("aimLaser", true); set => SetBool("aimLaser", value); }
        public static bool LeftHanded { get => GetBool("leftHanded", false); set => SetBool("leftHanded", value); }
        public static bool Haptics { get => GetBool("haptics", true); set => SetBool("haptics", value); }
        /// <summary>Occultation dynamique par l'API de profondeur (Quest 3), si disponible.</summary>
        public static bool DepthOcclusion { get => GetBool("depthOcclusion", true); set => SetBool("depthOcclusion", value); }
        public static bool TutorialDone { get => GetBool("tutorialDone", false); set => SetBool("tutorialDone", value); }

        public static Difficulty Difficulty
        {
            get => (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt(P + "difficulty", (int)Difficulty.Normal), 0, 2);
            set { PlayerPrefs.SetInt(P + "difficulty", (int)value); PlayerPrefs.Save(); }
        }

        public static PlayStyle PlayStyle
        {
            get => (PlayStyle)Mathf.Clamp(PlayerPrefs.GetInt(P + "playStyle", 0), 0, 1);
            set { PlayerPrefs.SetInt(P + "playStyle", (int)value); PlayerPrefs.Save(); }
        }

        /// <summary>Volume général 0..1.</summary>
        public static float Volume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(P + "volume", 0.8f));
            set { PlayerPrefs.SetFloat(P + "volume", Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        /// <summary>Fréquence d'affichage demandée (Hz). 72 par défaut : budget 13,9 ms par image.</summary>
        public static float RefreshRateHz
        {
            get => PlayerPrefs.GetFloat(P + "refreshRate", 72f);
            set { PlayerPrefs.SetFloat(P + "refreshRate", value); PlayerPrefs.Save(); }
        }

        public static int BestScore(Difficulty d) => PlayerPrefs.GetInt(P + "best." + d, 0);

        /// <summary>Enregistre le score s'il bat le record. Renvoie true si nouveau record.</summary>
        public static bool SubmitScore(Difficulty d, int score)
        {
            if (score <= BestScore(d)) return false;
            PlayerPrefs.SetInt(P + "best." + d, score);
            PlayerPrefs.Save();
            return true;
        }

        // ------------------------------------------------ zones interdites, par pièce
        [Serializable]
        sealed class ZoneList
        {
            public List<ForbiddenZone> zones = new List<ForbiddenZone>();
        }

        public static List<ForbiddenZone> LoadForbiddenZones(string roomFingerprint)
        {
            var json = PlayerPrefs.GetString(P + "zones." + roomFingerprint, "");
            if (string.IsNullOrEmpty(json)) return new List<ForbiddenZone>();
            try { return JsonUtility.FromJson<ZoneList>(json)?.zones ?? new List<ForbiddenZone>(); }
            catch (Exception) { return new List<ForbiddenZone>(); }
        }

        public static void SaveForbiddenZones(string roomFingerprint, List<ForbiddenZone> zones)
        {
            PlayerPrefs.SetString(P + "zones." + roomFingerprint, JsonUtility.ToJson(new ZoneList { zones = zones }));
            PlayerPrefs.Save();
        }
    }
}
