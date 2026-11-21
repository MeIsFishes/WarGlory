using UnityEngine;
namespace HighLevelWar
{
    public static class CrownCombatEffectsUiBuilder
    {
        public static void Build()
        {
            if(UnityEditor.EditorApplication.isPlaying)throw new System.InvalidOperationException("Edit Mode required");
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
                var root=CrownUiEditor.Rect("CrownCombatEffects",null,0,0,0,0);var view=root.gameObject.AddComponent<CrownCombatEffectsView>();
                view.TetherLinks=new CrownSpriteVisual[48];
                for(int i=0;i<view.TetherLinks.Length;i++)
                {view.TetherLinks[i]=CrownSpriteEditor.Image("TetherLink"+i,root,0,0,8,5,Color.white);view.TetherLinks[i].enabled=false;}
                view.Projectile=CrownSpriteEditor.Image("Projectile",root,0,0,32,32,Color.white);view.Projectile.preserveAspect=true;
                view.MapImpact=CrownSpriteEditor.Image("MapImpact",root,0,0,48,48,Color.white);
                view.MapFeedback=CrownUiEditor.Text("MapFeedback",root,"",0,23,128,28,16);
                view.MapFeedback.alignment=TMPro.TextAlignmentOptions.Center;
                view.MapFeedback.fontSharedMaterial=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(CrownUiEditor.Folder+"CrownFeedbackText.mat");view.MapFeedback.UpdateMeshPadding();
                view.ScatterProjectiles=new CrownSpriteVisual[CrownSettlementAttributeInfo.MaximumAttackCount];view.ScatterImpacts=new CrownSpriteVisual[CrownSettlementAttributeInfo.MaximumAttackCount];
                for(int i=0;i<view.ScatterProjectiles.Length;i++)
                {
                    view.ScatterProjectiles[i]=CrownSpriteEditor.Image("ScatterProjectile"+i,root,0,0,16,16,Color.white);view.ScatterProjectiles[i].preserveAspect=true;
                    view.ScatterImpacts[i]=CrownSpriteEditor.Image("ScatterImpact"+i,root,0,0,48,48,Color.white);
                    view.ScatterProjectiles[i].enabled=view.ScatterImpacts[i].enabled=false;
                }
                view.Projectile.enabled=view.MapImpact.enabled=view.MapFeedback.enabled=false;
                CrownSpriteEditor.ConfigureEffects(view);CrownUiEditor.Save(view,"CrownCombatEffects",true);
            }
            finally{UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
