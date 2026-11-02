using System;
using BbxCommon;

namespace HighLevelWar
{
    public enum ECrownSquadMission { Defend, Assault, Capture, RaidRanged, Medical }
    public enum ECrownAssemblyPolicy { Rally, ImmediateWhenFull }
    [Flags]
    public enum ECrownSquadMemberRole { None=0,Tank=1,Assault=2,Ranged=4,Healer=8,Support=16 }
    public sealed class CrownAiSquadData
    {
        public string Id,RoleId;
        public bool Enabled=true,NeutralOnly;
        public System.Collections.Generic.Dictionary<string,int> Base,Optional;
        public string BehaviorTask,CommandTask,DecisionTask;
        public int UnlockTier,Priority,RallyRadius,CohesionRadius;
        public double ScoreBias;
        public ECrownSquadMission Mission;
        public ECrownAssemblyPolicy AssemblyPolicy;
        public bool AvoidCombat;
        public void Initialize(string roleId)
        {
            RoleId=roleId;
            if(string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(RoleId) || string.IsNullOrWhiteSpace(BehaviorTask) || string.IsNullOrWhiteSpace(CommandTask) || string.IsNullOrWhiteSpace(DecisionTask) ||
                Base==null || Base.Count==0 || Optional==null || UnlockTier<1 || UnlockTier>3 || RallyRadius<1 || RallyRadius>5 || CohesionRadius<1 || CohesionRadius>8 ||
                Priority<1 || Priority>=100 || !double.IsFinite(ScoreBias) || !Enum.IsDefined(typeof(ECrownSquadMission),Mission) || !Enum.IsDefined(typeof(ECrownAssemblyPolicy),AssemblyPolicy))
                throw new ArgumentException("Invalid position formation: "+Id);
            int total=0;
            foreach(var slots in new[]{Base,Optional})foreach(var slot in slots)
            {
                if(string.IsNullOrWhiteSpace(slot.Key) || slot.Value<1 || slot.Value>32)throw new ArgumentException("Invalid position quantity: "+Id);
                total+=slot.Value;
            }
            if(total>32)throw new ArgumentException("Formation exceeds 32 positions: "+Id);
        }
    }
}
