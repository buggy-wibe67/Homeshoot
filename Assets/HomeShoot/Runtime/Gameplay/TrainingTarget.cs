// HomeShoot — cible du tutoriel : sphère verte flottante, détruite en un tir.
using System;
using HomeShoot.Core;
using UnityEngine;

namespace HomeShoot.Gameplay
{
    public sealed class TrainingTarget : MonoBehaviour, IShootable
    {
        Effects _fx;
        GameAudio _audio;
        Vector3 _base;
        float _t;

        public bool Alive { get; private set; }
        public event Action<TrainingTarget> Destroyed;

        public static TrainingTarget Create(Transform parent, Vector3 position, Effects fx, GameAudio audio)
        {
            var go = new GameObject("TrainingTarget");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            Prims.Part(go.transform, PrimitiveType.Sphere, Mat.Target, Vector3.zero, Vector3.one * 0.22f);
            Prims.Part(go.transform, PrimitiveType.Cylinder, Mat.RobotBody, Vector3.zero, new Vector3(0.3f, 0.01f, 0.3f), new Vector3(90f, 0f, 0f));
            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.15f;
            Prims.MakeKinematic(go);
            var t = go.AddComponent<TrainingTarget>();
            t._fx = fx;
            t._audio = audio;
            t._base = position;
            t._t = UnityEngine.Random.Range(0f, 6f);
            t.Alive = true;
            return t;
        }

        void Update()
        {
            _t += Time.deltaTime;
            transform.position = _base + new Vector3(0f, Mathf.Sin(_t * 1.5f) * 0.05f, 0f);
            transform.Rotate(0f, 40f * Time.deltaTime, 0f, Space.World);
        }

        public void TakeHit(int damage, Vector3 point, Vector3 direction)
        {
            if (!Alive) return;
            Alive = false;
            _fx.Explosion(transform.position, 6, 0.05f);
            _audio.PlayAt(Sfx.Explosion, transform.position, 0.6f);
            Destroyed?.Invoke(this);
            Destroy(gameObject);
        }
    }
}
