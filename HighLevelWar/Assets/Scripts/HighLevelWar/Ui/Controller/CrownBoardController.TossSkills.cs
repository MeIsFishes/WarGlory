using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private int tossSide=-1;
        private bool IsTossSelection=>selectedSkill!=null && CrownSkillTossRules.Enabled(DataApi.GetData<CrownSkillCsvData>(selectedSkill));
        private bool IsTossPending=>pending.HasValue && pending.Value.Kind==CrownActionKind.Skill && CrownSkillTossRules.Enabled(DataApi.GetData<CrownSkillCsvData>(pending.Value.SkillId));
        private void DrawTossHints(CrownUnitState unit,CrownCell cell,CrownMapDefinition map)
        {
            if(unit==null)return;
            int observer=CrownObserver.Player(component.State);
            var origin=CrownBoardRules.Footprint(unit);
            for(int side=0;side<4;side++)
            {
                if(tossSide>=0 && side!=tossSide)continue;
                var grab=CrownSkillAreaRules.Side(origin,side,2,1);
                for(int i=0;i<grab.Width*grab.Height;i++)if(map.InBounds(grab.CellAt(i)) && CrownBoardRules.CellVisible(component.State,observer,grab.CellAt(i)))
                {
                    var hint=ExtraHint(map,grab.CellAt(i));hint.Preview(null,1,0,null,null,new Color(1,.72f,.18f,.45f));
                }
            }
            if(tossSide<0 || CrownSkillTossRules.Side(unit,cell)!=tossSide)return;
            string error=CrownSkillTossRules.Problem(component.State,unit,cell,out var target,out var landing);
            if(target==null || target==unit || !CrownBoardRules.UnitVisible(component.State,observer,target))return;
            var footprint=CrownBoardRules.Footprint(target);
            for(int i=0;i<footprint.Width*footprint.Height;i++)if(map.InBounds(footprint.CellAt(i)) && CrownBoardRules.CellVisible(component.State,observer,footprint.CellAt(i)))ExtraHint(map,footprint.CellAt(i)).Preview(null,1,0,null,null,new Color(.85f,.5f,1,.6f));
            if(CrownSkillTossRules.Side(unit,cell)<0)return;
            landing=CrownSkillTossRules.Reflect(origin,footprint,tossSide);var destinationFootprint=CrownBoardRules.Footprint(target,landing);
            for(int i=0;i<destinationFootprint.Width*destinationFootprint.Height;i++)if(map.InBounds(destinationFootprint.CellAt(i)) && CrownBoardRules.CellVisible(component.State,observer,destinationFootprint.CellAt(i)))
                ExtraHint(map,destinationFootprint.CellAt(i)).Preview(null,error==null?1:6,0,null,null,error==null?new Color(.3f,1,.6f,.6f):new Color(1,.3f,.25f,.6f));
        }
        private void ShowTossConfirmation()
        {
            if(!IsTossPending)return;
            var a=pending.Value;var state=component.State;var unit=state.Units.Find(x=>x.Id==a.Unit);
            var skill=DataApi.GetData<CrownSkillCsvData>(a.SkillId);
            string error=CrownSkillRules.Error(state,unit,skill,state.Units.Find(x=>x.Id==a.Target),a.Destination);
            CrownSkillTossRules.Problem(state,unit,a.Destination,out var target,out var landing);
            string text=error??LocApi.GetLocText("CROWN_TOSS_CONFIRM",skill.DisplayName,CrownSkillRules.Cost(unit,skill),CrownBoardRules.UnitData(target).DisplayName,landing.ToString());
            ShowConfirmation(text,450,true);m_View.Confirm.interactable=error==null;
        }
        private bool ConfirmToss()
        {
            var a=pending.Value;var state=component.State;var unit=state.Units.Find(x=>x.Id==a.Unit);
            if(a.Revision!=state.Revision || CrownSkillRules.Error(state,unit,DataApi.GetData<CrownSkillCsvData>(a.SkillId),state.Units.Find(x=>x.Id==a.Target),a.Destination)!=null)
            {ShowTossConfirmation();return false;}
            return true;
        }
    }
}
