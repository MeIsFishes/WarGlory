using BbxCommon;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;

namespace HighLevelWar
{
    public abstract class CrownRecruitDetailController<TView> : CrownUiControllerBase<TView> where TView : CrownRecruitDetailView
    {
        private const float BodyWidth=780,SectionIndent=120;
        private static readonly string[] DetailKeys={"CROWN_PRODUCTION_ATTACKS","CROWN_PRODUCTION_PASSIVE","CROWN_PRODUCTION_ACTIVE"};

        private readonly CrownUnitPortrait.Detail detailPortrait=new();
        private CrownUnitStats detailStats;

        protected override void OnCrownInit()
        {
            m_View.DetailScroll.onValueChanged.AddListener(_=>CloseDetailHover());
            for(int i=0;i<m_View.AttributeHover.Length;i++)
            {
                int index=i;
                var hover=m_View.AttributeHover[i];
                hover.AddCallback(EUiEvent.Hover,_=>
                {
                    if(detailStats==null)return;
                    UiApi.GetUiController<CrownAttributeTooltipController>().Open((RectTransform)hover.transform,null,()=>
                    {
                        var stats=detailStats;
                        if(stats==null)return null;
                        if(index==2)return CrownAttackTooltipContent.Format(stats);
                        if(index==8)return CrownAttributeRules.Describe(stats,ECrownAttribute.SpMax);
                        return CrownAttributeRules.DescribeGroup(stats,index);
                    });
                });
            }
        }

        protected void BindDetails(CrownBattleState s,int player,CrownBuildingState b,CrownUnitStats d,CrownHeroCsvData hero,bool mythicMode=false)
        {
            detailStats=d;
            var unitId=d.Id;
            m_View.PortraitBackdrop.sprite=ResourceApi.LoadSprite(CrownUnitPortrait.BackdropKey(s,player));
            detailPortrait.Bind(m_View.Portrait,d.VisualId,CrownPlayerColors.ForPlayer(s,player));
            m_View.FactionFlag.gameObject.SetActive(true);
            m_View.FactionFlag.sprite=ResourceApi.LoadSprite(CrownFactionCsvData.Get(s.Armies[player].Info.Faction).HeaderFlagKey);
            var unit=DataApi.GetData<CrownUnitCsvData>(unitId);

            m_View.UnitName.text=hero==null?d.DisplayName:hero.Name+" <size=20><color=#704E2A>"+hero.Title+"</color></size>";
            int turns=CrownEconomyRules.InstantRecruitTurns;
            if(mythicMode)turns=CrownMythicRitualRules.Candidate(unitId).Turns;
            m_View.Metadata.text=hero!=null?LocApi.GetLocText("CROWN_HERO_INITIAL"):
                turns==0?LocApi.GetLocText("CROWN_RECRUIT_INSTANT"):LocApi.GetLocText("CROWN_RECRUIT_DURATION",turns);
            int count=d.ProductionCount;
            if(count>1)m_View.Metadata.text+=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0694")+count+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0428");
            m_View.AttributeValues[0].text=d.Hp.ToString();
            m_View.AttributeValues[1].text=d.Shield.ToString();
            m_View.AttributeValues[2].text=d.DamageMin+"~"+d.DamageMax;
            m_View.AttributeValues[3].text=d.Strikes.ToString();
            m_View.AttributeValues[4].text=d.Armor.ToString();
            m_View.AttributeValues[5].text=d.Move.ToString();
            m_View.AttributeValues[6].text=CrownUiText.Range(d);
            m_View.AttributeValues[7].text=CrownAttributeRules.Tags(d);
            m_View.AttributeValues[8].text=d.SpMax.ToString();
            var cost=CrownEconomyRules.RecruitmentCost(s,b,d);
            int tribute=b==null?unit.Tribute:CrownEconomyRules.RecruitTributeCost(s,b,unitId);
            LayoutCosts(cost.Food,cost.Gold,CrownEconomyRules.SupplyText((long)d.Supply*count),
                tribute,CrownFactionCsvData.Get(s.Armies[player].Info.Faction).UsesTribute);
            if(tribute>unit.Tribute)m_View.Metadata.text+=" · "+LocApi.GetLocText("CROWN_TRIBUTE_OUTSIDE");
            m_View.Description.text=hero?.Description??unit.Description;
            LayoutDetails(d,unit,hero,mythicMode);
        }

        protected void ClearDetails()
        {
            CloseDetailHover();
            detailStats=null;
            detailPortrait.Clear(m_View.Portrait);
            m_View.Entries.ClearItems();
            m_View.DetailScroll.StopMovement();
        }

        protected void CloseDetailHover()
        {
            UiApi.GetUiController<CrownAttributeTooltipController>()?.CloseForPanel(m_View.DetailContent);
            foreach(var hover in m_View.AttributeHover)hover.CancelHover();
        }

        private void LayoutCosts(int food,int gold,string supply,int tribute,bool showTribute)
        {
            void Set(int index,int slot,string key,string value)
            {
                float left=-BodyWidth/2+BodyWidth/(showTribute?4:3)*(slot+.5f);
                m_View.CostIcons[index].rectTransform.anchoredPosition=new Vector2(left-68,0);
                var label=m_View.ResourceAmounts[index];
                label.rectTransform.anchoredPosition=new Vector2(left+34,0);
                label.text=LocApi.GetLocText(key)+"  <b>"+value+"</b>";
            }
            Set(0,0,"CROWN_EFFECT_Food",food.ToString());
            Set(1,1,"CROWN_EFFECT_Gold",gold.ToString());
            m_View.CostIcons[3].gameObject.SetActive(showTribute);
            m_View.ResourceAmounts[3].gameObject.SetActive(showTribute);
            if(showTribute)Set(3,2,"CROWN_PRODUCTION_TRIBUTE",tribute.ToString());
            Set(2,showTribute?3:2,"CROWN_SUPPLY",supply);
        }

