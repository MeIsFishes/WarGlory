using System;
using System.Collections.Generic;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownCellHintController : CrownUiControllerBase<CrownCellHintView>
    {
        private static readonly int HintKindId=Shader.PropertyToID("_CrownHintKind");
        private Color? destinationFrameColor;
        private MaterialPropertyBlock targetProperties;
        private int targetShape,chainNumber;
        public void Bind(Vector2 position)
        {
            if(m_View.PathShape.Renderer.enabled)m_View.PathShape.Renderer.enabled=false;
            var rect=(RectTransform)m_View.transform;
            if(rect.anchoredPosition!=position)rect.anchoredPosition=position;
        }
        public static bool HasTargetMark(int target)=>target==2 || target==3 || target==4 || target==6;
        public void Preview(Sprite ghost,int target,int ghostColor=0,string ghostUnitId=null,string ghostVisualId=null,Color? hintColor=null,bool ghostLeft=false)
        {
            if(m_View.TargetMark.enabled)m_View.TargetMark.enabled=false;
            SetTargetIcon(target,hintColor);
            if(ghost==null)
            {
                if(m_View.Ghost.enabled)m_View.Ghost.enabled=false;
                if(m_View.DestinationFrame.enabled)m_View.DestinationFrame.enabled=false;
                if(m_View.DestinationEdgesRoot.gameObject.activeSelf)m_View.DestinationEdgesRoot.gameObject.SetActive(false);
                return;
            }

            var layout=ghostUnitId==null?null:BbxCommon.DataApi.GetData<CrownPresentationData>()?.Find(ghostVisualId??ghostUnitId);
            var size=Vector2.one*(layout?.MapSize??46);
            var position=layout?.MapOffset??new Vector2(0,3);
            if(layout!=null && ghost.name==layout.PreviewSpriteKey)
            {
                size*=layout.PreviewScale*layout.PreviewRasterExtent;
                position+=layout.PreviewOffset*(layout.MapSize/46);
            }
            bool mirror=layout?.MirrorForFacing(ghostLeft)??ghostLeft;
            if(mirror)position.x=2*(layout?.FacingCenterX??0)-position.x;
            var unit=ghostUnitId==null?null:BbxCommon.DataApi.GetData<CrownUnitCsvData>(ghostUnitId);
            var footprint=new CrownUnitFootprint(default,unit);
            var center=new Vector2((footprint.Width-1)*24,(footprint.Height-1)*24);
            var drawing=m_View.Ghost;
            drawing.rectTransform.sizeDelta=size;
            drawing.rectTransform.anchoredPosition=position+center;
            drawing.rectTransform.localScale=new Vector3(mirror?-1:1,1,1);
            drawing.sprite=ghost;
            if(!drawing.enabled)drawing.enabled=true;
            CrownPlayerColors.Apply(drawing,ghostColor);
            var data=BbxCommon.DataApi.GetData<CrownPresentationData>();
            drawing.color=new Color(1,1,1,data.DestinationAlpha);

            bool single=!footprint.IsMultiCell;
            if(m_View.DestinationEdgesRoot.gameObject.activeSelf!=single)m_View.DestinationEdgesRoot.gameObject.SetActive(single);
            if(!single)
            {
                ShowDestinationFrame(footprint);
                return;
            }
            if(m_View.DestinationFrame.enabled)m_View.DestinationFrame.enabled=false;
            var half=new Vector2(footprint.Width*24-3,footprint.Height*24-3);
            for(int i=0;i<m_View.DestinationEdges.Length;i++)
            {
                var edge=m_View.DestinationEdges[i];
                edge.color=data.PathHighlight;
                edge.rectTransform.anchoredPosition=center+new Vector2(i==0?-half.x:i==1?half.x:0,i==2?half.y:i==3?-half.y:0);
                edge.rectTransform.sizeDelta=i<2?new Vector2(2,footprint.Height*48-4):new Vector2(footprint.Width*48-4,2);
            }
        }
        private void SetTargetIcon(int target,Color? hintColor)
        {
            var icon=m_View.TargetIcon;
            int shape=target switch {2=>4,3=>5,4=>6,6=>7,_=>0};
            if(icon.enabled!=(shape!=0))icon.enabled=shape!=0;
            if(shape==0)return;
            icon.color=CrownRangePaint.TargetColor(target,hintColor);
            if(shape==targetShape)return;
            targetShape=shape;
            targetProperties??=new MaterialPropertyBlock();
            targetProperties.SetFloat(HintKindId,shape);
            icon.SetPropertyBlock(targetProperties);
        }
        public void ShowDestinationFrame(CrownUnitFootprint footprint,bool invalid=false)
        {
            var frame=m_View.DestinationFrame;
            var normalColor=destinationFrameColor??=frame.color;
            frame.enabled=true;
            frame.color=invalid?new Color(1,.24f,.24f,.9f):normalColor;
            frame.transform.localPosition=new Vector2((footprint.Width-1)*24,(footprint.Height-1)*24);
            frame.size=new Vector2(footprint.Width*48,footprint.Height*48)/frame.transform.localScale.x;
        }
        public void PathGeometry(bool active,Vector2 incoming,Vector2 outgoing,bool endpoint,Vector2 centerOffset=default)
        {
            if(!active)
            {
                if(m_View.PathShape.Renderer.enabled)m_View.PathShape.Renderer.enabled=false;
                return;
            }
            m_View.PathRoot.anchoredPosition=centerOffset;
            var data=BbxCommon.DataApi.GetData<CrownPresentationData>();
            m_View.PathShape.Set(incoming,outgoing,endpoint,data.PathWidth*48,data.PathOutline,data.PathHighlight,data.PathColor);
        }
        public void ChainGeometry(Vector2 from,Vector2 to,int order,Color color)
        {
            m_View.PathRoot.anchoredPosition=Vector2.zero;
            var data=BbxCommon.DataApi.GetData<CrownPresentationData>();
            m_View.PathShape.SetLink(from,to,data.PathWidth*36,data.PathOutline,Color.white,color);
            if(chainNumber!=order){chainNumber=order;m_View.TargetMark.text=order.ToString();}
            m_View.TargetMark.enabled=true;m_View.TargetMark.color=color;
        }
    }

    // A cell can contain overlapping move, threat, settlement and skill paint. Composite
    // identical presentations once and share their atlas sprite across all board positions.
    internal readonly struct CrownRangePaint
    {
        public readonly int Members,FillSize;
        public readonly Color32 Member,Border,Fill;
        public CrownRangePaint(int members,Color member,Color border,Color fill,int fillSize)
        {
            Members=members;Member=members==0?(Color32)Color.clear:(Color32)member;
            Border=border;Fill=fill;FillSize=fillSize;
        }
        public static Color TargetColor(int target,Color? hint)
        {
            if(hint.HasValue)return hint.Value;
            switch(target)
            {
                case 2:case 7:return new Color(.25f,1,.55f);
                case 3:return new Color(1,.65f,.2f);
                case 4:return new Color(.8f,.45f,1);
                case 6:return new Color(1,.6f,.45f);
                default:return new Color(1,.3f,.3f);
            }
        }
        public static CrownRangePaint Cell(bool selected,bool move,int members,Color owner,int target,Color? hint)
        {
            if(selected)return new CrownRangePaint(members,owner,new Color(1,.82f,.25f),new Color(1,.82f,.25f,.18f),46);
            if(move)return new CrownRangePaint(members,owner,new Color(.32f,.76f,1,.86f),new Color(.15f,.60f,.95f,.25f),46);
            if(target==0)return new CrownRangePaint(members,owner,Color.clear,Color.clear,0);
            var border=TargetColor(target,hint);var fill=border;
            if(!hint.HasValue)fill.a=target==7?.15f:.34f;
            return new CrownRangePaint(members,owner,border,fill,44);
        }
    }

    internal sealed class CrownRangeSpriteLayer
    {
        // Two texels per board unit represent the original half-unit border coordinates.
        private const int PixelSize=96,Across=4,PerPage=Across*Across;
        private static readonly Unity.Profiling.ProfilerMarker changeMarker=new("HighLevelWar.Board.RangeCellChanged");
        private readonly List<SpriteRenderer> cells=new();
        private readonly List<Texture2D> pages=new();
        private readonly List<(Sprite sprite,Color32[] pixels)> styles=new();
        private readonly Dictionary<(int under,int members,uint owner,uint border,uint fill,int size,int dx,int dy),int> lookup=new();
        private int[] shown=Array.Empty<int>(),next=Array.Empty<int>();
        private List<int> visibleCells=new(),paintedCells=new();
        private int width,height,uploaded;

        public void Begin(SpriteRenderer first,CrownMapDefinition map)
        {
            // Discard an unfinished paint pass if a caller restarts it before Apply.
            foreach(int index in paintedCells)next[index]=0;
            paintedCells.Clear();
            if(width==map.Width && height==map.Height)return;
            visibleCells.Clear();
            width=map.Width;height=map.Height;
            int count=width*height;
            if(cells.Count==0)cells.Add(first);
            while(cells.Count<count)cells.Add(UnityEngine.Object.Instantiate(first,first.transform.parent,false));
            for(int i=0;i<cells.Count;i++)
            {
                var cell=cells[i];cell.enabled=false;cell.sprite=null;
                if(i<count)cell.transform.localPosition=CrownBoardController.MapPoint(new CrownCell(i%width,i/width),map);
            }
            shown=new int[count];next=new int[count];
        }

        public void Add(int index,CrownRangePaint paint)=>Paint(index,paint,0,0);

        private void Paint(int index,CrownRangePaint paint,int dx,int dy)
        {
            int under=next[index];
            next[index]=Style(under,paint,dx,dy);
            if(under==0)paintedCells.Add(index);
        }

        public void Overlay(CrownCell anchor,CrownRangePaint paint,Vector2 offset=default)
        {
            // An even-sized footprint has its centre between board cells. Clip its single
            // overlay into the fixed neighbouring sprites without moving any renderer.
            int left=Mathf.FloorToInt(offset.x/48),right=Mathf.CeilToInt(offset.x/48);
            int top=Mathf.FloorToInt(-offset.y/48),bottom=Mathf.CeilToInt(-offset.y/48);
            for(int y=top;y<=bottom;y++)for(int x=left;x<=right;x++)
            {
                int col=anchor.X+x,row=anchor.Y+y;
                if((uint)col>=(uint)width || (uint)row>=(uint)height)continue;
                int i=row*width+col;
                Paint(i,paint,Mathf.RoundToInt((offset.x-x*48)*2),Mathf.RoundToInt((offset.y+y*48)*2));
            }
        }

        private static uint Packed(Color32 c)=>(uint)c.r|((uint)c.g<<8)|((uint)c.b<<16)|((uint)c.a<<24);
        private int Style(int under,CrownRangePaint paint,int dx,int dy)
        {
            var key=(under,paint.Members,Packed(paint.Member),Packed(paint.Border),Packed(paint.Fill),paint.FillSize,dx,dy);
            if(lookup.TryGetValue(key,out int id))return id;
            int index=styles.Count,page=index/PerPage,tile=index%PerPage;
            if(page==pages.Count)
                pages.Add(new Texture2D(PixelSize*Across,PixelSize*Across,TextureFormat.RGBA32,false)
                    {name="Battle range atlas",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave});
            var pixels=new Color32[PixelSize*PixelSize];
            if(under!=0)Array.Copy(styles[under-1].pixels,pixels,pixels.Length);
            // Match the original painter order, including corner alpha where two edges overlap.
            for(int edge=0;edge<4;edge++)
            {
                bool vertical=edge<2;
                int cx=edge==0?-46:edge==1?46:0,cy=edge==2?46:edge==3?-46:0;
                if((paint.Members&(1<<edge))!=0)Rect(cx,cy,vertical?4:96,vertical?96:4,paint.Member);
                if(paint.Border.a!=0)Rect(cx,cy,vertical?2:92,vertical?92:2,paint.Border);
            }
            if(paint.FillSize>0)Rect(0,0,paint.FillSize*2,paint.FillSize*2,paint.Fill);
            var texture=pages[page];int ox=tile%Across*PixelSize,oy=tile/Across*PixelSize;
            texture.SetPixels32(ox,oy,PixelSize,PixelSize,pixels);
            var sprite=Sprite.Create(texture,new Rect(ox,oy,PixelSize,PixelSize),Vector2.one*.5f,2,0,SpriteMeshType.FullRect);
            sprite.hideFlags=HideFlags.DontSave;styles.Add((sprite,pixels));id=styles.Count;lookup.Add(key,id);return id;

            void Rect(int cx,int cy,int w,int h,Color32 color)
            {
                int x0=48+dx+cx-w/2,y0=48+dy+cy-h/2,x1=Math.Min(PixelSize,x0+w),y1=Math.Min(PixelSize,y0+h);
                for(int y=Math.Max(0,y0);y<y1;y++)for(int x=Math.Max(0,x0);x<x1;x++)
                {
                    int p=y*PixelSize+x;
                    pixels[p]=Over(color,pixels[p]);
                }
            }
        }
        private static Color32 Over(Color32 top,Color32 bottom)
        {
            if(bottom.a==0 || top.a==255)return top;
            if(top.a==0)return bottom;
            int a=top.a*255,b=bottom.a*(255-top.a),sum=a+b;
            return new Color32((byte)((top.r*a+bottom.r*b+sum/2)/sum),(byte)((top.g*a+bottom.g*b+sum/2)/sum),
                (byte)((top.b*a+bottom.b*b+sum/2)/sum),(byte)((sum+127)/255));
        }
        public void Apply()
        {
            if(uploaded!=styles.Count)
            {
                for(int page=uploaded/PerPage;page<pages.Count;page++)pages[page].Apply(false,false);
                uploaded=styles.Count;
            }
            foreach(int index in visibleCells)
                if(next[index]==0)SetCellStyle(index,0);
            foreach(int index in paintedCells)
            {
                SetCellStyle(index,next[index]);
                next[index]=0;
            }
            (visibleCells,paintedCells)=(paintedCells,visibleCells);
            paintedCells.Clear();
        }

        private void SetCellStyle(int index,int style)
        {
            int prior=shown[index];
            if(style==prior)return;
            using var changed=changeMarker.Auto();
            var cell=cells[index];
            if(style!=0)cell.sprite=styles[style-1].sprite;
            if(style==0 || prior==0)cell.enabled=style!=0;
            shown[index]=style;
        }
        public void Release()
        {
            for(int i=0;i<cells.Count;i++)
            {
                if(cells[i]==null)continue;
                cells[i].enabled=false;cells[i].sprite=null;
                if(i!=0)ReleaseDrawing(cells[i].gameObject);
            }
            foreach(var style in styles)ReleaseDrawing(style.sprite);
            foreach(var page in pages)ReleaseDrawing(page);
            cells.Clear();styles.Clear();pages.Clear();lookup.Clear();width=height=uploaded=0;
            shown=next=Array.Empty<int>();visibleCells.Clear();paintedCells.Clear();
            static void ReleaseDrawing(UnityEngine.Object item)
            {if(Application.isPlaying)UnityEngine.Object.Destroy(item);else UnityEngine.Object.DestroyImmediate(item);}
        }
    }
}
