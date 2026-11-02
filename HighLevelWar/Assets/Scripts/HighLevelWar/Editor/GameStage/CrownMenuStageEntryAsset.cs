using System;
using BbxCommon.Editor;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Uses the normal GameEngine startup to enter the existing menu StageGroup.</summary>
    public sealed class CrownMenuStageEntryAsset : GameStageEntryAsset
    {
        public override bool ValidateEntry(out string error)
        {
            error=null;
            return true;
        }

        public override Func<bool> CreateStageGroupBuildCallback()=>() =>
        {
            var engine=FindObjectOfType<HighLevelWarGameEngine>();
            if(engine==null || !engine.StageGroupReady)return false;
            Debug.Log("Crown menu StageGroup ready via GameStageEntryLauncher.");
            return true;
        };
    }
}
