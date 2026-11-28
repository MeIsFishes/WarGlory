using System.Text;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private static string AttackChainSummary(CrownBattleState state,CrownCombatPreview preview)
        {
            var text=new StringBuilder();
            foreach(var hit in preview.Hits)
            {
                if(hit.ChainIndex<=1)continue;
                var target=state.Units.Find(unit=>unit.Id==hit.Target);
                if(target==null)continue;
                var name=CrownBoardRules.UnitData(target).DisplayName;
                string amount=LocApi.GetLocText("CROWN_CHAIN_DAMAGE_AMOUNT",hit.DamageMinimum,hit.DamageMaximum);
                if(text.Length>0)text.Append('\n');
                text.Append(LocApi.GetLocText("CROWN_CHAIN_TARGET",hit.ChainIndex,name,hit.Cell.ToString(),amount));
            }
            return text.ToString();
        }

        private string ChainSummary(TaskContextCrownSkill query)
        {
            var text=new StringBuilder();
            for(int i=0;i<query.ChainSteps.Count;i++)
            {
                var step=query.ChainSteps[i];var target=query.State.Units.Find(x=>x.Id==step.TargetId);
                if(target==null)continue;
                var stats=CrownBoardRules.UnitData(target);
                var data=CrownAttackData.Create(new CrownAttackProfile(CrownBoardRules.UnitData(query.Unit),query.Skill.AttackId),
                    stats,CrownCombatRules.Armor(query.State,target),CrownAttackData.TerrainMask(query.State,target),target.Hp);
                int minimum,maximum;
                try
                {
                    if(data.Healing)
                    {
                        int missing=Mathf.Max(0,stats.Hp-target.Hp);
                        double scale=query.ChainSpec.HealingScale(i);
                        minimum=Mathf.Min(missing,CrownHealingRules.ReceivedHealing(target,CrownAttackDynamicRules.Scale(data.Minimum,scale)));
                        maximum=Mathf.Min(missing,CrownHealingRules.ReceivedHealing(target,CrownAttackDynamicRules.Scale(data.Maximum,scale)));
                    }
                    else{minimum=data.DamageMinimum;maximum=data.DamageMaximum;}
                }
                finally{data.CollectToPool();}
                string amount=LocApi.GetLocText(query.Skill.SkillType==ECrownSkillType.Heal?
                    "CROWN_CHAIN_HEAL_AMOUNT":"CROWN_CHAIN_DAMAGE_AMOUNT",minimum,maximum);
                if(text.Length>0)text.Append('\n');
                text.Append(LocApi.GetLocText("CROWN_CHAIN_TARGET",i+1,stats.DisplayName,target.Cell.ToString(),amount));
            }
            return text.ToString();
        }

        private void DrawChainHints(CrownUnitState unit,CrownSkillCsvData skill,CrownUnitState target,
            CrownCell cell,CrownMapDefinition map)
        {
            if(target==null || CrownSkillRules.Error(component.State,unit,skill,target,cell)!=null)return;
            var query=CrownSkillRules.PreviewTargets(component.State,unit,skill,target,cell);
            try
            {
                var color=skill.SkillType==ECrownSkillType.Heal?new Color(1,.88f,.43f):new Color(.48f,.84f,1);
                for(int i=0;i<query.ChainSteps.Count;i++)
                {
                    var step=query.ChainSteps[i];var anchor=step.Footprint.Anchor;
                    var hint=ExtraHint(map,anchor);hint.Preview(null,0);
                    var from=(step.Origin-new Vector2(anchor.X,-anchor.Y))*48;
                    var to=new Vector2((step.Footprint.Width-1)*24,(step.Footprint.Height-1)*24);
                    hint.ChainGeometry(from,to,i+1,color);
                }
            }
            finally{query.CollectToPool();}
        }

    }
}
