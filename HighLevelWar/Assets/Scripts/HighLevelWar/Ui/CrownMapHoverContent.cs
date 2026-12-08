using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BbxCommon;

namespace HighLevelWar
{
    public static class CrownMapHoverContent
    {
        public static void AppendCards(List<CrownMapHoverCard> cards,CrownBattleState state,CrownCell cell,int observer,bool altHeld)
        {
            var definition=CrownBoardRules.BuildingAt(state,cell);
            int index=definition==null?-1:CrownBoardRules.Map(state).Buildings.IndexOf(definition);
            var intel=state.Intel[observer];
            int owner=index<0?-2:intel.BuildingOwners[index];
            cards.Add(TerrainCard(state,cell,observer,index>=0,owner));
            var text=SimplePool<StringBuilder>.Alloc();
            try
            {
                bool visible=CrownBoardRules.CellVisible(state,observer,cell);
                if(definition!=null)
                {
                    AppendSettlement(text,state,definition,intel,index,owner,observer,visible,altHeld);
                    string name=definition.Headquarters && owner>=0
                        ?CrownHeadquartersCsvData.Get(state.Armies[owner].Info.Faction,Math.Max(1,intel.HeadquartersTiers[index])).DisplayName
                        :LocApi.GetLocText(definition.Name);
                    string holding=owner==-2?LocApi.GetLocText("CROWN_TEXT_0244"):
                        owner<0?LocApi.GetLocText("CROWN_TEXT_0352"):PlayerName(state,owner);
                    cards.Add(new CrownMapHoverCard(name,text.ToString().TrimEnd(),holding));
                }
                if(visible && CrownDelayedAreaRules.At(state,cell) is { } area)
                    cards.Add(new CrownMapHoverCard(LocApi.GetLocText("CROWN_AREA_NAME"),CrownDelayedAreaRules.Summary(state,area)));
            }
            finally { text.Clear();text.CollectToPool(); }
        }

        private static CrownMapHoverCard TerrainCard(CrownBattleState state,CrownCell cell,int observer,bool settlement,int owner)
        {
            var terrain=CrownUiText.Terrain(Terrain(state,cell));
            var rules=DataApi.GetData<CrownRulesData>();
            bool allied=settlement && CrownTeamRules.SameTeam(state,owner,observer);
            int armor=settlement?(allied?rules.VillageArmor:0):CrownBoardRules.TerrainArmor(state,cell);
            int recovery=allied?rules.VillageRegeneration:0;
            string title=settlement?LocApi.GetLocText("CROWN_EDITOR_SettlementTab"):
                armor>0?terrain:LocApi.GetLocText("CROWN_EDITOR_TerrainTab");
            string armorLine=armor>0?LocApi.GetLocText("CROWN_MAP_HOVER_ARMOR",armor):null;
            string recoveryLine=recovery>0?LocApi.GetLocText("CROWN_MAP_HOVER_RECOVERY",recovery):null;
            string body=armorLine!=null && recoveryLine!=null?armorLine+"\n"+recoveryLine:
                armorLine??recoveryLine??(settlement?LocApi.GetLocText("CROWN_MAP_HOVER_NO_EFFECT"):
                    LocApi.GetLocText("CROWN_MAP_HOVER_NO_BONUS",terrain));
            return new CrownMapHoverCard($"{title} · ({cell})",body);
        }

        private static CrownTerrain Terrain(CrownBattleState state,CrownCell cell)
            =>CrownNavigationCache.For(state).MapInfo.Cells[cell.Y*CrownBoardRules.Map(state).Width+cell.X].Terrain;

        private static void AppendSettlement(StringBuilder text,CrownBattleState state,CrownBuildingDefinition definition,
            CrownIntel intel,int index,int owner,int observer,bool visible,bool altHeld)
        {
            var known=intel.Settlements[index];
            int capture=intel.CaptureProgress[index];
            int capturer=intel.CapturePlayers[index];
            int prosperity=!definition.Headquarters && owner>=0 && capture<=0?intel.Prosperity[index]:0;
            if(capture>0 && capturer>=0)
                AppendProgress(text,state,capturer,capture,"CROWN_MAP_HOVER_CAPTURE");
            else if(prosperity>0)
                AppendProgress(text,state,owner,prosperity,"CROWN_MAP_HOVER_PROSPERITY");

            bool inspectTechnology=owner==observer || visible;
            string id=CrownSettlementEffectRules.AttackId(state,definition,owner,inspectTechnology);
            if(!string.IsNullOrEmpty(id))
            {
                var attack=new CrownAttackProfile(inspectTechnology?state.Armies[owner]:null,id);
                text.Append("<row>");
                AppendIcon(text,"SiteArrows");
                text.Append(Range(attack.Minimum,attack.Maximum)).Append("    ");
                AppendIcon(text,"SiteTarget");
                text.Append(Range(attack.MinRange,attack.MaxRange)).Append(' ')
                    .Append(LocApi.GetLocText("CROWN_CONSTRUCTION_UnitCells")).Append("</row>");
            }
            if(known.MaxDefense>0)
            {
                text.Append(string.IsNullOrEmpty(id)?"<row>":"<row spaced>");
                AppendIcon(text,"Fortification");
                text.Append(LocApi.GetLocText("CROWN_SETTLEMENT_DEFENSE_POINTS",known.Defense,known.MaxDefense));
                text.Append("</row><gauge=").Append(known.Defense).Append('/').Append(known.MaxDefense).Append('>');
            }
            if(!string.IsNullOrEmpty(id) || known.MaxDefense>0)text.Append(CrownAttributeTooltipController.SectionBreak);
            AppendProduction(text,state,observer,definition,altHeld && prosperity>0);

            if(definition.Headquarters || definition.SettlementMenu==null)return;
            foreach(var route in definition.SettlementMenu.Routes)
            {
                var completed=known.Completed.Find(b=>b.RouteId==route.Id);
                var current=completed==null?null:route.Stages.Find(stage=>stage.Id==completed.StageId);
                if(current!=null)AppendUpgrade(text,current,definition.SettlementMenu.BonusKind);
            }
        }

