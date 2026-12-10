// HomeShoot — texte 3D simple (police intégrée), pour les étiquettes de la pièce et les indications.
using UnityEngine;

namespace HomeShoot.UI
{
    public static class WorldText
    {
        static Font _font;
        public static Font Font => _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static GameObject Create(Transform parent, Vector3 worldPos, string text, Color color, float characterSize, int fontSize = 48)
        {
            var go = new GameObject("Texte");
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = Font;
            tm.text = text;
            tm.fontSize = fontSize;
            tm.characterSize = characterSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = Font.material;
            return go;
        }
    }
}
