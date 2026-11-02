using System;
using BbxCommon;
using BbxCommon.Editor;

namespace HighLevelWar.Editor
{
    public sealed class CrownBattleStageEntryAsset : GameStageEntryAsset
    {
        public CrownBattleStageStartupData Startup=new(){MapId="forest-ridges"};
        [UnityEngine.Tooltip("Complete all available technologies for each player's faction at startup.")]
#if ODIN_INSPECTOR
        [Sirenix.OdinInspector.LabelText("Full Technology")]
#endif
        public bool FullTechnology;
        public override bool ValidateEntry(out string error)
        {
            try {Startup.ValidateStructure();error=null;return true;}
            catch(Exception e){error=e.Message;return false;}
        }
        public override Func<bool> CreateStageGroupBuildCallback() => () =>
        {
            var engine=FindObjectOfType<HighLevelWarGameEngine>();
            if(engine==null || !engine.StageGroupReady || DataApi.GetData<CrownMapCatalogData>()==null)return false;
            var input=Startup.CreateSnapshot();input.FullTechnology=FullTechnology;
            engine.EnterBattleStageGroup(input);return true;
        };
    }
}
