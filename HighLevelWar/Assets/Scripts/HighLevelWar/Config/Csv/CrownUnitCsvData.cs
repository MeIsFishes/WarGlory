using System;
using BbxCommon;

namespace HighLevelWar
{
    public enum CrownFaction { Empire=0, Republic=1, Goblin=2, Northern=3 }
    public enum CrownMovement { Foot, Mounted }
    public enum CrownTerrain { Plain, Road, Forest, Hill, Mountain, Shoal, Water, Bridge }

    public sealed class CrownUnitCsvData : CsvDataBase<CrownUnitCsvData>, ICrownUnitStats
    {
        public string Id,PortraitKey,AvatarKey;
        public int AvatarDyeTile = -1;
        public int FootprintWidth {get;set;}=1;
        public int FootprintHeight {get;set;}=1;
        public string DisplayNameKey;
        public string DescriptionKey;
        public string Description => LocApi.GetLocText(DescriptionKey);
        public string DisplayName { get => LocApi.GetLocText(DisplayNameKey); set => DisplayNameKey=value; }
        public CrownMovement Movement;
        public int Tier, Hp, Shield, Armor, Move, Vision;
        public int BonusCapacity = -1;
        public int Food, Gold, Supply;
        public int Tribute,GoldUpkeep;
        public int ProductionCount=1;
        public int SpMax=20,SpRecovery=5;
        public bool StartWithZeroSp;
        public int? KillExperience;
        public bool IsSummon;
        public string[] SkillIds=Array.Empty<string>();
        public bool Large;
        public string[] AttackIds=Array.Empty<string>();
        public CrownAttackCsvData AttackDefinition(string attackId)
        {
            if(Array.IndexOf(AttackIds,attackId)<0)throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0480")+Id+" / "+attackId);
            return DataApi.GetData<CrownAttackCsvData>(attackId)??throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0063")+attackId);
        }
        public CrownAttackCsvData PrimaryAttack
        {
            get {foreach(var id in AttackIds){var attack=AttackDefinition(id);if(!attack.IsHealing && !attack.SkillOnly)return attack;}return null;}
        }
        public CrownAttackCsvData HealingAttack
        {
            get {foreach(var id in AttackIds){var attack=AttackDefinition(id);if(attack.IsHealing && !attack.SkillOnly)return attack;}return null;}
        }
        public bool Indirect=>PrimaryAttack?.Indirect??false;
        public bool Healer=>HealingAttack!=null;
        public bool Scatter=>PrimaryAttack?.Scatter==true && !PrimaryAttack.SkillOnly;
        public bool Reload=>PrimaryAttack?.Reload??false;
        public int DamageMin=>PrimaryAttack?.DamageMin??0;
        public int DamageMax=>PrimaryAttack?.DamageMax??0;
        public int Strikes=>PrimaryAttack?.Strikes??0;
        public int MinRange=>PrimaryAttack?.MinRange??0;
        public int MaxRange=>PrimaryAttack?.MaxRange??0;
        public int ScatterCount=>PrimaryAttack?.ScatterCount??1;
        public int HealMin=>HealingAttack?.DamageMin??0;
        public int HealMax=>HealingAttack?.DamageMax??0;
        public int HealRange=>HealingAttack?.MaxRange??0;
        public bool SupportsFaction(CrownFaction faction)=>Array.IndexOf(CrownFactionCsvData.Get(faction).UnitIds,Id)>=0 ||
            faction==CrownFaction.Northern && CrownMythicRitualRules.Candidate(Id)!=null;
        public ECrownUnitTag Tags;
        [NonSerialized] internal CrownUnitStats BaseStats, InnateStats;
        public int Attack => (DamageMin+DamageMax)/2;
        public override string GetDataGroup() => "Crown";
        public override string[] GetTableNames() => new[] { "CrownUnitCsvData" };
        public override EDataLoad GetDataLoadType() => EDataLoad.Override;
        protected override void ReadLine()
        {
            Id = GetStringFromKey(nameof(Id)); DisplayName = GetStringFromKey(nameof(DisplayName));
            PortraitKey = GetStringFromKey(nameof(PortraitKey));
            AvatarKey = GetStringFromKey(nameof(AvatarKey));
            string dyeTile = GetStringFromKey(nameof(AvatarDyeTile), null);
            AvatarDyeTile = string.IsNullOrWhiteSpace(dyeTile) ? -1 :
                int.Parse(dyeTile, System.Globalization.CultureInfo.InvariantCulture);
            DescriptionKey = GetStringFromKey(nameof(DescriptionKey));
            Movement = ParseEnumFromKey<CrownMovement>(nameof(Movement));
            Tier=ParseIntFromKey(nameof(Tier)); Hp=ParseIntFromKey(nameof(Hp)); Shield=ParseIntFromKey(nameof(Shield));
            BonusCapacity=ParseIntFromKey(nameof(BonusCapacity),-1);
            Armor=ParseIntFromKey(nameof(Armor)); Move=ParseIntFromKey(nameof(Move));
            Vision=ParseIntFromKey(nameof(Vision)); Food=ParseIntFromKey(nameof(Food)); Gold=ParseIntFromKey(nameof(Gold));
            Tribute=ParseIntFromKey(nameof(Tribute),0);
            GoldUpkeep=ParseIntFromKey(nameof(GoldUpkeep),0);
            ProductionCount=ParseIntFromKey(nameof(ProductionCount),1);
            Supply=int.Parse(GetStringFromKey(nameof(Supply)),System.Globalization.NumberStyles.Integer,System.Globalization.CultureInfo.InvariantCulture);
            Large=ParseIntFromKey(nameof(Large))==1;
            FootprintWidth=ParseIntFromKey(nameof(FootprintWidth),1);FootprintHeight=ParseIntFromKey(nameof(FootprintHeight),1);
            SpMax=ParseIntFromKey(nameof(SpMax),20);SpRecovery=ParseIntFromKey(nameof(SpRecovery),5);
            StartWithZeroSp=ParseIntFromKey(nameof(StartWithZeroSp),0)!=0;IsSummon=ParseIntFromKey(nameof(IsSummon),0)!=0;
            string killExperience=GetStringFromKey(nameof(KillExperience));
            KillExperience=string.IsNullOrWhiteSpace(killExperience)?(int?)null:int.Parse(killExperience,System.Globalization.NumberStyles.Integer,System.Globalization.CultureInfo.InvariantCulture);
            SkillIds=GetStringFromKey(nameof(SkillIds)).Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries);
            AttackIds=GetStringFromKey(nameof(AttackIds)).Split(';');
            Tags=ECrownUnitTag.None;
            foreach (var tag in GetStringFromKey(nameof(Tags)).Split(';'))
                if (!string.IsNullOrEmpty(tag)) Tags |= (ECrownUnitTag)Enum.Parse(typeof(ECrownUnitTag), tag);
            if(FootprintWidth>1 || FootprintHeight>1)Tags|=ECrownUnitTag.Giant;
            Validate(); DataApi.SetData(Id, this);
        }
        string ICrownUnitStats.Id => Id;
        string ICrownUnitStats.DisplayName => DisplayName;
        string ICrownUnitStats.PortraitKey => PortraitKey;
        public string VisualId => CrownUnitModelRules.Select(Id).Id;
        CrownMovement ICrownUnitStats.Movement => Movement;
        int ICrownUnitStats.Tier => Tier;
        bool ICrownUnitStats.Large => Large;
        bool ICrownUnitStats.Indirect => Indirect;
        bool ICrownUnitStats.Healer => Healer;
        bool ICrownUnitStats.Scatter => Scatter;
        bool ICrownUnitStats.Reload => Reload;
        ECrownUnitTag ICrownUnitStats.Tags => Tags;
        CrownUnitFlags ICrownUnitStats.TagFlags => CrownTagEffectRules.Resolve(Tags);
        string[] ICrownUnitStats.AttackIds=>AttackIds;
        int ICrownUnitStats.AntiFlying=>0;
        int ICrownUnitStats.AntiArcher=>0;
        int ICrownUnitStats.AntiArcherOrMage=>0;
        int ICrownUnitStats.AntiMage=>0;
        int ICrownUnitStats.Regeneration=>0;
        int ICrownUnitStats.CounterDamageReduction=>0;

