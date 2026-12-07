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

        public static PlatformMode Resolve(PlatformMode requested)
        {
            if (requested == PlatformMode.Auto)
                return Application.isEditor || !QuestAvailable ? PlatformMode.Simulation : PlatformMode.Quest;
            if (requested == PlatformMode.Quest && !QuestAvailable)
            {
                HomeShootLog.Warn("Platform", "Mode Quest demandé mais paquets Meta absents : simulation utilisée.");
                return PlatformMode.Simulation;
            }
            return requested;
        }
    }
}
