// HomeShoot — effets visuels légers en pool : débris d'explosion, éclairs d'impact.
using System.Collections.Generic;
using HomeShoot.Core;
using UnityEngine;

namespace HomeShoot.Gameplay
{
    /// <summary>Effets visuels légers, tous mis à jour par un seul composant (pas de physique, pas d'allocation en jeu).</summary>
    public sealed class Effects : MonoBehaviour
    {
        struct Piece
        {
            public Transform T;
            public Vector3 Velocity;
            public Vector3 Spin;
            public float Life;
            public float MaxLife;
            public float Size;
            public bool Gravity;
        }

        const int DebrisCount = 64;
        const int FlashCount = 16;
        readonly List<Piece> _active = new List<Piece>();
        readonly Stack<Transform> _debris = new Stack<Transform>();
        readonly Stack<Transform> _flashes = new Stack<Transform>();
        float _floorY;

        public static Effects Create(Transform parent)
        {
            var go = new GameObject("Effects");
            go.transform.SetParent(parent, false);
            var e = go.AddComponent<Effects>();
            for (int i = 0; i < DebrisCount; i++) e._debris.Push(e.Make(PrimitiveType.Cube, Mat.Debris));
            for (int i = 0; i < FlashCount; i++) e._flashes.Push(e.Make(PrimitiveType.Sphere, Mat.HitFlash));
            return e;
        }

        Transform Make(PrimitiveType t, Mat m)
        {
            var tr = Prims.Part(transform, t, m, Vector3.zero, Vector3.one * 0.05f);
            tr.gameObject.SetActive(false);
            return tr;
        }

        public void SetFloor(float y) => _floorY = y;

        public void Explosion(Vector3 pos, int pieces = 10, float size = 0.07f)
        {
            Flash(pos, 0.45f, 0.18f);
            for (int i = 0; i < pieces && _debris.Count > 0; i++)
            {
                var t = _debris.Pop();
                t.gameObject.SetActive(true);
                t.position = pos;
                t.rotation = Random.rotation;
                var v = Random.insideUnitSphere * 2.2f;
                v.y = Mathf.Abs(v.y) + 1.2f;
                _active.Add(new Piece { T = t, Velocity = v, Spin = Random.insideUnitSphere * 540f, Life = 0f, MaxLife = 1.3f, Size = size * Random.Range(0.6f, 1.3f), Gravity = true });
            }
        }

        public void Flash(Vector3 pos, float size, float seconds)
        {
            if (_flashes.Count == 0) return;
            var t = _flashes.Pop();
            t.gameObject.SetActive(true);
            t.position = pos;
            _active.Add(new Piece { T = t, Life = 0f, MaxLife = seconds, Size = size, Gravity = false });
        }

        public void Impact(Vector3 pos) => Flash(pos, 0.08f, 0.08f);

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var p = _active[i];
                p.Life += dt;
                float k = p.Life / p.MaxLife;
                if (k >= 1f)
                {
                    p.T.gameObject.SetActive(false);
                    (p.Gravity ? _debris : _flashes).Push(p.T);
                    _active.RemoveAt(i);
                    continue;
                }
                if (p.Gravity)
                {
                    p.Velocity += Vector3.down * (9.81f * dt);
                    var pos = p.T.position + p.Velocity * dt;
                    if (pos.y < _floorY + p.Size * 0.5f)
                    {
                        pos.y = _floorY + p.Size * 0.5f;
                        p.Velocity = new Vector3(p.Velocity.x * 0.6f, -p.Velocity.y * 0.35f, p.Velocity.z * 0.6f);
                    }
                    p.T.position = pos;
                    p.T.Rotate(p.Spin * dt, Space.Self);
                    p.T.localScale = Vector3.one * (p.Size * (1f - k * k));
                }
                else
                {
                    p.T.localScale = Vector3.one * (p.Size * (0.4f + 0.6f * k));
                    if (k > 0.6f) p.T.localScale *= 1f - (k - 0.6f) * 2f;
                }
                _active[i] = p;
            }
        }

        public void ClearAll()
        {
            foreach (var p in _active)
            {
                p.T.gameObject.SetActive(false);
                (p.Gravity ? _debris : _flashes).Push(p.T);
            }
            _active.Clear();
        }
    }
}
