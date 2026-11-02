using System;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.EventSystems;
namespace HighLevelWar
{
    public sealed class CrownSettlementRowController : CrownUiControllerBase<CrownSettlementRowView>
    {
        public const float ReferenceWidth=146f*1920/855, ReferenceHeight=68f*1080/483, ReferenceStep=74f*1080/483;
        private string m_Id, m_ModelId;
        private Action<string> m_Select;
        private Action<string,Vector2> m_Drop;
        private bool m_Dragged;
        private bool m_Whole;
        private Material m_Material;
        private CrownMapPreview m_Preview;
        protected override void OnCrownInit()
        {
            m_View.Button.onClick.AddListener(()=>{if(!m_Dragged)m_Select?.Invoke(m_Id);});
            m_View.Events.AddCallback(EUiEvent.PointerDown,_=>m_Dragged=false);
            m_View.Events.AddCallback(EUiEvent.Drag,data=>m_Dragged=true);
            m_View.Events.AddCallback(EUiEvent.PointerUp,data=>{if(m_Dragged && data.button==PointerEventData.InputButton.Left)m_Drop?.Invoke(m_Id,data.position);});
        }
        public void Bind(CrownSettlementTemplateCsvData row,CrownBuildingTemplate model,CrownMapPreviewMaterials materials,
            int index,bool selected,string problem,Action<string> select,Action<string,Vector2> drop,string mapId="*")
        {
            m_Id=row.Id;m_Select=select;m_Drop=drop;
            var root=(RectTransform)transform;root.anchorMin=root.anchorMax=new Vector2(.5f,1);root.pivot=new Vector2(.5f,.5f);
            float fit = Mathf.Min(1, ((RectTransform)root.parent).rect.width / ReferenceWidth);
            root.localScale = Vector3.one * fit;
            root.sizeDelta=new Vector2(ReferenceWidth,ReferenceHeight);root.anchoredPosition=new Vector2(0,(-ReferenceHeight*.5f-index*ReferenceStep)*fit);
            m_View.Name.text=row.Name;
            m_View.Problem.text=problem??"";
            m_View.Problem.gameObject.SetActive(problem!=null);m_View.Capacity.gameObject.SetActive(problem==null);
            m_View.Selection.gameObject.SetActive(selected);m_View.Button.interactable=problem==null;
            if(m_ModelId!=model?.Id || m_Material==null || m_Whole!=(row.BuildLimit>0))
            {
                ReleaseMaterial();m_ModelId=model?.Id;
                m_Whole=row.BuildLimit>0;
                if(model!=null){m_Material=CrownVillageDrawRules.PreviewMaterial(model,materials,m_Whole);m_View.Model.material=m_Material;}
            }
            if(model!=null&&problem==null&&CrownSettlementLayoutCsvData.Find(mapId,model.Id)!=null)
            {
                m_View.Model.material=null;
                m_View.Model.sprite=(m_Preview??=new CrownMapPreview(materials)).RenderBuilding(mapId,model,model.Headquarters?model.Faction:CrownFaction.Empire,
                    CrownPlayerColors.Neutral,false,null,model.Tier);
            }
            else m_View.Model.sprite=model==null || problem!=null?null:ResourceApi.LoadSprite(CrownSettlementModels.BaseSpriteKey(row,model));
            m_View.Model.enabled=m_View.Model.sprite!=null;
            int count=model?.Footprint.Count??0;m_View.Footprint.ModifyCount<CrownMapEditorMarkController>(count);
            if(count==0){m_View.Capacity.text="—";return;}
            int minX=0,maxX=0,minY=0,maxY=0;
            foreach(var c in model.Footprint){minX=Math.Min(minX,c.X);maxX=Math.Max(maxX,c.X);minY=Math.Min(minY,c.Y);maxY=Math.Max(maxY,c.Y);}
            int width=maxX-minX+1,height=maxY-minY+1;
            m_View.Capacity.text=count==width*height ? width+" × "+height :
                LocApi.GetLocText(row.ShapeTag=="Cross"?"CROWN_EDITOR_FootprintCross":row.ShapeTag=="Corner"?"CROWN_EDITOR_FootprintCorner":"CROWN_EDITOR_FootprintCells",count);
            float scale=Math.Min(50f/(maxX-minX+1),50f/(maxY-minY+1));
            for(int i=0;i<count;i++){var c=model.Footprint[i];m_View.Footprint.GetItem<CrownMapEditorMarkController>(i).Bind(new Vector2((c.X-(minX+maxX)*.5f)*scale,((minY+maxY)*.5f-c.Y)*scale),Vector2.one*(scale-2),new Color(.95f,.77f,.42f),false);}
        }
        protected override void OnUiClose(){m_Select=null;m_Drop=null;m_Id=m_ModelId=null;m_View.Model.sprite=null;m_View.Model.material=null;m_Preview?.Dispose();m_Preview=null;ReleaseMaterial();}
        private void ReleaseMaterial()
        {
            if(m_Material!=null){if(Application.isPlaying)Destroy(m_Material);else DestroyImmediate(m_Material);}
            m_Material=null;
        }
    }
}
