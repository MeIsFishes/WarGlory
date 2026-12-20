using System;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public sealed partial class CrownUnitController
    {
        // The normal drawing owns the current action, its launch point and its echo.
        // Extra drawings remain in model order and never inherit the attack offset.
        private struct ModuleIdle
        {
            public int Frame;
            public float Remaining;
        }
        private ModuleIdle[] m_Idles=Array.Empty<ModuleIdle>();
        private CrownUnitModelCsvData m_ModuleModel;
        private const int LegacyCombinedPose=-2;
        private int m_AttackingModule=-1;
        private bool m_DrawingModules;
        private Vector2 SharedMotion=>m_AttackingModule<0?motion:Vector2.zero;

        private void BindModules(string modelId,bool changed)
        {
            var model=string.IsNullOrEmpty(modelId)?null:DataApi.GetData<CrownUnitModelCsvData>(modelId);
            if(model?.Modules.Length==0)model=null;
            if(model==m_ModuleModel && !changed)return;
            if(m_ModuleModel!=null)ClearModules();
            if(model==null)return;
            m_ModuleModel=model;
            if(m_Idles.Length<model.Modules.Length)m_Idles=new ModuleIdle[model.Modules.Length];
            Array.Clear(m_Idles,0,m_Idles.Length);
            m_View.Modules.ModifyCount<CrownUnitModuleController>(model.Modules.Length-1);
        }

        private void ClearModules()
        {
            if(m_ModuleModel==null)return;
            m_View.Modules.ClearItems();
            m_ModuleModel=null;m_DrawingModules=false;m_AttackingModule=-1;
            motion=Vector2.zero;
        }

        private bool TickModuleIdles(float delta)
        {
            if(m_ModuleModel==null || breathingRuntime==null)return false;
            bool changed=false;
            var interval=breathingClip.IdleFrameInterval;
            for(int i=0;i<m_ModuleModel.Modules.Length;i++)
            {
                ref var idle=ref m_Idles[i];
                if(idle.Remaining<=0)idle.Remaining=NextInterval();
                if(i==m_AttackingModule || ResponseSprite(i)!=null)continue;
                idle.Remaining-=Mathf.Max(0,delta);
                while(idle.Remaining<=0)
                {
                    idle.Frame=(idle.Frame+1)%breathingRuntime.FrameCount;
                    idle.Remaining+=NextInterval();changed=true;
                }
            }
            return changed;
            float NextInterval()=>Mathf.Max(.01f,Mathf.Lerp(interval.x,interval.y,(float)breathingRandom.NextDouble()));
        }

        private string ResponseSprite(int index)
        {
            if(m_AttackingModule<0)return null;
            var modules=m_ModuleModel.Modules;
            return modules[index].RespondTo==modules[m_AttackingModule].Id?modules[index].ResponseSprite:null;
        }

        private Sprite ModuleSprite(int index,FrameAnimationFrame pose)
        {
            var key=ResponseSprite(index)??m_ModuleModel.Modules[index].SpriteKey(pose.SpriteKey);
            if(!ResourceApi.TryGetPreparedAnimationSprite(key,out var sprite))
                throw new InvalidOperationException("Unprepared module frame: "+key);
            return sprite;
        }

        private FrameAnimationFrame ModuleIdleFrame(int index)
            =>breathingRuntime.Sequence.Frames[m_Idles[index].Frame%breathingRuntime.FrameCount];

        public void PoseMovement(Sprite sprite,FrameAnimationFrame frame,bool left,CrownAnimationData clip,float seconds)
            =>Pose(sprite,frame,left,-1,clip,seconds);

        private void DrawOtherModules(FrameAnimationFrame common,CrownAnimationData walk=null,float seconds=0)
        {
            int main=Math.Max(0,m_AttackingModule);
            for(int i=0,item=0;i<m_ModuleModel.Modules.Length;i++)
            {
                if(i==main)continue;
                var drawing=m_View.Modules.GetItem<CrownUnitModuleController>(item++);
                var pose=common??ModuleIdleFrame(i);
                if(walk!=null)
                {
                    // Stagger each gait on the continuous route clock, including across cell boundaries.
                    float phase=walk.Duration*i/m_ModuleModel.Modules.Length;
                    int step=CrownAnimationRules.MovementFrameAt(walk,seconds+phase);
                    pose=walk.Frames[step%walk.Frames.Length];
                }
                var sprite=ModuleSprite(i,pose);
                drawing.SetFrame(sprite,playerColor,dimmed,m_AttackingModule>=0?1:2+i,m_View.OcclusionLayer);
            }
        }

        private void SyncModules()
        {
            if(m_ModuleModel==null)return;
            for(int i=0;i<m_ModuleModel.Modules.Length-1;i++)
                m_View.Modules.GetItem<CrownUnitModuleController>(i).Sync(m_View,m_AttackingModule<0?Vector2.zero:motion,
                    m_DrawingModules && !Morphing);
        }

        private void CombinedFormFrame()
        {
            if(!m_DrawingModules || breathingRuntime==null)return;
            m_DrawingModules=false;m_AttackingModule=-1;
            animationImages.Bind(m_View.Unit,breathingRuntime.SpriteAt(m_Idles[0].Frame));
            idlePoseDirty=true;
            SyncModules();
        }

        public void PresentAction(Sprite sprite,FrameAnimationFrame frame,bool left,CrownActionPoseSample sample,
            CrownUnitState actor,CrownUnitState target)
        {
            var hit=sample.Event;
            int source=LegacyCombinedPose;
            if(m_ModuleModel!=null && hit.ActorModelId==m_ModuleModel.Id)
                for(int i=0;i<m_ModuleModel.Modules.Length;i++)
                    if(m_ModuleModel.Modules[i].Id==hit.ActorModuleId){source=i;break;}
            if(source>=0 && sample.Clip.Kind==CrownAnimationKind.Idle)
            {
                motion=Vector2.zero;
                Pose(sprite,frame,left);
                ClearPoseEcho();
                return;
            }
            Pose(sprite,frame,left,source);
            var style=sample.Style;
            float time=sample.MotionTime;
            if(source>=0 && style.Motion.Enabled)
            {
                // Sample the authored motion back to its start before handing off to the next member.
                var move=style.Motion;
                float duration=move.Duration;
                float peak=duration*.5f;
                if(target!=null)move.Direction=ECrownAnimationDirection.TowardInteraction;
                if((hit.HitPresentation&CrownHitPresentationOptions.Pounce)!=0 && target!=null)
                {
                    var from=CrownBoardRules.Footprint(actor).Center;
                    var to=CrownBoardRules.Footprint(target).Center;
                    move.ToDistance+=Mathf.Max(0,Vector2.Distance(from,to)-1);
                    peak=CrownFollowUpRules.PounceSeconds;
                    duration=Mathf.Max(peak*2,sample.Clip.Duration);
                }
                float elapsed=time-move.Delay;
                float progress=elapsed<=peak?Mathf.Clamp01(elapsed/peak):1-Mathf.InverseLerp(peak,duration,elapsed);
                time=move.Delay+move.Duration*progress;
                style.Motion=move;
            }
            Present(style,sample.Seconds,actor,target,time);
        }
    }
}
