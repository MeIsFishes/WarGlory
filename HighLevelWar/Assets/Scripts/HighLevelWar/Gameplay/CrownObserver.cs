namespace HighLevelWar
{
    public static class CrownObserver
    {
        public static bool IsLocal(CrownBattleState s,int player)
        {
            return player>=0 && player<s.Armies.Length && s.Armies[player].Info.Control==CrownPlayerControl.Local;
        }
        public static bool IsAi(CrownBattleState s,int player)
        {
            return player>=0 && player<s.Armies.Length && s.Armies[player].Info.Control==CrownPlayerControl.RoleAi;
        }
        public static int LocalCount(CrownBattleState s)
        {
            int count=0;foreach(var a in s.Armies)if(a.Info.Control==CrownPlayerControl.Local)count++;return count;
        }
        public static bool AgainstAi(CrownBattleState s)
        {
            foreach(var a in s.Armies)if(a.Info.Control==CrownPlayerControl.RoleAi)return true;return false;
        }
        public static int Player(CrownBattleState s)
        {
            // Spectators follow the incoming player as soon as the turn changes,
            // including that player's start-of-turn presentation. Each view still
            // controls which player's resources and private orders the UI displays.
            if(IsSpectating(s))return s.CurrentPlayer;
            int presented=s.Phase==CrownPhase.Presenting?s.PresentationPlayer:s.CurrentPlayer;
            if(IsLocal(s,presented))return presented;
            if(IsLocal(s,s.HumanPlayer))return s.HumanPlayer;
            for(int i=0;i<s.Armies.Length;i++)if(IsLocal(s,i))return i;
            throw new System.InvalidOperationException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0234"));
        }
        // The first local seat owns the toolbar throughout the match.
        public static int PanelPlayer(CrownBattleState state)
        {
            for(int player=0;player<state.Armies.Length;player++)
                if(IsLocal(state,player))return player;
            return state.CurrentPlayer;
        }
        public static bool CanOrderFromPanel(CrownBattleState state)=>
            CanControl(state) && PanelPlayer(state)==state.CurrentPlayer;
        public static bool IsSpectating(CrownBattleState s)=>LocalCount(s)==0;
        public static bool CanControl(CrownBattleState s)=>IsLocal(s,s.CurrentPlayer) && !s.Armies[s.CurrentPlayer].Info.Defeated;
    }
}
