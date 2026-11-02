using System;
using BbxCommon;
namespace HighLevelWar
{
    [Serializable]
    public struct CrownVillageIncomeSource
    {
        public string Id;
        public int MinimumProsperity,FoodBonus,GoldBonus;
        public double FoodMultiplier,GoldMultiplier;
        public bool Valid=>MinimumProsperity>=0 && MinimumProsperity<=3 && FoodBonus>=0 && GoldBonus>=0 &&
            double.IsFinite(FoodMultiplier) && double.IsFinite(GoldMultiplier) && FoodMultiplier>0 && GoldMultiplier>0;
        public bool Apply(TaskContextCrownVillageIncome context)
        {
            if(!Valid || context.Building==null || context.Building.Headquarters)return false;
            if(context.Prosperity>=MinimumProsperity)
            {
                context.FoodMultiplier*=(decimal)FoodMultiplier;context.GoldMultiplier*=(decimal)GoldMultiplier;
                context.FoodBonus=checked(context.FoodBonus+FoodBonus);context.GoldBonus=checked(context.GoldBonus+GoldBonus);
            }
            return true;
        }
    }
    public sealed class TaskContextCrownVillageIncome : TaskContextBase
    {
        public CrownBattleState State;
        public CrownBuildingDefinition Building;
        public int Player,Prosperity,Food,Gold,FoodBonus,GoldBonus;
        public decimal FoodMultiplier=1,GoldMultiplier=1;
        public bool IsPreview;
        public enum EField { }
        public override Type GetFieldEnumType()=>typeof(EField);
        protected override void RegisterFields() { }
        protected override void OnContextCollect()
        {State=null;Building=null;Player=Prosperity=Food=Gold=FoodBonus=GoldBonus=0;FoodMultiplier=GoldMultiplier=1;IsPreview=false;}
    }
    [TaskComment("根据黑板繁荣门槛累计村庄产出倍率；调用方汇总后统一取整，不直接发放库存")]
    public sealed class TaskOnceCrownVillageIncome : TaskOnceBase
    {
        public int MinimumProsperity,FoodBonus,GoldBonus;
        public double FoodMultiplier,GoldMultiplier;
        public enum EField {MinimumProsperity,FoodMultiplier,GoldMultiplier,FoodBonus,GoldBonus}
        protected override void RegisterFields()
        {
            RegisterField(EField.MinimumProsperity,MinimumProsperity,(f,c)=>MinimumProsperity=ReadInt(f,c));
            RegisterField(EField.FoodMultiplier,FoodMultiplier,(f,c)=>FoodMultiplier=ReadDouble(f,c));
            RegisterField(EField.GoldMultiplier,GoldMultiplier,(f,c)=>GoldMultiplier=ReadDouble(f,c));
            RegisterField(EField.FoodBonus,FoodBonus,(f,c)=>FoodBonus=ReadInt(f,c));
            RegisterField(EField.GoldBonus,GoldBonus,(f,c)=>GoldBonus=ReadInt(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownVillageIncome)TaskContext;
            var source=new CrownVillageIncomeSource{MinimumProsperity=MinimumProsperity,FoodMultiplier=FoodMultiplier,
                GoldMultiplier=GoldMultiplier,FoodBonus=FoodBonus,GoldBonus=GoldBonus};
            return source.Apply(c)?EOnceState.Succeeded:EOnceState.Failed;
        }
        protected override void OnTaskCollect(){MinimumProsperity=FoodBonus=GoldBonus=0;FoodMultiplier=GoldMultiplier=0;}
    }
    [TaskComment("以稳定来源登记玩家普通据点的永久收益修正，供预测与正式结算共用")]
    public sealed class TaskOnceCrownPermanentVillageIncome : TaskOnceBase
    {
        public int MinimumProsperity,FoodBonus,GoldBonus;
        public double FoodMultiplier=1,GoldMultiplier=1;
        public enum EField {MinimumProsperity,FoodMultiplier,GoldMultiplier,FoodBonus,GoldBonus}
        protected override void RegisterFields()
        {
            RegisterField(EField.MinimumProsperity,MinimumProsperity,(f,c)=>MinimumProsperity=ReadInt(f,c));
            RegisterField(EField.FoodMultiplier,FoodMultiplier,(f,c)=>FoodMultiplier=ReadDouble(f,c));
            RegisterField(EField.GoldMultiplier,GoldMultiplier,(f,c)=>GoldMultiplier=ReadDouble(f,c));
            RegisterField(EField.FoodBonus,FoodBonus,(f,c)=>FoodBonus=ReadInt(f,c));
            RegisterField(EField.GoldBonus,GoldBonus,(f,c)=>GoldBonus=ReadInt(f,c));
        }
        protected override EOnceState OnExecute()
        {
            var c=(TaskContextCrownTechnology)TaskContext;
            if(c.Mode!=ECrownTechnologyMode.Complete || c.State==null || c.Player<0 || c.Player>=c.State.Armies.Length || string.IsNullOrWhiteSpace(c.SourceId))return EOnceState.Failed;
            var source=new CrownVillageIncomeSource{Id=c.SourceId,MinimumProsperity=MinimumProsperity,FoodMultiplier=FoodMultiplier,
                GoldMultiplier=GoldMultiplier,FoodBonus=FoodBonus,GoldBonus=GoldBonus};
            if(!source.Valid)return EOnceState.Failed;
            CrownEconomyRules.SetVillageIncomeSource(c.State,c.Player,source);return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect(){MinimumProsperity=FoodBonus=GoldBonus=0;FoodMultiplier=GoldMultiplier=1;}
    }
}
