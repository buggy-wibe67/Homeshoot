// HomeShoot — panneau flottant lisible, construit par code (UGUI, aucune ressource externe).
// Il suit la tête "paresseusement" : il ne bouge que si le joueur tourne nettement la tête,
// pour rester lisible sans coller au regard.
using UnityEngine;
using UnityEngine.UI;

namespace HomeShoot.UI
{
    public sealed class FloatingPanel : MonoBehaviour
    {
        [Tooltip("Distance du panneau devant les yeux (m).")]
        public float distance = 1.1f;
        [Tooltip("Décalage vertical sous le regard (m).")]
        public float verticalOffset = -0.15f;
        [Tooltip("Angle au-delà duquel le panneau se recentre (degrés).")]
        public float recenterAngle = 28f;
        public float followSpeed = 4f;

        Transform _head;
        Text _title;
        Text _body;
        Text _footer;
        bool _recentering;

        public static FloatingPanel Create(string name = "HomeShoot Panel")
        {
            var go = new GameObject(name);
            var panel = go.AddComponent<FloatingPanel>();
            panel.Build();
            return panel;
        }

        void Build()
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)transform;
            rt.sizeDelta = new Vector2(900, 560);
            rt.localScale = Vector3.one * 0.001f; // 900 px => 0,9 m

            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(transform, false);
            Stretch((RectTransform)bg.transform);
            bg.GetComponent<Image>().color = new Color(0.05f, 0.07f, 0.12f, 0.88f);

            _title = MakeText("Title", font, 46, FontStyle.Bold, TextAnchor.UpperLeft);
            Anchor(_title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -90), new Vector2(-30, -20));

            _body = MakeText("Body", font, 32, FontStyle.Normal, TextAnchor.UpperLeft);
            Anchor(_body.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(30, 110), new Vector2(-30, -100));

            _footer = MakeText("Footer", font, 34, FontStyle.Bold, TextAnchor.LowerLeft);
            _footer.color = new Color(1f, 0.85f, 0.3f);
            Anchor(_footer.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(30, 20), new Vector2(-30, 105));
        }

        Text MakeText(string n, Font font, int size, FontStyle style, TextAnchor align)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(transform, false);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = align;
            t.color = Color.white;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.supportRichText = true;
            return t;
        }

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }

        static void Anchor(RectTransform r, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
        {
            r.anchorMin = min;
            r.anchorMax = max;
            r.offsetMin = offMin;
            r.offsetMax = offMax;
        }

        public void Show(string title, string body, string footer)
        {
            gameObject.SetActive(true);
            _title.text = title;
            _body.text = body;
            _footer.text = footer;
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>Replace immédiatement le panneau devant le joueur.</summary>
        public void SnapInFront()
        {
            if (!EnsureHead()) return;
            transform.SetPositionAndRotation(TargetPosition(), TargetRotation(TargetPosition()));
        }

        bool EnsureHead()
        {
            if (_head == null && Camera.main != null) _head = Camera.main.transform;
            return _head != null;
        }

        Vector3 TargetPosition()
        {
            var fwd = Vector3.ProjectOnPlane(_head.forward, Vector3.up);
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            return _head.position + fwd.normalized * distance + Vector3.up * verticalOffset;
        }

        Quaternion TargetRotation(Vector3 pos)
        {
            var away = pos - _head.position;
            away.y = 0;
            return away.sqrMagnitude < 1e-4f ? transform.rotation : Quaternion.LookRotation(away.normalized, Vector3.up);
        }

        void LateUpdate()
        {
            if (!EnsureHead()) return;
            var toPanel = transform.position - _head.position;
            float angle = Vector3.Angle(Vector3.ProjectOnPlane(_head.forward, Vector3.up), Vector3.ProjectOnPlane(toPanel, Vector3.up));
            float dist = toPanel.magnitude;
            if (angle > recenterAngle || dist > distance * 1.6f || dist < distance * 0.5f) _recentering = true;

            if (_recentering)
            {
                // unscaledDeltaTime : le panneau doit rester utilisable pendant la pause (timeScale = 0).
                float k = 1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime);
                var target = TargetPosition();
                transform.position = Vector3.Lerp(transform.position, target, k);
                transform.rotation = Quaternion.Slerp(transform.rotation, TargetRotation(target), k);
                if ((transform.position - target).sqrMagnitude < 0.0004f) _recentering = false;
            }
        }
    }
}
