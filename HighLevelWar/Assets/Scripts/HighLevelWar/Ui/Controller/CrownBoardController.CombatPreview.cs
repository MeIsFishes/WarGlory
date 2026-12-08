using System;
using BbxCommon;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private float combatPulseTime,combatViewportHeight=-1;
        private bool combatExpanded;
        private string combatLanguage;
        private int combatHp=-1,combatShield=-1,combatTemporaryShield=-1,combatPhysicalBarrier=-1,combatMagicalBarrier=-1;
        private bool combatPulseMinimum,combatPulseMaximum;
        private int combatMinimumLength,combatMaximumStart,combatMaximumLength;
        private void ResetCombatPulse()
        {
            ClearAttackBarPreview();combatPulseTime=0;
            bool resetNumber=combatPulseMinimum || combatPulseMaximum;
            combatPulseMinimum=combatPulseMaximum=false;
            if(resetNumber)ApplyCombatNumberPulse(1);
            foreach(var image in m_View.CombatGuaranteed)image.enabled=false;
            foreach(var image in m_View.CombatPossible)image.enabled=false;
        }
        private void UpdateCombatPulse(float deltaTime)
        {
            if(!combatWanted)return;
            combatPulseTime+=deltaTime;
            if(combatPulseMinimum || combatPulseMaximum)
            {
                float progress=Mathf.Repeat(combatPulseTime/.9f,1);
                float pulse=Mathf.SmoothStep(0,1,1-Mathf.Abs(progress*2-1));
                ApplyCombatNumberPulse(Mathf.Lerp(1,1.14f,pulse));
            }
            // First blink the minimum loss; then blink the full maximum loss.
            // The extra-loss region stays filled during the minimum preview.
            float phase=Mathf.Repeat(combatPulseTime,1.8f);
            float wave=(Mathf.Cos(phase*Mathf.PI*2/.9f)+1)*.5f;
            float pulseAlpha=Mathf.Lerp(.08f,1,wave);
            float flash=Mathf.Clamp01(CrownPreferences.Current.Flash);
            for(int row=0;row<2;row++)
            {
                var tint=row==0?new Color(.31f,.55f,.31f):new Color(.30f,.56f,.70f);
                tint.a=Mathf.Lerp(1,pulseAlpha,flash);m_View.CombatGuaranteed[row].color=tint;
                tint.a=Mathf.Lerp(.60f,phase<.9f?1:pulseAlpha,flash);m_View.CombatPossible[row].color=tint;
            }
        }
        private void ApplyCombatNumberPulse(float scale)
        {
            var text=m_View.CombatAmount;
            // Regenerate the base mesh so repeated ticks never accumulate a scale.
            // Vertex-only changes preserve TMP layout, autosizing, separators and strike count.
            text.ForceMeshUpdate();
            if(combatPulseMinimum)ScaleNumber(0,combatMinimumLength);
            if(combatPulseMaximum)ScaleNumber(combatMaximumStart,combatMaximumLength);
            text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
            void ScaleNumber(int start,int length)
            {
                int end=Math.Min(start+length,text.textInfo.characterCount);
                if(start>=end)return;
                var lower=new Vector3(float.MaxValue,float.MaxValue,0);
                var upper=new Vector3(float.MinValue,float.MinValue,0);
                for(int i=start;i<end;i++)
                {
                    var character=text.textInfo.characterInfo[i];if(!character.isVisible)continue;
                    lower=Vector3.Min(lower,character.bottomLeft);upper=Vector3.Max(upper,character.topRight);
                }
                Vector3 center=(lower+upper)*.5f;
                for(int i=start;i<end;i++)
                {
                    var character=text.textInfo.characterInfo[i];if(!character.isVisible)continue;
                    var vertices=text.textInfo.meshInfo[character.materialReferenceIndex].vertices;
                    for(int vertex=character.vertexIndex;vertex<character.vertexIndex+4;vertex++)
                        vertices[vertex]=center+(vertices[vertex]-center)*scale;
                }
            }
        }
        private void SetCombatVital(int row,int current,int maximum,int minimumLoss,int maximumLoss,string change)
        {
            maximum=Math.Max(current,maximum);minimumLoss=Mathf.Clamp(minimumLoss,0,current);maximumLoss=Mathf.Clamp(maximumLoss,minimumLoss,current);
            m_View.CombatVitalValues[row].text=current+" / "+maximum+"   <color="+(change.StartsWith("+")?"#567B34":"#984D35")+">"+change+"</color>";
            float unitWidth=maximum>0?(m_View.CombatTracks[row].rectTransform.rect.width-2)/maximum:0;
            // Loss regions must reveal the track, rather than an opaque fill of the same hue.
            var fill=m_View.CombatFills[row];fill.rectTransform.anchoredPosition=new Vector2(1,0);fill.rectTransform.sizeDelta=new Vector2((current-maximumLoss)*unitWidth,8);
            Set(m_View.CombatGuaranteed[row],current-minimumLoss,minimumLoss);
            Set(m_View.CombatPossible[row],current-maximumLoss,maximumLoss-minimumLoss);
            void Set(Image image,int left,int amount)
            {
                image.enabled=amount>0 && unitWidth>0;image.rectTransform.anchoredPosition=new Vector2(1+left*unitWidth,0);image.rectTransform.sizeDelta=new Vector2(amount*unitWidth,8);
            }
        }
        private void PresentCombatPreview(CrownUnitState actor,CrownUnitState target,CrownAttackData data,string extra,bool expanded)
            =>PaintCombatPreview(actor,target,null,data,extra,expanded);

        private void PaintCombatPreview(CrownUnitState actor,CrownUnitState target,CrownBuildingState fortification,CrownAttackData data,string extra,bool expanded)
        {
            bool defense=fortification!=null,valid=data!=null;
            var stats=defense?null:CrownBoardRules.UnitData(target);
            var display=valid?CrownCombatPreviewDisplay.Build(data,target):default;
            SetCombatPortrait(m_View.CombatActorPortrait,actor,-78);
            if(defense)
            {
                var portrait=m_View.CombatTargetPortrait;
                portrait.sprite=ResourceApi.LoadSprite("Crown_UI_Fortification");portrait.material=null;
                portrait.enabled=portrait.sprite!=null;portrait.rectTransform.sizeDelta=new Vector2(64,64);
                portrait.rectTransform.anchoredPosition=new Vector2(78,0);
            }
            else SetCombatPortrait(m_View.CombatTargetPortrait,target,78);
            m_View.CombatAmountLabel.text=LocApi.GetLocText(display.Healing?"CROWN_COMBAT_HEAL_LABEL":"CROWN_COMBAT_DAMAGE_LABEL");
            m_View.CombatVitalLabels[0].text=LocApi.GetLocText("CROWN_COMBAT_HP_LABEL");
            m_View.CombatVitalLabels[1].text=LocApi.GetLocText(defense?"CROWN_COMBAT_DEFENSE_LABEL":"CROWN_COMBAT_SHIELD_LABEL");
            m_View.CombatAmount.text=valid?display.Amount:LocApi.GetLocText("CROWN_COMBAT_UNAVAILABLE");
            m_View.CombatAmount.fontStyle=FontStyles.Normal;
            combatPulseMinimum=valid && display.MinimumLethal;combatPulseMaximum=valid && display.MaximumLethal && data.DamageMinimum!=data.DamageMaximum;
            combatMinimumLength=valid?data.DamageMinimum.ToString().Length:0;
            combatMaximumStart=combatMinimumLength+3;combatMaximumLength=valid?data.DamageMaximum.ToString().Length:0;
            string calculation=valid?display.Calculation:"";
            if(!string.IsNullOrEmpty(extra))calculation+="\n\n"+extra;
            bool details=expanded && !string.IsNullOrEmpty(calculation);
            BindCombatLines(m_View.CombatDetails,details?calculation:"");
            m_View.CombatDetails.gameObject.SetActive(details);
            m_View.CombatForecast.gameObject.SetActive(expanded && valid);
            if(expanded && valid)
            {
                m_View.CombatExpected.text=LocApi.GetLocText(display.Healing?"CROWN_COMBAT_EXPECTED_HEAL":"CROWN_COMBAT_EXPECTED",display.Forecast.Expected);
                double probability=0;
                if(!display.Healing)
                {
                    bool healthDependent=data.DependsOnTargetHealth;
                    foreach(var factor in data.Factors)healthDependent|=factor.TargetHpBelowPercent>0;
                    probability=defense?
                        CrownCombatRules.KillProbability(data.Minimum,data.Maximum,data.Strikes,fortification.Defense,0,data.Bonus,0,0,data.Reduction,data.RollInfo.Mode):
                        healthDependent && data.Strikes>1?
                        CrownCombatRules.KillProbability(component.State,actor,target,data.Profile.Definition.Id,data.Strikes):
                        CrownCombatRules.KillProbability(data.Minimum,data.Maximum,data.Strikes,target.Hp,checked(target.Shield+CrownTemporaryShieldRules.Available(target,data.Profile.EffectiveTags)),data.Bonus,data.Armor,0,data.Reduction,data.RollInfo.Mode);
                }
                m_View.CombatKill.gameObject.SetActive(probability>0);
                if(probability>0)m_View.CombatKill.text=LocApi.GetLocText(defense?"CROWN_COMBAT_BREACH":"CROWN_COMBAT_KILL",FormatCombatProbability(probability));
            }
            ClearAttackBarPreview();
            m_View.CombatVitalRows[0].gameObject.SetActive(!defense);
            if(defense)
            {
                m_View.CombatVitalRows[1].gameObject.SetActive(true);
                m_View.PhysicalBarrierFill.enabled=m_View.MagicalBarrierFill.enabled=false;
                SetCombatVital(0,0,0,0,0,"−0");
                SetCombatVital(1,fortification.Defense,fortification.MaxDefense,display.HpMinimum,display.HpMaximum,
                    "−"+CrownCombatPreviewDisplay.Range(display.HpMinimum,display.HpMaximum));
            }
            else
            {
                if(valid && !display.Healing)PreviewAttackBars(target,display,data.Profile.EffectiveTags);
                SetCombatVital(0,target.Hp,stats.Hp,display.HpMinimum,display.HpMaximum,(display.Healing?"+":"−")+(display.Healing?CrownCombatPreviewDisplay.Range(display.HealMinimum,display.HealMaximum):CrownCombatPreviewDisplay.Range(display.HpMinimum,display.HpMaximum)));
                int shield=target.Shield+target.TemporaryShield;
                int shieldCapacity=Math.Max(shield,stats.Shield+target.GrantedShieldCapacity+target.TemporaryShield);
                SetCombatVital(1,shield,shieldCapacity,display.ShieldMinimum+display.TemporaryMinimum,display.ShieldMaximum+display.TemporaryMaximum,"−"+CrownCombatPreviewDisplay.Range(display.ShieldMinimum+display.TemporaryMinimum,display.ShieldMaximum+display.TemporaryMaximum));
                float perPoint=shieldCapacity>0?(m_View.CombatTracks[1].rectTransform.rect.width-2)/shieldCapacity:0;
                m_View.PhysicalBarrierFill.enabled=target.PhysicalBarrier>0;
                m_View.MagicalBarrierFill.enabled=target.MagicalBarrier>0;
                CrownShieldBar.Layout(m_View.CombatFills[1].rectTransform,m_View.PhysicalBarrierFill.rectTransform,m_View.MagicalBarrierFill.rectTransform,
                    shield,target.PhysicalBarrier,target.MagicalBarrier,valid?data.Profile.EffectiveTags:0,perPoint,
                    (shield-display.ShieldMaximum-display.TemporaryMaximum)*perPoint);
                m_View.CombatVitalRows[1].gameObject.SetActive(shield>0);
            }
            for(int row=0;row<2;row++)m_View.CombatVitalValues[row].gameObject.SetActive(expanded);
            bool roll=valid && !display.Healing && display.RollMode!=CrownAttackRollMode.Normal;
            bool factors=expanded && valid && !string.IsNullOrEmpty(display.Factors);
            m_View.CombatJudgment.gameObject.SetActive(roll || factors);m_View.CombatRollGroup.gameObject.SetActive(roll);
            m_View.CombatFactors.gameObject.SetActive(factors);BindCombatLines(m_View.CombatFactors,factors?display.Factors:"");
            if(roll)
            {
                bool advantage=display.RollMode==CrownAttackRollMode.Advantage;
                var tint=advantage?new Color(.34f,.48f,.20f):new Color(.63f,.30f,.21f);
                m_View.CombatRollLabel.text=LocApi.GetLocText(advantage?"CROWN_COMBAT_ADVANTAGE":"CROWN_COMBAT_DISADVANTAGE");
                m_View.CombatRollLabel.color=m_View.CombatRollArrow.color=tint;
                m_View.CombatRollArrow.rectTransform.localScale=new Vector3(1,advantage?1:-1,1);
                float textWidth=Mathf.Min(280,m_View.CombatRollLabel.GetPreferredValues(m_View.CombatRollLabel.text).x);
                float groupWidth=textWidth+46;m_View.CombatRollGroup.sizeDelta=new Vector2(groupWidth,40);
                m_View.CombatRollArrow.rectTransform.anchoredPosition=new Vector2(-groupWidth*.5f+17,0);
                m_View.CombatRollLabel.rectTransform.sizeDelta=new Vector2(textWidth+2,40);m_View.CombatRollLabel.rectTransform.anchoredPosition=new Vector2(23,0);
            }
            LayoutCombatPreview(details,expanded && valid,expanded,roll,factors);
            ApplyCombatNumberPulse(1);
            UpdateCombatPulse(0);
        }
        private static void BindCombatLines(UiList list,string text)
        {
            if(string.IsNullOrEmpty(text)){list.ClearItems();return;}
            var lines=text.Split('\n');list.ItemWrapper.ModifyCount<CrownCombatLineController>(lines.Length);
            for(int i=0;i<lines.Length;i++)list.GetItem<CrownCombatLineController>(i).Bind(lines[i]);
        }
        private static float CombatListHeight(UiList list)
        {
            var rect=(RectTransform)list.transform;
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            return LayoutUtility.GetPreferredHeight(rect);
        }
        private void SetCombatPortrait(Image image,CrownUnitState unit,float x)
        {
            CrownUnitPortrait.BindAvatar(image,unit.UnitId,CrownPlayerColors.ForPlayer(component.State,unit.Owner));
            var sprite=image.sprite;
            image.enabled=sprite!=null;
            if(sprite==null)return;
            int index=Array.IndexOf(m_View.CombatPortraitKeys,sprite.name);
            var bounds=index<0?new Rect(0,0,1,1):m_View.CombatPortraitBounds[index];
            var original=sprite.rect.size;
            float scale=Mathf.Min(96/(original.x*bounds.width),68/(original.y*bounds.height));
            var size=original*scale;
            image.rectTransform.sizeDelta=size;
            image.rectTransform.anchoredPosition=new Vector2(x,0)-Vector2.Scale(bounds.center-new Vector2(.5f,.5f),size);
        }
        private void LayoutCombatPreview(bool details,bool forecast,bool expanded,bool roll,bool factors)
        {
            const float width=279;
            float amountHeight=Mathf.Max(44,m_View.CombatAmount.GetPreferredValues(m_View.CombatAmount.text,177,0).y+6);
            foreach(var text in new[]{m_View.CombatAmountLabel,m_View.CombatAmount})
            {var rect=text.rectTransform;rect.sizeDelta=new Vector2(rect.sizeDelta.x,amountHeight);rect.anchoredPosition=new Vector2(rect.anchoredPosition.x,-amountHeight*.5f);}
            float y=amountHeight+4;
            if(details){float height=CombatListHeight(m_View.CombatDetails);Place((RectTransform)m_View.CombatDetails.transform,y,height);y+=height+12;}
            if(forecast){LayoutRebuilder.ForceRebuildLayoutImmediate(m_View.CombatForecast);float height=LayoutUtility.GetPreferredHeight(m_View.CombatForecast);Place(m_View.CombatForecast,y,height);y+=height+12;}
            for(int row=0;row<2;row++)if(m_View.CombatVitalRows[row].gameObject.activeSelf)
            {float height=expanded?62:38;Place(m_View.CombatVitalRows[row],y,height);y+=height;}
            if(m_View.CombatJudgment.gameObject.activeSelf)
            {
                float factorHeight=factors?CombatListHeight(m_View.CombatFactors):0;
                float summaryHeight=roll?54:12;
                Place(m_View.CombatJudgment,y+6,summaryHeight+factorHeight+8);
                Place((RectTransform)m_View.CombatFactors.transform,summaryHeight,factorHeight);
                y+=summaryHeight+factorHeight+14;
            }
            float maximum=Mathf.Max(210,((RectTransform)transform).rect.height-180);
            float heightTotal=Mathf.Clamp(104+y,210,maximum);m_View.CombatPanel.sizeDelta=new Vector2(315,heightTotal);
            m_View.CombatScroll.viewport.sizeDelta=new Vector2(width,heightTotal-104);
            m_View.CombatScroll.content.sizeDelta=new Vector2(width,Mathf.Max(heightTotal-104,y));
            m_View.CombatScroll.verticalNormalizedPosition=1;m_View.CombatFade.blocksRaycasts=expanded;
            void Place(RectTransform rect,float top,float height)
            {rect.anchoredPosition=new Vector2(0,-top);rect.sizeDelta=new Vector2(rect.sizeDelta.x,height);}
        }
        private static string FormatCombatProbability(double probability)
        {
            if(probability>=1)return "100%";
            if(probability<.001)return "<0.1%";
            if(probability>.999)return ">99.9%";
            return (probability*100).ToString("0.#",System.Globalization.CultureInfo.InvariantCulture)+"%";
        }
    }
}
