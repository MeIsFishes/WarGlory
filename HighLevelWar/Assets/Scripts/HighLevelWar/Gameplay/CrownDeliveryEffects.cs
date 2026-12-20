using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    // Values select painted props and effect palettes in Crown_MarketDelivery.shader.
    public enum CrownDelivery { None, Stall, Apple, Banana, HealPotion, PowerPotion, FatiguePotion }

    [Flags]
    public enum CrownPotionStock { None=0, Power=1, Heal=2, Fatigue=4, All=Power|Heal|Fatigue }

    public static class CrownDeliveryEffects
    {
        public readonly struct Layer
        {
            public readonly Vector2 Position, Size;
            public readonly Vector4 Playback;
            public readonly bool Ground;
            public Layer(Vector2 point,Vector2 size,int mode,CrownDelivery item,float age,float spin=0,bool ground=false)
            {
                Position=point;Size=size;Ground=ground;
                Playback=new Vector4(mode,(int)item,age,spin);
            }
        }

        internal static CrownDelivery Read(TaskContextBase context,string key)
        {
            string name=CrownTaskInputs.Text(context,key);
            if(name.Length==0)return CrownDelivery.None;
            return (CrownDelivery)Enum.Parse(typeof(CrownDelivery),name);
        }
        public static bool IsPotion(CrownDelivery item)=>item is CrownDelivery.HealPotion or CrownDelivery.PowerPotion or CrownDelivery.FatiguePotion;
        public static float ImpactAt(CrownDelivery item)=>item==CrownDelivery.Stall?.42f:IsPotion(item)?.54f:.44f;
        public static float Duration(CrownDelivery item)=>ImpactAt(item)+(IsPotion(item)?1.08f:.52f);

        public static CrownPotionStock Stock(CrownUnitState unit,int ownTurn)
        {
            var stock=CrownPotionStock.None;
            foreach(var skill in unit.Skills)
            {
                if(skill.ReadyOwnTurn>ownTurn)continue;
                stock|=DataApi.GetData<CrownSkillCsvData>(skill.Id)?.EffectBlackboard?.GetString("Delivery") switch
                {
                    nameof(CrownDelivery.PowerPotion)=>CrownPotionStock.Power,
                    nameof(CrownDelivery.HealPotion)=>CrownPotionStock.Heal,
                    nameof(CrownDelivery.FatiguePotion)=>CrownPotionStock.Fatigue,
                    _=>CrownPotionStock.None
                };
            }
            return stock;
        }

        private const float BottleSize=9.014f;
        private const float BottleSpacing=6.658f, BottleCenterY=5.84f;

        // All stall poses register the board and the feet at the same local heights.
        public static void AddStock(List<Layer> layers,Vector2 origin,bool left,CrownPotionStock stock)
        {
            float side=left?-1:1;
            var size=Vector2.one*BottleSize;
            if((stock&CrownPotionStock.Power)!=0)layers.Add(new Layer(origin+new Vector2(0,BottleCenterY),size,2,CrownDelivery.PowerPotion,0));
            if((stock&CrownPotionStock.Heal)!=0)layers.Add(new Layer(origin+new Vector2(BottleSpacing*side,BottleCenterY),size,2,CrownDelivery.HealPotion,0));
            if((stock&CrownPotionStock.Fatigue)!=0)layers.Add(new Layer(origin+new Vector2(2*BottleSpacing*side,BottleCenterY),size,2,CrownDelivery.FatiguePotion,0));
        }

        // Board coordinates, 48 units per cell. The caller owns and reuses the layer buffer.
        public static void Sample(List<Layer> layers,CrownDelivery item,float time,Vector2 start,Vector2 end,
            bool left,CrownMapDefinition map,CrownCell cell,CrownPotionStock stock=CrownPotionStock.All)
        {
            layers.Clear();
            if(item==CrownDelivery.None || time<0 || time>=Duration(item))return;
            float contact=ImpactAt(item),age=time-contact,t=Mathf.Clamp01(time/contact);
            float side=left?-1:1;
            if(item==CrownDelivery.Stall)
            {
                float fall=age<0?134*(1-t*t):3.2f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/.13f));
                // The falling table and the settled bottles share the idle pose origin.
                var origin=start+Vector2.up*fall;
                layers.Add(new Layer(origin+new Vector2(4.507f*side,-5.428f),new Vector2(44.558f,21.613f),0,item,time,side));
                AddStock(layers,origin,left,stock);
                if(age>=0)layers.Add(new Layer(end, new Vector2(104,58),1,item,age));
                return;
            }
            bool bottle=IsPotion(item);
            if(age<0)
            {
                float height=(bottle?52:30)+.13f*Mathf.Abs(end.x-start.x);
                for(int i=4;i>=0;i--)
                {
                    float u=t-i*.039f;
                    if(u<0)continue;
                    Vector2 point=Vector2.Lerp(start,end,u)+Vector2.up*(4*height*u*(1-u));
                    if(i==0)
                    {
                        float size=bottle?Mathf.SmoothStep(BottleSize,18,u/.18f):24;
                        float rotation=bottle?5.1f:Mathf.PI*(item==CrownDelivery.Apple?2.5f:3f);
                        layers.Add(new Layer(point,Vector2.one*size,2,item,u,side*u*rotation));
                    }
                    else
                    {
                        var tangent=end-start+Vector2.up*(4*height*(1-2*u));
                        layers.Add(new Layer(point,Vector2.one*20,3,item,1-i*.17f,Mathf.Atan2(tangent.y,tangent.x)));
                    }
                }
                return;
            }
            if(!bottle)
            {
                layers.Add(new Layer(end,Vector2.one*72,4,item,age/.52f));
                return;
            }
            layers.Add(new Layer(end,new Vector2(82,44),5,item,age,ground:true));
            if(age<.46f)layers.Add(new Layer(end,Vector2.one*80,6,item,age/.46f));
            for(int i=0;i<5;i++)
            {
                int x=i==1?-1:i==2?1:0,y=i==3?-1:i==4?1:0;
                if(map!=null && !map.InBounds(new CrownCell(cell.X+x,cell.Y+y)))continue;
                float u=(age-(i==0?0:.085f))/.995f;
                if(u<0 || u>=1)continue;
                var center=end+new Vector2(48*x,-48*y+6+38*u*(2-u));
                layers.Add(new Layer(center,Vector2.one*31,7,item,u));
            }
        }
    }
}
