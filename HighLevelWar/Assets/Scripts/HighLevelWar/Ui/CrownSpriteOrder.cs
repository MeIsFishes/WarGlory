namespace HighLevelWar
{
    // All world subjects share cell depth. Interaction foreground remains independent.
    public static class CrownSpriteOrder
    {
        public const int BuildingBase=-17000,Forest=0;
        public const int Terrain=-30000,Grid=-29000,Ground=-28000,Ghost=17000,Fog=18000,Effects=20000,Foreground=25000,Projectile=30000;
        public const int Range=31000,Status=32000;
        public static int Cell(int x,int y,int width)=>BuildingBase+2*(y*(width+1)+x+1);
    }
}
