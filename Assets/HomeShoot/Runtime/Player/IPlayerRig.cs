// HomeShoot — abstraction du joueur : tête, main qui vise, autre main, boutons, vibrations.
// Implémentations : SimulatedPlayerRig (clavier/souris, éditeur) et QuestPlayerRig (OVRCameraRig + OVRInput).
using UnityEngine;

namespace HomeShoot.Player
{
    public enum PlayerButton
    {
        Fire,
        Confirm,
        Back,
        AltX,
        AltY,
        Menu,
    }

    /// <summary>État des commandes pour l'image en cours.</summary>
    public struct PlayerButtons
    {
        public bool FireHeld;
        public bool FireDown;
        public bool Confirm;
        public bool Back;
        public bool AltX;
        public bool AltY;
        public bool Menu;
        public bool ToggleHud;
        /// <summary>Navigation verticale « sur front » : +1 haut, -1 bas, 0 rien.</summary>
        public int NavY;
        /// <summary>Navigation horizontale « sur front » : +1 droite, -1 gauche.</summary>
        public int NavX;
        /// <summary>Valeur continue horizontale/verticale (réglage de taille d'arène…).</summary>
        public Vector2 Stick;
    }

    public interface IPlayerRig
    {
        /// <summary>Caméra (yeux).</summary>
        Transform Head { get; }
        /// <summary>Main qui tient l'arme ; forward = direction de visée.</summary>
        Transform AimHand { get; }
        /// <summary>Autre main (affichage de poignet).</summary>
        Transform OffHand { get; }
        bool IsReady { get; }
        PlayerButtons Read();
        void Haptic(float amplitude, float seconds);
        /// <summary>Nom affiché du bouton (« A » sur Quest, « Entrée » au clavier).</summary>
        string Label(PlayerButton b);
        /// <summary>Replace l'arme sur la main dominante après un changement de l'option « Gaucher ».</summary>
        void ApplyHandedness();
    }

    public static class PlayerButtonsExtensions
    {
        public static string Hint(this IPlayerRig rig, PlayerButton b, string action) => $"[{rig.Label(b)}] {action}";
    }
}
