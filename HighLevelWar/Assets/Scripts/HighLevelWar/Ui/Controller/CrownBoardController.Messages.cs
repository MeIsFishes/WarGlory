using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private const int VisibleBattleMessages=4;
        private const float BattleMessageSpacing=8f;
        private readonly Queue<string> pendingBattleMessages=new();
        private ListenableItemListener skillFailure;
        private float battleMessageClock;

        private void PostBattleMessage(string message)
        {
            if(string.IsNullOrEmpty(message))return;
            pendingBattleMessages.Enqueue(message);
            UpdateBattleMessages(0);
        }

        private void PostVitalMessage(CrownBattleComponent source,CrownBattleEvent entry)
        {
            bool healing=entry.Kind is "治疗" or "区域治疗";
            if(!healing && !CrownPresentation.IsDamage(entry))return;
            long amount=healing?-(long)entry.HpLoss:(long)entry.HpLoss+entry.ShieldLoss+entry.TemporaryShieldLoss;
            if(amount<=0)return;
            int observer=CrownObserver.Player(source.State);
            int viewer=1<<observer;
            if(entry.KnowledgeCaptured
                ? (entry.ObserverMask&entry.TargetMask&viewer)==0
                : !source.VisualVisible[observer].Contains(entry.Target))return;
            var target=source.VisualUnits.Find(unit=>unit.Id==entry.Target);
            if(target==null)return;
            PostBattleMessage(LocApi.GetLocText(healing?"CROWN_MESSAGE_HEALING":"CROWN_MESSAGE_DAMAGE",
                CrownBoardRules.UnitData(target).DisplayName,amount));
        }

        private void UpdateBattleMessages(float seconds)
        {
            var messages=m_View.BattleMessages.ItemWrapper;
            if(messages.Count==0 && pendingBattleMessages.Count==0)return;
            battleMessageClock+=seconds;
            while(messages.Count>0 && messages.GetItem<CrownBattleMessageController>(0).ExpiresAt<=battleMessageClock)
                messages.RemoveItem(0);
            float top=0;
            bool settled=true;
            for(int i=0;i<messages.Count;i++)
            {
                var item=messages.GetItem<CrownBattleMessageController>(i);
                settled&=item.MoveTo(top,seconds);
                top-=item.Height+BattleMessageSpacing;
            }
            if(pendingBattleMessages.Count==0 || messages.Count>=VisibleBattleMessages || !settled)return;
            messages.AddItem<CrownBattleMessageController>().Bind(pendingBattleMessages.Dequeue(),top,battleMessageClock);
        }

        private void ClearBattleMessages()
        {
            pendingBattleMessages.Clear();
            battleMessageClock=0;
            m_View.BattleMessages?.ClearItems();
        }
    }
}
