namespace HighLevelWar
{
    /// <summary>Stable, bounded tie variation, independent from combat RandomState.</summary>
    public static class CrownAiVariation
    {
        public static float Command(CrownBattleState s,CrownAction action)
        {
            uint value=s.InitialSeed;
            Mix((uint)action.Player);Mix((uint)s.Armies[action.Player].Info.OwnTurn);Mix((uint)action.Unit);
            Mix((uint)action.Kind);Mix((uint)action.Target);Mix((uint)action.Destination.X);Mix((uint)action.Destination.Y);
            if(action.AttackId!=null)foreach(char c in action.AttackId)Mix(c);
            // A maximum score difference of two can be reversed, never task priority.
            return (value%2001)/1000f-1f;
            void Mix(uint next){value=unchecked((value^next)*16777619u);value^=value>>13;}
        }
    }
}
