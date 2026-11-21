using UnityEngine;
namespace HighLevelWar
{
    public static class CrownUnitUiBuilder
    {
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
            view.HitFlash=CrownSpriteEditor.Image("HitFlash",view.UnitLayer,0,3,46,46,Color.white);view.HitFlash.preserveAspect=true;view.HitFlash.enabled=false;
            view.Effect=CrownSpriteEditor.Image("Effect",view.OverlayLayer,0,3,46,46,Color.white);view.Effect.preserveAspect=true;view.Effect.enabled=false;
            view.StatusBacking=CrownUiEditor.Image("UnitStatusBacking",root,16,-14,14,11,new Color(.025f,.045f,.06f,.88f));
            view.Status=CrownUiEditor.Text("UnitStatus",root,"",16,-14,14,16,10);view.Status.alignment=TMPro.TextAlignmentOptions.Center;view.Status.enableWordWrapping=false;
            view.HealthTrack=CrownUiEditor.Image("HealthTrack",root,0,0,32,2,new Color(.025f,.045f,.06f));
            view.HealthTrail=CrownUiEditor.Image("HealthTrail",view.HealthTrack.transform,1,0,30,1,new Color(.4f,.82f,.55f,.45f));view.HealthTrail.enabled=false;
            view.HealthFill=CrownUiEditor.Image("HealthFill",view.HealthTrack.transform,1,0,30,1,new Color(.4f,.82f,.55f));
            view.ShieldTrack=CrownUiEditor.Image("ShieldTrack",root,0,0,32,2,new Color(.19f,.36f,.48f));
            view.ShieldTrail=CrownUiEditor.Image("ShieldTrail",view.ShieldTrack.transform,1,0,30,1,new Color(.45f,.8f,1,.45f));view.ShieldTrail.enabled=false;
            view.ShieldFill=CrownUiEditor.Image("ShieldFill",view.ShieldTrack.transform,1,0,30,1,new Color(.45f,.8f,1));
            view.ReloadIcon=CrownUiEditor.Image("ReloadIcon",root,-14,14,18,18,Color.white);view.ReloadIcon.preserveAspect=true;
            view.ShieldPulse=CrownUiEditor.Rect("ShieldPulse",view.UnitFooter,-14,-5,12,12).gameObject.AddComponent<UnityEngine.UI.RawImage>();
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
            CrownUnitStatusUiLayout.Add(view);
            view.TemporaryShieldGlow=CrownSpriteEditor.Image("TemporaryShieldGlow",view.UnitLayer,0,3,46,46,new Color(1,.84f,.4f,0));
            view.TemporaryShieldGlow.material=view.HitFlash.material;view.TemporaryShieldGlow.preserveAspect=true;
            view.TemporaryShieldGlow.enabled=false;
            CrownSpriteEditor.ConfigureUnit(view);CrownUiEditor.Save(view,"CrownUnit",true);
        }
    }
}