        int ICrownUnitStats.Hp => Hp;
        int ICrownUnitStats.Shield => Shield;
        int ICrownUnitStats.DamageMin => DamageMin;
        int ICrownUnitStats.DamageMax => DamageMax;
        int ICrownUnitStats.Strikes => Strikes;
        int ICrownUnitStats.Armor => Armor;
        int ICrownUnitStats.Move => Move;
        int ICrownUnitStats.MinRange => MinRange;
        int ICrownUnitStats.MaxRange => MaxRange;
        int ICrownUnitStats.Vision => Vision;
        int ICrownUnitStats.Food => Food;
        int ICrownUnitStats.Gold => Gold;
        int ICrownUnitStats.ProductionCount => ProductionCount;
        int ICrownUnitStats.Supply => (Tags & ECrownUnitTag.Hero)!=0?CrownHeroRules.Supply:Supply;
        int ICrownUnitStats.HealMin => HealMin;
        int ICrownUnitStats.HealMax => HealMax;
        int ICrownUnitStats.HealRange => HealRange;
        int ICrownUnitStats.AntiLarge =>0;
        int ICrownUnitStats.AntiArmor =>0;
        int ICrownUnitStats.ScatterCount => ScatterCount;
        int ICrownUnitStats.Attack => Attack;
        public void Validate()
        {
            CrownTaskInputs.ValidateUnitTags(Tags);
            // Balance values belong to the table; validate only usable data and supported structure.
            if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(AvatarKey) || BonusCapacity < -1 || FootprintWidth<1 || FootprintHeight<1 || Tier<1 || Tier>3 || Hp<1 ||
                Armor<0 || Shield<0 || Move<0 || Vision<0 || SpMax<0 || SpRecovery<0 ||
                GoldUpkeep<0 || Tribute<0 || KillExperience<0 || ProductionCount<1 || Food<0 || Gold<0 || Supply<0 || !IsSummon && Supply==0 || AttackIds==null || AttackIds.Length==0)
                throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0481") + Id);
            var ids=new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach(var id in AttackIds)if(string.IsNullOrWhiteSpace(id) || !ids.Add(id))throw new ArgumentException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0482")+Id);
        }
    }
}
