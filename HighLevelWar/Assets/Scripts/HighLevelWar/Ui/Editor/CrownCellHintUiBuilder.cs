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
            view.Edges=new UnityEngine.UI.Image[4];view.SelectedEdges=new UnityEngine.UI.Image[4];view.DestinationEdges=new UnityEngine.UI.Image[4];
            for(int i=0;i<4;i++)
            {
                bool vertical=i<2;float x=i==0?-23:i==1?23:0,y=i==2?23:i==3?-23:0;
                view.Edges[i]=CrownUiEditor.Image("MemberEdge"+i,root,x,y,vertical?2:48,vertical?48:2,Color.white);
                view.SelectedEdges[i]=CrownUiEditor.Image("SelectedEdge"+i,root,x,y,vertical?1:46,vertical?46:1,Color.white);
                view.DestinationEdges[i]=CrownUiEditor.Image("DestinationEdge"+i,root,x*21/23,y*21/23,vertical?2:44,vertical?44:2,Color.white);
            }
            view.Selection=CrownUiEditor.Image("Selection",root,0,0,46,46,Color.yellow);
            view.TargetOverlay=CrownUiEditor.Image("TargetOverlay",root,0,0,44,44,Color.clear);
            view.DestinationFrame=CrownUiEditor.Image("DestinationFrame",root,0,0,96,96,new Color(1,1,1,.7f));
            view.DestinationFrame.sprite=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Crown/Art/UI/Crown_MoveDestinationFrame.png");
            if(view.DestinationFrame.sprite==null)throw new System.InvalidOperationException("Movement destination frame sprite is missing");
            view.DestinationFrame.type=UnityEngine.UI.Image.Type.Sliced;view.DestinationFrame.fillCenter=false;
            view.DestinationFrame.pixelsPerUnitMultiplier=4;view.DestinationFrame.enabled=false;
            view.TargetMark=CrownUiEditor.Text("TargetMark",root,"",0,0,44,44,24);view.TargetMark.alignment=TMPro.TextAlignmentOptions.Center;
            view.Ghost=CrownUiEditor.Image("DestinationGhost",root,0,3,46,46,new Color(1,1,1,.45f));view.Ghost.preserveAspect=true;
            view.PathRoot=CrownUiEditor.Rect("Path",root,0,0,48,48);
            var image=view.PathRoot.gameObject.AddComponent<UnityEngine.UI.Image>();
            view.PathShape=view.PathRoot.gameObject.AddComponent<UiPathShape>();view.PathShape.Graphic=image;
            foreach(var graphic in root.GetComponentsInChildren<UnityEngine.UI.Graphic>())graphic.raycastTarget=false;
            CrownUiEditor.Save(view,"CrownCellHint",true);
        }
    }
}
