using System.Collections.Generic;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
namespace HighLevelWar
{
    public sealed class CrownUpgradeController : CrownUiControllerBase<CrownUpgradeView>
    {
        private CrownBattleComponent component;private string id;private ListenableItemListener changed;
        private RectTransform trigger,toolbar;
        private float slide,outsideTime;
        private bool closing,dismissing;
        private readonly CrownMapPreview[] architecture=new CrownMapPreview[3];
        public void Dismiss(){if(IsShown()){dismissing=true;closing=true;}}
        protected override void OnTypographyChanged(){if(component?.State!=null)Refresh();}
        private void LayoutDetails()
        {
            const float buttonHeight=64;
            m_View.Title.rectTransform.sizeDelta=new Vector2(1280,64);
            m_View.Title.rectTransform.anchoredPosition=new Vector2(0,345);
            PlaceButton(m_View.Back,buttonHeight);PlaceButton(m_View.CancelOrder,buttonHeight);PlaceButton(m_View.Upgrade,buttonHeight);
            m_View.Back.gameObject.SetActive(false);
            var action=(RectTransform)m_View.Upgrade.transform;action.anchoredPosition=new Vector2(0,action.anchoredPosition.y);
            action=(RectTransform)m_View.CancelOrder.transform;action.anchoredPosition=new Vector2(0,action.anchoredPosition.y);
            bool hasReasons=!string.IsNullOrEmpty(m_View.Reasons.text);
            float reasonHeight=hasReasons?Mathf.Max(30,m_View.Reasons.GetPreferredValues(m_View.Reasons.text,1260,0).y):0;
            m_View.Reasons.gameObject.SetActive(hasReasons);
            PlaceText(m_View.Reasons,0,-m_View.Panel.rect.height*.5f+108+reasonHeight*.5f,1260,reasonHeight);
            m_View.BodyScroll.viewport.offsetMin=new Vector2(36,108+(hasReasons?reasonHeight+16:0));
            m_View.BodyScroll.viewport.offsetMax=new Vector2(-36,-108);
            m_View.Paper.offsetMin=new Vector2(20,96);m_View.Paper.offsetMax=new Vector2(-20,-84);
            int visibleUnlocks=0;
            foreach(var frame in m_View.UnlockFrames)if(frame.gameObject.activeSelf)visibleUnlocks++;
            for(int i=0;i<3;i++)
            {
                float x=-430+i*430;
                m_View.TierBadges[i].rectTransform.anchoredPosition=new Vector2(x,-212);
                m_View.TierBadges[i].rectTransform.sizeDelta=new Vector2(240,48);
                m_View.TierLabels[i].rectTransform.sizeDelta=new Vector2(220,44);
                PlaceText(m_View.TierStates[i],x,-254,380,36);
                float unlockX=320+(i-(visibleUnlocks-1)*.5f)*190;
                m_View.UnlockFrames[i].rectTransform.anchoredPosition=new Vector2(unlockX,-390);
                PlaceText(m_View.UnlockNames[i],unlockX,-478,180,44);
            }
            PlaceText(m_View.Cost,-328,-306,600,48);PlaceText(m_View.Unlocks,328,-306,600,48);
            for(int i=0;i<4;i++)
            {
                bool fee=i<2;float x=fee?-328:-470+(i-2)*270,y=fee?-358-i*44:-476;
                m_View.ResourceIcons[i].rectTransform.anchoredPosition=new Vector2(x-(fee?254:108),y);
                PlaceText(m_View.ResourceValues[i],x+(fee?34:26),y,fee?500:220,44);
            }
            PlaceText(m_View.BalanceCaption,-328,-438,600,36);
            float progressHeight=Mathf.Max(38,m_View.Progress.GetPreferredValues(m_View.Progress.text,1260,0).y);
            PlaceText(m_View.Progress,0,-522-progressHeight*.5f,1260,progressHeight);
            float contentHeight=522+progressHeight+12;
            m_View.BodyContent.sizeDelta=new Vector2(1308,Mathf.Max(m_View.BodyScroll.viewport.rect.height,contentHeight));
        }

