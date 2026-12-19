using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public sealed class CrownHeroUpgradeCsvData : CsvDataBase<CrownHeroUpgradeCsvData>
    {
        public string Id, NameKey, DescriptionKey, IconKey;
        public Vector4 IconUv=new Vector4(0,0,1,1);
        public string[] PrerequisiteIds = Array.Empty<string>();
        public string[] DisabledUpgradeIds = Array.Empty<string>();
        public int PointCost = 1, MaxPurchases = 1;
        public int Row, GroupCapacity;
        public string HitAttackId;
        public CrownHitPresentationOptions HitVisual,BlockedMagicVisual;
        public string GroupId,ComponentId;
        public CrownTaskResponseBinding Responses;
        public string DisplayName => LocApi.GetLocText(NameKey);
        public string Description
        {
            get
            {
                string text=CrownTechnologyText.Get(DescriptionKey,Responses?.Blackboard);
                var names=SimplePool<List<string>>.Alloc();names.Clear();
                try
                {
                    foreach(var other in DataApi.GetEnumerator<CrownHeroUpgradeCsvData>())
                        if(CrownHeroRules.UpgradesConflict(this,other))names.Add(other.DisplayName);
                    return names.Count==0?text:text+"\n<color=#EF7777>"+
                        LocApi.GetLocText("CROWN_HERO_UPGRADE_EXCLUSIVE",string.Join("、",names))+"</color>";
                }
                finally{names.Clear();names.CollectToPool();}
            }
        }
        public override string GetDataGroup() => "Crown";
        public override string[] GetTableNames() => new[] { "CrownHeroUpgradeCsvData" };
        public override EDataLoad GetDataLoadType() => EDataLoad.Override;
        protected override void ReadLine()
        {
            Id = GetStringFromKey(nameof(Id)); NameKey = GetStringFromKey(nameof(NameKey));
            DescriptionKey = GetStringFromKey(nameof(DescriptionKey)); IconKey = GetStringFromKey(nameof(IconKey));
            IconUv=ParseVector4FromKey(nameof(IconUv),new Vector4(0,0,1,1));
            if(IconUv.x<0 || IconUv.y<0 || IconUv.z<=0 || IconUv.w<=0 || IconUv.x+IconUv.z>1.00001f || IconUv.y+IconUv.w>1.00001f)
                throw new ArgumentException("Invalid hero upgrade icon crop: "+Id);
            PrerequisiteIds = GetStringFromKey(nameof(PrerequisiteIds)).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            DisabledUpgradeIds = GetStringFromKey(nameof(DisabledUpgradeIds)).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            PointCost = ParseIntFromKey(nameof(PointCost)); MaxPurchases = ParseIntFromKey(nameof(MaxPurchases));
            Row=ParseIntFromKey(nameof(Row),0);
            GroupId=GetStringFromKey(nameof(GroupId),"");GroupCapacity=ParseIntFromKey(nameof(GroupCapacity),0);
            HitAttackId=GetStringFromKey(nameof(HitAttackId),"");
            HitVisual=ParseEnumFromKey<CrownHitPresentationOptions>(nameof(HitVisual),CrownHitPresentationOptions.None);
            BlockedMagicVisual=ParseEnumFromKey<CrownHitPresentationOptions>(nameof(BlockedMagicVisual),CrownHitPresentationOptions.None);
            ComponentId=GetStringFromKey(nameof(ComponentId),"");
            Responses = CrownTaskResponseBinding.Parse(GetStringFromKey("ResponseTargets"),
                GetStringFromKey("TaskKeys"), GetStringFromKey("TaskBlackboard"));
            if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(NameKey) ||
                string.IsNullOrWhiteSpace(DescriptionKey) || string.IsNullOrWhiteSpace(IconKey) ||
                PointCost < 1 || MaxPurchases != 1 || Row<0 || Row>2 || GroupCapacity<0 ||
                (string.IsNullOrEmpty(GroupId)!=(GroupCapacity==0)) || !Responses.Has(ECrownTaskResponse.Attributes))
                throw new ArgumentException("Invalid hero upgrade: " + Id);
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var key in PrerequisiteIds)
                if (key == Id || !keys.Add(key)) throw new ArgumentException("Invalid hero prerequisite: " + Id);
            keys.Clear();
            foreach(var key in DisabledUpgradeIds)
                if(string.IsNullOrWhiteSpace(key) || key==Id || !keys.Add(key))
                    throw new ArgumentException("Invalid disabled hero upgrade: "+Id);
            DataApi.SetData(Id, this);
        }

        public CrownAttributeSource Source(string unitId)
        {
            var context = TaskApi.CreateContext<TaskContextCrownTechnology>();
            try
            {
                context.SourceId = Id; context.SourceName = DisplayName; context.Mode = ECrownTechnologyMode.Describe;
                Responses.Run(ECrownTaskResponse.Attributes, context);
                var source = context.Source ?? throw new InvalidOperationException("Hero upgrade task did not produce a source: " + Id);
                source.Id = "hero-upgrade:" + Id;
                source.UnitId = unitId;
                source.Duration = null;
                source.Validate();
                return source;
            }
            finally { context.CollectToPool(); }
        }
    }
}
