using System;
using BbxCommon;
using BbxCommon.Editor;

namespace HighLevelWar.Editor
{
    public sealed class CrownMapEditorStageEntryAsset : GameStageEntryAsset
    {
        public override bool ValidateEntry(out string error) { error = null; return true; }
        public override Func<bool> CreateStageGroupBuildCallback() => () =>
        {
            var engine = FindObjectOfType<HighLevelWarGameEngine>();
            if (engine == null || !engine.StageGroupReady || DataApi.GetData<CrownMapCatalogData>() == null) return false;
            engine.EnterMapEditorStageGroup(); return true;
        };
    }
}
