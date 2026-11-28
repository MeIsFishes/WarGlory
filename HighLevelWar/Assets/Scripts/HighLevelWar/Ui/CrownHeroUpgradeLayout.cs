using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public static class CrownHeroUpgradeLayout
    {
        public static Vector2Int Cell(string[] ids,int index)
        {
            int row=DataApi.GetData<CrownHeroUpgradeCsvData>(ids[index]).Row;
            int column=0;
            for(int i=0;i<index;i++)
                if(DataApi.GetData<CrownHeroUpgradeCsvData>(ids[i]).Row==row)column++;
            return new Vector2Int(column,row);
        }
        public static Vector2Int Size(string[] ids)
        {
            var size=Vector2Int.one;
            for(int i=0;i<ids.Length;i++){var cell=Cell(ids,i);size.x=Mathf.Max(size.x,cell.x+1);size.y=Mathf.Max(size.y,cell.y+1);}
            return size;
        }
    }
}