        private static float Paragraph(TextMeshProUGUI text,float top)
        {
            var rect=text.rectTransform;
            float height=Mathf.Ceil(text.GetPreferredValues(text.text,BodyWidth,0).y);
            rect.sizeDelta=new Vector2(BodyWidth,height);
            rect.anchoredPosition=new Vector2(0,-top);
            return top+height;
        }

        private float LayoutSummary()
        {
            float metadataWidth=Mathf.Clamp(m_View.Metadata.GetPreferredValues(m_View.Metadata.text).x+4,90,224);
            m_View.Metadata.rectTransform.sizeDelta=new Vector2(metadataWidth,54);
            m_View.Metadata.rectTransform.anchoredPosition=new Vector2(226-metadataWidth*.5f,-32);
            m_View.UnitName.rectTransform.sizeDelta=new Vector2(440-metadataWidth,60);
            m_View.UnitName.rectTransform.anchoredPosition=new Vector2(-6-metadataWidth*.5f,-30);
            var tags=m_View.AttributeValues[7];
            float height=Mathf.Max(62,Mathf.Ceil(tags.GetPreferredValues(tags.text,386,0).y)+6);
            var cell=(RectTransform)m_View.AttributeHover[7].transform;
            cell.sizeDelta=new Vector2(452,height);
            cell.anchoredPosition=new Vector2(0,-281-height*.5f);
            tags.rectTransform.sizeDelta=new Vector2(386,height);
            return 368+height-62;
        }

        protected void LayoutDetails(CrownUnitStats stats,CrownUnitCsvData unit,CrownHeroCsvData hero,bool mythicMode=false)
        {
            float top=stats==null?368:LayoutSummary();
            m_View.IntroductionRule.anchoredPosition=new Vector2(0,-top);
            top=Paragraph(m_View.Description,top+13)+14;
            var list=m_View.Entries;
            var rect=(RectTransform)list.transform;
            rect.anchoredPosition=new Vector2(0,-top);
            foreach(var section in m_View.SectionTitles)section.gameObject.SetActive(false);
            var skills=stats?.SpawnSkillIds??unit?.SkillIds;
            int count=stats==null?0:stats.AttackIds.Length+skills.Length+(hero?.UpgradeIds.Length??0);
            list.ModifyCount<CrownProductionEntryController>(count);
            int index=0;
            float y=0;
            void Section(int slot,string label)
            {
                var heading=m_View.SectionTitles[slot];
                heading.gameObject.SetActive(true);
                heading.text=label;
                heading.rectTransform.anchoredPosition=new Vector2(slot==3?0:-337,-top-y-26);
                y+=8;
            }

            for(int slot=0;slot<3 && stats!=null;slot++)
            {
                float x=SectionIndent,rowHeight=0;
                bool started=false;
                foreach(string id in slot==0?stats.AttackIds:skills)
                {
                    var skill=slot==0?null:DataApi.GetData<CrownSkillCsvData>(id);
                    if(skill!=null && skill.IsPassive!=(slot==1))continue;
                    if(!started){Section(slot,LocApi.GetLocText(DetailKeys[slot]));started=true;}
                    var entry=list.GetItem<CrownProductionEntryController>(index++);
                    var size=skill==null?entry.Attack(stats,id,BodyWidth-SectionIndent):
                        entry.Skill(stats,skill,hero!=null,BodyWidth-SectionIndent);
                    if(x+size.x>BodyWidth && rowHeight>0)
                    {
                        y+=rowHeight+(slot==0?4:12);
                        x=SectionIndent;rowHeight=0;
                    }
                    entry.Place(x,y);
                    rowHeight=Mathf.Max(rowHeight,size.y);
                    x+=size.x+24;
                }
                if(started)y+=rowHeight+10;
            }
            if(hero!=null && hero.UpgradeIds.Length>0)
            {
                Section(3,LocApi.GetLocText("CROWN_PRODUCTION_OPTIONS",hero.UpgradeIds.Length));
                y+=40;
                int columns=4;
                foreach(string id in hero.UpgradeIds)
                    if(DataApi.GetData<CrownHeroUpgradeCsvData>(id).DisplayName.Length>7){columns=3;break;}
                float step=(BodyWidth+14)/columns,rowHeight=0;
                for(int i=0;i<hero.UpgradeIds.Length;i++)
                {
                    var entry=list.GetItem<CrownProductionEntryController>(index++);
                    var option=DataApi.GetData<CrownHeroUpgradeCsvData>(hero.UpgradeIds[i]);
                    var size=entry.Upgrade(option,step-14);
                    entry.Place(i%columns*step,y);
                    rowHeight=Mathf.Max(rowHeight,size.y);
                    if(i%columns==columns-1 || i==hero.UpgradeIds.Length-1){y+=rowHeight+9;rowHeight=0;}
                }
            }
            rect.sizeDelta=new Vector2(BodyWidth,y);
            top+=y;
            m_View.RitualRules.gameObject.SetActive(mythicMode && unit!=null);
            if(m_View.RitualRules.gameObject.activeSelf)
            {
                m_View.RitualRules.text=LocApi.GetLocText("CROWN_RITUAL_RULES");
                top=Paragraph(m_View.RitualRules,top+10);
            }
            m_View.DetailContent.sizeDelta=new Vector2(820,top+12);
        }
    }
}
