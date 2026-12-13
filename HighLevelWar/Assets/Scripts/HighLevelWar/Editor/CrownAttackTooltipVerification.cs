using System;
using System.Collections.Generic;
using System.IO;
using BbxCommon;
using BbxCommon.Ui;
using UnityEditor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    public static class CrownAttackTooltipVerification
    {
        public static string RunMapHover()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            ResourceApi.Initialize();
            using var data=new CrownVerificationDataScope();
            using var preload=UiApi.EditorOperation.BeginPreloadedViewValidationScope();
            var previousLanguage=LocApi.GetCurrentLanguage();
            var loader=LocApi.LoadCsvByNameFunction;
            var root=new GameObject("Map hover verification",typeof(RectTransform),typeof(Canvas));
            var area=(RectTransform)root.transform;
            area.sizeDelta=new Vector2(1920,1080);
            CrownAttributeTooltipController tooltip=null;
            int checks=0;
            try
            {
                if(LocApi.GetLanguageList().Count==0)
                    new LocLanguageCsvData().ReadFromString("LocLanguageList",File.ReadAllText("Assets/Resources/Crown/Localization/LocLanguageList.csv"));
                LocApi.LoadCsvByNameFunction=ResourceApi.LoadLocKeyTable;
                LocApi.SetCurrentLanguage("zh_CN");

                var headquarters=new CrownBuildingDefinition{Id="headquarters",Headquarters=true,Anchor=new CrownCell(2,2)};
                var hospital=new CrownBuildingDefinition{Id="hospital",Name="Hospital",Anchor=new CrownCell(4,4),Food=20,Gold=10};
                hospital.SettlementMenu.Routes.Add(new CrownSettlementRouteDefinition{Id="infirmary",Stages={
                    new CrownSettlementStageDefinition{Id="infirmary1",Name="Old infirmary",VisualId="anse-hospital-1",NextStageId="infirmary2"},
                    new CrownSettlementStageDefinition{Id="infirmary2",Name="Current infirmary",VisualId="anse-hospital-2",Level=2,Effects={
                        new CrownSettlementEffectDefinition{Kind=ECrownSettlementEffectKind.Attribute,Attribute=ECrownAttribute.Hp,Amount=5}}}}});
                var map=new CrownMapDefinition{Id="map-hover-verification",Width=8,Height=8,Buildings={headquarters,hospital}};
                var state=new CrownBattleState
                {
                    MapId=map.Id,ActiveMap=map,
                    Buildings={new CrownBuildingState{Id=headquarters.Id,Owner=0,Tier=1,Defense=20,MaxDefense=40},
                        new CrownBuildingState{Id=hospital.Id,Owner=0,Tier=1,Prosperity=2,
                            CompletedConstruction={new CrownSettlementBuiltStage{RouteId="infirmary",StageId="infirmary2"}}}},
                    Armies=new[]{new CrownArmyState{Info={Team=0,Faction=CrownFaction.Empire}},
                        new CrownArmyState{Info={Team=1,Faction=CrownFaction.Republic}}}
                };
                CrownCell cell=headquarters.Anchor;
                var cards=new List<CrownMapHoverCard>();
                List<CrownMapHoverCard> Read(CrownCell target,bool alt=false)
                {
                    cards.Clear();
                    CrownMapHoverContent.AppendCards(cards,state,target,0,alt);
                    return cards;
                }

                Check(Read(default).Count==1 && cards[0].Body=="平地 · 无加成","plain terrain only");
                Check(Read(cell).Count==2 && cards[0].Title.StartsWith("据点 · (") && !cards[1].Title.Contains("("),"coordinates are terrain only");
                string headquartersBody=cards[1].Body;
                Check(headquartersBody.Contains("SiteArrows") && headquartersBody.Contains("9–17") &&
                    headquartersBody.Contains("SiteTarget") && headquartersBody.Contains("0–3"),"headquarters profile");
                Check(headquartersBody.IndexOf("SiteTarget",StringComparison.Ordinal)<headquartersBody.IndexOf("Fortification",StringComparison.Ordinal) &&
                    headquartersBody.Contains("<gauge=20/40><hr><sprite name=\"Food\">"),"combat order and production divider");
                Check(Read(hospital.Anchor,true)[1].Body.Contains("基础 +20") && cards[1].Body.Contains("繁荣加成"),"Alt income breakdown");
                Check(cards[1].Body.Contains("Current infirmary") && !cards[1].Body.Contains("Old infirmary") &&
                    cards[1].Body.Contains("+5"),"current building stage only");
                Check(cards[1].Body.Contains("FlagEmpire") && cards[1].Body.Contains("繁荣点") && !cards[1].Body.Contains("占领点"),"prosperity flag");
                state.Buildings[1].CaptureOwner=1;
                state.Buildings[1].CapturePoints=2;
                Check(Read(hospital.Anchor,true)[1].Body.Contains("FlagRepublic") && cards[1].Body.Contains("占领点") &&
                    !cards[1].Body.Contains("繁荣点") && !cards[1].Body.Contains("繁荣加成"),"capture takes precedence, without a breakdown");
                state.Buildings[1].CaptureOwner=-1;
                state.Buildings[1].CapturePoints=0;

                var anchor=(RectTransform)new GameObject("Hover anchor",typeof(RectTransform)).transform;
                anchor.SetParent(area,false);
                anchor.anchoredPosition=new Vector2(-area.rect.width*.5f+24,area.rect.height*.5f-110);
                var prefab=Resources.Load<CrownAttributeTooltipView>("Crown/UI/CrownAttributeTooltip");
                tooltip=(CrownAttributeTooltipController)UiApi.OpenUiController(prefab,UiApi.GetUiControllerTypeId(prefab),area,false);
                var view=tooltip.GetComponentInChildren<CrownAttributeTooltipView>(true);
                bool appendThird=false;
                void Bind(CrownTooltipFrame frame=CrownTooltipFrame.Dropdown) => tooltip.OpenMapPreview(anchor,(queue,alt)=>
                {
                    CrownMapHoverContent.AppendCards(queue,state,cell,0,alt);
                    if(appendThird)queue.Add(new CrownMapHoverCard("Additional","Third item"));
                },frame);

                Bind();
                var list=view.MapCards.ItemWrapper;
                Check(list.Count==2 && !view.Panel.gameObject.activeSelf,"shared map queue shown");
                var upper=list.GetItem<CrownMapTooltipCardController>(0);
                var lower=list.GetItem<CrownMapTooltipCardController>(1);
                var upperView=upper.GetComponentInChildren<CrownAttributeTooltipView>(true);
                var lowerView=lower.GetComponentInChildren<CrownAttributeTooltipView>(true);
                Check(upperView.Panel.rect.width==lowerView.Panel.rect.width &&
                    lowerView.Panel.rect.height>upperView.Panel.rect.height,"equal width and content height");
                Check(upperView.Title.fontSize==lowerView.Title.fontSize &&
                    upperView.Header.rect.height==lowerView.Header.rect.height,"matching title typography");
                var dropdown=Resources.Load<CrownBoardView>("Crown/UI/CrownBoard").HeadquartersMenu.GetComponent<UnityEngine.UI.Image>();
                bool MatchesFrame(CrownAttributeTooltipView card,UnityEngine.UI.Image reference,float inset)
                {
                    var image=card.Panel.GetComponent<UnityEngine.UI.Image>();
                    return image.sprite==reference.sprite && image.type==reference.type &&
                        image.pixelsPerUnitMultiplier==reference.pixelsPerUnitMultiplier &&
                        card.Paper.offsetMin==Vector2.one*inset && card.Paper.offsetMax.x==-inset;
                }
                Check(MatchesFrame(upperView,dropdown,6) && MatchesFrame(lowerView,dropdown,6),"both cards use the dropdown frame");
                float gap=upperView.Panel.TransformPoint(new Vector2(0,upperView.Panel.rect.yMin)).y-lowerView.Panel.position.y;
                Check(Mathf.Abs(gap-4)<.01f,"compact gap between cards");
                var standard=prefab.Panel.GetComponent<UnityEngine.UI.Image>();
                Bind(CrownTooltipFrame.Standard);
                Check(MatchesFrame(upperView,standard,16),"same content updates when only the frame changes");
                Bind();
                Check(MatchesFrame(upperView,dropdown,6),"reused card restores dropdown frame");
                appendThird=true;
                Bind();
                Check(list.Count==3 && list.GetItem<CrownMapTooltipCardController>(2).transform.position.y<lower.transform.position.y,
                    "an additional card joins the bottom");
                area.sizeDelta=new Vector2(800,480);
                anchor.anchoredPosition=new Vector2(-376,130);
                Bind();
                var queueRect=(RectTransform)view.MapCards.transform;
                Check(queueRect.localScale.x<1 && queueRect.localScale.x==queueRect.localScale.y &&
                    queueRect.TransformPoint(queueRect.rect.min).y>=area.rect.yMin,"short viewport fits the whole stack");
                area.sizeDelta=new Vector2(1920,1080);
                anchor.anchoredPosition=new Vector2(-936,430);
                appendThird=false;
                cell=default;
                Bind();
                Check(list.Count==1 && list.GetItem<CrownMapTooltipCardController>(0)==upper,"terrain reuses the first card");
                tooltip.CloseFor(anchor);
                Check(list.Count==0 && !view.MapCards.gameObject.activeSelf,"hover exit clears the queue");
                tooltip.Open(anchor,"Attribute",()=>"Existing tooltip",frame:CrownTooltipFrame.Dropdown);
                Check(MatchesFrame(view,dropdown,6),"single panel accepts dropdown frame");
                tooltip.Open(anchor,"Attribute",()=>"Existing tooltip");
                Check(MatchesFrame(view,standard,16),"default single panel restores the original frame");
                Check(view.Panel.gameObject.activeSelf && !view.MapCards.gameObject.activeSelf,"single-panel tooltip still opens");
                var priest=DataApi.GetData<CrownUnitCsvData>("Shared_Priest");
                tooltip.Open(anchor,null,()=>CrownAttackTooltipContent.Format(priest));
                Check(view.PageTitles.ItemWrapper.Count==priest.AttackIds.Length && !view.Scroll.horizontal,"ordinary attack titles fit");
                for(int i=0;i<priest.AttackIds.Length;i++)
                {
                    var attack=DataApi.GetData<CrownAttackCsvData>(priest.AttackIds[i]);
                    var label=view.PageTitles.GetItem<CrownAttackTooltipColumnController>(i)
                        .GetComponentInChildren<CrownAttackTooltipColumnView>(true).Body;
                    label.ForceMeshUpdate(true);
                    var first=label.textInfo.characterInfo[0];
                    Check(first.elementType==TMPro.TMP_TextElementType.Sprite &&
                        first.spriteIndex==view.MapIcons.GetSpriteIndexFromName(attack.IconKey) &&
                        Mathf.Abs(first.topRight.y-first.bottomLeft.y-first.pointSize)<1f &&
                        label.text.Contains(attack.DisplayName),"correct attack title icon "+attack.Id);
                }
                tooltip.CloseFor(anchor);
                tooltip.Open(anchor,"Attribute",()=>"Plain text");
                Check(view.PageTitles.ItemWrapper.Count==0,"plain text clears attack headings");
                return checks+" map hover checks passed";
            }
            finally
            {
                tooltip?.Close();
                UnityEngine.Object.DestroyImmediate(root);
                LocApi.LoadCsvByNameFunction=loader;
                LocApi.SetCurrentLanguage(previousLanguage);
            }

            void Check(bool result,string name)
            {
                if(!result)throw new InvalidOperationException(name);
                checks++;
            }
        }

        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            string language=LocApi.GetCurrentLanguage();var loader=LocApi.LoadCsvByNameFunction;int checks=0;
            var samples=new List<string>();
            var icons=Resources.Load<CrownAttributeTooltipView>("Crown/UI/CrownAttributeTooltip").MapIcons;
            foreach(var attack in DataApi.GetEnumerator<CrownAttackCsvData>())
                Check(icons.GetSpriteIndexFromName(attack.IconKey)>=0,"Unknown attack icon: "+attack.Id+" / "+attack.IconKey);
            void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);checks++;}
            try
            {
                if(LocApi.GetLanguageList().Count==0)new LocLanguageCsvData().ReadFromString("LocLanguageList",File.ReadAllText("Assets/Resources/Crown/Localization/LocLanguageList.csv"));
                LocApi.LoadCsvByNameFunction=ResourceApi.LoadLocKeyTable;LocApi.SetCurrentLanguage(null);
                foreach(string current in new[]{"zh_CN","en_US"})
                {
                    LocApi.SetCurrentLanguage(current);
                    foreach(var unit in DataApi.GetEnumerator<CrownUnitCsvData>())foreach(string id in unit.AttackIds)
                    {
                        var row=CrownAttributeRules.DescribeAttack(unit,id);var attack=new CrownAttackProfile(unit,id);
                        Check(!string.IsNullOrWhiteSpace(row.Name) && row.Name!=attack.Definition.DisplayNameKey,current+" missing attack name: "+id);
                        Check(!row.Basic.Contains("<b>") && !row.Basic.Contains("<size=") && !row.Sources.Contains("<b>"),"Only attack heading should be bold: "+id);
                        Check(!row.Basic.Contains('{') && !row.Sources.Contains('{'),"Unformatted description: "+id);
                        Check(row.Basic.Contains(attack.Minimum.ToString()) && row.Basic.Contains(attack.Maximum.ToString()),"Projected damage missing: "+id);
                    }
                    var state=new CrownBattleState{CurrentPlayer=0,Armies=new[]{new CrownArmyState(),new CrownArmyState()}};
                    var unitState=new CrownUnitState{Id=100,UnitId="Republic_CrossbowMilitia",Owner=0};CrownAttributeRules.Bind(state,unitState);
                    CrownAttributeRules.SetTemporary(unitState,new CrownAttributeSource{Id="tooltip:melee",Description="Melee training",AttackAllTags=ECrownAttackTag.Melee|ECrownAttackTag.Physical,
                        Changes=new List<CrownAttributeChange>{new(){Attribute=ECrownAttribute.DamageMin,Flat=2,Multiplier=1},new(){Attribute=ECrownAttribute.DamageMax,Flat=3,Multiplier=1}}});
                    var stats=CrownAttributeRules.ForUnit(unitState);
                    var dagger=CrownAttributeRules.DescribeAttack(stats,"Shared_Dagger_MeleeAttack");
                    Check(dagger.Sources.Contains("Melee training") && dagger.Sources.Contains("2 ~ 3"),"Melee source and paired attack increase missing");
                    Check(CrownAttributeRules.DescribeAttack(DataApi.GetData<CrownUnitCsvData>("Republic_CrossbowMilitia"),"Shared_Dagger_MeleeAttack").Sources.Length==0,"Empty bonus section should be omitted");
                    Check(CrownAttributeRules.DescribeAttack(DataApi.GetData<CrownUnitCsvData>("Shared_Priest"),"Shared_Priest_Healing").Sources.Length==0,"Healing should not inherit damage bonus factors");
                    samples.Add(current+"\n"+CrownAttributeRules.DescribeAttacks(stats));
                }
            }
            finally{LocApi.SetCurrentLanguage(language);LocApi.LoadCsvByNameFunction=loader;}
            return checks+" attack tooltip checks passed\n"+string.Join("\n\n",samples);
        }
    }
}
