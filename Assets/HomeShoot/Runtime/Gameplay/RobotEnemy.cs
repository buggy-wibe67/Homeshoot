// HomeShoot — robot au sol : se déplace sur la grille de la pièce (A*, autour des meubles et des zones
// interdites), choisit un poste de tir avec vue sur le joueur, prévient avant de tirer, puis se repositionne.
using System.Collections.Generic;
using HomeShoot.Core;
using HomeShoot.PlayArea;
using HomeShoot.Room;
using UnityEngine;

namespace HomeShoot.Gameplay
{
    public sealed class RobotEnemy : EnemyBase
    {
        enum State { Move, Aim, Hold }

        public const float Speed = 0.85f;
        /// <summary>Un robot ne s'approche jamais à moins de cette distance du joueur.</summary>
        public const float PersonalSpace = 1.1f;
        const float Height = 1.05f;

        State _state;
        List<Vector2> _path = new List<Vector2>();
        int _pathIndex;
        float _repathTimer;
        float _fireTimer;
        float _aimTimer;
        float _sightTimer;
        bool _canSee;
        float _walkPhase;
        Transform _legL, _legR;

        protected override void BuildVisual()
        {
            Kind = EnemyKind.Robot;
            Visual = new GameObject("Visual").transform;
            Visual.SetParent(transform, false);
            // Corps simple en volumes : ~1 m de haut, à l'échelle d'un petit robot domestique.
            Prims.Part(Visual, PrimitiveType.Cube, Mat.RobotBody, new Vector3(0, 0.6f, 0), new Vector3(0.38f, 0.42f, 0.28f));
            Prims.Part(Visual, PrimitiveType.Cube, Mat.RobotAccent, new Vector3(0, 0.6f, 0.145f), new Vector3(0.24f, 0.12f, 0.02f));
            Prims.Part(Visual, PrimitiveType.Cube, Mat.RobotBody, new Vector3(0, 0.92f, 0), new Vector3(0.26f, 0.2f, 0.24f));
            Prims.Part(Visual, PrimitiveType.Cylinder, Mat.RobotAccent, new Vector3(0, 1.06f, 0), new Vector3(0.02f, 0.06f, 0.02f));
            Eye = Prims.Part(Visual, PrimitiveType.Sphere, Mat.EnemyEye, new Vector3(0, 0.93f, 0.125f), Vector3.one * EyeBaseScale);
            Prims.Part(Visual, PrimitiveType.Cube, Mat.RobotAccent, new Vector3(-0.24f, 0.62f, 0.02f), new Vector3(0.08f, 0.3f, 0.08f));
            Prims.Part(Visual, PrimitiveType.Cube, Mat.RobotAccent, new Vector3(0.24f, 0.62f, 0.02f), new Vector3(0.08f, 0.3f, 0.08f));
            _legL = Prims.Part(Visual, PrimitiveType.Cube, Mat.RobotBody, new Vector3(-0.1f, 0.2f, 0), new Vector3(0.1f, 0.38f, 0.12f));
            _legR = Prims.Part(Visual, PrimitiveType.Cube, Mat.RobotBody, new Vector3(0.1f, 0.2f, 0), new Vector3(0.1f, 0.38f, 0.12f));

            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, Height * 0.5f, 0);
            col.size = new Vector3(0.45f, Height, 0.34f);
            Prims.MakeKinematic(gameObject);
        }

