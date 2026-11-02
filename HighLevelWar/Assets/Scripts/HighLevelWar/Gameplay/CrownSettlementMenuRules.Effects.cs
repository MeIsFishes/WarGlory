using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;
namespace HighLevelWar
{
    public enum ECrownSettlementTagSelection { All, Any, Excluded }
    public static partial class CrownSettlementMenuRules
    {
        private static CrownSettlementEffectDefinition CopyEffect(CrownSettlementEffectDefinition source)
            =>source==null?null:JsonUtility.FromJson<CrownSettlementEffectDefinition>(JsonUtility.ToJson(source));
        private static List<CrownSettlementEffectDefinition> CopyEffects(List<CrownSettlementEffectDefinition> source)
        {
            var result=new List<CrownSettlementEffectDefinition>();
            if(source!=null)foreach(var effect in source)result.Add(CopyEffect(effect));
            return result;
        }
        public static void OpenEffects(CrownMapEditorComponent session,string routeId,string stageId)
        {
            EditingTarget(session);var stage=Stage(Route(session.EditingMenu,routeId),stageId);
            session.EditingEffects=CopyEffects(stage.Effects);session.EffectsRouteId=routeId;session.EffectsStageId=stageId;
            session.EffectsEditingRevision=session.ConstructionBufferRevision;
            session.SelectedConstructionEffectId=session.EditingEffects.Find(e=>e!=null)?.Id;
            CrownMapEditingRules.Notify(session,false);
        }
        public static void CloseEffects(CrownMapEditorComponent session)
        {
            session.EditingEffects=null;session.EffectsRouteId=session.EffectsStageId=session.SelectedConstructionEffectId=null;
            session.EffectsEditingRevision=0;
        }
        public static void CancelEffects(CrownMapEditorComponent session)
        {CloseEffects(session);CrownMapEditingRules.Notify(session,false);}
        private static void RequireEffects(CrownMapEditorComponent session)
        {
            EditingTarget(session);
            if(session.EditingEffects==null || session.EffectsEditingRevision!=session.ConstructionBufferRevision)
                throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_EditingExpired");
            Stage(Route(session.EditingMenu,session.EffectsRouteId),session.EffectsStageId);
        }
        private static CrownSettlementEffectDefinition Effect(List<CrownSettlementEffectDefinition> effects,string id)
            =>effects?.Find(e=>e!=null && e.Id==id)??throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_EffectMissing");
        public static void SelectEffect(CrownMapEditorComponent session,string id)
        {RequireEffects(session);Effect(session.EditingEffects,id);session.SelectedConstructionEffectId=id;CrownMapEditingRules.Notify(session,false);}
        public static string AddEffect(CrownMapEditorComponent session,string copyId=null)
        {
            RequireEffects(session);
            var effect=copyId==null?new CrownSettlementEffectDefinition{Amount=1}:CopyEffect(Effect(session.EditingEffects,copyId));
            effect.Id="effect-"+Guid.NewGuid().ToString("N");
            session.EditingEffects.Add(effect);session.SelectedConstructionEffectId=effect.Id;
            CrownMapEditingRules.Notify(session,false);return effect.Id;
        }
        public static void RemoveEffect(CrownMapEditorComponent session,string id)
        {
            RequireEffects(session);session.EditingEffects.Remove(Effect(session.EditingEffects,id));
            if(session.SelectedConstructionEffectId==id)session.SelectedConstructionEffectId=session.EditingEffects.Find(e=>e!=null)?.Id;
            CrownMapEditingRules.Notify(session,false);
        }
        public static void EditEffect(CrownMapEditorComponent session,string id,Action<CrownSettlementEffectDefinition> operation)
        {
            RequireEffects(session);if(operation==null)throw new ArgumentNullException(nameof(operation));
            var changed=CopyEffects(session.EditingEffects);var effect=Effect(changed,id);operation(effect);
            session.EditingEffects=changed;
            if(session.SelectedConstructionEffectId==id)session.SelectedConstructionEffectId=effect.Id;
            CrownMapEditingRules.Notify(session,false);
        }
        public static void SetEffectTag(CrownMapEditorComponent session,string id,ECrownSettlementTagSelection selection,ECrownUnitTag tag,bool selected)
        {
            if(!Enum.IsDefined(typeof(ECrownSettlementTagSelection),selection) || tag==ECrownUnitTag.None || !Enum.IsDefined(typeof(ECrownUnitTag),tag))
                throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_EffectFilter",id);
            EditEffect(session,id,e=>
            {
                e.Filter??=new CrownSettlementUnitFilter();
                switch(selection)
                {
                    case ECrownSettlementTagSelection.All:e.Filter.AllTags=selected?e.Filter.AllTags|tag:e.Filter.AllTags&~tag;break;
                    case ECrownSettlementTagSelection.Any:e.Filter.AnyTags=selected?e.Filter.AnyTags|tag:e.Filter.AnyTags&~tag;break;
                    case ECrownSettlementTagSelection.Excluded:e.Filter.ExcludedTags=selected?e.Filter.ExcludedTags|tag:e.Filter.ExcludedTags&~tag;break;
                }
            });
        }
        public static void SetEffectUnit(CrownMapEditorComponent session,string id,string unitId,bool excluded,bool selected)
        {
            if(string.IsNullOrWhiteSpace(unitId) || selected && DataApi.GetData<CrownUnitCsvData>(unitId)==null)
                throw CrownSettlementEffectRules.Error("CROWN_CONSTRUCTION_EffectFilter",id);
            EditEffect(session,id,e=>
            {
                e.Filter??=new CrownSettlementUnitFilter();
                var original=excluded?e.Filter.ExcludedUnitIds:e.Filter.IncludedUnitIds;
                var units=new List<string>(original??Array.Empty<string>());units.RemoveAll(value=>value==unitId);
                if(selected)units.Add(unitId);units.Sort(StringComparer.Ordinal);
                if(excluded)e.Filter.ExcludedUnitIds=units.ToArray();else e.Filter.IncludedUnitIds=units.ToArray();
            });
        }
        public static void ApplyEffects(CrownMapEditorComponent session)
        {
            RequireEffects(session);string routeId=session.EffectsRouteId,stageId=session.EffectsStageId;
            var effects=CopyEffects(session.EditingEffects);
            Edit(session,menu=>Stage(Route(menu,routeId),stageId).Effects=effects);
        }
    }
}
