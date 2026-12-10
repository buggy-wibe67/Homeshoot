// HomeShoot — drone : vole dans la pièce entre 1 m et le plafond, sans traverser murs ni meubles
// (chaque trajet est vérifié contre la géométrie de la pièce), garde ses distances et tire après un avertissement.
using HomeShoot.Core;
using HomeShoot.Room;
using UnityEngine;

namespace HomeShoot.Gameplay
{
    public sealed class DroneEnemy : EnemyBase
    {
        public const float Speed = 0.9f;
        const float MinDistance = 1.7f;
        const float MaxDistance = 3.4f;

        Vector3 _waypoint;
        Vector3 _velocity;
        float _retarget;
        float _fireTimer;
        float _aimTimer;
        bool _aiming;
        float _bob;
        Transform _rotorA, _rotorB;

        protected override float EyeBaseScale => 0.06f;

        protected override void BuildVisual()
        {
            Kind = EnemyKind.Drone;
            Visual = new GameObject("Visual").transform;
            Visual.SetParent(transform, false);
            Prims.Part(Visual, PrimitiveType.Sphere, Mat.DroneBody, Vector3.zero, new Vector3(0.3f, 0.2f, 0.3f));
            Prims.Part(Visual, PrimitiveType.Cube, Mat.RobotBody, Vector3.zero, new Vector3(0.62f, 0.03f, 0.05f));
            _rotorA = Prims.Part(Visual, PrimitiveType.Cylinder, Mat.RobotAccent, new Vector3(-0.31f, 0.04f, 0), new Vector3(0.18f, 0.005f, 0.18f));
            _rotorB = Prims.Part(Visual, PrimitiveType.Cylinder, Mat.RobotAccent, new Vector3(0.31f, 0.04f, 0), new Vector3(0.18f, 0.005f, 0.18f));
            Eye = Prims.Part(Visual, PrimitiveType.Sphere, Mat.EnemyEye, new Vector3(0, -0.02f, 0.14f), Vector3.one * EyeBaseScale);

            var col = gameObject.AddComponent<SphereCollider>();
            col.radius = 0.24f;
            Prims.MakeKinematic(gameObject);
        }

        protected override void OnSpawn()
        {
            _waypoint = transform.position;
            _velocity = Vector3.zero;
            _retarget = 0f;
            _fireTimer = 1.5f + Random.Range(0f, 1f);
            _aiming = false;
            _bob = Random.Range(0f, 6f);
        }

        protected override void Tick(float dt)
        {
            _rotorA.Rotate(0f, 1440f * dt, 0f, Space.Self);
            _rotorB.Rotate(0f, -1440f * dt, 0f, Space.Self);
            if (Age < MaterializeSeconds) return;
            FacePlayer(dt, 200f);
            _fireTimer -= dt;

            if (_aiming)
            {
                // en visée, le drone ralentit fortement : l'avertissement reste lisible
                _velocity = Vector3.MoveTowards(_velocity, Vector3.zero, 2f * dt);
                _aimTimer -= dt;
                SetEyeCharge(1f - Mathf.Clamp01(_aimTimer / Ctx.Difficulty.TelegraphSeconds));
                if (_aimTimer <= 0f)
                {
                    _aiming = false;
                    SetEyeCharge(0f);
                    if (CanSeePlayer())
                    {
                        Ctx.Projectiles.Fire(Muzzle, Ctx.Head + Vector3.down * 0.25f, Ctx.Difficulty.ProjectileSpeed * 1.1f);
                        Ctx.Audio.PlayAt(Sfx.EnemyShot, Muzzle);
                    }
                    _fireTimer = Ctx.FireCooldown * Random.Range(0.9f, 1.3f);
                    _retarget = 0f;
                }
            }
            else
            {
                _retarget -= dt;
                if (_retarget <= 0f || (transform.position - _waypoint).magnitude < 0.15f) PickWaypoint();
                var desired = (_waypoint - transform.position);
                desired = desired.magnitude > 0.01f ? desired.normalized * Speed : Vector3.zero;
                _velocity = Vector3.MoveTowards(_velocity, desired, 1.5f * dt);
                if (_fireTimer <= 0f && CanSeePlayer() && DistanceToPlayer() >= MinDistance * 0.8f)
                {
                    _aiming = true;
                    _aimTimer = Ctx.Difficulty.TelegraphSeconds;
                    Ctx.Audio.PlayAt(Sfx.EnemyCharge, Muzzle, 0.6f);
                }
            }

            var next = transform.position + _velocity * dt;
            if (Ctx.Planner.IsValidAirPosition(next) && (next - Ctx.Head).magnitude > 1.0f) transform.position = next;
            else { _velocity = Vector3.zero; _retarget = 0f; }

            _bob += dt * 2.2f;
            Visual.localPosition = new Vector3(0f, Mathf.Sin(_bob) * 0.03f, 0f);
        }

        float DistanceToPlayer() => (transform.position - Ctx.Head).magnitude;

        void PickWaypoint()
        {
            _retarget = Random.Range(2.5f, 4.5f);
            var head = Ctx.Head;
            var here = transform.position;
            float top = Ctx.FloorY + Ctx.Room.EffectiveCeiling - 0.45f;
            for (int attempt = 0; attempt < 16; attempt++)
            {
                float ang = Random.Range(0f, 360f);
                // dans une petite pièce, on accepte de se rapprocher un peu (jamais à moins de 1,2 m)
                float minD = attempt < 8 ? MinDistance : 1.2f;
                float dist = Random.Range(minD, MaxDistance);
                var flat = Geometry2D.RotateYaw(new Vector2(0f, dist), ang);
                float y = Mathf.Min(top, Ctx.FloorY + Random.Range(1.2f, 2.1f));
                var p = new Vector3(head.x + flat.x, y, head.z + flat.y);
                if ((p - here).magnitude > 2.5f) p = here + (p - here).normalized * 2.5f;
                if (!Ctx.Planner.IsValidAirPosition(p)) continue;
                if ((p - head).magnitude < minD) continue;
                // trajet : ne pas passer près de la tête du joueur, ne traverser ni mur ni meuble
                if (CombatMath.DistancePointSegment(head, here, p) < Mathf.Min(1.1f, minD - 0.1f)) continue;
                if (RoomRaycast.Blocked(here, p, out _)) continue;
                if (!PathInAir(here, p)) continue;
                _waypoint = p;
                return;
            }
            _waypoint = here; // aucune bonne position : il reste sur place et réessaiera
        }

        bool PathInAir(Vector3 a, Vector3 b)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 0.25f));
            for (int i = 1; i <= steps; i++)
                if (!Ctx.Planner.IsValidAirPosition(Vector3.Lerp(a, b, i / (float)steps))) return false;
            return true;
        }
    }
}
