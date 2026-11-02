namespace HighLevelWar
{
    public static class CrownBuildingUiBuilder
    {
        public static void Build()
        {
            if(UnityEditor.EditorApplication.isPlaying)throw new System.InvalidOperationException("Edit Mode only");
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var temporary=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(temporary);
                var v=CrownUiEditor.Sheet<CrownBuildingView>("CrownBuilding","CROWN_TEXT_0879",out var panel,1200,850);
                v.Panel=panel;
                v.OwnershipFlag=CrownUiEditor.Image("OwnershipFlag",panel,470,350,68,94,UnityEngine.Color.white);
                v.OwnershipFlag.preserveAspect=true;
                v.OwnershipMark=CrownUiEditor.Text("OwnershipMark",panel,"",470,350,110,70,26);
                v.OwnershipMark.alignment=TMPro.TextAlignmentOptions.Center;
                var viewport=CrownUiEditor.Rect("Viewport",panel,0,-5,1030,570);
                viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
                var hit=viewport.gameObject.AddComponent<UnityEngine.UI.Image>();hit.color=UnityEngine.Color.clear;hit.raycastTarget=true;
                v.Details=CrownUiEditor.Text("Details",viewport,"",0,0,1030,570,26);
                v.Details.richText=false;
                var rect=v.Details.rectTransform;rect.anchorMin=rect.anchorMax=rect.pivot=new UnityEngine.Vector2(.5f,1);rect.anchoredPosition=UnityEngine.Vector2.zero;
                v.Details.alignment=TMPro.TextAlignmentOptions.TopLeft;
                v.Scroll=viewport.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();v.Scroll.viewport=viewport;v.Scroll.content=rect;v.Scroll.horizontal=false;v.Scroll.movementType=UnityEngine.UI.ScrollRect.MovementType.Clamped;
                var track=CrownUiEditor.Image("DetailsScrollTrack",panel,540,-5,10,570,new UnityEngine.Color(.8f,.73f,.53f,.18f));track.raycastTarget=true;
                var bar=track.gameObject.AddComponent<UnityEngine.UI.Scrollbar>();
                var handle=CrownUiEditor.Image("Handle",track.transform,0,0,0,0,new UnityEngine.Color(.8f,.73f,.53f,.8f));handle.raycastTarget=true;
                bar.handleRect=handle.rectTransform;bar.targetGraphic=handle;bar.direction=UnityEngine.UI.Scrollbar.Direction.BottomToTop;
                v.Scroll.verticalScrollbar=bar;v.Scroll.verticalScrollbarVisibility=UnityEngine.UI.ScrollRect.ScrollbarVisibility.AutoHide;
                v.Back=CrownUiEditor.Button("Back",panel,"CROWN_TEXT_0874",-370,-340,230);
                v.Production=CrownUiEditor.Button("Production",panel,"CROWN_TEXT_0880",0,-340,230);
                v.Upgrade=CrownUiEditor.Button("Upgrade",panel,"CROWN_BUILD_DETAILS_Options",370,-340,230);CrownUiEditor.Save(v,"CrownBuilding");
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temporary,true);
            }
        }
    }
}
