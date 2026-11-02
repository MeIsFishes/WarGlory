using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public static class CrownMapProblemRowUiBuilder
    {
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Edit Mode only");
            var original = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
                var root = CrownUiEditor.Rect("CrownMapProblemRow", null, 0, 0, 290, 48);
                var view = root.gameObject.AddComponent<CrownMapProblemRowView>();
                var background = CrownUiEditor.Image("Problem", root, 0, 0, 290, 48, new Color(.7f, .4f, .12f, .09f));
                var box = background.rectTransform; box.anchorMin = Vector2.zero; box.anchorMax = Vector2.one; box.sizeDelta = Vector2.zero;
                background.raycastTarget = true; view.Button = background.gameObject.AddComponent<Button>(); view.Button.targetGraphic = background;
                var colors = view.Button.colors; colors.highlightedColor = new Color(1, .85f, .4f); colors.pressedColor = new Color(.8f, .6f, .25f);
                colors.disabledColor = Color.white; view.Button.colors = colors;
                view.Message = CrownUiEditor.Text("Message", background.transform, "", 0, 0, 266, 32, 18);
                view.Message.alignment = TextAlignmentOptions.MidlineLeft; view.Message.richText = false;
                view.Message.color = new Color(.22f, .12f, .07f);
                var text = view.Message.rectTransform; text.anchorMin = Vector2.zero; text.anchorMax = Vector2.one;
                text.offsetMin = new Vector2(12, 8); text.offsetMax = new Vector2(-12, -8);
                CrownUiEditor.Save(view, "CrownMapProblemRow", true);
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
