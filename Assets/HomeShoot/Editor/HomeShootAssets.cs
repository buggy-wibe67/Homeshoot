// HomeShoot — création des matériaux et de la palette (aucun asset externe ni payant).
// Si le shader d'occultation par la profondeur ne compile pas avec la version installée du SDK Meta,
// on bascule automatiquement sur le shader sans occultation et on le signale.
using System.IO;
using HomeShoot.Core;
using UnityEditor;
using UnityEngine;

namespace HomeShoot.EditorTools
{
    public static class HomeShootAssets
    {
        public const string Root = "Assets/HomeShoot/Generated";
        public const string PalettePath = Root + "/HomeShootPalette.asset";

        [MenuItem("HomeShoot/Outils/Recréer les matériaux", priority = 20)]
        public static VisualPalette CreateOrUpdate()
        {
            Directory.CreateDirectory(Root + "/Materials");
            AssetDatabase.Refresh();

            var occluded = Shader.Find(VisualPalette.ToonOccludedShader);
            bool occludedOk = occluded != null && !ShaderUtil.ShaderHasError(occluded);
            if (!occludedOk)
                Debug.LogWarning("[HomeShoot][Assets] Shader HomeShoot/ToonOccluded indisponible ou en erreur : les ennemis n'auront pas l'occultation dynamique (Depth API). Vérifiez la version du Meta XR Core SDK.");

            var palette = AssetDatabase.LoadAssetAtPath<VisualPalette>(PalettePath);
            if (palette == null)
            {
                palette = ScriptableObject.CreateInstance<VisualPalette>();
                AssetDatabase.CreateAsset(palette, PalettePath);
            }
            palette.entries.Clear();

            foreach (Mat id in System.Enum.GetValues(typeof(Mat)))
            {
                var spec = VisualPalette.SpecFor(id);
                var shaderName = spec.Shader == VisualPalette.ToonOccludedShader && !occludedOk ? VisualPalette.ToonShader : spec.Shader;
                var shader = Shader.Find(shaderName);
                if (shader == null)
                {
                    Debug.LogError($"[HomeShoot][Assets] Shader introuvable : {shaderName} (le projet utilise-t-il URP ?)");
                    continue;
                }
                string path = $"{Root}/Materials/HS_{id}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.shader = shader;
                VisualPalette.Configure(mat, spec);
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
                palette.entries.Add(new VisualPalette.Entry { id = id, material = mat });
            }
            EditorUtility.SetDirty(palette);
            AssetDatabase.SaveAssets();
            Debug.Log($"[HomeShoot][Assets] {palette.entries.Count} matériaux prêts (occultation dynamique : {(occludedOk ? "oui" : "non")}).");
            return palette;
        }
    }
}
