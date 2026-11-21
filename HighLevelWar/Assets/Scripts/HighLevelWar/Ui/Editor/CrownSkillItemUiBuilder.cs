using UnityEngine;
namespace HighLevelWar
{
    public static class CrownSkillItemUiBuilder
    {
        public static void Build()
        {
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var temporary=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(temporary);
                CrownUiEditor.EnsureFolders();var root=CrownUiEditor.Rect("CrownSkillItem",null,0,0,CrownSkillItemView.ButtonSize,CrownSkillItemView.ButtonSize);var v=root.gameObject.AddComponent<CrownSkillItemView>();
                root.anchorMin=root.anchorMax=new Vector2(.5f,.5f);
                var hit=CrownUiEditor.Image("Select",root,0,0,CrownSkillItemView.ButtonSize,CrownSkillItemView.ButtonSize,Color.clear);hit.raycastTarget=true;
                v.Select=hit.gameObject.AddComponent<UnityEngine.UI.Button>();v.Select.targetGraphic=hit;v.Select.transition=UnityEngine.UI.Selectable.Transition.None;
                CrownUiEditor.Image("Frame",v.Select.transform,0,0,80,80,new Color(.58f,.43f,.22f));
                CrownUiEditor.Image("IconBackground",v.Select.transform,0,0,76,76,new Color(.043f,.129f,.251f));
                v.Icon=CrownUiEditor.Rect("Icon",v.Select.transform,0,0,CrownSkillItemView.IconSize,CrownSkillItemView.IconSize).gameObject.AddComponent<UnityEngine.UI.RawImage>();
                v.Icon.color=Color.white;v.Icon.raycastTarget=false;
                v.Selection=CrownUiEditor.Image("Selection",v.Select.transform,0,0,88,88,new Color(.65f,.85f,1,.9f));
                v.Selection.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_SelectionFrame.png");v.Selection.type=UnityEngine.UI.Image.Type.Sliced;v.Selection.enabled=false;
                v.Grayscale=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/UI/CrownTechnologyGrayscale.mat");
                if(v.Grayscale==null)throw new System.InvalidOperationException("Missing shared UI grayscale material");
                // 30% overhang on each axis relative to the 80 x 80 icon frame.
                v.SpCostIcon=CrownUiEditor.Rect("SpCost",v.Select.transform,34,-34,30,30).gameObject.AddComponent<UnityEngine.UI.RawImage>();
                v.SpCostIcon.texture=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_SpDroplet.png");
                v.SpCostIcon.uvRect=new Rect(.08f,.02f,.84f,.96f);v.SpCostIcon.raycastTarget=false;
                v.SpCostText=CrownUiEditor.Text("Cost",v.SpCostIcon.transform,"",0,0,25,25,18);
                v.SpCostText.font=CrownUiEditor.SerifFont();v.SpCostText.fontSharedMaterial=CrownUiEditor.FeedbackTextMaterial();
                v.SpCostText.color=Color.white;v.SpCostText.alignment=TMPro.TextAlignmentOptions.Center;v.SpCostText.enableWordWrapping=false;
                v.SpCostText.enableAutoSizing=true;v.SpCostText.fontSizeMin=8;v.SpCostText.fontSizeMax=18;v.SpCostText.UpdateMeshPadding();
                v.DurationBackground=CrownUiEditor.Image("DurationBadge",v.Select.transform,30,30,36,26,new Color(.08f,.14f,.25f,.96f));
                v.DurationBackground.raycastTarget=false;
                v.DurationText=CrownUiEditor.Text("Duration",v.DurationBackground.transform,"",0,0,34,24,16);
                v.DurationText.alignment=TMPro.TextAlignmentOptions.Center;v.DurationText.enableWordWrapping=false;v.DurationBackground.gameObject.SetActive(false);
                v.Hotkey=CrownUiEditor.Text("Hotkey",v.Select.transform,"",-CrownSkillItemView.IconSize*.5f,-CrownSkillItemView.IconSize*.5f,24,24,24);
                const string hotkeyMaterialPath="Assets/Resources/Crown/UI/CrownSkillHotkeyText.mat";
                var hotkeyMaterial=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(hotkeyMaterialPath);
                if(hotkeyMaterial==null)
                {
                    hotkeyMaterial=new Material(CrownUiEditor.FeedbackTextMaterial());
                    UnityEditor.AssetDatabase.CreateAsset(hotkeyMaterial,hotkeyMaterialPath);
                }
                hotkeyMaterial.SetFloat("_OutlineWidth",.4f);UnityEditor.EditorUtility.SetDirty(hotkeyMaterial);
                v.Hotkey.font=CrownUiEditor.SerifFont();v.Hotkey.fontSharedMaterial=hotkeyMaterial;
                v.Hotkey.fontStyle=TMPro.FontStyles.Bold;v.Hotkey.color=Color.white;
                v.Hotkey.alignment=TMPro.TextAlignmentOptions.MidlineGeoAligned;v.Hotkey.enableWordWrapping=false;
                v.Hotkey.raycastTarget=false;v.Hotkey.UpdateMeshPadding();v.Hotkey.gameObject.SetActive(false);
                v.Hover=v.Select.gameObject.AddComponent<BbxCommon.Ui.UiEventListener>();CrownUiEditor.Save(v,"CrownSkillItem",true);
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temporary,true);
            }
        }
    }
}