        private void PlaceButton(UnityEngine.UI.Button button,float height)
        {
            var rect=(RectTransform)button.transform;rect.sizeDelta=new Vector2(rect.sizeDelta.x,height);
            rect.anchoredPosition=new Vector2(rect.anchoredPosition.x,-m_View.Panel.rect.height*.5f+24+height*.5f);
        }
        private static void PlaceText(TMPro.TextMeshProUGUI text,float x,float y,float width,float height)
        {text.rectTransform.anchoredPosition=new Vector2(x,y);text.rectTransform.sizeDelta=new Vector2(width,height);}
        protected override void InitListeners()=>changed=ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show,_=>Refresh());
        protected override void OnCrownInit()
        {
            m_View.Back.onClick.AddListener(Hide);
            m_View.Upgrade.onClick.AddListener(()=>UiApi.GetUiController<CrownConfirmationController>().Ask(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0835"),new CrownAction{Kind=CrownActionKind.Upgrade,Building=id}));
            m_View.CancelOrder.onClick.AddListener(()=>UiApi.GetUiController<CrownConfirmationController>().Ask(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0690"),new CrownAction{Kind=CrownActionKind.CancelOrder,Building=id}));
        }
        public void OpenBuilding(string buildingId)
        {
            id=buildingId;closing=false;dismissing=false;outsideTime=0;
            UiApi.GetUiController<CrownTechnologyController>().Dismiss();
            var board=UiApi.GetUiController<CrownBoardController>().GetComponentInChildren<CrownBoardView>(true);
            trigger=(RectTransform)board.Headquarters.transform;toolbar=board.ResourcePanel;
            if(!IsShown())Show();else Refresh();
        }
        protected override void OnCrownShow()
        {
            transform.SetAsLastSibling();component=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();
            if(component!=null){component.UiBlockers++;component.NonPausingUiBlockers++;}
            slide=0;outsideTime=0;closing=false;dismissing=false;changed.RebindTarget(component?.Changed);Refresh();
            m_View.BodyScroll.StopMovement();m_View.BodyScroll.verticalNormalizedPosition=1;LayoutHover();
        }
        private void Refresh()
        {
            var s=component?.State;var b=s==null?null:CrownBoardRules.Building(s,id);
            if(b==null || !CrownObserver.CanControl(s) || b.Owner!=s.CurrentPlayer || s.Phase!=CrownPhase.Ready){Hide();return;}
            var def=CrownBoardRules.Map(s).Buildings.Find(x=>x.Id==id);if(!def.Headquarters){Hide();return;}var r=DataApi.GetData<CrownRulesData>();var a=s.Armies[b.Owner];
            m_View.Title.text=BbxCommon.LocApi.GetLocText(def.Name)+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0836");
            m_View.Progress.text=b.Order!=CrownOrderKind.None?CrownTechnologyRules.OrderLabel(b):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0837")+CrownUiText.BaseName(a.Info.Faction,b.Tier)+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0838");
            for(int i=0;i<m_View.Tiers.Length;i++)
            {
                m_View.TierLabels[i].text=CrownUiText.BaseName(a.Info.Faction,i+1);
                var model=DataApi.GetData<CrownMapCatalogData>().HeadquartersTemplate(a.Info.Faction,i+1);
                m_View.Tiers[i].sprite=(architecture[i]??=CrownMapPreview.ForSettlement()).RenderBuilding(CrownBoardRules.Map(s).Id,
                    model,a.Info.Faction,CrownPlayerColors.ForPlayer(s,b.Owner),true,null,i+1);
                bool current=i+1==b.Tier,next=i==b.Tier;
                m_View.Tiers[i].material=null;
                m_View.Tiers[i].color=i+1<=b.Tier || next?Color.white:new Color(.55f,.58f,.62f);
                m_View.TierBadges[i].color=current?Color.Lerp(Color.white,CrownPlayerColors.Color(CrownPlayerColors.ForPlayer(s,b.Owner)),.55f):next?new Color(1,.84f,.5f):new Color(.65f,.7f,.75f);
                m_View.TierStates[i].text=current?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0839"):next?(b.Order==CrownOrderKind.Upgrade?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0840"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0841")):i+1<b.Tier?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0842"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0843");
                m_View.TierStates[i].text+=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0844")+CrownEconomyRules.FoodIncome(def,i+1)+"/"+CrownEconomyRules.GoldIncome(def,i+1);
            }
            var unlocks=new List<CrownUnitCsvData>();foreach(var d in DataApi.GetEnumerator<CrownUnitCsvData>())if(d.SupportsFaction(a.Info.Faction) && d.Tier==b.Tier+1)unlocks.Add(d);
            CrownUiText.SortRoster(unlocks,a.Info.Faction);
            m_View.Unlocks.text=b.Tier==3?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0845"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0846");
            for(int n=0;n<m_View.UnlockPortraits.Length;n++)
            {
                bool show=n<unlocks.Count;m_View.UnlockFrames[n].gameObject.SetActive(show);m_View.UnlockNames[n].gameObject.SetActive(show);
                if(!show)continue;var d=unlocks[n];m_View.UnlockPortraits[n].sprite=ResourceApi.LoadSprite(CrownUnitPortrait.Key(d));CrownPlayerColors.Apply(m_View.UnlockPortraits[n],CrownPlayerColors.ForPlayer(s,b.Owner));m_View.UnlockNames[n].text=d.DisplayName;
            }
            var errors=new List<string>();if(!def.Headquarters)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0201"));if(b.Tier>=3)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0202"));
            if(b.RecruitmentUsedThisTurn)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_RECRUIT_TURN_LIMIT"));
            if(b.Order!=CrownOrderKind.None && b.Order!=CrownOrderKind.Upgrade)errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0185"));
            if(s.Units.Exists(u=>u.Owner!=b.Owner && def.Contains(u.Cell) && CrownBoardRules.UnitVisible(s,b.Owner,u)))errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0186"));
            if(b.Tier<3)
            {
                int i=b.Tier-1;m_View.Cost.text=b.Order==CrownOrderKind.Upgrade?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0847" ,CrownUiText.BaseName(a.Info.Faction,b.Tier+1)):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0848" ,CrownUiText.BaseName(a.Info.Faction,b.Tier+1),r.UpgradeTurns[i]);
                m_View.ResourceValues[0].text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0695")+r.UpgradeFood[i];m_View.ResourceValues[1].text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0696")+r.UpgradeGold[i];
                if(b.Order!=CrownOrderKind.Upgrade)
                {if(a.Economy.Food<r.UpgradeFood[i])errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0192"));if(a.Economy.Gold<r.UpgradeGold[i])errors.Add(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0193"));}
            }
            else m_View.Cost.text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0849");
            m_View.FeeGroup.SetActive(b.Tier<3);
            bool estimate=b.Tier<3 && b.Order==CrownOrderKind.None;
            m_View.BalanceCaption.text=estimate?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0850"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0701");
            m_View.ResourceValues[2].text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0702")+(estimate?a.Economy.Food-r.UpgradeFood[b.Tier-1]:a.Economy.Food);
            m_View.ResourceValues[3].text=BbxCommon.LocApi.GetLocText("CROWN_TEXT_0703")+(estimate?a.Economy.Gold-r.UpgradeGold[b.Tier-1]:a.Economy.Gold);
            m_View.Reasons.color=new Color(.55f,.10f,.08f);
            m_View.Reasons.text=string.Join("\n",errors);m_View.Upgrade.interactable=errors.Count==0 && b.Order==CrownOrderKind.None && b.Tier<3;
            m_View.Upgrade.gameObject.SetActive(b.Tier<3 && b.Order!=CrownOrderKind.Upgrade);
            m_View.CancelOrder.gameObject.SetActive(b.Order==CrownOrderKind.Upgrade);
            m_View.CancelOrder.interactable=b.Order==CrownOrderKind.Upgrade;
            LayoutDetails();
        }
        private void LayoutHover()
        {
            var canvas=(RectTransform)transform.GetComponentInParent<Canvas>().transform;
            // Overlap the shared frame sprite's transparent rim so the visible borders touch.
            float top=toolbar==null?60:canvas.rect.yMax-canvas.InverseTransformPoint(toolbar.TransformPoint(new Vector3(0,toolbar.rect.yMin,0))).y-12;
            float scale=Mathf.Max(.1f,Mathf.Min(.72f,(canvas.rect.width-24)/1380f,(canvas.rect.height-top-16)/790f));
            float left=trigger==null?12:canvas.InverseTransformPoint(trigger.TransformPoint(new Vector3(trigger.rect.xMin,0,0))).x-canvas.rect.xMin;
            left=Mathf.Clamp(left,12,Mathf.Max(12,canvas.rect.width-1380*scale-12));
            m_View.SlideClip.localScale=Vector3.one*scale;m_View.SlideClip.anchoredPosition=new Vector2(left,-top);
            m_View.Panel.anchoredPosition=new Vector2(690,-395+(1-Mathf.SmoothStep(0,1,slide))*790);
        }
        protected override void OnCrownUpdate(float deltaTime)
        {
            if(!IsShown() || component==null)return;
            var canvas=transform.GetComponentInParent<Canvas>();var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            bool inside=RectTransformUtility.RectangleContainsScreenPoint(m_View.SlideClip,Input.mousePosition,camera) && RectTransformUtility.RectangleContainsScreenPoint(m_View.Panel,Input.mousePosition,camera) ||
                trigger!=null && RectTransformUtility.RectangleContainsScreenPoint(trigger,Input.mousePosition,camera);
            outsideTime=inside?0:outsideTime+deltaTime;
            if(inside && !dismissing)closing=false;
            if(component.UiBlockers>component.NonPausingUiBlockers || Input.GetKeyDown(KeyCode.Escape))dismissing=true;
            if(outsideTime>.3f || dismissing)closing=true;
            slide=Mathf.MoveTowards(slide,closing?0:1,deltaTime/.18f);LayoutHover();
            if(closing && slide<=0)Hide();
        }
        protected override void OnUiHide()
        {
            for(int i=0;i<architecture.Length;i++){m_View.Tiers[i].sprite=null;architecture[i]?.Dispose();architecture[i]=null;}
            if(component!=null){component.UiBlockers=System.Math.Max(0,component.UiBlockers-1);component.NonPausingUiBlockers=System.Math.Max(0,component.NonPausingUiBlockers-1);}
            component=null;trigger=toolbar=null;closing=false;dismissing=false;outsideTime=slide=0;
        }
    }
}

