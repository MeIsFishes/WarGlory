using BbxCommon.Ui;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public static class CrownSettlementPartUiBuilder
    {
        public static void Build()
        {
            const string path = "Assets/Resources/Crown/Art/UI/Crown_SettlementPartSurface.mat";
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Crown/Art/UI/Crown_VillageForeground.shader");
            if (shader == null) throw new System.InvalidOperationException("Missing settlement surface shader");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
            material = new Material(shader); AssetDatabase.CreateAsset(material, path);
            material.shader = shader;
            material.SetInt("_VillageStencilOp", 2);
            material.SetFloat("_ContactShadow", 0);
            material.SetFloat("_ChromaMatte", 0);
            material.SetFloat("_AdaptRoad", 0);
            material.SetFloat("_OwnershipTint", 0);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            }
            var root = CrownUiEditor.Rect("CrownSettlementPart", null, 0, 0, 48, 48);
            var view = root.gameObject.AddComponent<CrownSettlementPartView>();
            view.Drawing = CrownUiEditor.Rect("Drawing", root, 0, 0, 0, 0);
            view.Body = Image("Body", view.Drawing, material);
            view.Smoke = Image("Smoke", view.Drawing, null);
            view.Mallet = Image("Mallet", view.Drawing, null);
            CrownSpriteEditor.ConfigurePart(view);CrownUiEditor.Save(view, "CrownSettlementPart", true);
        }

        private static CrownSpriteVisual Image(string name, Transform parent, Material material)
        {
            var image = CrownUiEditor.Rect(name, parent, 0, 0, 48, 48).gameObject.AddComponent<CrownSpriteVisual>();
            image.enabled = false;
            image.material = material;
            return image;
        }
    }
}
