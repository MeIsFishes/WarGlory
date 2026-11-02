using System.Collections.Generic;
using BbxCommon;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownUnitBonusGroupController : CrownUiControllerBase<CrownUnitBonusGroupView>
    {
        public static float Height(List<CrownUnitCsvData> roster,int tier)
        {int count=0;foreach(var unit in roster)if(unit.Tier==tier)count++;return Mathf.Max(288,count*104+24);}
        public float Bind(CrownBattleComponent battle,int player,int tier,List<CrownUnitCsvData> roster,float top)
        {
            var state=battle.State;var faction=state.Armies[player].Info.Faction;
            int count=0;foreach(var unit in roster)if(unit.Tier==tier)count++;
            float height=Height(roster,tier);
            ((RectTransform)m_View.transform).sizeDelta=new Vector2(940,height);
            CrownUnitBonusUiText.Position(this,m_View,new Vector2(0,-top-height*.5f));
            m_View.Headquarters.sprite=ResourceApi.LoadSprite(CrownHeadquartersCsvData.Get(faction,tier).ModelKey);
            m_View.Name.text=CrownUiText.BaseName(faction,tier);m_View.Tier.text=BbxCommon.LocApi.GetLocText("CROWN_BONUS_UI_Level",tier);
            bool locked=tier>CrownEconomyRules.HeadquartersTier(state,player);
            m_View.Headquarters.color=locked?new Color(.55f,.55f,.55f):Color.white;
            var rows=(RectTransform)m_View.Rows.transform;rows.sizeDelta=new Vector2(660,height);rows.anchoredPosition=new Vector2(130,0);
            m_View.Rows.ModifyCount<CrownUnitBonusRowController>(count);int index=0;
            foreach(var unit in roster)
                if(unit.Tier==tier)
                {
                    var row=m_View.Rows.GetItem<CrownUnitBonusRowController>(index);
                    row.Bind(battle,player,unit,null,null,null);row.SetPosition(new Vector2(0,-12-index*104-52));index++;
                }
            m_View.Divider.anchoredPosition=new Vector2(0,-height*.5f+1);
            return height;
        }
        protected override void OnUiClose()=>m_View.Rows.ClearItems();
    }
}
