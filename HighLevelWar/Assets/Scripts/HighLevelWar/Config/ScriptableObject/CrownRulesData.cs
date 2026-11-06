using System;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    [CreateAssetMenu(fileName="CrownRulesData", menuName="HighLevelWar/Crown Rules")]
    public sealed class CrownRulesData : BbxScriptableObject
    {
        public int[] HeadquartersSupply={20,25,30};
        public int CaptureThreshold=3, CapturePerFullHealth=1, HealAmount=8;
        public int VillageArmor=2, VillageRegeneration=5;
        public int ProsperityIncomePercent=20;
        public int SettlementVision=3;
        public int RepairPercent=20;
        public int UpkeepHpLossPercent=20;
        public int ScatterCells=5;
        public int InitialFood=100,InitialGold=50;
        public int HeadquartersFood=100,HeadquartersGold=40,HeadquartersFoodPerTier=25,HeadquartersGoldPerTier=10;
        public int[] UpgradeFood={300,600}, UpgradeGold={100,250}, UpgradeTurns={1,1};
        protected override void OnLoad()
        {
            if (UpkeepHpLossPercent<1 || UpkeepHpLossPercent>100 || HeadquartersSupply==null || HeadquartersSupply.Length!=3 || Array.Exists(HeadquartersSupply,x=>x<0) || SettlementVision<0 || CaptureThreshold<1 || UpgradeFood.Length!=2 || UpgradeGold.Length!=2 || UpgradeTurns.Length!=2)
                throw new InvalidOperationException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0532"));
            DataApi.SetData(this);
        }
        protected override void OnUnload() => DataApi.ReleaseData<CrownRulesData>();
    }
}
