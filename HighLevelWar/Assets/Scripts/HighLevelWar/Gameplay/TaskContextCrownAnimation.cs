using System;
using BbxCommon;

namespace HighLevelWar
{
    public sealed class TaskContextCrownAnimation : TaskContextBase
    {
        public enum EField { }
        public override Type GetFieldEnumType()=>typeof(EField);
        protected override void RegisterFields() { }
        public void SetEvent(bool heavyAttack,bool heavyHit,bool moving)
        {
            SetBlackBoardDoubleValue("Crown.Animation.HeavyAttack",heavyAttack?1:0);
            SetBlackBoardDoubleValue("Crown.Animation.HeavyHit",heavyHit?1:0);
            SetBlackBoardDoubleValue("Crown.Animation.Moving",moving?1:0);
        }
        protected override void OnContextCollect() { }
    }
}
