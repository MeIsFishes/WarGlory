using UnityEngine;
namespace HighLevelWar
{
    public static class CrownCellHintUiBuilder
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
            CrownUiEditor.EnsureFolders();var root=CrownUiEditor.Rect("CrownCellHint",null,0,0,48,48);var view=root.gameObject.AddComponent<CrownCellHintView>();
            var material=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_WorldUi.mat");
            view.DestinationEdgesRoot=CrownUiEditor.Rect("DestinationEdges",root,0,0,48,48);
            view.DestinationEdges=new CrownSpriteVisual[4];
            for(int i=0;i<4;i++)
            {
                bool vertical=i<2;float x=i==0?-23:i==1?23:0,y=i==2?23:i==3?-23:0;
                var edge=CrownSpriteEditor.StatusImage("DestinationEdge"+i,view.DestinationEdgesRoot,x*21/23,y*21/23,vertical?2:44,vertical?44:2,Color.white);
                edge.Renderer.sortingOrder=CrownSpriteOrder.CellHint;
                view.DestinationEdges[i]=edge;
            }
            view.DestinationEdgesRoot.gameObject.SetActive(false);
            var frame=NativeQuad("DestinationFrame",root,0,material);
            frame.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_MoveDestinationFrame.png");
            if(frame.sprite==null)throw new System.InvalidOperationException("Movement destination frame sprite is missing");
            frame.drawMode=SpriteDrawMode.Sliced;frame.color=new Color(1,1,1,.7f);
            // Match the former world Canvas reference PPU of 100 and Image multiplier of 4.
            frame.transform.localScale=new Vector3(25,25,1);frame.size=Vector2.one*(96f/25);
            view.DestinationFrame=frame;
            view.TargetMark=CrownUiEditor.Text("TargetMark",root,"",-16,-16,44,44,24);view.TargetMark.alignment=TMPro.TextAlignmentOptions.Center;
            view.TargetMark.raycastTarget=false;view.TargetMark.enabled=false;
            view.TargetIcon=NativeQuad("TargetIcon",root,1,material);
            var iconBounds=view.TargetIcon.sprite.bounds.size;
            view.TargetIcon.transform.localScale=new Vector3(16/iconBounds.x,16/iconBounds.y,1);
            view.Ghost=CrownSpriteEditor.Image("DestinationGhost",root,0,3,46,46,new Color(1,1,1,.45f));
            view.Ghost.preserveAspect=true;view.Ghost.enabled=false;view.Ghost.Renderer.sortingOrder=CrownSpriteOrder.CellHint+2;
            view.PathRoot=CrownUiEditor.Rect("Path",root,0,0,48,48);
            view.PathShape=view.PathRoot.gameObject.AddComponent<UiPathShape>();
            view.PathShape.Renderer=NativeQuad("Sprite",view.PathRoot,3,material);
            CrownUiEditor.Save(view,"CrownCellHint",true);
        }
        private static SpriteRenderer NativeQuad(string name,Transform parent,int order,Material material)
        {
            var drawing=new GameObject(name,typeof(SpriteRenderer)){layer=CrownBattleSpriteViewport.Layer};
            drawing.transform.SetParent(parent,false);
            var renderer=drawing.GetComponent<SpriteRenderer>();
            renderer.sprite=CrownSpriteEditor.SharedQuad();
            renderer.sharedMaterial=material;
            renderer.sortingOrder=CrownSpriteOrder.CellHint+order;
            renderer.enabled=false;
            return renderer;
        }
    }
}
