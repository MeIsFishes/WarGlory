using System;
using System.Collections;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    /// <summary>Pooled query-local army cost overlay. Static navigation layers are borrowed, never edited.</summary>
    public sealed class CrownMarchRouteCosts : PooledObject,IReadOnlyList<int>
    {
        private int[] pollution=Array.Empty<int>(),query=Array.Empty<int>();
        private bool[] shared=Array.Empty<bool>();
        private long[] integral=Array.Empty<long>();
        private IReadOnlyList<int> basis;
        private int width,height,count,radius,amount;
        private bool averaged,gradient,hasPollution;
        public int Count=>count;
        public int this[int index]{get{if((uint)index>=(uint)count)throw new ArgumentOutOfRangeException(nameof(index));return query[index];}}
        public int MinimumStepCost=>averaged?9:1;
        public void Initialize(CrownBattleState state,CrownBuildingDefinition source,CrownBuildingDefinition target,CrownAiFrontPolicyData policy)
        {
            var map=CrownBoardRules.Map(state);width=map.Width;height=map.Height;count=width*height;
            averaged=policy.UseArmyAverageCosts;gradient=policy.GradientPollution;radius=policy.PollutionRadius;amount=policy.PollutionCost;
            if(radius<0 || amount<0)throw new ArgumentOutOfRangeException(nameof(policy));
            var nav=CrownNavigationCache.For(state);
            basis=averaged?nav.ArmyCosts9(policy.ArmyBlockedCostMultiplier):nav.FootCosts;
            if(pollution.Length<count){pollution=new int[count];query=new int[count];shared=new bool[count];}
            Array.Clear(pollution,0,count);
            hasPollution=false;
            for(int i=0;i<count;i++)
            {
                var footprint=new CrownUnitFootprint(new CrownCell(i%width,i/width));
                shared[i]=CrownFrontTopology.Gap(footprint,source)<=policy.EndpointSharedRadius || CrownFrontTopology.Gap(footprint,target)<=policy.EndpointSharedRadius;
            }
            Rebuild();
        }
        public bool IsShared(CrownCell cell)=>shared[cell.Y*width+cell.X];
        public int RawPollution(CrownCell cell)=>pollution[cell.Y*width+cell.X];
        public void AddRoute(IReadOnlyList<CrownCell> path)
        {
            if(amount==0 || path.Count==0)return;
            for(int sample=0;sample<path.Count;sample++)
            {
                var cell=path[sample];
                for(int y=(int)Math.Max(0,(long)cell.Y-radius);y<=Math.Min(height-1L,(long)cell.Y+radius);y++)
                for(int x=(int)Math.Max(0,(long)cell.X-radius);x<=Math.Min(width-1L,(long)cell.X+radius);x++)
                {
                    int distance=Math.Abs(x-cell.X)+Math.Abs(y-cell.Y),index=y*width+x;
                    if(distance>radius || shared[index])continue;
                    long extra=(long)amount*(gradient?radius+1L-distance:1);
                    pollution[index]=(int)Math.Min(int.MaxValue,pollution[index]+extra);
                    hasPollution=true;
                }
            }
            Rebuild();
        }
        private void Rebuild()
        {
            int stride=width+1;
            if(averaged && hasPollution)
            {
                int size=stride*(height+1);if(integral.Length<size)integral=new long[size];
                Array.Clear(integral,0,size);
                for(int y=0;y<height;y++)
                {
                    long row=0;
                    for(int x=0;x<width;x++){row+=pollution[y*width+x];integral[(y+1)*stride+x+1]=integral[y*stride+x+1]+row;}
                }
            }
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
            {
                int index=y*width+x;if(basis[index]<0){query[index]=-1;continue;}
                long extra=0;
                if(hasPollution && !shared[index])
                {
                    if(!averaged)extra=pollution[index];
                    else
                    {
                        int left=Math.Max(0,x-1),right=Math.Min(width,x+2),top=Math.Max(0,y-1),bottom=Math.Min(height,y+2);
                        extra=integral[bottom*stride+right]-integral[top*stride+right]-integral[bottom*stride+left]+integral[top*stride+left];
                    }
                }
                query[index]=(int)Math.Min(int.MaxValue,basis[index]+extra);
            }
        }
        public long PathCost9(IReadOnlyList<CrownCell> path,bool polluted)
        {
            if(path==null)return long.MaxValue;long sum=0;
            for(int i=1;i<path.Count;i++){int index=path[i].Y*width+path[i].X;int value=polluted?query[index]:basis[index];if(value<0)return long.MaxValue;sum+=value;}
            return averaged?sum:sum*9;
        }
        public long RawPollutionCost(IReadOnlyList<CrownCell> path)
        {long sum=0;for(int i=1;i<path.Count;i++)sum+=RawPollution(path[i]);return sum;}
        public IEnumerator<int> GetEnumerator(){for(int i=0;i<count;i++)yield return query[i];}
        IEnumerator IEnumerable.GetEnumerator()=>GetEnumerator();
        protected override void OnCollect(){basis=null;width=height=count=radius=amount=0;averaged=gradient=hasPollution=false;}
    }
}
