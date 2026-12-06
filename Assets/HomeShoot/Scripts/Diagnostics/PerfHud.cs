// HomeShoot — petit affichage de diagnostic (images/s, temps d'image, pire image, fréquence).
// Bascule : clic du joystick gauche. À compléter par OVR Metrics Tool sur le casque pour les
// mesures fiables CPU/GPU.
#if HOMESHOOT_META
using HomeShoot.Core;
using UnityEngine;

namespace HomeShoot.Diagnostics
{
    public sealed class PerfHud : MonoBehaviour
    {
        public float sampleWindow = 1f;
        public Vector3 offsetFromHead = new Vector3(-0.25f, -0.25f, 0.8f);

        TextMesh _text;
        float _accum;
        int _frames;
        float _worst;
        string _extra = "";

        void Start()
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("PerfHud Text");
            go.transform.SetParent(transform, false);
            _text = go.AddComponent<TextMesh>();
            _text.font = font;
            _text.fontSize = 40;
            _text.characterSize = 0.004f;
            _text.anchor = TextAnchor.LowerLeft;
            _text.color = new Color(0.6f, 1f, 0.6f);
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            go.SetActive(GameSettings.ShowPerfHud);
        }

        public void SetExtra(string extra) => _extra = extra ?? "";

        void Update()
        {
            if (OVRInput.GetDown(OVRInput.Button.PrimaryThumbstick))
            {
                GameSettings.ShowPerfHud = !GameSettings.ShowPerfHud;
                _text.gameObject.SetActive(GameSettings.ShowPerfHud);
            }

            float dt = Time.unscaledDeltaTime;
            _accum += dt;
            _frames++;
            if (dt > _worst) _worst = dt;

            if (_accum >= sampleWindow)
            {
                float fps = _frames / _accum;
                float ms = 1000f * _accum / _frames;
                float hz = OVRPlugin.systemDisplayFrequency;
                float budget = hz > 0 ? 1000f / hz : 0f;
                _text.text = $"{fps:0} img/s  {ms:0.0} ms (budget {budget:0.0} ms @ {hz:0} Hz)\npire image {_worst * 1000f:0.0} ms\n{_extra}";
                _accum = 0; _frames = 0; _worst = 0;
            }

            var cam = Camera.main;
            if (cam != null && _text.gameObject.activeSelf)
            {
                var t = cam.transform;
                _text.transform.SetPositionAndRotation(t.TransformPoint(offsetFromHead), t.rotation);
            }
        }
    }
}
#endif
