using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BbxCommon;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Read-only browser of the production model routing and authored frames.</summary>
    public sealed class CrownUnitFramesWindow : EditorWindow
    {
        private sealed class UnitRow
        {
            public string Id,Name;
            public bool Flying;
            public CrownUnitModelCsvData[] Models;
            public string[] ModelNames;
            public GUIContent Label,Header;
        }
        private sealed class FrameCard
        {
            public CrownAnimationData Clip;
            public FrameAnimationFrame Frame;
            public CrownUnitPoses Layout;
            public GUIContent ClipLabel,Timing,SpriteLabel,MissingLabel;
        }
        private sealed class ModelPreview
        {
            public string[] ClipNames,Summaries;
            public FrameCard[][] FrameSets;
        }
        private const float PreviewSize=210,CardWidth=PreviewSize+10,CardHeight=PreviewSize+124,CardGap=8;
        private const double SearchDelay=.5;
        private static readonly GUIContent SelectAnimationLabel=new("选中动画配置");
        private static readonly GUIContent FootLabel=new("脚底标注","地面单位的青线和白点表示着地重心基线与支撑中心。黄点标出有高差的原始接地点。飞行单位显示爪或蹄的标注。");
        private static readonly GUIContent ZoomOutLabel=new("缩小","使用游戏内的上一档地图倍率");
        private static readonly GUIContent ZoomInLabel=new("放大","使用游戏内的下一档地图倍率");
        private UnitRow[] units=Array.Empty<UnitRow>();
        private UnitRow[] filteredUnits=Array.Empty<UnitRow>();
        private UnitRow selectedUnit;
        private CrownAnimationData[] clips=Array.Empty<CrownAnimationData>();
        private CrownPresentationData presentation;
        private readonly Dictionary<string,Sprite> sprites=new(StringComparer.Ordinal);
        private readonly Dictionary<CrownUnitModelCsvData,ModelPreview> previews=new();
        private string search=string.Empty,appliedSearch=string.Empty,selectedId,error;
        private bool searchPending;
        private double searchApplyAt;
        private int modelIndex,clipIndex;
        private Vector2 unitScroll,frameScroll;
        private float previewZoom=1;
        private readonly GUIContent zoomLabel=new("1×");

        [MenuItem("Crown/单位帧预览")]
        public static void Open()
        {
            bool alreadyOpen=HasOpenInstances<CrownUnitFramesWindow>();
            var window=GetWindow<CrownUnitFramesWindow>("单位帧预览");
            if(!alreadyOpen)window.position=new Rect(window.position.position,new Vector2(1280,800));
        }

        private void OnEnable()
        {
            minSize=new Vector2(760,500);
            EditorApplication.update+=ApplyPendingSearch;
            Reload();
        }
        private void OnDisable(){EditorApplication.update-=ApplyPendingSearch;searchPending=false;}

        private void SetSearch(string value)
        {
            if(search==value)return;
            search=value;searchPending=true;
            searchApplyAt=EditorApplication.timeSinceStartup+SearchDelay;
        }

        private void ChangePreviewZoom(bool increase)
        {
            float next=CrownMapZoom.Step(previewZoom,increase);
            if(Mathf.Approximately(next,previewZoom))return;
            previewZoom=next;zoomLabel.text=next.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+"×";
            Repaint();
        }

        private void ApplyPendingSearch()
        {
            if(!searchPending || EditorApplication.isPlayingOrWillChangePlaymode)return;
            // Wait for an IME composition to commit before starting the quiet period.
            if(!string.IsNullOrEmpty(Input.compositionString))
            {searchApplyAt=EditorApplication.timeSinceStartup+SearchDelay;return;}
            if(EditorApplication.timeSinceStartup<searchApplyAt)return;
            appliedSearch=search;searchPending=false;
            FilterUnits();unitScroll=Vector2.zero;Repaint();
        }

        private void FilterUnits()
        {
            filteredUnits=string.IsNullOrWhiteSpace(appliedSearch)?units:units.Where(u=>
                u.Id.IndexOf(appliedSearch,StringComparison.OrdinalIgnoreCase)>=0 ||
                u.Name.IndexOf(appliedSearch,StringComparison.OrdinalIgnoreCase)>=0).ToArray();
        }

        private void Reload()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            error=null;sprites.Clear();previews.Clear();
            units=filteredUnits=Array.Empty<UnitRow>();selectedUnit=null;
            string language=LocApi.GetCurrentLanguage();var loader=LocApi.LoadCsvByNameFunction;
            try
            {
                ResourceApi.Initialize();
                using var scope=new CrownVerificationDataScope();
                if(LocApi.GetLanguageList().Count==0)
                    new LocLanguageCsvData().ReadFromString("LocLanguageList",File.ReadAllText("Assets/Resources/Crown/Localization/LocLanguageList.csv"));
                LocApi.LoadCsvByNameFunction=ResourceApi.LoadLocKeyTable;LocApi.SetCurrentLanguage("zh_CN");
                var models=DataApi.GetEnumerator<CrownUnitModelCsvData>().ToArray();
                units=DataApi.GetEnumerator<CrownUnitCsvData>().Select(u=>new UnitRow
                {Id=u.Id,Name=u.DisplayName,Flying=(u.Tags&ECrownUnitTag.Flying)!=0,
                    Models=models.Where(m=>m.UnitId==u.Id).OrderBy(m=>m.Priority).ThenBy(m=>m.Id).ToArray()})
                    .OrderBy(u=>u.Name,StringComparer.Ordinal).ThenBy(u=>u.Id).ToArray();
                foreach(var unit in units)
                {
                    unit.Label=new GUIContent(unit.Name+"\n"+unit.Id);
                    unit.Header=new GUIContent(unit.Name+" / "+unit.Id);
                    unit.ModelNames=unit.Models.Select(m=>m.Id).ToArray();
                }
                clips=DataApi.GetEnumerator<CrownAnimationData>().OrderBy(c=>c.Kind==CrownAnimationKind.Idle?0:1).ThenBy(c=>c.Id).ToArray();
                presentation=DataApi.GetData<CrownPresentationData>();
            }
            catch(Exception exception){error=exception.Message;}
            finally{LocApi.SetCurrentLanguage(language);LocApi.LoadCsvByNameFunction=loader;}
            selectedUnit=units.FirstOrDefault(u=>u.Id==selectedId);
            FilterUnits();frameScroll=Vector2.zero;
            Repaint();
        }

        private bool mirror,showHead,showFoot;

        private void OnGUI()
        {
            using(new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                SetSearch(GUILayout.TextField(search,GUI.skin.FindStyle("ToolbarSearchTextField")??EditorStyles.toolbarTextField,GUILayout.Width(320)));
                using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                    if(GUILayout.Button("刷新",EditorStyles.toolbarButton,GUILayout.Width(48)))Reload();
                mirror=GUILayout.Toggle(mirror,"朝左",EditorStyles.toolbarButton,GUILayout.Width(48));
                showHead=GUILayout.Toggle(showHead,"头部标注",EditorStyles.toolbarButton,GUILayout.Width(70));
                showFoot=GUILayout.Toggle(showFoot,FootLabel,EditorStyles.toolbarButton,GUILayout.Width(70));
                GUILayout.FlexibleSpace();
                using(new EditorGUI.DisabledScope(previewZoom<=CrownMapZoom.Minimum))
                    if(GUILayout.Button(ZoomOutLabel,EditorStyles.toolbarButton,GUILayout.Width(48)))ChangePreviewZoom(false);
                GUILayout.Label(zoomLabel,EditorStyles.miniLabel,GUILayout.Width(44));
                using(new EditorGUI.DisabledScope(previewZoom>=CrownMapZoom.Maximum))
                    if(GUILayout.Button(ZoomInLabel,EditorStyles.toolbarButton,GUILayout.Width(48)))ChangePreviewZoom(true);
            }
            if(EditorApplication.isPlayingOrWillChangePlaymode)
            {EditorGUILayout.HelpBox("请在 Edit Mode 浏览正式配置帧。",MessageType.Info);return;}
            if(error!=null){EditorGUILayout.HelpBox(error,MessageType.Error);return;}
            using(new EditorGUILayout.HorizontalScope())
            {
                using(var scroll=new EditorGUILayout.ScrollViewScope(unitScroll,GUILayout.Width(230)))
                {
                    unitScroll=scroll.scrollPosition;
                    foreach(var unit in filteredUnits)
                    {
                        if(GUILayout.Toggle(unit==selectedUnit,unit.Label,"Button",GUILayout.Height(42)) && selectedUnit!=unit)
                        {selectedUnit=unit;selectedId=unit.Id;modelIndex=clipIndex=0;frameScroll=Vector2.zero;}
                    }
                }
                using(new EditorGUILayout.VerticalScope())DrawUnit();
            }
        }

        private void DrawUnit()
        {
            var unit=selectedUnit;
            if(unit==null || unit.Models.Length==0){EditorGUILayout.HelpBox("输入兵种中文名或配置 ID，并选择单位。",MessageType.Info);return;}
            EditorGUILayout.LabelField(unit.Header,EditorStyles.boldLabel);
            modelIndex=Mathf.Clamp(modelIndex,0,unit.Models.Length-1);
            int model=EditorGUILayout.Popup("模型",modelIndex,unit.ModelNames);
            if(model!=modelIndex){modelIndex=model;clipIndex=0;frameScroll=Vector2.zero;}
            var row=unit.Models[modelIndex];
            var preview=PreviewForModel(unit,row);
            clipIndex=Mathf.Clamp(clipIndex,0,preview.FrameSets.Length-1);
            int clip=EditorGUILayout.Popup("动作",clipIndex,preview.ClipNames);
            if(clip!=clipIndex){clipIndex=clip;frameScroll=Vector2.zero;}
            EditorGUILayout.LabelField(preview.Summaries[clipIndex],EditorStyles.wordWrappedMiniLabel);
            DrawFrames(preview.FrameSets[clipIndex]);
        }

        private ModelPreview PreviewForModel(UnitRow unit,CrownUnitModelCsvData model)
        {
            if(previews.TryGetValue(model,out var preview))return preview;
            var available=FramesForModel(clips,model);
            preview=new ModelPreview
            {
                ClipNames=new string[available.Length+1],Summaries=new string[available.Length+1],
                FrameSets=new FrameCard[available.Length+1][]
            };
            preview.ClipNames[0]="全部帧";
            var all=new List<FrameCard>();
            for(int c=0;c<available.Length;c++)
            {
                var animation=available[c];
                var frames=animation.Frames;
                var cards=new FrameCard[frames.Length];
                var clipLabel=new GUIContent(animation.Id);
                var layout=presentation?.Find(animation.VisualId=="*"?model.VisualId:animation.VisualId);
                bool idle=animation.Kind==CrownAnimationKind.Idle;
                var interval=animation.IdleFrameInterval;
                for(int i=0;i<frames.Length;i++)
                {
                    cards[i]=new FrameCard
                    {
                        Clip=animation,Frame=frames[i],Layout=layout,ClipLabel=clipLabel,
                        Timing=new GUIContent(idle?
                            (interval.x==interval.y?$"第 {i+1} 帧 · 固定 {interval.x:0.###} 秒":$"第 {i+1} 帧 · 随机 {interval.x:0.###}～{interval.y:0.###} 秒"):
                            $"第 {i+1} 帧 · {frames[i].Seconds:0.###} 秒"),
                        SpriteLabel=new GUIContent(frames[i].SpriteKey),MissingLabel=new GUIContent("缺失帧："+frames[i].SpriteKey)
                    };
                }
                preview.ClipNames[c+1]=animation.Id;preview.FrameSets[c+1]=cards;all.AddRange(cards);
            }
            preview.FrameSets[0]=all.ToArray();
            for(int i=0;i<preview.Summaries.Length;i++)
                preview.Summaries[i]=$"共 {preview.FrameSets[i].Length} 帧。统一取景与正式 Scale / Offset；横线为地面参照。";
            previews.Add(model,preview);
            return preview;
        }

        private void DrawFrames(FrameCard[] cards)
        {
            var view=GUILayoutUtility.GetRect(GUIContent.none,GUIStyle.none,GUILayout.ExpandWidth(true),GUILayout.ExpandHeight(true));
            if(Event.current.type==EventType.Layout || view.width<=0 || view.height<=0)return;
            float width=Mathf.Max(1,view.width-GUI.skin.verticalScrollbar.fixedWidth-GUI.skin.verticalScrollbar.margin.left);
            int columns=Mathf.Max(1,Mathf.FloorToInt((width+CardGap)/(CardWidth+CardGap)));
            int rows=(cards.Length+columns-1)/columns;
            float stride=CardHeight+CardGap;
            var content=new Rect(0,0,Mathf.Max(width,columns*(CardWidth+CardGap)-CardGap),Mathf.Max(0,rows*stride-CardGap));
            float visibleHeight=view.height;
            if(content.width>width)visibleHeight-=GUI.skin.horizontalScrollbar.fixedHeight+GUI.skin.horizontalScrollbar.margin.top;
            visibleHeight=Mathf.Max(0,visibleHeight);
            frameScroll.x=Mathf.Clamp(frameScroll.x,0,Mathf.Max(0,content.width-width));
            frameScroll.y=Mathf.Clamp(frameScroll.y,0,Mathf.Max(0,content.height-visibleHeight));
            frameScroll=GUI.BeginScrollView(view,frameScroll,content,false,true);
            try
            {
                int first=Mathf.Clamp(Mathf.FloorToInt(frameScroll.y/stride),0,rows);
                int end=Mathf.Min(rows,Mathf.CeilToInt((frameScroll.y+visibleHeight)/stride));
                for(int i=first*columns;i<Mathf.Min(cards.Length,end*columns);i++)
                    DrawFrame(cards[i],new Rect((i%columns)*(CardWidth+CardGap),(i/columns)*stride,CardWidth,CardHeight));
            }
            finally{GUI.EndScrollView();}
        }

        internal static CrownAnimationData[] FramesForModel(IEnumerable<CrownAnimationData> source,CrownUnitModelCsvData model)
        {
            // Auxiliary groups can contain Idle clips (for example an escaping horse).
            // A routed dependency is not one of this unit's own poses.
            string fatigueGroup=model.Group("Fatigue",allowMissing:true);
            return source.Where(clip=>
            {
                bool ownGroup=clip.Kind switch
                {
                    CrownAnimationKind.Idle=>clip.GroupId==model.IdleGroup || clip.GroupId==fatigueGroup,
                    CrownAnimationKind.Move=>clip.GroupId==model.MoveGroup,
                    CrownAnimationKind.Hit=>clip.GroupId==model.HitGroup,
                    CrownAnimationKind.Death=>clip.GroupId==model.DeathGroup,
                    CrownAnimationKind.Action or CrownAnimationKind.SkillAction=>model.ActionGroups.ContainsValue(clip.GroupId),
                    CrownAnimationKind.Presentation=>clip.VisualId==model.VisualId && model.ActionGroups.ContainsValue(clip.GroupId),
                    _=>false
                };
                string visual=clip.Kind==CrownAnimationKind.Move && !string.IsNullOrEmpty(model.MoveVisualId)?model.MoveVisualId:model.VisualId;
                return ownGroup && (clip.VisualId==visual || clip.VisualId=="*");
            }).ToArray();
        }

        private void DrawFrame(FrameCard card,Rect bounds)
        {
            var frame=card.Frame;
            GUI.Box(bounds,GUIContent.none,EditorStyles.helpBox);
            GUI.Label(new Rect(bounds.x+5,bounds.y+5,bounds.width-10,30),card.ClipLabel,EditorStyles.wordWrappedMiniLabel);
            var rect=new Rect(bounds.x+5,bounds.y+39,PreviewSize,PreviewSize);
            if(Event.current.type==EventType.Repaint)
            {
                EditorGUI.DrawRect(rect,new Color(.10f,.13f,.16f));
                if(!sprites.TryGetValue(frame.SpriteKey,out var sprite))
                {
                    try{sprite=AssetDatabase.LoadAssetAtPath<Sprite>(CrownAnimationResolutionAssets.RuntimePath(frame.SpriteKey));}
                    catch(FileNotFoundException){sprite=null;}
                    if(sprite==null)sprite=ResourceApi.LoadSprite(frame.SpriteKey);
                    sprites[frame.SpriteKey]=sprite;
                }
                var layout=card.Layout;
                if(sprite!=null && layout!=null)
                {
                    // Only the authored frame transform scales; the preview bounds stay fixed.
                    float pixels=previewZoom;
                    var registration=layout.MapOffset+frame.Offset*(layout.MapSize/46);
                    bool flip=layout.MirrorForFacing(mirror);
                    if(flip)registration.x=2*layout.FacingCenterX-registration.x;
                    Vector2 size=sprite.rect.size*frame.SourceUv.size;
                    size*=layout.MapSize*frame.Scale*frame.RasterExtent/Mathf.Max(size.x,size.y)*pixels;
                    var center=rect.center+new Vector2(registration.x,20-registration.y)*pixels;
                    var uv=new Rect((sprite.rect.x+frame.SourceUv.x*sprite.rect.width)/sprite.texture.width,(sprite.rect.y+frame.SourceUv.y*sprite.rect.height)/sprite.texture.height,frame.SourceUv.width*sprite.rect.width/sprite.texture.width,frame.SourceUv.height*sprite.rect.height/sprite.texture.height);
                    if(flip){uv.x+=uv.width;uv.width=-uv.width;}
                    GUI.BeginClip(rect);
                    try
                    {
                        EditorGUI.DrawRect(new Rect(0,rect.height*.5f+39*pixels,rect.width,1),new Color(.3f,.4f,.43f));
                        GUI.DrawTextureWithTexCoords(new Rect(center-size*.5f-rect.position,size),sprite.texture,uv,true);
                        if(showHead && frame.Head.z>0)
                        {
                            var head=frame.Head;
                            float x=flip?1-head.x:head.x;
                            var headCenter=center-rect.position+new Vector2((x-.5f)*size.x,(.5f-head.y)*size.y);
                            using(new Handles.DrawingScope(Color.yellow))
                                Handles.DrawWireDisc(headCenter,Vector3.forward,head.z*size.x);
                        }
                        var foot=frame.Foot;
                        if(showFoot && foot.w>foot.z)
                        {
                            var origin=center-size*.5f-rect.position;
                            float y=origin.y+(1-foot.y)*size.y;
                            float x=origin.x+(flip?1-foot.x:foot.x)*size.x;
                            frame.GetFootSpan(flip,out var left,out var right);
                            var start=origin+new Vector2(left.x*size.x,(1-left.y)*size.y);
                            var end=origin+new Vector2(right.x*size.x,(1-right.y)*size.y);
                            if(!selectedUnit.Flying && frame.FootEdgeYOffsets!=Vector2.zero)
                            {
                                EditorGUI.DrawRect(new Rect(x-2,y-2,4,4),Color.yellow);
                                EditorGUI.DrawRect(new Rect(start.x-2,start.y-2,4,4),Color.yellow);
                                EditorGUI.DrawRect(new Rect(end.x-2,end.y-2,4,4),Color.yellow);
                                y-=CrownUnitPoses.GroundContactOffset(frame.FootEdgeYOffsets)*size.y;
                                start.y=end.y=y;
                            }
                            using(new Handles.DrawingScope(Color.cyan))
                                Handles.DrawAAPolyLine(2,start,end);
                            EditorGUI.DrawRect(new Rect(x-2,y-2,4,4),Color.white);
                        }
                    }
                    finally{GUI.EndClip();}
                }
                if(sprite==null)GUI.Label(rect,card.MissingLabel,EditorStyles.wordWrappedMiniLabel);
            }
            GUI.Label(new Rect(bounds.x+5,bounds.y+PreviewSize+43,bounds.width-10,20),card.Timing,EditorStyles.miniLabel);
            GUI.Label(new Rect(bounds.x+5,bounds.y+PreviewSize+65,bounds.width-10,30),card.SpriteLabel,EditorStyles.wordWrappedMiniLabel);
            if(GUI.Button(new Rect(bounds.x+5,bounds.y+PreviewSize+99,bounds.width-10,20),SelectAnimationLabel))
            {Selection.activeObject=card.Clip;EditorGUIUtility.PingObject(card.Clip);}
        }
    }
}
