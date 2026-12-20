using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private Material deliverySurface;
        private readonly List<CrownDeliveryEffects.Layer> deliveryLayers=new(7);

        private void RenderDelivery(CrownBattleEvent hit,CrownMapDefinition map,ref int count)
        {
            CrownUnitState actor=null;
            foreach(var unit in component.VisualUnits)
                if(unit.Id==hit.Actor){actor=unit;break;}
            var source=UnitDrawing(hit.Actor);
            if(actor==null || source==null)return;
            bool left=hit.ActorFacingLeft;
            Vector2 start=UnitPoint(actor,map),end=MapPoint(hit.Cell,map);
            if(hit.Delivery==CrownDelivery.Stall)
            {
                end=start+Vector2.down*20;
            }
            else if(CrownDeliveryEffects.IsPotion(hit.Delivery))
            {
                if(component.PresentationTime<CrownDeliveryEffects.ImpactAt(hit.Delivery))
                {
                    if(!component.Animations.PrepareCurrent(component,hit))return;
                    var clip=component.Animations.Event(component,hit.SubjectId,CrownBoardRules.UnitData(actor).VisualId,hit);
                    var pose=clip.Frames[0];
                    start=source.SpellFramePoint(Sprite(pose.SpriteKey),pose,left,clip);
                }
            }
            else
            {
                var receiver=UnitDrawing(hit.Target);
                if(receiver==null || !receiver.DewAnchors(out var head,out var foot))return;
                end=Vector2.Lerp(foot,head,.64f);
                if(source.DrawLayout is not { } vendor)return;
                // Fruit leaves the forward side of the idle pose, at the height of the hands.
                start=source.DrawPosition+vendor.RegisteredCenter(new Vector2(9.61f,0),end.x<start.x);
            }
            var stock=hit.Delivery==CrownDelivery.Stall?CurrentStock(actor):CrownPotionStock.None;
            CrownDeliveryEffects.Sample(deliveryLayers,hit.Delivery,component.PresentationTime,start,end,left,map,hit.Cell,stock);
            RenderDeliveryLayers(ref count);
        }

        private CrownPotionStock CurrentStock(CrownUnitState actor)
        {
            // The animation snapshot can predate the cooldown created by this throw.
            if(actualUnits.TryGetValue(actor.Id,out var live))actor=live;
            return CrownDeliveryEffects.Stock(actor,component.State.Armies[actor.Owner].Info.OwnTurn);
        }

        private void RenderPotionStock(CrownBattleEvent? current,ref int count)
        {
            foreach(var pair in unitDrawings)
            {
                var source=pair.Value;
                if(source.DrawLayout?.UnitId!="Werewolf_MarketVendor_Stall")continue;
                if(!drawnUnits.TryGetValue(pair.Key,out var actor))continue;
                if(current.HasValue && current.Value.Actor==actor.Id && current.Value.Delivery==CrownDelivery.Stall)continue;
                deliveryLayers.Clear();
                CrownDeliveryEffects.AddStock(deliveryLayers,source.DrawPosition,source.DrawFacingLeft,CurrentStock(actor));
                if(deliveryLayers.Count>0)RenderDeliveryLayers(ref count);
            }
        }

        private void RenderDeliveryLayers(ref int count)
        {
            if(deliverySurface==null)
                deliverySurface=Array.Find(ResourceApi.LoadNativeMaterials("Crown/Art/Effects/Market"),m=>m.name=="Crown_MarketSurface")
                    ??throw new InvalidOperationException("Missing Crown_MarketSurface");

            foreach(var layer in deliveryLayers)
                AreaItem(count++).Surface(deliverySurface,layer.Position,layer.Size,0,layer.Playback,layer.Ground);
        }
    }
}
