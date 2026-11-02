using BbxCommon;
using TMPro;
using UnityEngine;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private float combatPulseTime;
        private bool combatPulseMinimum,combatPulseMaximum;
        private void ResetCombatPulse()
        {
            ClearAttackBarPreview();combatPulseTime=0;combatPulseMinimum=combatPulseMaximum=false;
            foreach(var tween in m_View.CombatLethalPulse)tween.ApplyTime(0);
        }
        private void UpdateCombatPulse(float deltaTime)
        {
            if(!combatWanted)return;
            combatPulseTime+=deltaTime;
            for(int i=0;i<2;i++)
            {
                var tween=m_View.CombatLethalPulse[i];
                bool active=i==0?combatPulseMinimum:combatPulseMaximum;
                tween.ApplyTime(active?Mathf.Repeat(combatPulseTime,tween.Duration):0);
            }
        }
        private void SetCombatVital(int row,int current,int minimum,int maximum,bool minimumLethal,bool maximumLethal)
        {
            int first=row*4;bool range=minimum!=maximum;float x=0;
            for(int part=0;part<4;part++)
            {
                var text=m_View.CombatVitals[first+part];
                text.gameObject.SetActive(part<2 || range);
                text.text=part==0?LocApi.GetLocText(row==0?"CROWN_COMBAT_HP":"CROWN_COMBAT_SHIELD",current):
                    part==1?"-"+minimum:part==2?"~":maximum.ToString();
                text.fontStyle=(part==1 && minimumLethal || part==3 && maximumLethal)?FontStyles.Bold:FontStyles.Normal;
                float width=text.GetPreferredValues(text.text).x;
                text.rectTransform.anchoredPosition=new Vector2(x,-20-row*38);
                text.rectTransform.sizeDelta=new Vector2(width+16,40);
                x+=width+(part==0?16:part==1 && minimumLethal?8:4);
            }
            if(row==0){combatPulseMinimum=minimumLethal;combatPulseMaximum=range && maximumLethal;}
        }
    }
}
