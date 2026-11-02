namespace HighLevelWar
{
    /// <summary>Player identity and team relation are independent of faction and color.</summary>
    public static class CrownTeamRules
    {

        public static bool IsParticipant(CrownBattleState state,int player)
        {
            if(state==null)return false;
            
            return player>=0 && player<state.Armies.Length && state.Armies[player].Info.Control!=CrownPlayerControl.Closed;
        }

        public static bool IsAlive(CrownBattleState state,int player)
            =>IsParticipant(state,player) && !state.Armies[player].Info.Defeated;

        // Defeated members retain their team identity for observation and final results.
        public static bool SameTeam(CrownBattleState state,int first,int second)
            =>IsParticipant(state,first) && IsParticipant(state,second) && state.Armies[first].Info.Team==state.Armies[second].Info.Team;

        public static bool IsEnemy(CrownBattleState state,int first,int second)
        {
            if(first==second || first< -1 || second< -1)return false;
            if(first==-1)return IsParticipant(state,second);
            if(second==-1)return IsParticipant(state,first);
            return IsParticipant(state,first) && IsParticipant(state,second) && !SameTeam(state,first,second);
        }

        public static int WinnerTeam(CrownBattleState state)
            =>state.Winner>=0 && IsParticipant(state,state.Winner)?state.Armies[state.Winner].Info.Team:state.Winner;

        public static string RelationLabel(CrownBattleState state,int observer,int owner)
        {
            if(owner==-2)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0244");
            if(owner==-1)return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0352");
            if(!IsParticipant(state,owner))return BbxCommon.LocApi.GetLocText("CROWN_TEXT_0353");
            return (owner==observer?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0354"):SameTeam(state,observer,owner)?BbxCommon.LocApi.GetLocText("CROWN_TEXT_0355"):BbxCommon.LocApi.GetLocText("CROWN_TEXT_0356"))+
                BbxCommon.LocApi.GetLocText("CROWN_TEXT_0357")+(owner+1)+BbxCommon.LocApi.GetLocText("CROWN_TEXT_0358")+state.Armies[owner].Info.Team;
        }
    }
}
