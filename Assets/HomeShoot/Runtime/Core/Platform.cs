// HomeShoot — sélection explicite de la plateforme : Quest 3 réel ou simulation dans l'éditeur.
// La plateforme Quest est enregistrée par le code Meta (dossier Assets/HomeShoot/Quest, compilé seulement
// avec les paquets Meta) : le cœur du jeu ne dépend jamais directement du SDK Meta.
using System;
using HomeShoot.Player;
using HomeShoot.Room;
using HomeShoot.Safety;
using UnityEngine;

namespace HomeShoot.Core
{
    public enum PlatformMode
    {
        /// <summary>Quest sur casque Android, simulation dans l'éditeur.</summary>
        Auto = 0,
        /// <summary>Intégration Quest réelle (passthrough, MRUK, manettes).</summary>
        Quest = 1,
        /// <summary>Simulation clavier/souris avec pièces fictives.</summary>
        Simulation = 2,
    }

    public enum RoomRenderMode
    {
        /// <summary>Simulation : pièce affichée en volumes opaques.</summary>
        SimulatedSolid,
        /// <summary>Quest, vérification : surfaces colorées semi-transparentes sur le passthrough.</summary>
        PassthroughReview,
        /// <summary>Quest, partie : surfaces invisibles qui masquent le virtuel situé derrière (occultation statique).</summary>
        PassthroughOccluders,
    }

    public interface IPlatform
    {
        string Name { get; }
        bool IsSimulation { get; }
        IRoomDataSource RoomSource { get; }
        IPlayerRig Rig { get; }
        ISafetySignals SafetySignals { get; }
        /// <summary>Mode d'affichage de la pièce pendant la vérification et pendant la partie.</summary>
        RoomRenderMode ReviewRenderMode { get; }
        RoomRenderMode PlayRenderMode { get; }
        /// <summary>Hauteur du sol réel connue sans données de scène (Quest : origine « sol »).</summary>
        float DefaultFloorY { get; }
        /// <summary>Occultation dynamique (API de profondeur). False si indisponible.</summary>
        bool DepthOcclusionAvailable { get; }
        void SetDepthOcclusion(bool enabled);
        void ApplyDisplaySettings(float refreshRateHz);
        /// <summary>Appelé à chaque image par le jeu (signaux, contrôles de simulation…).</summary>
        void Tick();
    }

    /// <summary>Point d'enregistrement de la plateforme Quest (fait par le code Meta au démarrage).</summary>
    public static class PlatformRegistry
    {
        /// <summary>Fabrique de la plateforme Quest ; null si les paquets Meta ne sont pas compilés.</summary>
        public static Func<HomeShootBootstrap, IPlatform> QuestFactory;

        /// <summary>Fabrique de la source « pièce d'exemple MRUK » (outil officiel Meta) pour la simulation.</summary>
        public static Func<HomeShootBootstrap, IRoomDataSource> MrukSampleRoomFactory;

        public static bool QuestAvailable => QuestFactory != null;

        /// <summary>Le programme tourne-t-il sur un appareil Android (le casque), hors éditeur ?</summary>
        public static bool IsAndroidDevice => !Application.isEditor && Application.platform == RuntimePlatform.Android;

        public static PlatformMode Resolve(PlatformMode requested) => Resolve(requested, IsAndroidDevice, QuestAvailable, out _);

        /// <summary>
        /// Choix de la plateforme. Règle : sur le casque, jamais de simulation de secours. Si l'intégration Quest
        /// manque, <paramref name="error"/> est renseigné et le jeu affiche l'erreur au lieu de jouer en simulation.
        /// Auto = Quest sur un appareil Android, simulation dans l'éditeur et dans la version ordinateur.
        /// </summary>
        public static PlatformMode Resolve(PlatformMode requested, bool androidDevice, bool questAvailable, out string error)
        {
            error = null;
            bool wantQuest = requested == PlatformMode.Quest || (requested == PlatformMode.Auto && androidDevice);
            if (!wantQuest) return PlatformMode.Simulation;
            if (!questAvailable)
            {
                error = "Intégration Quest absente de ce build (paquets Meta non compilés, symbole HOMESHOOT_META manquant).";
                return PlatformMode.Quest;
            }
            if (!androidDevice && !Application.isEditor)
            {
                error = "Mode Quest demandé hors du casque : seule la simulation fonctionne sur ordinateur.";
                return PlatformMode.Quest;
            }
            return PlatformMode.Quest;
        }
    }
}
