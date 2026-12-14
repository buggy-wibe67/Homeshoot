// HomeShoot — diagnostic de performances : images/s, temps moyen et pire image sur 1 s, budget visé.
// Affiché près de la main gauche. Pour des mesures fiables CPU/GPU sur casque : OVR Metrics Tool.
using HomeShoot.Core;
using HomeShoot.UI;
using UnityEngine;

namespace HomeShoot.Diagnostics
{
    public sealed class PerfHud : MonoBehaviour
    {
        TextMesh _text;
        Transform _anchor;
        float _accum;
        int _frames;
        float _worst;
        int _overBudget;
        public string Extra = "";

        /// <summary>Dernière mesure (pour les journaux).</summary>
        public float LastFps { get; private set; }
        public float LastWorstMs { get; private set; }

        public static PerfHud Create(Transform parent, Transform anchor)
        {
            var go = new GameObject("PerfHud");
            go.transform.SetParent(parent, false);
            var h = go.AddComponent<PerfHud>();
            h._anchor = anchor;
            var t = WorldText.Create(go.transform, Vector3.zero, "", new Color(0.6f, 1f, 0.6f), 0.0035f, 40);
            h._text = t.GetComponent<TextMesh>();
            h._text.anchor = TextAnchor.LowerLeft;
            h._text.alignment = TextAlignment.Left;
            go.SetActive(GameSettings.ShowPerfHud);
            return h;
        }

        public void Toggle()
        {
            GameSettings.ShowPerfHud = !GameSettings.ShowPerfHud;
            gameObject.SetActive(GameSettings.ShowPerfHud);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float budget = 1f / Mathf.Max(30f, GameSettings.RefreshRateHz);
            _accum += dt;
            _frames++;
            if (dt > _worst) _worst = dt;
            if (dt > budget * 1.5f) _overBudget++;

            if (_accum >= 1f)
            {
                LastFps = _frames / _accum;
                LastWorstMs = _worst * 1000f;
                _text.text = $"{LastFps:0} img/s   moy. {1000f * _accum / _frames:0.0} ms   budget {budget * 1000f:0.0} ms\n" +
                             $"pire {LastWorstMs:0.0} ms   images lentes {_overBudget}\n{Extra}";
                _accum = 0; _frames = 0; _worst = 0; _overBudget = 0;
            }

            if (_anchor != null)
            {
                transform.SetPositionAndRotation(_anchor.position + _anchor.up * 0.15f, _anchor.rotation); // au-dessus du HUD de jeu du poignet
            }
        }
    }
}
