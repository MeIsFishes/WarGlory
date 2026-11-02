using System;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public sealed class CrownBuildingRoadEditor : EditorWindow
    {
        private CrownMapCatalogData catalog;
        private int selected,drag=-1;
        private Vector2 scroll;
        private string message;
        public static void Open(CrownMapCatalogData data)
        {var window=GetWindow<CrownBuildingRoadEditor>("建筑路径标记");window.catalog=data;window.minSize=new Vector2(480,600);}
        private void OnGUI()
        {
            catalog=(CrownMapCatalogData)EditorGUILayout.ObjectField("地图目录",catalog,typeof(CrownMapCatalogData),false);
            if(catalog==null || catalog.BuildingTemplates.Count==0)return;
            selected=Mathf.Clamp(selected,0,catalog.BuildingTemplates.Count-1);
            selected=EditorGUILayout.Popup("村庄 / 大本营",selected,catalog.BuildingTemplates.ConvertAll(t=>t.Name).ToArray());
            var model=catalog.BuildingTemplates[selected];var p=model.Roads;
            EditorGUILayout.HelpBox("点坐标使用模型UV（左下为0,0）。拖动圆点调整门口与路口；右键添加点。黄色为连接，青色为出口，红线为原图地面剔除轮廓。编号从0开始。道路可从建筑下方直连，由模型遮挡；对外入口只在邻接道路/桥梁可达时连接。",MessageType.Info);
            float height=Mathf.Min(position.width-24,420);var area=GUILayoutUtility.GetRect(position.width-24,height);
            EditorGUI.DrawRect(area,new Color(.2f,.27f,.2f));
            Texture2D texture=null;
            string modelKey=CrownHeadquartersAssets.ModelKey(model);
            foreach(string guid in AssetDatabase.FindAssets(modelKey+" t:Texture2D"))
            {var candidate=AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid));if(candidate.name==modelKey){texture=candidate;break;}}
            if(texture!=null)GUI.DrawTexture(area,texture,ScaleMode.StretchToFill,true);
            if(p!=null)
            {
                Handles.BeginGUI();Handles.color=Color.yellow;
                foreach(var link in p.Links)if(link.From>=0 && link.From<p.Points.Count && link.To>=0 && link.To<p.Points.Count)Handles.DrawLine(Screen(p.Points[link.From]),Screen(p.Points[link.To]));
                Handles.color=new Color(1,.3f,.25f);
                foreach(var polygon in p.GroundCutouts)for(int n=0;n<polygon.Points.Count;n++)Handles.DrawLine(Screen(polygon.Points[n]),Screen(polygon.Points[(n+1)%polygon.Points.Count]));
                for(int n=0;n<p.Points.Count;n++){var pt=Screen(p.Points[n]);Handles.color=p.Exits.Contains(n)?Color.cyan:Color.yellow;Handles.DrawSolidDisc(pt,Vector3.forward,5);GUI.Label(new Rect(pt.x+5,pt.y-18,40,20),n.ToString());}
                Handles.EndGUI();
                var e=Event.current;
                if(e.type==EventType.MouseDown && area.Contains(e.mousePosition))
                {
                    if(e.button==1){Undo.RecordObject(catalog,"Add building road point");p.Points.Add(Uv(e.mousePosition));EditorUtility.SetDirty(catalog);e.Use();}
                    else if(e.button==0)for(int n=0;n<p.Points.Count;n++)if(Vector2.Distance(Screen(p.Points[n]),e.mousePosition)<10){Undo.RecordObject(catalog,"Move building road point");drag=n;e.Use();break;}
                }
                if(drag>=0 && e.type==EventType.MouseDrag){p.Points[drag]=Uv(e.mousePosition);EditorUtility.SetDirty(catalog);e.Use();Repaint();}
                if(e.type==EventType.MouseUp)drag=-1;
            }
            if(GUILayout.Button("验证并保存当前模型"))
            {
                try{model.Validate();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssetIfDirty(catalog);message="模型路径配置已保存。";}
                catch(Exception e){message=e.Message;}
            }
            if(!string.IsNullOrEmpty(message))EditorGUILayout.HelpBox(message,MessageType.Info);
            scroll=EditorGUILayout.BeginScrollView(scroll);
            var serialized=new SerializedObject(catalog);serialized.Update();
            EditorGUILayout.PropertyField(serialized.FindProperty("BuildingTemplates").GetArrayElementAtIndex(selected).FindPropertyRelative("Roads"),true);
            serialized.ApplyModifiedProperties();EditorGUILayout.EndScrollView();
            Vector2 Screen(Vector2 uv)=>new Vector2(area.x+uv.x*area.width,area.y+(1-uv.y)*area.height);
            Vector2 Uv(Vector2 point)=>new Vector2(Mathf.Clamp01((point.x-area.x)/area.width),Mathf.Clamp01(1-(point.y-area.y)/area.height));
        }
    }
}
