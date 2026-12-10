// HomeShoot — projectiles ennemis : lents, lumineux, arrêtés par les murs et les meubles (couverture),
// et destructibles par le joueur. Un seul composant les met tous à jour (pool, pas d'allocation en jeu).
using System;
using System.Collections.Generic;
using HomeShoot.Core;
using UnityEngine;

namespace HomeShoot.Gameplay
{
    public sealed class ProjectileSystem : MonoBehaviour
    {
        public const float Radius = 0.07f;
        public const float MaxLife = 7f;
        const int PoolSize = 24;

        readonly List<ProjectileBody> _active = new List<ProjectileBody>();
        readonly Stack<ProjectileBody> _free = new Stack<ProjectileBody>();
        Func<Vector3> _playerHead;
        Effects _fx;
        GameAudio _audio;

        /// <summary>Un projectile a touché le joueur.</summary>
        public event Action OnPlayerHit;
        /// <summary>Le joueur a détruit un projectile.</summary>
        public event Action OnDestroyedByPlayer;

        public int ActiveCount => _active.Count;

        public static ProjectileSystem Create(Transform parent, Func<Vector3> playerHead, Effects fx, GameAudio audio)
        {
            var go = new GameObject("Projectiles");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<ProjectileSystem>();
            s._playerHead = playerHead;
            s._fx = fx;
            s._audio = audio;
            for (int i = 0; i < PoolSize; i++) s._free.Push(s.Make(i));
            return s;
        }

        ProjectileBody Make(int i)
        {
            var go = new GameObject("Projectile" + i);
            go.transform.SetParent(transform, false);
            // Visuel : noyau lumineux + halo. Collider un peu plus gros que le visuel pour pouvoir le détruire.
            Prims.Part(go.transform, PrimitiveType.Sphere, Mat.EnemyProjectile, Vector3.zero, Vector3.one * (Radius * 2f));
            Prims.Part(go.transform, PrimitiveType.Sphere, Mat.EnemyEye, Vector3.zero, Vector3.one * (Radius * 1.1f));
            var col = go.AddComponent<SphereCollider>();
            col.radius = Radius * 1.6f;
            Prims.MakeKinematic(go);
            var p = go.AddComponent<ProjectileBody>();
            p.Owner = this;
            go.SetActive(false);
            return p;
        }

        public void Fire(Vector3 from, Vector3 target, float speed)
        {
            if (_free.Count == 0) return;
            var p = _free.Pop();
            var dir = (target - from);
            dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector3.forward;
            p.transform.position = from;
            p.Velocity = dir * speed;
            p.Life = 0f;
            p.Active = true;
            p.gameObject.SetActive(true);
            _active.Add(p);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var head = _playerHead();
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var p = _active[i];
                var from = p.transform.position;
                var to = from + p.Velocity * dt;
                p.Life += dt;
                if (CombatMath.HitsPlayer(from, to, head, Radius))
                {
                    Release(p, i);
                    OnPlayerHit?.Invoke();
                    continue;
                }
                if (RoomRaycast.Blocked(from, to, out var hit))
                {
                    _fx.Impact(hit.point);
                    _audio.PlayAt(Sfx.Hit, hit.point, 0.5f);
                    Release(p, i);
                    continue;
                }
                if (p.Life > MaxLife) { Release(p, i); continue; }
                p.transform.position = to;
            }
        }

        internal void DestroyByPlayer(ProjectileBody p)
        {
            int i = _active.IndexOf(p);
            if (i < 0) return;
            _fx.Flash(p.transform.position, 0.2f, 0.12f);
            _audio.PlayAt(Sfx.ProjectilePop, p.transform.position);
            Release(p, i);
            OnDestroyedByPlayer?.Invoke();
        }

        void Release(ProjectileBody p, int index)
        {
            p.Active = false;
            p.gameObject.SetActive(false);
            _active.RemoveAt(index);
            _free.Push(p);
        }

        public void ClearAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--) Release(_active[i], i);
        }
    }
}
