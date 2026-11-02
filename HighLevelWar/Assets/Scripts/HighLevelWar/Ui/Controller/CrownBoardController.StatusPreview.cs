namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private int combatBarTarget=-1,skillBarTarget=-1;
        private string hoveredSkill;
        private void ClearAttackBarPreview()
        {
            var drawing=UnitDrawing(combatBarTarget);
            drawing?.ClearStatusPreview(0);drawing?.ClearStatusPreview(1);combatBarTarget=-1;
        }
        private void PreviewAttackBars(CrownUnitState target,CrownCombatPreviewDisplay display)
        {
            combatBarTarget=target.Id;var drawing=UnitDrawing(target.Id);var stats=CrownBoardRules.UnitData(target);
            drawing?.PreviewStatusLoss(0,target.Hp,stats.Hp,display.HpMinimum,display.HpMaximum);
            drawing?.PreviewStatusLoss(1,target.Shield,stats.Shield,display.ShieldMinimum,display.ShieldMaximum);
        }
        private void ClearSkillBarPreview()
        {UnitDrawing(skillBarTarget)?.ClearStatusPreview(2);skillBarTarget=-1;hoveredSkill=null;}
        private void SkillHover(string id,bool entered)
        {
            if(!entered){if(hoveredSkill==id)ClearSkillBarPreview();return;}
            ClearSkillBarPreview();
            var unit=component?.State?.Units.Find(x=>x.Id==selected);
            if(unit==null || selectedUnits.Count!=1 || id==null || unit.Skills.FindIndex(x=>x.Id==id)<0)return;
            if(BbxCommon.DataApi.GetData<CrownSkillCsvData>(id)?.IsPassive!=false)return;
            hoveredSkill=id;skillBarTarget=unit.Id;UnitDrawing(unit.Id)?.PreviewSp();
        }
    }
}
