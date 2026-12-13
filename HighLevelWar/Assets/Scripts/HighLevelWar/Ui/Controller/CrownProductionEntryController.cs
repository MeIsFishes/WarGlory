using System;
using System.Text;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    public sealed class CrownProductionEntryController : CrownUiControllerBase<CrownProductionEntryView>
    {
        private RectTransform Root=>(RectTransform)transform;
        private string title;
        private Sprite headerIcon;
        private Func<string> readBody;
        private readonly CrownSkillDiagram diagram=new();
        private CrownSkillCsvData rangeSkill;
        private CrownUnitStats rangeStats;

        protected override void OnCrownInit()
        {
            m_View.Hover.AddCallback(EUiEvent.Hover,_=>
            {
                if(readBody!=null)
                    UiApi.GetUiController<CrownAttributeTooltipController>().Open(Root,title,readBody,headerIcon,skill:rangeSkill,stats:rangeStats);
            });
            m_View.Hover.AddCallback(EUiEvent.PointerEnter,_=>
                m_View.HitArea.color=new Color(1,.84f,.5f,.38f));
            m_View.Hover.AddCallback(EUiEvent.PointerExit,_=>m_View.HitArea.color=Color.clear);
        }

        private void ResetEntry()
        {
            m_View.Hover.CancelHover();
            UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseFor(Root);
            m_View.HitArea.color=Color.clear;
            m_View.Icon.texture=null;
            headerIcon=null;
            title=null;
            readBody=null;
            rangeSkill=null;
            rangeStats=null;
            m_View.SkillRange.gameObject.SetActive(false);
        }

        protected override void OnUiHide()=>ResetEntry();
        protected override void OnCrownDestroy()=>diagram.Release();

        private void Icon(string key,Vector4 crop)
        {
            var sprite=ResourceApi.LoadSprite(key);
            if(sprite==null)return;
            var r=sprite.rect;
            var texture=sprite.texture;
            m_View.Icon.texture=texture;
            m_View.Icon.uvRect=new Rect((r.x+crop.x*r.width)/texture.width,(r.y+crop.y*r.height)/texture.height,
                crop.z*r.width/texture.width,crop.w*r.height/texture.height);
            if(crop==new Vector4(0,0,1,1))headerIcon=sprite;
        }

        internal Vector2 Attack(CrownUnitStats stats,string id,float width)
        {
            ResetEntry();
            var attack=DataApi.GetData<CrownAttackCsvData>(id);
            readBody=()=>CrownAttackTooltipContent.FormatSingle(stats,id);
            return Measure($"<size=24><sprite name=\"{attack.IconKey}\"></size> {attack.DisplayName}",null,0,width,false);
        }

        private static string Fee(CrownSkillCsvData skill,string visual)
        {
            var text=new StringBuilder();
            void Add(string part)
            {
                if(text.Length>0)text.Append("  ");
                text.Append(part);
            }
            if(skill.SpCost>0)Add(skill.SpCost+" SP");
            if(skill.FoodCost>0)Add(skill.FoodCost+" "+LocApi.GetLocText("CROWN_EFFECT_Food"));
            if(skill.GoldCost>0)Add(skill.GoldCost+" "+LocApi.GetLocText("CROWN_EFFECT_Gold"));
            if(skill.Cooldown>0)Add(LocApi.GetLocText("CROWN_PRODUCTION_CD",skill.Cooldown));
            if(skill.ModelIds.Length>0 && Array.IndexOf(skill.ModelIds,visual)<0)Add(LocApi.GetLocText("CROWN_PRODUCTION_FORM"));
            return text.ToString();
        }

        internal Vector2 Skill(CrownUnitStats stats,CrownSkillCsvData skill,bool compact,float width)
        {
            ResetEntry();
            Icon(skill.IconKey,skill.IconUv);
            title=skill.DisplayName;
            string fee=Fee(skill,stats.VisualId);
            string description=CrownSkillRules.Description(skill,stats.Id);
            if(!skill.IsPassive)
            {
                rangeSkill=skill;
                rangeStats=stats;
                diagram.Bind(m_View.SkillRange,skill,stats);
            }
            if(compact || !skill.IsPassive || !string.IsNullOrEmpty(skill.PayloadId))
            {
                readBody=()=>LocApi.GetLocText(skill.IsPassive?"CROWN_PRODUCTION_PASSIVE":"CROWN_PRODUCTION_ACTIVE")+
                    (fee.Length>0?"　"+fee:"")+"\n\n"+description+CrownAttackTooltipContent.SkillDetails(stats,skill);
            }
            string label=compact?title:"<b><size=21>"+title+"</size></b>";
            if(fee.Length>0)label+="  <size=16><color=#765226>"+fee+"</color></size>";
            var size=Measure(label,compact?null:description,48,width,!compact);
            if(!skill.IsPassive)
            {
                float inset=compact?0:m_View.Label.rectTransform.anchoredPosition.x;
                float available=size.x-inset;
                float height=CrownSkillDiagram.Place(m_View.SkillRange,inset+available*.5f,size.y+6,available,24);
                if(height>0)size.y+=height+8;
            }
            return Root.sizeDelta=size;
        }

        internal Vector2 Upgrade(CrownHeroUpgradeCsvData option,float width)
        {
            ResetEntry();
            Icon(option.IconKey,option.IconUv);
            title=option.DisplayName;
            string points=LocApi.GetLocText("CROWN_PRODUCTION_POINTS",option.PointCost);
            string needs=option.PrerequisiteIds.Length==0?null:LocApi.GetLocText("CROWN_PRODUCTION_NEEDS",
                string.Join("、",Array.ConvertAll(option.PrerequisiteIds,id=>DataApi.GetData<CrownHeroUpgradeCsvData>(id).DisplayName)));
            readBody=()=>
            {
                var body=new StringBuilder(points);
                if(needs!=null)body.Append('\n').Append(needs);
                body.Append("\n\n").Append(option.Description.Replace("#EF7777","#963D29"));
                if(option.MaxPurchases>1)body.Append('\n').Append(LocApi.GetLocText("CROWN_PRODUCTION_MAX",option.MaxPurchases));
                if(option.GroupCapacity>0)body.Append('\n').Append(LocApi.GetLocText("CROWN_PRODUCTION_GROUP",option.GroupCapacity));
                return body.ToString();
            };
            string note=needs??(option.PointCost>1?points:null);
            return Measure(title,note==null?null:"<size=16>"+note+"</size>",42,width,true);
        }

        // Measure after binding the actual localized text. Compact rows wrap between entries.
        private Vector2 Measure(string label,string description,float icon,float width,bool fullRow)
        {
            // UiList creates the controller's RectTransform after OnUiInit.
            Root.anchorMin=Root.anchorMax=Root.pivot=new Vector2(0,1);
            var heading=m_View.Label;
            var body=m_View.Description;
            float x=icon>0?icon+(fullRow && icon==48?17:11):0;
            heading.text=label;
            if(!fullRow)width=Mathf.Min(width,Mathf.Ceil(heading.GetPreferredValues(label).x)+x+3);
            float available=width-x;
            float labelHeight=Mathf.Ceil(heading.GetPreferredValues(label,available,0).y);
            float bodyHeight=0;
            body.gameObject.SetActive(!string.IsNullOrEmpty(description));
            if(body.gameObject.activeSelf)
            {
                body.text=description;
                bodyHeight=Mathf.Ceil(body.GetPreferredValues(description,available,0).y)+2;
                body.rectTransform.sizeDelta=new Vector2(available,bodyHeight);
            }
            float height=Mathf.Max(icon==0?32:icon+4,labelHeight+bodyHeight);
            float top=(height-labelHeight-bodyHeight)*.5f;
            heading.rectTransform.sizeDelta=new Vector2(available,labelHeight);
            heading.rectTransform.anchoredPosition=new Vector2(x,-top);
            body.rectTransform.anchoredPosition=new Vector2(x,-top-labelHeight-2);
            var frame=m_View.Frame.rectTransform;
            frame.gameObject.SetActive(icon>0);
            frame.sizeDelta=Vector2.one*(icon+3);
            frame.anchoredPosition=new Vector2(icon*.5f,-(fullRow && icon==48?icon*.5f+2:height*.5f));
            m_View.HitArea.raycastTarget=readBody!=null;
            return Root.sizeDelta=new Vector2(width,height);
        }

        internal void Place(float x,float top)=>Root.anchoredPosition=new Vector2(x,-top);
    }
}
