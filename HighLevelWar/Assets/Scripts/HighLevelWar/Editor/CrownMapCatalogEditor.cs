using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace HighLevelWar.Editor
{
    [CustomEditor(typeof(CrownMapCatalogData))]
    public sealed class CrownMapCatalogEditor : UnityEditor.Editor
    {
        private enum Brush { Inspect,Terrain,PlaceVillage,PlaceSpawnVillage,MoveBuilding }
        private int headquartersOwner;
        private int mapIndex,buildingIndex,templateIndex;
        private Brush brush;
        private CrownTerrain terrain;
        private Vector2 scroll;
        private string message;
        private bool details;
        private readonly Dictionary<string,Material> villagePreviews=new();
        private Dictionary<string,CrownUnitCsvData> unitData=new();
        private Hash128 unitHash;
        private Material terrainPreview;
        private CrownTerrainLayout previewLayout;
        private string terrainPreviewState;
        private void OnDisable(){foreach(var material in villagePreviews.Values)if(material!=null)DestroyImmediate(material);villagePreviews.Clear();previewLayout?.Dispose();if(terrainPreview!=null)DestroyImmediate(terrainPreview);}
        private string artId;
        private CrownCell inspected;
        private readonly Dictionary<string,Texture2D> artTextures=new();
        public override void OnInspectorGUI()
        {
            if(!EditorApplication.isPlaying)
            {
                var hash=AssetDatabase.GetAssetDependencyHash("Assets/Resources/Crown/Data/CrownUnitCsvData.csv");
                if(hash!=unitHash || unitData.Count==0){unitData=CrownMapAuthoringValidation.ReadUnits();unitHash=hash;}
            }
            var catalog=(CrownMapCatalogData)target;
            if(GUILayout.Button("编辑村庄 / 大本营路径标记"))CrownBuildingRoadEditor.Open(catalog);
            if(catalog.Maps.Count==0){EditorGUILayout.HelpBox("当前配置中没有地图。",MessageType.Info);return;}
            mapIndex=Mathf.Clamp(mapIndex,0,catalog.Maps.Count-1);
            mapIndex=EditorGUILayout.Popup("地图",mapIndex,catalog.Maps.ConvertAll(m=>m.Name).ToArray());var map=catalog.Maps[mapIndex];
            EditorGUI.BeginChangeCheck();
            int capacity=EditorGUILayout.IntSlider("参战人数上限",map.MaxPlayers,2,CrownSetupRules.MaximumPlayers);
            if(EditorGUI.EndChangeCheck()){Undo.RecordObject(target,"Change Crown map capacity");map.MaxPlayers=capacity;EditorUtility.SetDirty(target);}
            EditorGUILayout.HelpBox("出生点按Owner 0—"+(map.MaxPlayers-1)+"对应玩家1—"+map.MaxPlayers+"；每方须独立2×2出生村庄及2—30支初始部队。启用槽位开局才替换主城。",MessageType.Info);
            buildingIndex=Mathf.Clamp(buildingIndex,0,Mathf.Max(0,map.Buildings.Count-1));
            if(map.Buildings.Count>0)buildingIndex=EditorGUILayout.Popup("当前建筑",buildingIndex,map.Buildings.ConvertAll(b=>b.Id+" · "+b.Name).ToArray());
            brush=(Brush)EditorGUILayout.EnumPopup("画笔",brush);
            if(brush==Brush.PlaceSpawnVillage)
            {
                headquartersOwner=EditorGUILayout.IntSlider("出生玩家槽位（从0开始）",headquartersOwner,0,map.MaxPlayers-1);
                EditorGUILayout.HelpBox("先放置2×2出生土堡，并在下方配置产出。开局时有人使用此槽位才替换为阵营主城；空槽位保留为中立土堡，占领后显示所属阵营的土堡外观。",MessageType.Info);
                int hq=catalog.BuildingTemplates.FindIndex(t=>t.Id=="village-spawn-4");
                if(hq>=0)templateIndex=hq;
            }
            var selectedBuilding=map.Buildings.Count==0?null:map.Buildings[buildingIndex];
            if(catalog.BuildingTemplates.Count>0)
            {
                templateIndex=Mathf.Clamp(templateIndex,0,catalog.BuildingTemplates.Count-1);
                var villages=catalog.BuildingTemplates.FindAll(t=>!t.Headquarters);
                int choice=Mathf.Max(0,villages.IndexOf(catalog.BuildingTemplates[templateIndex]));
                using(new EditorGUI.DisabledScope(brush==Brush.PlaceSpawnVillage))choice=EditorGUILayout.Popup("村庄模型",choice,villages.ConvertAll(t=>t.Name+" · "+t.Footprint.Count+"格").ToArray());
                templateIndex=catalog.BuildingTemplates.IndexOf(villages[choice]);
                var template=catalog.BuildingTemplates[templateIndex];
                var preview=GUILayoutUtility.GetRect(128,128,GUILayout.ExpandWidth(false));
                var texture=Texture(CrownHeadquartersAssets.ModelKey(template));if(texture!=null)DrawVillage(preview,texture,ScaleMode.ScaleToFit,template);
                if(selectedBuilding!=null && GUILayout.Button("替换为此村庄（保留归属、等级、产量）"))
                {
                    Undo.RecordObject(target,"Replace Crown village template");
                    try{RequireModel(template);CrownBuildingEditing.ApplyTemplate(catalog,map,selectedBuilding,template.Id);EditorUtility.SetDirty(target);message="已整体替换村庄";}
                    catch(Exception error){message=error.Message;}
                }
            }
            if(brush==Brush.Terrain)
            {
                var next=(CrownTerrain)EditorGUILayout.EnumPopup("规则地形",terrain);
                if(next!=terrain){terrain=next;artId=null;}
                DrawPalette(catalog);
            }
            var inspectedArt=catalog.ArtAt(map,inspected);
            EditorGUILayout.LabelField("所选格 "+inspected,"规则: "+map.BaseTerrain(inspected)+" / 外观: "+(inspectedArt?.Name??"默认"));
            EditorGUILayout.HelpBox("PlaceVillage放置普通村庄；PlaceSpawnVillage放置固定2×2出生村庄，产出在下方配置；MoveBuilding整体移动。右键选建筑，支持撤销。",MessageType.Info);
            if(selectedBuilding!=null)EditorGUILayout.LabelField("建筑信息",(selectedBuilding.Members.Count+1)+"格 / 所属 "+selectedBuilding.Owner+" / 食物 "+selectedBuilding.Food+" / 黄金 "+selectedBuilding.Gold);
            if(selectedBuilding!=null && GUILayout.Button("删除当前建筑及其守军、装饰（可撤销）"))
            {
                Undo.RecordObject(target,"Delete Crown building");map.Buildings.Remove(selectedBuilding);EditorUtility.SetDirty(target);return;
            }
            scroll=EditorGUILayout.BeginScrollView(scroll,GUILayout.Height(Mathf.Min(560,map.Height*25+20)));
            Rect area=GUILayoutUtility.GetRect(map.Width*25,map.Height*25,GUILayout.ExpandWidth(false));
            DrawMap(map,area);EditorGUILayout.EndScrollView();
            if(GUILayout.Button("验证全部地图"))
            {
                try{CrownMapAuthoringValidation.Validate(catalog);foreach(var art in catalog.TerrainArt)if(Texture(art.SpriteKey)==null)throw new ArgumentException("素材资源缺失: "+art.SpriteKey);foreach(var template in catalog.BuildingTemplates)if(Texture(CrownHeadquartersAssets.ModelKey(template))==null)throw new ArgumentException("模型资源缺失: "+CrownHeadquartersAssets.ModelKey(template));message="通过：全部地图、素材引用、建筑、格子和初始单位完整占地有效。";}
                catch(Exception e){message=e.Message;}
            }
            if(!string.IsNullOrEmpty(message))EditorGUILayout.HelpBox(message,MessageType.None);
            details=EditorGUILayout.Foldout(details,"地图、单位与建筑经济配置",true);if(details)DrawEditableDetails();
        }
        private void DrawEditableDetails()
        {
            serializedObject.Update();
            // A placed village is one authored model. Its footprint and render bounds are not
            // independent map fields, including in the advanced inspector.
            var map=serializedObject.FindProperty("Maps").GetArrayElementAtIndex(mapIndex);
            EditorGUILayout.LabelField("初始资源（固定）","200食物 / 50黄金");
            foreach(var field in new[]{"Id","Name","DescriptionKey","Width","Height","Objective","Units"})
                EditorGUILayout.PropertyField(map.FindPropertyRelative(field),true);
            var buildings=map.FindPropertyRelative("Buildings");
            if(buildingIndex<buildings.arraySize)
            {
                EditorGUILayout.Space();EditorGUILayout.LabelField("当前建筑",EditorStyles.boldLabel);
                var building=buildings.GetArrayElementAtIndex(buildingIndex);
                bool hq=building.FindPropertyRelative("Headquarters").boolValue;
                if(hq)EditorGUILayout.LabelField("主城规则","固定2×2；60食物15黄金，每级增加20/5；更换等级请替换主城模型");
                foreach(var field in hq?new[]{"Id","Name","Owner","Guards"}:new[]{"Id","Name","SpawnPoint","Tier","Owner","Food","Gold","Guards"})
                    EditorGUILayout.PropertyField(building.FindPropertyRelative(field),true);
            }
            serializedObject.ApplyModifiedProperties();
        }
        private Texture2D Texture(string key)
        {
            if(!artTextures.TryGetValue(key,out var texture) || texture==null)
            {
                texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/Terrain/"+key+".png");
                if(texture==null)texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/Buildings/"+key+".png");
                if(texture==null)
                    try{texture=AssetDatabase.LoadAssetAtPath<Texture2D>(CrownAnimationResolutionAssets.RuntimePath(key));}
                    catch(System.IO.FileNotFoundException){}
                artTextures[key]=texture;
            }
            return texture;
        }
        private void RequireModel(CrownBuildingTemplate village)
        {
            if(Texture(village.SpriteKey)==null)throw new ArgumentException("此村庄缺少完整模型，请先补齐素材: "+village.Name);
        }
        private void DrawVillage(Rect rect,Texture texture,ScaleMode scale,CrownBuildingTemplate template,int owner=-1,CrownMapDefinition map=null,CrownCell anchor=default)
        {
            if(Event.current.type!=EventType.Repaint)return;
            string key=template.Id+"|"+owner;
            if(!villagePreviews.TryGetValue(key,out var material) || material==null)
            {
                var source=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_VillageSurface.mat");
                if(source==null){EditorGUI.HelpBox(rect,"缺少村庄显示材质",MessageType.Error);return;}
                material=new Material(source){hideFlags=HideFlags.HideAndDontSave};villagePreviews[key]=material;
            }
            material.SetFloat("_ChromaMatte",template.UseChromaMatte?1:0);
            CrownPlayerColors.ConfigureVillage(material,template);
            CrownTerrainPresentation.ConfigureVillageRoad(material,template,map==null?null:terrainPreview,anchor,map);
            CrownPlayerColors.ApplyVillage(material,owner>=0?CrownPlayerColors.Presets[owner]:CrownPlayerColors.Neutral,owner>=0);
            DrawMaterialTexture(rect,texture,material,scale);
        }
        private static void DrawMaterialTexture(Rect rect,Texture texture,Material material,ScaleMode scale)
        {
            if(Event.current.type!=EventType.Repaint || texture==null)return;
            if(scale==ScaleMode.ScaleToFit)
            {
                float factor=Mathf.Min(rect.width/texture.width,rect.height/texture.height);
                var size=new Vector2(texture.width,texture.height)*factor;rect=new Rect(rect.center-size*.5f,size);
            }
            // DrawPreviewTexture injects an integer _ColorMask into these UI shaders'
            // float property sheet. Direct material drawing avoids that type collision.
            Graphics.DrawTexture(rect,texture,material);
        }
        private void DrawPalette(CrownMapCatalogData catalog)
        {
            var variants=catalog.TerrainArt.FindAll(a=>a.Terrain==terrain && a.BuildingOnly);
            int index=variants.FindIndex(a=>a.Id==artId)+1;
            var labels=new string[variants.Count+1];labels[0]="自动适配";
            for(int i=0;i<variants.Count;i++)labels[i+1]=variants[i].Name;
            index=EditorGUILayout.Popup("村庄装饰",index,labels);artId=index==0?null:variants[index-1].Id;
            var art=index==0?null:variants[index-1];var key=art?.SpriteKey??("Crown_Terrain_"+terrain);
            var preview=GUILayoutUtility.GetRect(84,84,GUILayout.ExpandWidth(false));DrawTexture(preview,key,art?.QuarterTurns??0);
            EditorGUILayout.HelpBox("地形格只配置类型，连接和纹理由适配器生成。村庄模型独立配置，可选装饰仅用于建筑占地。",MessageType.None);
        }
        private void DrawTexture(Rect rect,string key,int quarterTurns)
        {
            var texture=Texture(key);if(texture==null){EditorGUI.DrawRect(rect,Color.magenta);return;}
            var matrix=GUI.matrix;
            // IMGUI y points down; match the counter-clockwise runtime rotation.
            GUIUtility.RotateAroundPivot(-quarterTurns*90,rect.center);GUI.DrawTexture(rect,texture,ScaleMode.StretchToFill);GUI.matrix=matrix;
        }
        private void DrawMap(CrownMapDefinition map,Rect area)
        {
            var selected=map.Buildings.Count==0?null:map.Buildings[buildingIndex];
            var catalog=(CrownMapCatalogData)target;
            var previewState=JsonUtility.ToJson(catalog)+"/"+map.Id;
            if(terrainPreview==null)
            {
                var source=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Crown/Art/UI/Crown_TerrainSurface.mat");
                if(source!=null)terrainPreview=new Material(source){hideFlags=HideFlags.HideAndDontSave};
            }
            if(terrainPreview!=null && previewState!=terrainPreviewState)
            {
                BbxCommon.ResourceApi.Initialize();using var data=new CrownVerificationDataScope();
                previewLayout?.Dispose();
                previewLayout=CrownTerrainAdapter.Build(map,catalog);previewLayout.Bind(terrainPreview);
                terrainPreviewState=previewState;
            }
            for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
            {
                var cell=new CrownCell(x,y);var rect=new Rect(area.x+x*25,area.y+y*25,24,24);
                var t=map.BaseTerrain(cell);Color color=t==CrownTerrain.Water?new Color(.2f,.4f,.65f):t==CrownTerrain.Forest?new Color(.15f,.35f,.2f):t==CrownTerrain.Mountain?Color.gray:t==CrownTerrain.Road||t==CrownTerrain.Bridge?new Color(.65f,.5f,.3f):new Color(.4f,.5f,.3f);
                var building=map.Buildings.Find(b=>b.Contains(cell));if(building!=null)color=building==selected?new Color(.7f,.53f,.15f):building.Owner==0?new Color(.6f,.2f,.2f):building.Owner==1?new Color(.15f,.5f,.5f):new Color(.55f,.5f,.4f);
                if(terrainPreview!=null && previewLayout!=null)
                {
                    terrainPreview.SetVector("_PreviewCell",new Vector4(x,map.Height-1-y,0,1));
                    DrawMaterialTexture(new Rect(rect.x,rect.y,25,25),Texture(previewLayout.At(cell).SpriteKey),terrainPreview,ScaleMode.StretchToFill);
                }
                else DrawTexture(rect,catalog.TerrainSpriteKey(map,cell),catalog.ArtAt(map,cell)?.QuarterTurns??0);
                EditorGUI.DrawRect(new Rect(rect.x+24,rect.y,1,25),new Color(0,0,0,.2f));
                EditorGUI.DrawRect(new Rect(rect.x,rect.y+24,25,1),new Color(0,0,0,.2f));
                if(building!=null){color.a=.22f;EditorGUI.DrawRect(rect,color);}
                if(selected==null || !selected.Contains(cell))continue;
                var edge=new Color(1,.9f,.45f);
                if(!selected.Contains(new CrownCell(x-1,y)))EditorGUI.DrawRect(new Rect(rect.x,rect.y,2,25),edge);
                if(!selected.Contains(new CrownCell(x+1,y)))EditorGUI.DrawRect(new Rect(rect.x+23,rect.y,2,25),edge);
                if(!selected.Contains(new CrownCell(x,y-1)))EditorGUI.DrawRect(new Rect(rect.x,rect.y,25,2),edge);
                if(!selected.Contains(new CrownCell(x,y+1)))EditorGUI.DrawRect(new Rect(rect.x,rect.y+23,25,2),edge);
            }
            foreach(var b in map.Buildings)
            {
                var template=catalog.Template(b.TemplateId);if(template==null)continue;
                var texture=Texture(CrownHeadquartersAssets.ModelKey(template));if(texture==null)continue;
                var size=template.ModelSize*25;
                var rect=new Rect(area.x+(b.Anchor.X+.5f+template.ModelOffset.x)*25-size.x*.5f,area.y+(b.Anchor.Y+.5f+template.ModelOffset.y)*25-size.y*.5f,size.x,size.y);
                DrawVillage(rect,texture,ScaleMode.StretchToFill,template,b.Owner,map,b.Anchor);
                // Input and capture marker remain tied to the grid, never the image rectangle.

            }
            // Draw logical footprint above the whole model, including concave edges.
            var units=new List<CrownUnitPlacement>(map.Units);foreach(var village in map.Buildings)units.AddRange(village.Guards);
            foreach(var unit in units)
            {
                if(!unitData.TryGetValue(unit.UnitId??"",out var data))continue;
                var footprint=new CrownUnitFootprint(unit.Cell,data);
                bool legal=footprint.InBounds(map) && CrownBoardRules.FootprintCost(map,data,unit.Cell)>=0;
                foreach(var other in units)if(other!=unit && unitData.TryGetValue(other.UnitId??"",out var otherData) && footprint.Overlaps(new CrownUnitFootprint(other.Cell,otherData)))legal=false;
                var rect=new Rect(area.x+unit.Cell.X*25,area.y+footprint.Top*25,25*footprint.Width,25*footprint.Height);
                var tint=legal?new Color(.22f,.72f,1,.24f):new Color(1,.15f,.12f,.50f);
                EditorGUI.DrawRect(rect,tint);GUI.Label(rect,"●");
            }
            if(selected!=null)for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
            {
                if(!selected.Contains(new CrownCell(x,y)))continue;
                var rect=new Rect(area.x+x*25,area.y+y*25,25,25);var edge=new Color(1,.9f,.45f);
                if(!selected.Contains(new CrownCell(x-1,y)))EditorGUI.DrawRect(new Rect(rect.x,rect.y,2,25),edge);
                if(!selected.Contains(new CrownCell(x+1,y)))EditorGUI.DrawRect(new Rect(rect.x+23,rect.y,2,25),edge);
                if(!selected.Contains(new CrownCell(x,y-1)))EditorGUI.DrawRect(new Rect(rect.x,rect.y,25,2),edge);
                if(!selected.Contains(new CrownCell(x,y+1)))EditorGUI.DrawRect(new Rect(rect.x,rect.y+23,25,2),edge);
            }
            var e=Event.current;if((e.type!=EventType.MouseDown && e.type!=EventType.MouseDrag)||!area.Contains(e.mousePosition))return;
            var clicked=new CrownCell((int)((e.mousePosition.x-area.x)/25),(int)((e.mousePosition.y-area.y)/25));
            inspected=clicked;
            if(e.button==1 || brush==Brush.Inspect){int found=map.Buildings.FindIndex(b=>b.Contains(clicked));if(found>=0)buildingIndex=found;e.Use();Repaint();return;}
            if(e.button!=0)return;
            if((brush==Brush.PlaceVillage || brush==Brush.PlaceSpawnVillage) && e.type!=EventType.MouseDown){e.Use();return;}
            Undo.RecordObject(target,"Edit Crown map");
            try
            {
                switch(brush)
                {
                    case Brush.Terrain:
                        catalog.PaintTerrain(map,clicked,terrain,artId);break;
                    case Brush.PlaceVillage:
                    case Brush.PlaceSpawnVillage:
                        if(catalog.BuildingTemplates.Count==0)throw new ArgumentException("请先添加完整村庄素材");
                        if(catalog.BuildingTemplates[templateIndex].Headquarters || (brush==Brush.PlaceSpawnVillage && catalog.BuildingTemplates[templateIndex].Id!="village-spawn-4"))throw new ArgumentException("请选择与放置画笔对应的主城或村庄模型");
                        RequireModel(catalog.BuildingTemplates[templateIndex]);
                        int suffix=1;while(map.Buildings.Exists(b=>b.Id=="V"+suffix))suffix++;
                        var placed=CrownBuildingEditing.Place(catalog,map,catalog.BuildingTemplates[templateIndex].Id,clicked,"V"+suffix,brush==Brush.PlaceSpawnVillage?headquartersOwner:-1,brush==Brush.PlaceSpawnVillage);
                        placed.Name=catalog.BuildingTemplates[templateIndex].Name;buildingIndex=map.Buildings.IndexOf(placed);break;
                    case Brush.MoveBuilding:
                        if(selected==null)throw new ArgumentException("请先选择建筑");
                        CrownBuildingEditing.Translate(catalog,map,selected,clicked);break;
                }
                EditorUtility.SetDirty(target);message="已修改 "+map.Id+" · "+clicked+"。请验证地图后保存项目。";
            }
            catch(Exception error){message=error.Message;}
            e.Use();Repaint();
        }
    }
}
