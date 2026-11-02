using System.Text;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private string chainConfirmationStamp;
        private bool IsChainPending => pending.HasValue && pending.Value.Kind==CrownActionKind.Skill &&
            !string.IsNullOrEmpty(DataApi.GetData<CrownSkillCsvData>(pending.Value.SkillId)?.PreviewTargetTask);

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
                        minimum=Mathf.Min(missing,CrownHealingRules.ReceivedHealing(target,data.Minimum));
                        maximum=Mathf.Min(missing,CrownHealingRules.ReceivedHealing(target,data.Maximum));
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

        private void ShowChainConfirmation(bool changed)
        {
            if(!IsChainPending)return;
            var action=pending.Value;var state=component.State;
            var skill=DataApi.GetData<CrownSkillCsvData>(action.SkillId);
            var unit=state.Units.Find(x=>x.Id==action.Unit);
            var target=state.Units.Find(x=>x.Id==action.Target);
            // The identity stays fixed when the original first target changes location.
            if(target!=null)action.Destination=target.Cell;
            action.Revision=state.Revision;pending=action;
            string error=CrownSkillRules.Error(state,unit,skill,target,action.Destination);
            string summary="",targets="";
            if(error==null)
            {
                var query=CrownSkillRules.PreviewTargets(state,unit,skill,target,action.Destination);
                try{summary=ChainSummary(query);targets=ChainValues(query);}finally{query.CollectToPool();}
            }
            chainConfirmationStamp=ChainStamp(action,unit,summary,targets,error);
            string text=LocApi.GetLocText("CROWN_CHAIN_CONFIRM",skill.DisplayName,unit==null?skill.SpCost:CrownSkillRules.Cost(unit,skill));
            if(changed)text+="\n"+LocApi.GetLocText("CROWN_CHAIN_CHANGED");
            text+="\n\n"+(error??summary);
            hovered=action.Destination;
            ShowConfirmation(text,action.Destination.X<CrownBoardRules.Map(state).Width*.5f?450:-450);
            m_View.Confirm.interactable=error==null;
        }

        private static string ChainValues(TaskContextCrownSkill query)
        {
            var values=SimplePool<StringBuilder>.Alloc();values.Clear();
            try
            {
                foreach(var step in query.ChainSteps)
                {
                    var target=query.State.Units.Find(x=>x.Id==step.TargetId);
                    var footprint=step.Footprint;
                    values.Append(step.TargetId).Append(':').Append(footprint.Anchor.X).Append(',')
                        .Append(footprint.Anchor.Y).Append(',').Append(footprint.Width).Append(',').Append(footprint.Height)
                        .Append(':').Append(target?.Hp??0).Append('/')
                        .Append(target==null?0:CrownBoardRules.UnitData(target).Hp).Append(';');
                }
                return values.ToString();
            }
            finally{values.Clear();values.CollectToPool();}
        }

        private string ChainStamp(CrownAction action,CrownUnitState unit,string summary,string targets,string error)
            =>component.State.Revision+":"+action.Target+":"+action.Destination+":"+
              (unit==null?"missing":unit.Sp+":"+unit.Hp+":"+CrownBoardRules.UnitData(unit).Hp+":"+
                unit.Acted+":"+unit.Cell+":"+CrownSkillRules.Cost(unit,DataApi.GetData<CrownSkillCsvData>(action.SkillId)))+
              ":"+targets+":"+summary+":"+error;

        private bool ConfirmChain()
        {
            var action=pending.Value;var state=component.State;
            var skill=DataApi.GetData<CrownSkillCsvData>(action.SkillId);
            var unit=state.Units.Find(x=>x.Id==action.Unit);var target=state.Units.Find(x=>x.Id==action.Target);
            var cell=target==null?action.Destination:target.Cell;
            string error=CrownSkillRules.Error(state,unit,skill,target,cell);string summary="",targets="";
            if(error==null)
            {
                var query=CrownSkillRules.PreviewTargets(state,unit,skill,target,cell);
                try{summary=ChainSummary(query);targets=ChainValues(query);}finally{query.CollectToPool();}
            }
            var current=action;current.Destination=cell;
            if(error!=null || current.Revision!=state.Revision || ChainStamp(current,unit,summary,targets,error)!=chainConfirmationStamp)
            {ShowChainConfirmation(true);return false;}
            return true;
        }
    }
}
