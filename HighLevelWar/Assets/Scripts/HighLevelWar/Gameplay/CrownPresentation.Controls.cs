namespace HighLevelWar
{
    public static partial class CrownPresentation
    {
        public static bool Skip(CrownBattleComponent component)
        {
            if(component?.State?.Phase!=CrownPhase.Presenting || component.PresentationModalBlocked)return false;
            Tick(component,0,1,true);
            return true;
        }
    }
}
