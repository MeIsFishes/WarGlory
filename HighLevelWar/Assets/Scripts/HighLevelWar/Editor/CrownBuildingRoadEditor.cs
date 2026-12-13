using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public sealed class CrownBuildingRoadEditor : EditorWindow
    {
        private CrownMapCatalogData catalog;
        private int selected,drag=-1;
        private int mode,selectedShadow,selectedRegion,dragShadow=-1;
        private string[] modelKeys=Array.Empty<string>();
        private readonly Dictionary<string,CrownWholeSettlementAppearance> shadowAppearances=new(StringComparer.Ordinal);
        private Texture2D shadowPreview;
        private string shadowPreviewKey;
        private bool editMirroredShadow;
        private float shadowMargin=.4f;
        private Vector2 scroll;
        private string message;
        public static void Open(CrownMapCatalogData data)
        {var window=GetWindow<CrownBuildingRoadEditor>("据点标注");window.SetCatalog(data);window.minSize=new Vector2(480,600);}
        private void OnGUI()
        {
            var source=(CrownMapCatalogData)EditorGUILayout.ObjectField("地图目录",catalog,typeof(CrownMapCatalogData),false);
            if(source!=catalog)SetCatalog(source);
            if(catalog==null || catalog.BuildingTemplates.Count==0)return;
            mode=GUILayout.Toolbar(mode,new[]{"道路","阴影"});
            if(mode==1){DrawShadowAnnotations();return;}
            selected=Mathf.Clamp(selected,0,catalog.BuildingTemplates.Count-1);
            selected=EditorGUILayout.Popup("据点模型",selected,catalog.BuildingTemplates.ConvertAll(t=>t.Name).ToArray());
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
        private void SetCatalog(CrownMapCatalogData source)
        {
            catalog=source;
            shadowPreviewKey=null;shadowPreview=null;dragShadow=-1;
            shadowAppearances.Clear();
            if(catalog==null){modelKeys=Array.Empty<string>();return;}
            var keys=new SortedSet<string>(StringComparer.Ordinal);
            foreach(var model in catalog.BuildingTemplates)
                if(model!=null && !string.IsNullOrEmpty(model.SpriteKey))keys.Add(model.SpriteKey);
            foreach(var guid in AssetDatabase.FindAssets("t:TextAsset",new[]{"Assets/Resources/Crown/Data/SettlementLayouts"}))
            {
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>(AssetDatabase.GUIDToAssetPath(guid));
                var layout=JsonUtility.FromJson<CrownSettlementLayoutDocument>(asset.text);
                Collect(layout.Models);Collect(layout.UnoccupiedModels);
            }
            modelKeys=new string[keys.Count];keys.CopyTo(modelKeys);

            void Collect(CrownWholeSettlementAppearance[] appearances)
            {
                if(appearances==null)return;
                foreach(var appearance in appearances)
                {
                    if(string.IsNullOrEmpty(appearance?.ModelSpriteKey))continue;
                    keys.Add(appearance.ModelSpriteKey);
                    if(string.IsNullOrEmpty(appearance.ShadowKey))continue;
                    keys.Add(appearance.ShadowKey);
                    shadowAppearances[appearance.ShadowKey]=appearance;
                }
            }
        }
        private void DrawShadowAnnotations()
        {
            if(modelKeys.Length==0)return;
            int next=EditorGUILayout.Popup("据点图像",Mathf.Clamp(selectedShadow,0,modelKeys.Length-1),modelKeys);
            if(next!=selectedShadow){selectedShadow=next;selectedRegion=0;dragShadow=-1;message=null;}
            string key=modelKeys[selectedShadow];
            shadowAppearances.TryGetValue(key,out var appearance);
            string textureKey=appearance?.ModelSpriteKey??key;
            Rect uv=appearance?.EffectiveModelUv??new Rect(0,0,1,1);
            if(shadowPreviewKey!=key)
            {
                shadowPreviewKey=key;
                shadowPreview=null;
                foreach(string guid in AssetDatabase.FindAssets(textureKey+" t:Texture2D",new[]{"Assets/Resources/Crown/Art/Buildings"}))
                {
                    var asset=AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid));
                    if(asset!=null && asset.name==textureKey){shadowPreview=asset;break;}
                }
            }
            var annotation=catalog.SettlementShadow(key);
            EditorGUILayout.HelpBox("拖动青色顶点，右键为当前区域追加顶点。阴影可以画到原图边界外。多个区域重叠时采用最深值。",MessageType.Info);
            bool editMirror=annotation!=null && EditorGUILayout.Toggle("编辑镜像外观的独立阴影",editMirroredShadow);
            if(editMirror!=editMirroredShadow){editMirroredShadow=editMirror;selectedRegion=0;dragShadow=-1;}
            shadowMargin=EditorGUILayout.Slider("预览边缘留白",shadowMargin,.1f,1);
            float ratio=shadowPreview!=null?shadowPreview.width*uv.width/(shadowPreview.height*uv.height):1;
            var area=GUILayoutUtility.GetRect(position.width-24,Mathf.Min(position.width-24,390));
            EditorGUI.DrawRect(area,new Color(.20f,.24f,.19f));
            float h=Mathf.Min(area.height,area.width/ratio)/(1+2*shadowMargin);
            var drawing=new Rect(area.center-new Vector2(h*ratio,h)*.5f,new Vector2(h*ratio,h));
            if(shadowPreview!=null)
                GUI.DrawTextureWithTexCoords(drawing,shadowPreview,editMirror?new Rect(uv.xMax,uv.y,-uv.width,uv.height):uv,true);
            if(annotation==null)
            {
                if(GUILayout.Button("创建阴影标注"))
                {
                    Undo.RecordObject(catalog,"Create settlement shadow annotation");
                    var entry=new CrownSettlementShadowAnnotation{SpriteKey=key};
                    entry.Regions.Add(NewShadowRegion());
                    catalog.SettlementShadows.Add(entry);
                    EditorUtility.SetDirty(catalog);
                }
                return;
            }
            var regions=editMirror?annotation.MirroredRegions:annotation.Regions;
            if(regions.Count>0)
            {
                int regionIndex=EditorGUILayout.IntSlider("当前区域",Mathf.Clamp(selectedRegion,0,regions.Count-1),0,regions.Count-1);
                if(regionIndex!=selectedRegion){selectedRegion=regionIndex;dragShadow=-1;}
                DrawShadowVertices(area,drawing,regions);
            }
            EditorGUILayout.BeginHorizontal();
            using(new EditorGUI.DisabledScope(regions.Count>=CrownSettlementShadowAnnotation.MaxRegions))
                if(GUILayout.Button("添加区域"))
                {
                    Undo.RecordObject(catalog,"Add settlement shadow region");
                    regions.Add(NewShadowRegion());
                    selectedRegion=regions.Count-1;dragShadow=-1;
                    EditorUtility.SetDirty(catalog);
                }
            if(GUILayout.Button("验证并保存阴影"))
            {
                try{catalog.ValidateSettlementShadows();AssetDatabase.SaveAssetIfDirty(catalog);message="阴影标注已保存。";}
                catch(ArgumentException exception){message=exception.Message;}
            }
            EditorGUILayout.EndHorizontal();
            if(!string.IsNullOrEmpty(message))EditorGUILayout.HelpBox(message,MessageType.Info);
            scroll=EditorGUILayout.BeginScrollView(scroll);
            var serialized=new SerializedObject(catalog);serialized.Update();
            int index=catalog.SettlementShadows.IndexOf(annotation);
            var property=serialized.FindProperty("SettlementShadows").GetArrayElementAtIndex(index);
            EditorGUILayout.PropertyField(property.FindPropertyRelative("IncludeProjection"),new GUIContent("保留轮廓投影"));
            EditorGUILayout.PropertyField(property.FindPropertyRelative(editMirror?"MirroredRegions":"Regions"),true);
            serialized.ApplyModifiedProperties();
            EditorGUILayout.EndScrollView();
            if(regions.Count==0 && editMirror)
                EditorGUILayout.HelpBox("未绘制独立区域时，镜像外观使用翻转后的普通阴影标注。",MessageType.Info);
            else if(regions.Count==0 && !annotation.IncludeProjection)
                EditorGUILayout.HelpBox("空标注表示该外观无阴影。",MessageType.Info);
        }
        private void DrawShadowVertices(Rect area,Rect drawing,List<CrownSettlementShadowRegion> regions)
        {
            Vector2 Screen(Vector2 uv)=>new Vector2(drawing.x+uv.x*drawing.width,drawing.y+(1-uv.y)*drawing.height);
            Vector2 Uv(Vector2 point)=>new Vector2(Mathf.Clamp((point.x-drawing.x)/drawing.width,-1,2),
                Mathf.Clamp(1-(point.y-drawing.y)/drawing.height,-1,2));
            Handles.BeginGUI();
            for(int i=0;i<regions.Count;i++)
            {
                Handles.color=i==selectedRegion?Color.cyan:new Color(.58f,.50f,.84f);
                var points=regions[i].Points;
                for(int j=0;j<points.Count;j++)
                {
                    var p=Screen(points[j]);
                    Handles.DrawLine(p,Screen(points[(j+1)%points.Count]));
                    if(i==selectedRegion)Handles.DrawSolidDisc(p,Vector3.forward,4);
                }
            }
            Handles.EndGUI();
            var active=regions[selectedRegion].Points;
            var evt=Event.current;
            if(evt.type==EventType.MouseDown && area.Contains(evt.mousePosition))
            {
                int edges=0;foreach(var region in regions)edges+=region.Points.Count;
                if(evt.button==1 && edges<CrownSettlementShadowAnnotation.MaxEdges)
                {
                    Undo.RecordObject(catalog,"Add settlement shadow vertex");active.Add(Uv(evt.mousePosition));
                    EditorUtility.SetDirty(catalog);evt.Use();Repaint();
                }
                else if(evt.button==0)for(int i=0;i<active.Count;i++)
                    if(Vector2.Distance(Screen(active[i]),evt.mousePosition)<10)
                    {Undo.RecordObject(catalog,"Move settlement shadow vertex");dragShadow=i;evt.Use();break;}
            }
            if(dragShadow>=0 && dragShadow<active.Count && evt.type==EventType.MouseDrag)
            {
                active[dragShadow]=Uv(evt.mousePosition);
                EditorUtility.SetDirty(catalog);evt.Use();Repaint();
            }
            if(evt.type==EventType.MouseUp)dragShadow=-1;
        }
        private static CrownSettlementShadowRegion NewShadowRegion()=>new()
        {
            Points=new List<Vector2>{new(.2f,.20f),new(.80f,.20f),new(.95f,.02f),new(.4f,.02f)}
        };
    }
}
