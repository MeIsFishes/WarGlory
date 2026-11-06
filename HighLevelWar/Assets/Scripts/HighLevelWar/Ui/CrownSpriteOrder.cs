namespace HighLevelWar
{
    // Keep the full cell depth range on either side of the forest, within signed 16-bit sorting orders.
    public static class CrownSpriteOrder
    {
        public const int BuildingBase=-17000,Forest=0;
        public const int Terrain=-30000,Grid=-29000,Ground=-28000,Ghost=17000,Fog=18000,Effects=20000,Foreground=25000,Projectile=30000;
    }
}