        private static string PlayerName(CrownBattleState state,int player)
        {
            string name=state.Armies[player].Info.Identity?.Name;
            return string.IsNullOrWhiteSpace(name)?LocApi.GetLocText("CROWN_TURN_PLAYER",player+1):
                name.Replace("<","<noparse><</noparse>");
        }

        private static string Range(int minimum,int maximum) => minimum==maximum?minimum.ToString():$"{minimum}–{maximum}";

        private static void AppendProgress(StringBuilder text,CrownBattleState state,int player,int points,string label)
        {
            var faction=state.Armies[player].Info.Faction;
            text.Append("<row>");
            AppendIcon(text,"Flag"+faction);
            text.Append(CrownFactionCsvData.Get(faction).DisplayName).Append(" · ").Append(PlayerName(state,player))
                .Append("   ").Append(LocApi.GetLocText(label)).Append(" <color=#")
                .Append(CrownPlayerColors.ForPlayer(state,player).ToString("X6",CultureInfo.InvariantCulture)).Append('>');
            int filled=Math.Clamp(points,0,3);
            text.Append('◆',filled).Append('◇',3-filled).Append("</color></row>");
        }

        private static void AppendProduction(StringBuilder text,CrownBattleState state,int observer,
            CrownBuildingDefinition definition,bool expanded)
        {
            var total=CrownEconomyRules.KnownBuildingIncome(state,observer,definition);
            var baseline=expanded?CrownEconomyRules.KnownBuildingIncome(state,observer,definition,projectedProsperity:0):total;
            AppendYield("Food",total.Food,baseline.Food);
            AppendYield("Gold",total.Gold,baseline.Gold);
            if(total.Tribute!=0 || baseline.Tribute!=0)AppendYield("Tribute",total.Tribute,baseline.Tribute);

            void AppendYield(string icon,int amount,int baseAmount)
            {
                if(expanded)text.Append("<row>");
                else if(icon!="Food")text.Append("   ");
                AppendIcon(text,icon);
                text.Append('+').Append(amount);
                if(expanded)
                {
                    text.Append("   <size=-4>").Append(LocApi.GetLocText("CROWN_MAP_HOVER_INCOME_DETAIL",
                        baseAmount,(amount-baseAmount).ToString("+0;-0;+0",CultureInfo.InvariantCulture))).Append("</size></row>");
                }
            }
        }

        private static void StartSection(StringBuilder text,string title)
        {
            if(text.Length>0)text.Append(CrownAttributeTooltipController.SectionBreak);
            text.Append("<b><size=+4>").Append(title).AppendLine("</size></b>");
        }

        private static void AppendUpgrade(StringBuilder text,CrownSettlementStageDefinition stage,ECrownUnitBonusKind bonus)
        {
            StartSection(text,stage.DisplayName);
            foreach(var effect in stage.Effects)
            {
                bool global=effect.Kind==ECrownSettlementEffectKind.Attribute;
                if(global)
                {
                    var filter=effect.Filter;
                    bool wholeArmy=filter!=null && filter.AllTags==0 && filter.AnyTags==0 && filter.ExcludedTags==0 &&
                        filter.IncludedUnitIds is not {Length:>0} && filter.ExcludedUnitIds is not {Length:>0};
                    text.Append("<size=-2>").Append(wholeArmy?LocApi.GetLocText("CROWN_MAP_HOVER_ARMY"):
                        CrownSettlementEffectText.Filter(filter).Replace("\n"," · ").Replace("\r",string.Empty)).Append("</size>   ");
                }
                AppendIcon(text,global?EffectIcon(bonus,effect.Attribute):effect.Resource.ToString());
                if(global)text.Append(CrownSettlementEffectText.Property(effect)).Append(' ');
                if(effect.Amount>0)text.Append('+');
                text.Append(effect.Amount.ToString("G",CultureInfo.InvariantCulture));
                if(effect.Operation==ECrownSettlementEffectOperation.Percent)text.Append('%');
                text.AppendLine();
            }
        }

        private static string EffectIcon(ECrownUnitBonusKind kind,ECrownAttribute attribute)
        {
            if(kind!=ECrownUnitBonusKind.None)return kind.ToString();
            return attribute switch
            {
                ECrownAttribute.Hp or ECrownAttribute.Regeneration or ECrownAttribute.HealMin or ECrownAttribute.HealMax=>"Health",
                ECrownAttribute.Armor or ECrownAttribute.Shield=>"Armor",
                ECrownAttribute.Food or ECrownAttribute.Gold or ECrownAttribute.ProductionCount=>"Recruitment",
                ECrownAttribute.Move=>"Move",
                _=>"Attack"
            };
        }

        private static void AppendIcon(StringBuilder text,string icon)
            =>text.Append("<sprite name=\"").Append(icon).Append("\"> ");
    }
}
