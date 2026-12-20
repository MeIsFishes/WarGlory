using UnityEngine;
namespace HighLevelWar
{
    public static class CrownUnitUiBuilder
    {
        public static void ConfigureModules(CrownUnitView view)
        {
            if(view.Modules!=null)return;
            var root=CrownUiEditor.Rect("Modules",view.UnitLayer,0,0,48,48);
            view.Modules=root.gameObject.AddComponent<BbxCommon.Ui.UiList>();
            view.Modules.ArragementType=BbxCommon.Ui.UiList.EArrangement.Manual;
        }
        public static void ConfigureGroundShadow(CrownUnitView view)
        {
            if(view.GroundShadow==null)
                view.GroundShadow=CrownSpriteEditor.GroundShadow(view.UnitLayer,"Crown_Shadow_UnitContact",CrownSpriteOrder.UnitShadow);
        }
        public static void Build()
        {
            if(UnityEditor.EditorApplication.isPlaying)throw new System.InvalidOperationException("Edit Mode only");
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var temporary=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(temporary);BuildContents();
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temporary,true);
            }
        }
        // Only visible Canvas text needs to follow its unit across cameras. Keep every sprite under the fixed overlay.
        public static void ConfigureStatusText(CrownUnitView view)
        {
            view.Feedback.spriteAsset=UnityEditor.AssetDatabase.LoadAssetAtPath<TMPro.TMP_SpriteAsset>(CrownAttributeTooltipUiBuilder.MapIconsPath);
            if(view.StatusTextLayer!=null)return;
            view.StatusTextLayer=CopyRect("StatusTextLayer",view.OverlayLayer,view.OverlayLayer);
            view.StatusTextLayer.anchoredPosition3D=Vector3.zero;
            view.StatusTextFooter=CopyRect("TextFooter",view.StatusTextLayer,view.UnitFooter);
            view.AltValuesRoot=CopyRect("AltValues",view.StatusTextFooter,(RectTransform)view.AltStats.transform);
            view.TemporaryShieldTextBadge=CopyRect("TemporaryShieldTextBadge",view.StatusTextFooter,view.TemporaryShieldBadge);
            view.Status.rectTransform.SetParent(view.StatusTextFooter,false);
            for(int i=0;i<view.StatValues.Length;i++)
            {
                var value=view.StatValues[i].rectTransform;
                var icon=view.StatIcons[i].rectTransform;
                value.SetParent(view.AltValuesRoot,false);
                value.anchoredPosition+=icon.anchoredPosition;
                value.gameObject.SetActive(icon.gameObject.activeSelf);
            }
            view.TemporaryShieldValue.rectTransform.SetParent(view.TemporaryShieldTextBadge,false);
            view.Feedback.rectTransform.SetParent(view.StatusTextLayer,false);
        }
        public static void ConfigureBarriers(CrownUnitView view)
        {
            view.ShieldFill.color=CrownShieldBar.Universal;
            var trail=CrownShieldBar.Universal;
            trail.a=view.ShieldTrail.color.a;
            view.ShieldTrail.color=trail;
            if(view.PhysicalBarrierFill==null)view.PhysicalBarrierFill=Clone("PhysicalShield");
            if(view.MagicalBarrierFill==null)view.MagicalBarrierFill=Clone("MagicalShield");
            view.PhysicalBarrierFill.color=CrownShieldBar.Physical;
            view.MagicalBarrierFill.color=CrownShieldBar.Magical;
            CrownSpriteVisual Clone(string name)
            {
                var part=Object.Instantiate(view.ShieldFill,view.ShieldFill.transform.parent);
                part.name=name;part.enabled=false;
                return part;
            }
        }
        private static RectTransform CopyRect(string name,RectTransform parent,RectTransform source)
        {
            var rect=CrownUiEditor.Rect(name,parent,0,0,0,0);
            rect.anchorMin=source.anchorMin;rect.anchorMax=source.anchorMax;rect.pivot=source.pivot;
            rect.sizeDelta=source.sizeDelta;rect.anchoredPosition3D=source.anchoredPosition3D;
            rect.localRotation=source.localRotation;rect.localScale=source.localScale;
            rect.gameObject.layer=source.gameObject.layer;
            rect.gameObject.SetActive(source.gameObject.activeSelf);
            return rect;
        }
        private static void BuildContents()
        {
            CrownUiEditor.EnsureFolders();var root=CrownUiEditor.Rect("CrownUnit",null,0,0,48,48);var view=root.gameObject.AddComponent<CrownUnitView>();
            view.GroundLayer=CrownUiEditor.Rect("GroundLayer",root,0,0,48,48);
            view.HeroHalo=CrownUiEditor.Rect("HeroHalo",view.GroundLayer,0,0,52,52).gameObject.AddComponent<CrownSpriteVisual>();
            const string haloPath="Assets/Resources/Crown/Art/UI/Crown_HeroHalo.mat";
            var haloMaterial=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(haloPath);
            if(haloMaterial==null)
            {
                var shader=UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Crown/Art/UI/Crown_HeroHalo.shader");
                if(shader==null)throw new System.InvalidOperationException("Missing hero halo shader");
                haloMaterial=new Material(shader);UnityEditor.AssetDatabase.CreateAsset(haloMaterial,haloPath);
            }
            view.HeroHalo.material=haloMaterial;view.HeroHalo.color=new Color(1,.96f,.78f,.85f);view.HeroHalo.enabled=false;
            haloMaterial.SetFloat("_Layer",0);UnityEditor.EditorUtility.SetDirty(haloMaterial);
            view.UnitLayer=CrownUiEditor.Rect("UnitLayer",root,0,0,48,48);
            ConfigureModules(view);
            view.HeroRing=CrownUiEditor.Rect("HeroRing",view.UnitLayer,0,0,52,52).gameObject.AddComponent<CrownSpriteVisual>();
            const string ringPath="Assets/Resources/Crown/Art/UI/Crown_HeroRing.mat";
            var ringMaterial=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(ringPath);
            if(ringMaterial==null){ringMaterial=new Material(haloMaterial.shader);UnityEditor.AssetDatabase.CreateAsset(ringMaterial,ringPath);}
            ringMaterial.SetFloat("_Layer",1);UnityEditor.EditorUtility.SetDirty(ringMaterial);
            view.HeroRing.material=ringMaterial;view.HeroRing.enabled=false;
            view.DrawingGroup=view.UnitLayer.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();
            view.OverlayLayer=CrownUiEditor.Rect("OverlayLayer",root,0,0,48,48);
            view.UnitFooter=CrownUiEditor.Rect("UnitFooter",view.OverlayLayer,0,0,48,48);
            view.PoseEcho=CrownSpriteEditor.Image("PoseEcho",view.UnitLayer,0,3,46,46,Color.white);view.PoseEcho.preserveAspect=true;view.PoseEcho.enabled=false;
            view.Unit=CrownSpriteEditor.Image("Unit",view.UnitLayer,0,3,46,46,Color.white);view.Unit.preserveAspect=true;
            view.GroundLayer.SetParent(view.UnitLayer,false);
            ConfigureGroundShadow(view);
            view.HitFlash=CrownSpriteEditor.Image("HitFlash",view.UnitLayer,0,3,46,46,Color.white);view.HitFlash.preserveAspect=true;view.HitFlash.enabled=false;
            view.Effect=CrownSpriteEditor.Image("Effect",view.OverlayLayer,0,3,46,46,Color.white);view.Effect.preserveAspect=true;view.Effect.enabled=false;
            view.StatusBacking=CrownSpriteEditor.StatusImage("UnitStatusBacking",root,16,-14,14,11,new Color(.025f,.045f,.06f,.88f));
            view.Status=CrownUiEditor.Text("UnitStatus",root,"",16,-14,14,16,10);view.Status.alignment=TMPro.TextAlignmentOptions.Center;view.Status.enableWordWrapping=false;
            view.HealthTrack=CrownSpriteEditor.StatusImage("HealthTrack",root,0,0,32,2,new Color(.025f,.045f,.06f));
            view.HealthTrail=CrownSpriteEditor.StatusImage("HealthTrail",view.HealthTrack.transform,1,0,30,1,new Color(.4f,.82f,.55f,.45f));view.HealthTrail.enabled=false;
            view.HealthFill=CrownSpriteEditor.StatusImage("HealthFill",view.HealthTrack.transform,1,0,30,1,new Color(.4f,.82f,.55f));
            view.ShieldTrack=CrownSpriteEditor.StatusImage("ShieldTrack",root,0,0,32,2,CrownShieldBar.Track);
            view.ShieldTrail=CrownSpriteEditor.StatusImage("ShieldTrail",view.ShieldTrack.transform,1,0,30,1,Color.white*.45f);view.ShieldTrail.enabled=false;
            view.ShieldFill=CrownSpriteEditor.StatusImage("ShieldFill",view.ShieldTrack.transform,1,0,30,1,CrownShieldBar.Universal);
            view.ReloadIcon=CrownSpriteEditor.StatusImage("ReloadIcon",root,-14,14,18,18,Color.white);view.ReloadIcon.preserveAspect=true;
            view.ShieldPulse=CrownSpriteEditor.StatusImage("ShieldPulse",view.UnitFooter,-14,-5,12,12,Color.white);
            view.UnitBounds=CrownUiEditor.Rect("UnitDrawBounds",view.UnitLayer,0,3,46,46);
            view.OcclusionLayer=CrownUiEditor.Rect("OcclusionLayer",root,0,0,48,48);
            view.OcclusionGroup=view.OcclusionLayer.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();view.OcclusionGroup.sortingOrder=CrownSpriteOrder.Ghost;
            view.OcclusionBody=CrownSpriteEditor.Image("Body",view.OcclusionLayer,0,0,46,46,Color.white);
            view.HitFlash.material=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_HitFlash.mat");
            view.ReloadIcon.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_Icon_Hourglass.png");
            view.ShieldPulse.texture=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_AttributeIcons.png");
            view.ShieldPulse.uvRect=new Rect(1f/3f,.5f,1f/3f,.5f);
            foreach(var item in new Transform[]{view.StatusBacking.transform,view.Status.transform,view.HealthTrack.transform,view.ShieldTrack.transform,view.ReloadIcon.transform})item.SetParent(view.UnitFooter,false);
            foreach(var fill in new[]{view.HealthTrail,view.HealthFill,view.ShieldTrail,view.ShieldFill}){fill.rectTransform.anchorMin=fill.rectTransform.anchorMax=new Vector2(0,.5f);fill.rectTransform.pivot=new Vector2(0,.5f);}
            view.Feedback=CrownUiEditor.Text("Feedback",view.OverlayLayer,"",0,23,64,28,16);view.Feedback.alignment=TMPro.TextAlignmentOptions.Center;view.Feedback.enableWordWrapping=false;
            view.Feedback.fontSharedMaterial=CrownUiEditor.FeedbackTextMaterial();view.Feedback.UpdateMeshPadding();
            foreach(var graphic in root.GetComponentsInChildren<UnityEngine.UI.Graphic>())graphic.raycastTarget=false;
            CrownUnitStatusUiLayout.Add(view);ConfigureStatusText(view);
            view.TemporaryShieldGlow=CrownSpriteEditor.Image("TemporaryShieldGlow",view.UnitLayer,0,3,46,46,new Color(1,.84f,.4f,0));
            view.TemporaryShieldGlow.material=view.HitFlash.material;view.TemporaryShieldGlow.preserveAspect=true;
            view.TemporaryShieldGlow.enabled=false;
            CrownSpriteEditor.ConfigureUnit(view);ConfigureBarriers(view);CrownUiEditor.Save(view,"CrownUnit",true);
        }
    }
}
