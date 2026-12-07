// HomeShoot — tout ce dont les ennemis ont besoin, regroupé (pièce, grille, joueur, effets, réglages).
using System.Collections.Generic;
using HomeShoot.PlayArea;
using HomeShoot.Player;
using HomeShoot.Room;
using UnityEngine;

namespace HomeShoot.Gameplay
{
    public sealed class CombatContext
    {
        public RoomModel Room;
        public PlayAreaGrid Grid;
        public SpawnPlanner Planner;
        public IPlayerRig Rig;
        public GameAudio Audio;
        public Effects Fx;
        public ProjectileSystem Projectiles;
        public DifficultyProfile Difficulty;
        /// <summary>Délai entre deux tirs d'un ennemi pour la vague en cours.</summary>
        public float FireCooldown = 3f;
        public readonly List<EnemyBase> Enemies = new List<EnemyBase>();

        public Vector3 Head => Rig.Head.position;
        public Vector2 PlayerFloor => Geometry2D.XZ(Rig.Head.position);
        public float FloorY => Room.FloorY;
    }
}
