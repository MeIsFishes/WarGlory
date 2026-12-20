using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public static class CrownPauseUiBuilder
    {
        public static void Build()
        {
            var root=CrownUiEditor.Rect("CrownPause",null,0,0,1920,1080);
            var v=root.gameObject.AddComponent<CrownPauseView>();
            v.DefaultShow=false;
            var outside=CrownUiEditor.Image("Shade",root,0,0,1920,1080,Color.clear);
            outside.raycastTarget=true;
            v.Outside=outside.gameObject.AddComponent<Button>();
            v.Outside.navigation=new Navigation{mode=Navigation.Mode.None};
            v.Clip=CrownUiEditor.DropClip(root,"ToolClip",380,296);
            v.Clip.anchorMin=v.Clip.anchorMax=v.Clip.pivot=Vector2.one;
            v.Clip.anchoredPosition=new Vector2(-24,-100);
            var panel=CrownUiEditor.Image("Panel",v.Clip,0,0,380,296,Color.white,true);
            panel.raycastTarget=true;
            panel.pixelsPerUnitMultiplier=12;
            v.Panel=panel.rectTransform;
            v.Log=CrownUiEditor.Button("Log",v.Panel,"CROWN_TEXT_0866",0,96,332);
            v.Settings=CrownUiEditor.Button("Settings",v.Panel,"CROWN_TEXT_0897",0,32,332);
            v.Surrender=CrownUiEditor.Button("Surrender",v.Panel,"CROWN_TEXT_0151",0,-32,332);
            v.Menu=CrownUiEditor.Button("Menu",v.Panel,"CROWN_TEXT_0903",0,-96,332);
            CrownUiEditor.Save(v,"CrownPause");
        }
    }
}
