using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public static class CrownUiText
    {
        public static void FillRoster(CrownFaction faction, List<CrownUnitCsvData> roster)
        {
            roster.Clear();
            foreach (string id in CrownFactionCsvData.Get(faction).UnitIds)
            {
                var unit = DataApi.GetData<CrownUnitCsvData>(id);
                if (unit != null && !unit.IsSummon && (unit.Tags & (ECrownUnitTag.Hero | ECrownUnitTag.Summon)) == 0)
                    roster.Add(unit);
            }
        }

        public static string BaseName(CrownFaction faction,int tier)=>tier<1 || tier>3?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0634"):CrownHeadquartersCsvData.Get(faction,tier).DisplayName;
        public static void SortRoster(System.Collections.Generic.List<CrownUnitCsvData> roster,CrownFaction faction)
        {
            if(roster.Count==0)return;
            var order=CrownFactionCsvData.Get(faction).UnitIds;
            roster.Sort((a,b)=>a.Tier!=b.Tier?a.Tier.CompareTo(b.Tier):System.Array.IndexOf(order,a.Id).CompareTo(System.Array.IndexOf(order,b.Id)));
        }
        private static readonly string[] TerrainNames={"CROWN_TEXT_0801","CROWN_TEXT_0802","CROWN_TEXT_0803","CROWN_TEXT_0804","CROWN_TEXT_0805","CROWN_TEXT_0806","CROWN_TEXT_0807","CROWN_TEXT_0808"};
        public static string Terrain(CrownTerrain terrain)=>BbxCommon.LocApi.GetLocText(TerrainNames[(int)terrain]);
        public static string Range(ICrownUnitStats d)=>d.Strikes<=0?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0809"):d.MinRange==d.MaxRange?d.MinRange.ToString():d.MinRange+"—"+d.MaxRange;
        public static string UnitAbility(ICrownUnitStats d)
        {
            string ability=d.AttackIds.Length>0 && new CrownAttackProfile(d,d.AttackIds[0]).Definition.IsHealing?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0810")+d.HealRange+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0811")+d.HealMin+"—"+d.HealMax+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0812"):d.Scatter?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0813")+d.ScatterCount+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0814"):d.Reload?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0815"):d.Indirect?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0816"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0818");
            if(d.Regeneration>0)ability+=BbxCommon.LocApi.GetLocText("CROWN_ABILITY_REGENERATION",d.Regeneration);
            if(d.Scatter)ability+=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0826");
            if(d.Reload)ability+=BbxCommon.LocApi.GetLocText("CROWN_RELOAD_TURNS",new CrownAttackProfile(d,d.AttackIds[0]).ReloadTurns);
            foreach(var attackId in d.AttackIds)
            {
                var attack=new CrownAttackProfile(d,attackId);
                string kind=attack.Definition.IsHealing?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0061"):attack.DamageType==CrownDamageType.Magical?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0828"):BbxCommon.LocApi.GetLocText(attack.DamageType==CrownDamageType.Other?"CROWN_ATTACK_GENERIC":"CROWN_TEXT_0829");
                ability+="\n"+attack.Definition.DisplayName+"："+kind+" "+attack.Minimum+"—"+attack.Maximum+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0830")+attack.MinRange+"—"+attack.MaxRange+"，"+attack.Strikes+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0831");
                ability+="\n"+BbxCommon.LocApi.GetLocText("CROWN_ATTACK_TAGS",CrownAttributeRules.AttackTags(attack.Tags));
                foreach(var tag in attack.BonusKinds)
                {
                    int bonus=attack.BonusForTag(tag);if(bonus<=0)continue;
                    string target=CrownAttributeRules.BonusTargetTags(tag);
                    ability+=BbxCommon.LocApi.GetLocText("CROWN_ATTACK_TAG_BONUS",target,bonus);
                }
            }
            if((d.Tags & ECrownUnitTag.Flying)!=0)ability+=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0832");
            var definition=BbxCommon.DataApi.GetData<CrownUnitCsvData>(d.Id);
            if(definition!=null)foreach(var id in definition.SkillIds)
            {
                var skill=BbxCommon.DataApi.GetData<CrownSkillCsvData>(id);
                if(skill?.IsPassive==true)ability+="\n"+skill.DisplayName+"："+CrownSkillRules.Description(skill,d.Id);
            }
            return ability;
        }

    }
}
