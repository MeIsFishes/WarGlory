namespace HighLevelWar
{
    // All world subjects share cell depth. Interaction foreground remains independent.
    public static class CrownSpriteOrder
    {
        public const int BuildingBase=-17000,Forest=0;
        public const int SettlementShadow=-29801,ForestShadow=-29799,UnitShadow=-29798;
        public const int Terrain=-30000,AuthoredTerrain=-29999,Grid=-29000,Ground=-28000,Ghost=17000,Effects=20000,Foreground=25000,Projectile=30000;
        public const int Range=31000,SettlementMarkers=31999,Status=32000,CellHint=32600;
        internal const int UnitStencilBit=64,BuildingStencilBit=128;
        // Within each row, all tree crowns draw before any unit; both retain their column order.
        public static int ForestCell(int x,int y,int width)=>Cell(-1,y,width)+1+x;
        public static int UnitCell(int x,int y,int width)=>ForestCell(x,y,width)+width;
        public static int Cell(int x,int y,int width)=>BuildingBase+2*(y*(width+1)+x+1);
    }
}
