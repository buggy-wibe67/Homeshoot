// HomeShoot — arme du joueur, tenue par la main qui vise : tir instantané (rayon), surchauffe,
// laser de visée, rayon lumineux bref, vibration et son. Le visuel est construit en primitives.
using System;
using HomeShoot.Core;
using HomeShoot.Player;
using UnityEngine;

namespace HomeShoot.Gameplay
{
    public sealed class Blaster : MonoBehaviour
    {
        public const float Range = 12f;
        public const int Damage = 1;

        IPlayerRig _rig;
        GameAudio _audio;
        Effects _fx;
        Transform _muzzle;
        Transform _heatBar;
        Renderer _heatRenderer;
        Material _heatMat;
        LineRenderer _beam;
        LineRenderer _laser;
        Transform _laserDot;
        float _beamTimer;

        public readonly BlasterHeat Heat = new BlasterHeat();
        /// <summary>Tir effectué : (a touché une cible).</summary>
        public event Action<bool> Fired;

        public static Blaster Create(Transform parent, IPlayerRig rig, GameAudio audio, Effects fx)
        {
            var go = new GameObject("Blaster");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<Blaster>();
            b._rig = rig;
            b._audio = audio;
            b._fx = fx;
            b.Build();
            return b;
        }

        void Build()
        {
            var t = transform;
            Prims.Part(t, PrimitiveType.Cube, Mat.Blaster, new Vector3(0, 0, 0.06f), new Vector3(0.045f, 0.055f, 0.2f));
            Prims.Part(t, PrimitiveType.Cube, Mat.Blaster, new Vector3(0, -0.06f, -0.01f), new Vector3(0.035f, 0.09f, 0.045f), new Vector3(15f, 0, 0));
            Prims.Part(t, PrimitiveType.Cylinder, Mat.PlayerBeam, new Vector3(0, 0.005f, 0.17f), new Vector3(0.03f, 0.012f, 0.03f), new Vector3(90f, 0, 0));
            _heatBar = Prims.Part(t, PrimitiveType.Cube, Mat.Target, new Vector3(0, 0.032f, 0.06f), new Vector3(0.012f, 0.008f, 0.16f));
            _heatRenderer = _heatBar.GetComponent<Renderer>();
            _heatMat = new Material(_heatRenderer.sharedMaterial) { name = "HS_HeatBar" };
            _heatRenderer.sharedMaterial = _heatMat;
            _muzzle = new GameObject("Muzzle").transform;
            _muzzle.SetParent(t, false);
            _muzzle.localPosition = new Vector3(0, 0.005f, 0.18f);

            _beam = MakeLine("Beam", 0.012f, new Color(0.4f, 1f, 1f, 1f));
            _beam.enabled = false;
            _laser = MakeLine("AimLaser", 0.002f, new Color(1f, 0.25f, 0.25f, 0.55f));
            _laserDot = Prims.Part(transform.parent != null ? transform.parent : transform, PrimitiveType.Sphere, Mat.EnemyEye, Vector3.zero, Vector3.one * 0.015f);
            _laserDot.SetParent(null, true);
        }

        LineRenderer MakeLine(string name, float width, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.startWidth = width;
            lr.endWidth = width * 0.6f;
            lr.startColor = color;
            lr.endColor = new Color(color.r, color.g, color.b, color.a * 0.3f);
            lr.sharedMaterial = VisualPalette.Resolve(Mat.PlayerBeam);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
            if (_laserDot != null) _laserDot.gameObject.SetActive(visible && GameSettings.AimLaser);
        }

        void OnDestroy()
        {
            if (_laserDot != null) Destroy(_laserDot.gameObject);
        }

        /// <summary>Appelé par la session de jeu à chaque image (rien ne se passe en pause : dt = 0).</summary>
        public void Tick(float dt, bool triggerHeld)
        {
            if (!gameObject.activeSelf) return;
            // suit la main qui vise
            var hand = _rig.AimHand;
            transform.SetPositionAndRotation(hand.position, hand.rotation);

            var ray = new Ray(_muzzle.position, _muzzle.forward);
            bool any = RoomRaycast.Shoot(ray, Range, out var hit, out var target);
            var end = any ? hit.point : ray.GetPoint(Range);

            bool laser = GameSettings.AimLaser;
            _laser.enabled = laser;
            _laserDot.gameObject.SetActive(laser && any);
            if (laser)
            {
                _laser.SetPosition(0, _muzzle.position);
                _laser.SetPosition(1, end);
                if (any) _laserDot.position = hit.point - ray.direction * 0.01f;
            }

            if (dt > 0f && Heat.Tick(dt, triggerHeld))
            {
                _beam.enabled = true;
                _beam.SetPosition(0, _muzzle.position);
                _beam.SetPosition(1, end);
                _beamTimer = 0.05f;
                _audio.PlayPlayer(Sfx.Shot, 0.55f);
                _fx.Flash(_muzzle.position, 0.05f, 0.05f);
                if (GameSettings.Haptics) _rig.Haptic(0.35f, 0.04f);
                bool hitTarget = target != null;
                if (hitTarget) target.TakeHit(Damage, hit.point, ray.direction);
                else if (any) _fx.Impact(hit.point);
                Fired?.Invoke(hitTarget);
            }
            if (_beamTimer > 0f)
            {
                _beamTimer -= dt;
                if (_beamTimer <= 0f) _beam.enabled = false;
            }

            // barre de chaleur : verte -> rouge, clignote en surchauffe
            float h = Heat.Heat;
            _heatBar.localScale = new Vector3(0.012f, 0.008f, Mathf.Max(0.005f, 0.16f * h));
            _heatBar.localPosition = new Vector3(0, 0.032f, 0.06f - 0.08f * (1f - h));
            var c = Heat.Overheated ? (Mathf.Repeat(Time.time * 6f, 1f) < 0.5f ? Color.red : new Color(0.4f, 0f, 0f)) : Color.Lerp(new Color(0.2f, 1f, 0.4f), new Color(1f, 0.5f, 0.1f), h);
            _heatMat.SetColor("_Color", c);
            _heatMat.SetColor("_EmissionColor", c);
        }

        public void ResetState()
        {
            Heat.Reset();
            _beam.enabled = false;
            _beamTimer = 0f;
        }
    }
}
