using System;
using System.Collections.Generic;
using BbxCommon;

namespace HighLevelWar
{
    public partial class CrownAiSystem
    {
        internal static int Softmax(IReadOnlyList<double> scores,double temperature,double minimum,ref uint random,double retention=.95)
        {
            if(double.IsNaN(temperature) || double.IsInfinity(temperature) || temperature<=0 || double.IsNaN(minimum) || double.IsInfinity(minimum))throw new ArgumentException("Invalid softmax policy");
            double max=double.NegativeInfinity;int last=-1;
            for(int i=0;i<scores.Count;i++)
            {
                if(double.IsNaN(scores[i]) || double.IsInfinity(scores[i]))throw new ArgumentException("Nonfinite candidate score");
                if(scores[i]>=minimum){max=Math.Max(max,scores[i]);last=i;}
            }
            if(last<0)return -1;
            var probabilities=SimplePool<List<double>>.Alloc();probabilities.Clear();
            var order=SimplePool<List<int>>.Alloc();order.Clear();
            try
            {
                double sum=0;
                for(int i=0;i<scores.Count;i++)
                {
                    double weight=scores[i]>=minimum?Math.Exp((scores[i]-max)/temperature):0;
                    probabilities.Add(weight);sum+=weight;if(weight>0)order.Add(i);
                }
                order.Sort((a,b)=>scores[a]==scores[b]?a.CompareTo(b):scores[b].CompareTo(scores[a]));
                if(!double.IsFinite(retention) || retention<=0 || retention>1)throw new ArgumentOutOfRangeException(nameof(retention));
                double retained=0;int count=0;
                while(count<order.Count && retained<sum*retention)retained+=probabilities[order[count++]];
                for(int i=count;i<order.Count;i++)probabilities[order[i]]=0;
                for(int i=0;i<count;i++)probabilities[order[i]]/=retained;
                random=unchecked(random*1664525u+1013904223u);double pick=((double)random+.5)/4294967296d;
                for(int i=0;i<probabilities.Count;i++){pick-=probabilities[i];if(pick<0)return i;}
                return order[count-1];
            }
            finally{order.Clear();order.CollectToPool();probabilities.Clear();probabilities.CollectToPool();}
        }
        private static int Distance(CrownUnitFootprint unit,CrownBuildingDefinition building)
        {
            int distance=unit.DistanceTo(building.Anchor);
            foreach(var cell in building.Members)distance=Math.Min(distance,unit.DistanceTo(cell));
            return distance;
        }
    }
    [TaskComment("已停用，仅用于读取旧图。使用角色的前线规划任务。")]
    [Obsolete("Use the role front operation PlanningTask")]
    public sealed class TaskOnceCrownMobilization : TaskOnceBase
    {
        public string PointScoreTask;
        public double Temperature,MinimumScore;
        public int MaximumAssemblyTurns,ObservationRadius;
        public enum EField { PointScoreTask,Temperature,MinimumScore,MaximumAssemblyTurns,ObservationRadius }
        protected override void RegisterFields()
        {
            RegisterField(EField.PointScoreTask,PointScoreTask,(f,c)=>PointScoreTask=ReadString(f,c));
            RegisterField(EField.Temperature,Temperature,(f,c)=>Temperature=ReadDouble(f,c));
            RegisterField(EField.MinimumScore,MinimumScore,(f,c)=>MinimumScore=ReadDouble(f,c));
            RegisterField(EField.MaximumAssemblyTurns,MaximumAssemblyTurns,(f,c)=>MaximumAssemblyTurns=ReadInt(f,c));
            RegisterField(EField.ObservationRadius,ObservationRadius,(f,c)=>ObservationRadius=ReadInt(f,c));
        }
        protected override EOnceState OnExecute()=>EOnceState.Failed;
    }
}
