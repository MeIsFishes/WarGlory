using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;
using TMPro;
using System.Collections.Generic;

namespace HighLevelWar
{
    public sealed class CrownTurnBannerController : CrownUiControllerBase<CrownTurnBannerView>
    {
        private CrownBattleComponent battle;
        private ListenableItemListener changed,invalid;
        private bool playing;
        private int player,ownTurn;
        private Material brushMaterial,borderMaterial,portraitMaterial,nameMaterial;
        private readonly List<TMP_SubMeshUI> nameSubMeshes=new();
        private float highlightTime;
        private Canvas renderCanvas;
        private static readonly int SweepPosition=Shader.PropertyToID("_SweepPosition");
        private static readonly int WorldToSweep=Shader.PropertyToID("_WorldToSweep");
        private static readonly int WorldToPortraitMask=Shader.PropertyToID("_WorldToPortraitMask");
        private static readonly int PortraitMaskRect=Shader.PropertyToID("_PortraitMaskRect");

        protected override void InitListeners()
        {
            changed=ModelWrapper.CreateVariableDirtyListener<int>(EControllerLifeCycle.Show,_=>TryStart());
            invalid=ModelWrapper.CreateVariableInvalidListener(EControllerLifeCycle.Show,Unbind);
        }
        protected override void OnCrownInit()
        {
            // Each pooled page owns its materials for its entire lifetime.
            brushMaterial=new Material(m_View.Brush.material);
            borderMaterial=new Material(m_View.PlayerColor.material);
            portraitMaterial=new Material(m_View.Portrait.material);
            nameMaterial=new Material(m_View.PlayerName.fontSharedMaterial);
            m_View.Brush.material=brushMaterial;m_View.PlayerColor.material=borderMaterial;
            m_View.Portrait.material=portraitMaterial;
            m_View.PlayerName.fontSharedMaterial=nameMaterial;
            m_View.Animation.OnPlayingFinishes=Finish;
            m_View.Content.SetActive(false);
        }
        protected override void OnCrownShow()=>BindBattle();
        protected override void OnCrownUpdate(float deltaTime)
        {
            if(!IsShown())return;
            BindBattle();
            if(playing && (battle?.State==null || battle.State.Winner!=-2 ||
                battle.State.CurrentPlayer!=player || battle.State.Armies[player].Info.OwnTurn!=ownTurn))Finish();
            TryStart();
            if(playing)
            {
                highlightTime+=deltaTime;
                UpdateHighlight();
            }
        }
        private void BindBattle()
        {
            var current=EcsApi.GetSingletonRawComponent<CrownBattleComponent>();
            if(current==battle)return;
            Unbind();battle=current;
            changed.RebindTarget(battle?.Changed);invalid.RebindTarget(battle?.Changed);
        }
        private void TryStart()
        {
            if(!IsShown() || playing || battle?.State==null || !battle.TurnBannerPending ||
                (battle.State.Phase!=CrownPhase.Ready && battle.State.Phase!=CrownPhase.Presenting) || battle.UiBlockers>0 ||
                HighLevelWarGameEngine.Instance!=null && !HighLevelWarGameEngine.Instance.StageGroupReady)return;
            var state=battle.State;player=state.CurrentPlayer;ownTurn=state.Armies[player].Info.OwnTurn;
            var identity=state.Armies[player].Info.Identity;
            if(identity==null)throw new System.InvalidOperationException("Battle player identity is missing: "+player);
            // A quiet navy body with a restrained player-color rim over the identity.
            m_View.PlayerColor.color=Color.Lerp(BannerInk,CrownPlayerColors.Color(identity.ColorRgb),.65f);
            m_View.Portrait.sprite=string.IsNullOrEmpty(identity.PortraitKey)?null:ResourceApi.LoadSprite(identity.PortraitKey);
            m_View.Portrait.color=m_View.Portrait.sprite==null?Color.black:Color.white;
            m_View.PlayerName.text=identity.Name;
            transform.SetAsLastSibling();
            m_View.Content.SetActive(true);playing=true;battle.UiBlockers++;battle.TurnBannerUiBlockers++;
            // Extend the authored brush to the actual viewport without moving the identity.
            float width=Mathf.Max(((RectTransform)m_View.transform).rect.width,1920);
            m_View.Banner.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width+320);
            m_View.Animation.Continue();m_View.Animation.Play();
            m_View.PlayerName.ForceMeshUpdate();
            m_View.PlayerName.GetComponentsInChildren(true,nameSubMeshes);
            highlightTime=0;UpdateHighlight();
            battle.Changed.SetValue(battle.Changed.Value+1);
        }
        private static readonly Color BannerInk=new Color(.055f,.09f,.14f);
        private void UpdateHighlight()
        {
            // Start halfway through fade-in and finish before fade-out, without extending the timeline.
            // World-to-local mapping also keeps the band continuous across batched UI meshes.
            float progress=Mathf.InverseLerp(.10f,.75f,highlightTime/m_View.Fade.Duration);
            var portrait=m_View.Portrait.rectTransform;var name=m_View.PlayerName.rectTransform;
            float position=Mathf.Lerp(portrait.localPosition.x+portrait.rect.xMin-120,
                name.localPosition.x+name.rect.xMax+120,progress);
            // Screen-space overlay UI batches in root-Canvas coordinates, as on the board.
            // The page is initialized before the framework attaches it to its Canvas.
            if(renderCanvas==null)
            {
                var parent=m_View.GetComponentInParent<Canvas>();
                if(parent!=null)renderCanvas=parent.rootCanvas;
            }
            var renderToWorld=renderCanvas!=null && renderCanvas.renderMode==RenderMode.ScreenSpaceOverlay?
                renderCanvas.transform.localToWorldMatrix:Matrix4x4.identity;
            var matrix=m_View.IdentityRoot.worldToLocalMatrix*renderToWorld;
            void Apply(Material material)
            {
                if(material==null)return;
                material.SetFloat(SweepPosition,position);material.SetMatrix(WorldToSweep,matrix);
            }
            Apply(brushMaterial);Apply(borderMaterial);Apply(portraitMaterial);Apply(nameMaterial);
            Apply(m_View.Portrait.materialForRendering);Apply(m_View.PlayerName.materialForRendering);
            var maskRect=(RectTransform)m_View.PortraitMask.transform;
            var clipRect=maskRect.rect;
            var clipBounds=new Vector4(clipRect.x,clipRect.y,clipRect.width,clipRect.height);
            var clipMatrix=maskRect.worldToLocalMatrix*renderToWorld;
            void ApplyPortraitClip(Material material)
            {
                material.SetMatrix(WorldToPortraitMask,clipMatrix);
                material.SetVector(PortraitMaskRect,clipBounds);
            }
            ApplyPortraitClip(portraitMaterial);ApplyPortraitClip(m_View.Portrait.materialForRendering);
            // TMP creates atlas/fallback materials when a name needs another atlas or font.
            foreach(var mesh in nameSubMeshes)if(mesh!=null)Apply(mesh.materialForRendering);
        }
        private void Finish()
        {
            if(playing)
            {
                playing=false;
                if(battle?.State!=null)
                {
                    battle.AnnouncedTurnPlayer=player;battle.AnnouncedOwnTurn=ownTurn;
                    battle.UiBlockers=Mathf.Max(0,battle.UiBlockers-1);
                    battle.TurnBannerUiBlockers=Mathf.Max(0,battle.TurnBannerUiBlockers-1);
                    battle.AiThinkSeconds=0;
                }
                m_View.Animation.Stop();m_View.Content.SetActive(false);
                highlightTime=0;UpdateHighlight();
                if(battle?.State!=null)battle.Changed.SetValue(battle.Changed.Value+1);
            }
        }
        private void Unbind()
        {
            changed.RebindTarget(null);invalid.RebindTarget(null);Finish();
            if(battle?.State!=null)
            {
                // Hiding the page also cancels an intro still waiting for loading or another modal.
                battle.AnnouncedTurnPlayer=battle.State.CurrentPlayer;
                battle.AnnouncedOwnTurn=battle.State.Armies[battle.State.CurrentPlayer].Info.OwnTurn;
            }
            battle=null;renderCanvas=null;
        }
        protected override void OnUiHide()=>Unbind();
        protected override void OnUiClose()=>Unbind();
        protected override void OnCrownDestroy()
        {
            Unbind();m_View.Animation.OnPlayingFinishes=null;
            m_View.Brush.material=null;m_View.PlayerColor.material=null;
            m_View.Portrait.material=null;m_View.PlayerName.fontSharedMaterial=null;
            void Release(Material material)
            {
                if(material==null)return;
                if(Application.isPlaying)Object.Destroy(material);else Object.DestroyImmediate(material);
            }
            Release(brushMaterial);Release(borderMaterial);Release(portraitMaterial);Release(nameMaterial);
            renderCanvas=null;
            nameSubMeshes.Clear();
        }
    }
}
