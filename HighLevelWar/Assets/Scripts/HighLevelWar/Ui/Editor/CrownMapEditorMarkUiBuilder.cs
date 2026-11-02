using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownMapEditorMarkUiBuilder
    {
        public static void Build()
        {
            if (UnityEditor.EditorApplication.isPlaying) throw new System.InvalidOperationException("Edit Mode only");
            var original = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var temporary = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(temporary);
                var root = CrownUiEditor.Rect("CrownMapEditorMark", null, 0, 0, 40, 40);
                var view = root.gameObject.AddComponent<CrownMapEditorMarkView>();
                view.Fill = CrownUiEditor.Image("Fill", root, 0, 0, 40, 40, Color.white);
                view.Fill.rectTransform.anchorMin = Vector2.zero; view.Fill.rectTransform.anchorMax = Vector2.one; view.Fill.rectTransform.sizeDelta = Vector2.zero;
                view.Borders = new Image[4];
                for (int i = 0; i < 4; i++)
                {
                    var line = CrownUiEditor.Image("Border" + i, root, 0, 0, 0, 0, Color.white); var rect = line.rectTransform;
                    bool horizontal = i < 2; float edge = i % 2;
                    rect.anchorMin = horizontal ? new Vector2(0, edge) : new Vector2(edge, 0);
                    rect.anchorMax = horizontal ? new Vector2(1, edge) : new Vector2(edge, 1);
                    rect.pivot = horizontal ? new Vector2(.5f, edge) : new Vector2(edge, .5f);
                    rect.sizeDelta = horizontal ? new Vector2(0, 2) : new Vector2(2, 0);
                    view.Borders[i] = line;
                }
                CrownUiEditor.Save(view, "CrownMapEditorMark", true);
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temporary, true);
            }
        }
    }
}
