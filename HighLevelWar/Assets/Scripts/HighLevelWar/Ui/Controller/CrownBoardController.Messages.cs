using System.Collections.Generic;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private const int VisibleBattleMessages=4;
        private const float BattleMessageSpacing=8f;
        internal const float BattleMessageDropdownGap=12f;
        internal const float BattleMessageBottomSpace=VisibleBattleMessages*CrownBattleMessageView.SingleLineHeight+
            (VisibleBattleMessages-1)*BattleMessageSpacing+2*BattleMessageDropdownGap;
        private readonly Queue<(string text,bool richText)> pendingBattleMessages=new();
        private ListenableItemListener skillFailure;
        private float battleMessageClock;
        private Vector2 battleMessageHome;
        private Vector2 battleMessageVelocity;
        private const float PlayerNoticeEnterTime=.3f, PlayerNoticeHoldTime=1f, PlayerNoticeExitTime=.16f;
        private const float PlayerNoticeEnterOffset=-36f, PlayerNoticeExitOffset=28f;
        private int activePlayerNotice=-1, exitingPlayerNotice=-1;
        private float playerNoticeTime, playerNoticeExitTime, playerNoticeExitY, playerNoticeExitAlpha;
        private RectTransform BattleMessageRoot=>(RectTransform)m_View.BattleMessages.transform;

        private void ConfigureBattleMessageSorting()
        {
            // Enable the override once the prefab is under the HUD canvas.
            var canvas=BattleMessageRoot.GetComponent<Canvas>();
            canvas.overrideSorting=true;
            canvas.sortingOrder=CrownUiScene.GetSortingOrder(CrownUiGroup.Pages)+1;
            if(m_View.PlayerNoticeCanvas!=null)
            {
                m_View.PlayerNoticeCanvas.overrideSorting=true;
                m_View.PlayerNoticeCanvas.sortingOrder=canvas.sortingOrder+1;
            }
        }

        internal void ShowResourceShortage()
        {
            ShowPlayerNotice("CROWN_PLAYER_NOTICE_RESOURCES");
            CrownAudio.Play("Invalid");
        }

        internal void ShowPlayerNotice(string localizationKey)
        {
            if(!IsShown() || m_View.PlayerNotices?.Length!=2)return;
            if(activePlayerNotice>=0)ExitPlayerNotice();
            activePlayerNotice=exitingPlayerNotice==0?1:0;
            playerNoticeTime=0;
            m_View.PlayerNoticeLabels[activePlayerNotice].text=LocApi.GetLocText(localizationKey);
            SetPlayerNotice(activePlayerNotice,PlayerNoticeEnterOffset,0);
            m_View.PlayerNotices[activePlayerNotice].gameObject.SetActive(true);
        }

        private void ExitPlayerNotice()
        {
            if(exitingPlayerNotice>=0)m_View.PlayerNotices[exitingPlayerNotice].gameObject.SetActive(false);
            exitingPlayerNotice=activePlayerNotice;
            activePlayerNotice=-1;
            var group=m_View.PlayerNotices[exitingPlayerNotice];
            playerNoticeExitY=((RectTransform)group.transform).anchoredPosition.y;
            playerNoticeExitAlpha=group.alpha;
            playerNoticeExitTime=0;
        }

        private void SetPlayerNotice(int index,float y,float alpha)
        {
            var group=m_View.PlayerNotices[index];
            ((RectTransform)group.transform).anchoredPosition=new Vector2(0,y);
            group.alpha=alpha;
        }

        private void UpdatePlayerNotices(float seconds)
        {
            static float EaseOut(float progress)
            {
                float remaining=1-Mathf.Clamp01(progress);
                return 1-remaining*remaining*remaining;
            }

            if(exitingPlayerNotice>=0)
            {
                playerNoticeExitTime+=seconds;
                float progress=EaseOut(playerNoticeExitTime/PlayerNoticeExitTime);
                SetPlayerNotice(exitingPlayerNotice,Mathf.Lerp(playerNoticeExitY,PlayerNoticeExitOffset,progress),
                    Mathf.Lerp(playerNoticeExitAlpha,0,progress));
                if(playerNoticeExitTime>=PlayerNoticeExitTime)
                {
                    m_View.PlayerNotices[exitingPlayerNotice].gameObject.SetActive(false);
                    exitingPlayerNotice=-1;
                }
            }
            if(activePlayerNotice<0)return;
            playerNoticeTime+=seconds;
            float entry=EaseOut(playerNoticeTime/PlayerNoticeEnterTime);
            SetPlayerNotice(activePlayerNotice,Mathf.Lerp(PlayerNoticeEnterOffset,0,entry),entry);
            if(playerNoticeTime>=PlayerNoticeEnterTime+PlayerNoticeHoldTime)ExitPlayerNotice();
        }

        private void PostSkillFailure(string reason)
        {
            if(reason==LocApi.GetLocText("CROWN_SKILL_COOLING"))ShowPlayerNotice("CROWN_SKILL_COOLING");
            else if(reason==LocApi.GetLocText("CROWN_SKILL_SP_LOW"))ShowPlayerNotice("CROWN_PLAYER_NOTICE_ACTION_POINTS");
            else if(reason==LocApi.GetLocText("CROWN_SKILL_ACTION_USED"))ShowPlayerNotice("CROWN_SKILL_ACTION_USED");
            else if(reason==LocApi.GetLocText(CrownSkillTossRules.LandingOccupiedLocKey))ShowPlayerNotice(CrownSkillTossRules.LandingOccupiedLocKey);
            else if(reason==LocApi.GetLocText(CrownSkillTossRules.NoLandingLocKey))ShowPlayerNotice(CrownSkillTossRules.NoLandingLocKey);
            else PostBattleMessage(reason);
        }

        private static float DropdownColumn(RectTransform frame,RectTransform hud)
        {
            float right=hud.InverseTransformPoint(frame.TransformPoint(frame.rect.max)).x;
            return Mathf.Min(right+BattleMessageDropdownGap,
                Mathf.Max(hud.rect.xMin+BattleMessageDropdownGap,hud.rect.xMax-CrownBattleMessageView.CardWidth-BattleMessageDropdownGap));
        }

        internal Vector2? BattleTooltipAnchor(RectTransform source,RectTransform space)
        {
            var dropdown=Match(Dropdown) ?? Match(headquartersDropdown) ??
                Match(UiApi.GetUiController<CrownTechnologyController>()?.VisibleDropdown) ??
                Match(UiApi.GetUiController<CrownUnitOverviewController>()?.VisibleDropdown) ??
                Match(UiApi.GetUiController<CrownUpgradeController>()?.VisibleDropdown);
            if(dropdown==null)return null;

            var hud=(RectTransform)BattleMessageRoot.parent;
            var panel=dropdown.Panel;
            float top=hud.InverseTransformPoint(panel.TransformPoint(new Vector2(0,panel.rect.yMax)+PanelTopLeftInset(panel))).y;
            return (Vector2)space.InverseTransformPoint(hud.TransformPoint(
                new Vector2(DropdownColumn(dropdown.Frame,hud),top)));

            CrownDropdownController Match(CrownDropdownController candidate) =>
                candidate?.Frame!=null && candidate.Frame.gameObject.activeInHierarchy && source.IsChildOf(candidate.Frame)?candidate:null;
        }

        internal Vector2 PanelTopLeftInset(RectTransform panel)
        {
            // The shared panel texture's left, top and bottom alpha insets are 75, 79 and 80 source pixels.
            return new Vector2(PanelLeftInsetRatio,-79f/80f)*PanelFrameInset(panel);
        }

        private void UpdateBattleMessagePosition(float seconds)
        {
            if(seconds<=0)return;
            var root=BattleMessageRoot;
            var parent=(RectTransform)root.parent;
            var attributes=UiApi.GetUiController<CrownAttributeTooltipController>();
            var target=battleMessageHome;
            RectTransform tooltip=null;
            var heroMenu=Dropdown.Frame;
            var unitOverview=UiApi.GetUiController<CrownUnitOverviewController>()?.VisibleDropdownFrame;
            IncludeDropdown(heroMenu);
            IncludeDropdown(headquartersDropdown.Frame);
            IncludeDropdown(UiApi.GetUiController<CrownTechnologyController>()?.VisibleDropdownFrame);
            IncludeDropdown(unitOverview);
            IncludeDropdown(UiApi.GetUiController<CrownUpgradeController>()?.VisibleDropdownFrame);

            if(heroMenu!=null && heroMenu.gameObject.activeInHierarchy)
            {
                var heroPreview=UiApi.GetUiController<CrownHeroPreviewController>();
                var preview=heroPreview?.VisiblePanelFor(heroMenu);
                if(preview!=null)
                {
                    tooltip=heroPreview.ActiveAbilityTooltip ?? preview;
                }
            }
            if(unitOverview!=null && unitOverview.gameObject.activeInHierarchy)
                tooltip=UiApi.GetUiController<CrownUnitBonusTooltipController>()?.VisiblePanelFor(unitOverview) ?? tooltip;

            if(tooltip!=null && tooltip.gameObject.activeInHierarchy)
            {
                var inset=PanelTopLeftInset(tooltip);
                var lowerLeft=parent.InverseTransformPoint(tooltip.TransformPoint(
                    tooltip.rect.min+new Vector2(inset.x,PanelFrameInset(tooltip))));
                target=new Vector2(lowerLeft.x-parent.rect.xMin,lowerLeft.y-parent.rect.yMax-BattleMessageDropdownGap);
            }

            var position=Vector2.SmoothDamp(root.anchoredPosition,target,ref battleMessageVelocity,.10f,Mathf.Infinity,seconds);
            if((position-target).sqrMagnitude<.01f && battleMessageVelocity.sqrMagnitude<1f)
            {
                position=target;
                battleMessageVelocity=Vector2.zero;
            }
            root.anchoredPosition=position;
            if(m_View.CellInfo.gameObject.activeSelf)PositionCellInfo();

            void IncludeDropdown(RectTransform frame)
            {
                if(frame==null || !frame.gameObject.activeInHierarchy)return;
                target.x=Mathf.Max(target.x,DropdownColumn(frame,parent)-parent.rect.xMin);
                tooltip=attributes?.VisiblePanelFor(frame) ?? tooltip;
            }
        }

        private void ResetBattleMessagePosition()
        {
            battleMessageVelocity=Vector2.zero;
            BattleMessageRoot.anchoredPosition=battleMessageHome;
        }

        private void PositionCellInfo()
        {
            const float centerX=196;
            var panel=m_View.CellInfo;
            float top=-ResourceBarHeight-20;
            var root=BattleMessageRoot;
            var messages=m_View.BattleMessages.ItemWrapper;
            if(messages.Count>0 && root.anchoredPosition.x<centerX+panel.rect.xMax &&
                root.anchoredPosition.y>top-panel.rect.height)
            {
                var last=(RectTransform)messages.GetItem<CrownBattleMessageController>(messages.Count-1).transform;
                top=Mathf.Min(top,root.anchoredPosition.y+last.localPosition.y+last.rect.yMin-BattleMessageSpacing);
            }
            panel.anchoredPosition=new Vector2(centerX,top-panel.rect.height*.5f);
        }

        private void PostBattleMessage(string message,bool richText=false)
        {
            if(string.IsNullOrEmpty(message))return;
            pendingBattleMessages.Enqueue((message,richText));
            UpdateBattleMessages(0);
        }

        private static string MessageName(string name)=>name?.Replace("<","<noparse><</noparse>");

        private void PostTurnCompletionMessage(CrownBattleState state,CrownBattleEvent entry)
        {
            string OwnerName()
            {
                string name=state.Armies[entry.Player].Info.Identity?.Name;
                return string.IsNullOrWhiteSpace(name)?LocApi.GetLocText("CROWN_TURN_PLAYER",entry.Player+1):name;
            }
            string ColoredOwnerName() =>
                $"<color=#{CrownPlayerColors.ForPlayer(state,entry.Player):X6}>{MessageName(OwnerName())}</color>";
            int observer=CrownObserver.Player(state);
            if(!entry.KnowledgeCaptured || (entry.ObserverMask&(1<<observer))!=0)
            {
                if(entry.Kind==CrownPresentation.UnitOverlayEventKind && entry.Spawn!=null && !string.IsNullOrEmpty(entry.RecruitmentSiteName))
                {
                    var unit=DataApi.GetData<CrownUnitCsvData>(entry.Spawn.UnitId);
                    if(unit!=null)PostBattleMessage(LocApi.GetLocText("CROWN_MESSAGE_RECRUITED",ColoredOwnerName(),
                        MessageName(LocApi.GetLocText(entry.RecruitmentSiteName)),MessageName(unit.DisplayName)),true);
                }
                else if(entry.Kind==CrownMythicRitualRules.StartedKind)
                    PostBattleMessage(LocApi.GetLocText("CROWN_MESSAGE_RITUAL_STARTED",OwnerName()));
                else if(entry.Kind==CrownMythicRitualRules.InterruptedKind)
                    PostBattleMessage(LocApi.GetLocText("CROWN_MESSAGE_RITUAL_INTERRUPTED",OwnerName()));
                else if(entry.Kind=="召唤" && entry.Spawn!=null && !string.IsNullOrEmpty(entry.SubjectId) &&
                    DataApi.GetData<CrownMythicRitualCsvData>(entry.SubjectId)!=null)
                    PostBattleMessage(LocApi.GetLocText("CROWN_MESSAGE_RITUAL_SUCCEEDED",OwnerName(),DataApi.GetData<CrownUnitCsvData>(entry.Spawn.UnitId).DisplayName));
            }
            if(entry.Player<0 || entry.Player!=observer)return;
            if(entry.Kind==CrownTechnologyRules.CompletedKind)
            {
                var technology=DataApi.GetData<CrownTechnologyCsvData>(entry.SubjectId);
                if(technology!=null)PostBattleMessage(LocApi.GetLocText("CROWN_MESSAGE_RESEARCH_COMPLETE",ColoredOwnerName(),MessageName(technology.DisplayName)),true);
            }
            else if(entry.Kind==CrownSettlementPresentation.CompletedKind && entry.Settlement!=null)
                PostBattleMessage(LocApi.GetLocText("CROWN_MESSAGE_CONSTRUCTION_COMPLETE",entry.Settlement.BuildingName,
                    LocApi.GetLocText(entry.Settlement.StageName)));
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
                settled&=item.UpdatePosition(top,seconds,battleMessageClock,i==0);
                top-=item.Height+BattleMessageSpacing;
            }
            if(pendingBattleMessages.Count==0 || messages.Count>=VisibleBattleMessages || !settled)return;
            var message=pendingBattleMessages.Dequeue();
            messages.AddItem<CrownBattleMessageController>().Bind(message.text,top,battleMessageClock,message.richText);
        }

        private void ClearBattleMessages()
        {
            pendingBattleMessages.Clear();
            battleMessageClock=0;
            m_View.BattleMessages?.ClearItems();
            activePlayerNotice=exitingPlayerNotice=-1;
            if(m_View.PlayerNotices!=null)
                foreach(var notice in m_View.PlayerNotices)notice.gameObject.SetActive(false);
        }
    }
}
