// HomeShoot — base commune des ennemis : vie, éclair quand ils sont touchés, apparition progressive,
// œil qui s'allume avant de tirer (avertissement lisible), explosion à la mort. Réutilisés en pool.
using System;
using System.Collections.Generic;
using HomeShoot.Core;
using UnityEngine;

namespace HomeShoot.Gameplay
{
    public abstract class EnemyBase : MonoBehaviour, IShootable
    {
        public const float MaterializeSeconds = 0.4f;

        protected CombatContext Ctx;
        protected Transform Visual;
        protected Transform Eye;
        readonly List<Renderer> _renderers = new List<Renderer>();
        readonly List<Material> _materials = new List<Material>();
        float _flashTimer;
        protected float Age;

        public EnemyKind Kind { get; protected set; }
        public int Health { get; private set; }
        public int MaxHealth { get; private set; }
        public bool Alive { get; private set; }
        /// <summary>Position d'où partent les tirs (œil).</summary>
        public Vector3 Muzzle => Eye.position;

        public event Action<EnemyBase> Died;

        /// <summary>Construit le visuel une seule fois (le pool réutilise l'objet).</summary>
        protected abstract void BuildVisual();
        protected abstract void OnSpawn();
        protected abstract void Tick(float dt);

        protected void RegisterRenderers()
        {
            _renderers.Clear();
            _materials.Clear();
            foreach (var r in Visual.GetComponentsInChildren<Renderer>(true))
            {
                _renderers.Add(r);
                _materials.Add(r.sharedMaterial);
            }
        }

        public void Spawn(CombatContext ctx, Vector3 position, int health)
        {
            Ctx = ctx;
            if (Visual == null) { BuildVisual(); RegisterRenderers(); }
            transform.position = position;
            MaxHealth = Health = Mathf.Max(1, health);
            Alive = true;
            Age = 0f;
            _flashTimer = 0f;
            RestoreMaterials();
            Visual.localScale = Vector3.one * 0.01f;
            SetEyeCharge(0f);
            gameObject.SetActive(true);
            OnSpawn();
        }

        void Update()
        {
            if (!Alive) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Age += dt;
            Visual.localScale = Vector3.one * Mathf.SmoothStep(0.01f, 1f, Mathf.Clamp01(Age / MaterializeSeconds));
            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f) RestoreMaterials();
            }
            Tick(dt);
        }

        public void TakeHit(int damage, Vector3 point, Vector3 direction)
        {
            if (!Alive) return;
            Health -= Mathf.Max(1, damage);
            Ctx.Fx.Impact(point);
            if (Health <= 0) { Die(); return; }
            Ctx.Audio.PlayAt(Sfx.Hit, point, 0.8f);
            FlashMaterials();
            OnHit(direction);
        }

        protected virtual void OnHit(Vector3 direction) { }

        void Die()
        {
            Alive = false;
            var c = Visual.position + Vector3.up * 0.1f;
            Ctx.Fx.Explosion(Kind == EnemyKind.Drone ? transform.position : c, Kind == EnemyKind.Drone ? 8 : 12);
            Ctx.Audio.PlayAt(Sfx.Explosion, c);
            gameObject.SetActive(false);
            Died?.Invoke(this);
        }

        /// <summary>Retrait sans explosion (fin de partie, retour au menu).</summary>
        public void Despawn()
        {
            Alive = false;
            gameObject.SetActive(false);
        }

        void FlashMaterials()
        {
            var flash = VisualPalette.Resolve(Mat.HitFlash);
            foreach (var r in _renderers) r.sharedMaterial = flash;
            _flashTimer = 0.07f;
        }

        void RestoreMaterials()
        {
            for (int i = 0; i < _renderers.Count; i++) _renderers[i].sharedMaterial = _materials[i];
        }

        /// <summary>0 = œil normal ; 1 = prêt à tirer (l'œil grossit).</summary>
        protected void SetEyeCharge(float k)
        {
            if (Eye != null) Eye.localScale = Vector3.one * Mathf.Lerp(EyeBaseScale, EyeBaseScale * 2.2f, k);
        }

        protected virtual float EyeBaseScale => 0.07f;

        /// <summary>Tourne doucement le corps vers le joueur (lacet seulement).</summary>
        protected void FacePlayer(float dt, float degreesPerSecond)
        {
            var to = Ctx.Head - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 1e-4f) return;
            var target = Quaternion.LookRotation(to.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, degreesPerSecond * dt);
        }

        protected bool CanSeePlayer() => RoomRaycast.HasLineOfSight(Muzzle, Ctx.Head);
    }
}