        protected override void OnSpawn()
        {
            _state = State.Hold;
            _path.Clear();
            _pathIndex = 0;
            _fireTimer = 1.2f + Random.Range(0f, 1f); // jamais de tir immédiat à l'apparition
            _sightTimer = 0f;
            _repathTimer = 0f;
            var to = Ctx.Head - transform.position; to.y = 0;
            if (to.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(to.normalized, Vector3.up);
        }

        protected override void Tick(float dt)
        {
            if (Age < MaterializeSeconds) return;
            _fireTimer -= dt;
            _sightTimer -= dt;
            if (_sightTimer <= 0f) { _canSee = CanSeePlayer(); _sightTimer = 0.25f; }
            FacePlayer(dt, _state == State.Move ? 140f : 220f);

            switch (_state)
            {
                case State.Move:
                    _repathTimer -= dt;
                    if (_fireTimer <= 0f && _canSee && InRange()) { BeginAim(); break; }
                    if (!FollowPath(dt) || _repathTimer <= 0f)
                    {
                        // arrivé, bloqué ou trop long : on s'arrête un instant (limite aussi le nombre de calculs A*)
                        _state = State.Hold;
                        _fireTimer = Mathf.Max(_fireTimer, 0.4f);
                    }
                    break;
                case State.Aim:
                    _aimTimer -= dt;
                    SetEyeCharge(1f - Mathf.Clamp01(_aimTimer / Ctx.Difficulty.TelegraphSeconds));
                    if (_aimTimer <= 0f)
                    {
                        SetEyeCharge(0f);
                        if (CanSeePlayer()) Fire();
                        _fireTimer = Ctx.FireCooldown * Random.Range(0.85f, 1.2f);
                        // après un tir, on change souvent de place : le joueur doit suivre et se mettre à couvert
                        if (Random.value < 0.6f) ChooseSpot(); else _state = State.Hold;
                    }
                    break;
                case State.Hold:
                    if (_fireTimer <= 0f)
                    {
                        if (_canSee && InRange()) BeginAim();
                        else ChooseSpot();
                    }
                    break;
            }
            AnimateLegs(dt, _state == State.Move);
        }

        bool InRange()
        {
            float d = (Geometry2D.XZ(transform.position) - Ctx.PlayerFloor).magnitude;
            return d >= PersonalSpace && d <= 5.5f;
        }

        void BeginAim()
        {
            _state = State.Aim;
            _aimTimer = Ctx.Difficulty.TelegraphSeconds;
            Ctx.Audio.PlayAt(Sfx.EnemyCharge, Muzzle, 0.7f);
        }

        void Fire()
        {
            // On vise le haut du buste, pas les yeux : plus lisible et plus confortable.
            var target = Ctx.Head + Vector3.down * 0.25f;
            Ctx.Projectiles.Fire(Muzzle + transform.forward * 0.08f, target, Ctx.Difficulty.ProjectileSpeed);
            Ctx.Audio.PlayAt(Sfx.EnemyShot, Muzzle);
        }

        void ChooseSpot()
        {
            var here = Geometry2D.XZ(transform.position);
            _repathTimer = 3f;
            if (Ctx.Planner.TryFiringSpot(Ctx.PlayerFloor, here, out var spot))
            {
                _path = GridPathfinder.FindPath(Ctx.Grid, here, spot);
                _pathIndex = 0;
                _state = _path.Count > 0 ? State.Move : State.Hold;
            }
            else _state = State.Hold;
            if (_state == State.Hold) _fireTimer = Mathf.Max(_fireTimer, 0.8f);
        }

        /// <summary>Avance le long du chemin. Renvoie false quand le chemin est terminé ou bloqué.</summary>
        bool FollowPath(float dt)
        {
            if (_pathIndex >= _path.Count) return false;
            var pos = Geometry2D.XZ(transform.position);
            var target = _path[_pathIndex];
            var next = Vector2.MoveTowards(pos, target, Speed * dt);
            next += Separation(pos) * dt;

            // Ne jamais entrer dans l'espace personnel du joueur ni sortir de la zone praticable.
            if ((next - Ctx.PlayerFloor).magnitude < PersonalSpace) return false;
            if (!Ctx.Grid.IsWalkable(Ctx.Grid.WorldToCell(next))) return false;

            transform.position = Geometry2D.ToWorld(next, Ctx.FloorY);
            if ((next - target).magnitude < 0.05f) _pathIndex++;
            return true;
        }

        /// <summary>Écarte légèrement les ennemis au sol les uns des autres.</summary>
        Vector2 Separation(Vector2 pos)
        {
            var push = Vector2.zero;
            foreach (var e in Ctx.Enemies)
            {
                if (e == this || !e.Alive || e.Kind == EnemyKind.Drone) continue;
                var d = pos - Geometry2D.XZ(e.transform.position);
                float m = d.magnitude;
                if (m > 1e-3f && m < 0.6f) push += d / m * (0.6f - m) * 1.5f;
            }
            return push;
        }

        void AnimateLegs(float dt, bool walking)
        {
            _walkPhase += dt * (walking ? 9f : 0f);
            float s = walking ? Mathf.Sin(_walkPhase) * 0.05f : 0f;
            _legL.localPosition = new Vector3(-0.1f, 0.2f + Mathf.Max(0, s), s * 0.6f);
            _legR.localPosition = new Vector3(0.1f, 0.2f + Mathf.Max(0, -s), -s * 0.6f);
        }

        protected override void OnHit(Vector3 direction)
        {
            // petit recul visuel, puis riposte un peu plus tard (pas instantanée)
            _fireTimer = Mathf.Max(_fireTimer, 0.6f);
        }
    }
}
