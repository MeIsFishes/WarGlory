using System.Globalization;
using System.Text;
using BbxCommon;

namespace HighLevelWar
{
    internal static class CrownMapHoverContent
    {
        public static (string Title, string Owner) Header(CrownBattleState state,CrownCell cell,int observer)
        {
            var definition=CrownBoardRules.BuildingAt(state,cell);
            if(definition==null)
            {
                var terrain=Terrain(state,cell);
                string name=CrownBoardRules.TerrainArmor(state,cell)>0?CrownUiText.Terrain(terrain):LocApi.GetLocText("CROWN_EDITOR_TerrainTab");
                return ($"{name} · ({cell})",string.Empty);
            }
            int index=CrownBoardRules.Map(state).Buildings.IndexOf(definition);
            int holding=state.Intel[observer].BuildingOwners[index];
            string owner=holding==-2?LocApi.GetLocText("CROWN_TEXT_0244"):
                holding<0?LocApi.GetLocText("CROWN_TEXT_0352"):LocApi.GetLocText("CROWN_TURN_PLAYER",holding+1);
            return ($"{LocApi.GetLocText(definition.Name)} · ({cell})",owner);
        }

        public static string Body(CrownBattleState state,CrownCell cell,int observer)
        {
            var text=SimplePool<StringBuilder>.Alloc();
            try
            {
                var definition=CrownBoardRules.BuildingAt(state,cell);
                if(definition==null)
                {
                    int armor=CrownBoardRules.TerrainArmor(state,cell);
                    text.Append(armor>0?LocApi.GetLocText("CROWN_MAP_HOVER_ARMOR",armor):
                        LocApi.GetLocText("CROWN_MAP_HOVER_NO_BONUS",CrownUiText.Terrain(Terrain(state,cell))));
                }
                else AppendSettlement(text,state,definition,observer);
                var area=CrownDelayedAreaRules.At(state,cell);
                if(area!=null && CrownBoardRules.CellVisible(state,observer,cell))
                {
                    StartSection(text,LocApi.GetLocText("CROWN_AREA_NAME"));
                    text.Append(CrownDelayedAreaRules.Summary(state,area));
                }
                return text.ToString().TrimEnd();
            }
            finally { text.Clear();text.CollectToPool(); }
        }

        private static CrownTerrain Terrain(CrownBattleState state,CrownCell cell)
            =>CrownNavigationCache.For(state).MapInfo.Cells[cell.Y*CrownBoardRules.Map(state).Width+cell.X].Terrain;

        private static void AppendSettlement(StringBuilder text,CrownBattleState state,CrownBuildingDefinition definition,int observer)
        {
            int index=CrownBoardRules.Map(state).Buildings.IndexOf(definition);
            var intel=state.Intel[observer];
            var known=intel.Settlements[index];
            int owner=intel.BuildingOwners[index];
            if(CrownTeamRules.SameTeam(state,owner,observer))
            {
                var rules=DataApi.GetData<CrownRulesData>();
                if(rules.VillageArmor>0)text.AppendLine(LocApi.GetLocText("CROWN_MAP_HOVER_ARMOR",rules.VillageArmor));
                if(rules.VillageRegeneration>0)text.AppendLine(LocApi.GetLocText("CROWN_MAP_HOVER_RECOVERY",rules.VillageRegeneration));
            }
            var income=CrownEconomyRules.KnownBuildingIncome(state,observer,definition);
            AppendIcon(text,"Food");text.Append('+').Append(income.Food).Append("   ");
            AppendIcon(text,"Gold");text.Append('+').Append(income.Gold);
            if(income.Tribute>0){text.Append("   ");AppendIcon(text,"Tribute");text.Append('+').Append(income.Tribute);}
            if(known.MaxDefense>0)
            {
                text.AppendLine();
                AppendIcon(text,"Fortification");
                text.Append(LocApi.GetLocText("CROWN_SETTLEMENT_DEFENSE_POINTS",known.Defense,known.MaxDefense));
                text.Append("<gauge=").Append(known.Defense).Append('/').Append(known.MaxDefense).Append('>');
            }
            if(definition.Headquarters || definition.SettlementMenu==null)return;
            var template=CrownSettlementConstructionRules.Template(definition);
            if(template==null)return;
            foreach(var route in definition.SettlementMenu.Routes)
            {
                var completed=known.Completed.Find(b=>b.RouteId==route.Id);
                var current=completed==null?null:route.Stages.Find(stage=>stage.Id==completed.StageId);
                if(current!=null && current.Effects.Exists(effect=>effect.Kind==ECrownSettlementEffectKind.Attribute))
                    AppendUpgrade(text,current,definition.SettlementMenu.BonusKind,globalOnly:true);
                if(known.UsedBuilds>=template.BuildLimit || route.Stages.Count==0)continue;
                if(current==null && CrownSettlementConstructionRules.RouteConflict(definition,known.Completed,route)!=null)continue;
                var next=current==null?route.Stages[0]:route.Stages.Find(stage=>stage.Id==current.NextStageId);
                if(next!=null)AppendUpgrade(text,next,definition.SettlementMenu.BonusKind,globalOnly:false);
            }
        }

        private static void StartSection(StringBuilder text,string title)
        {
            if(text.Length>0)text.Append(CrownAttributeTooltipController.SectionBreak);
            text.Append("<b><size=+4>").Append(title).AppendLine("</size></b>");
        }

        private static void AppendUpgrade(StringBuilder text,CrownSettlementStageDefinition stage,ECrownUnitBonusKind bonus,bool globalOnly)
        {
            StartSection(text,stage.DisplayName);
            foreach(var effect in stage.Effects)
            {
                bool global=effect.Kind==ECrownSettlementEffectKind.Attribute;
                if(globalOnly && !global)continue;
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
