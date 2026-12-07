// HomeShoot — un projectile ennemi (géré par ProjectileSystem). Le joueur peut le détruire en tirant dessus.
using UnityEngine;

namespace HomeShoot.Gameplay
{
    public sealed class ProjectileBody : MonoBehaviour, IShootable
    {
        public ProjectileSystem Owner;
        public Vector3 Velocity;
        public float Life;
        public bool Active;
        public bool Alive => Active;
        public void TakeHit(int damage, Vector3 point, Vector3 direction) => Owner.DestroyByPlayer(this);
    }
}
