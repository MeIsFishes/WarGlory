using System;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public static class CrownHeroUpgradeLayout
    {
        public static Vector2Int Cell(string[] ids,int index)
        {
            if(!HasConfiguredRows(ids))
                return new Vector2Int(index%CrownHeroUpgradeChoiceView.Columns,index/CrownHeroUpgradeChoiceView.Columns);
            return ConfiguredCell(ids,index);
        }

        private static Vector2Int ConfiguredCell(string[] ids,int index)
        {
            int row=DataApi.GetData<CrownHeroUpgradeCsvData>(ids[index]).Row;
            int column=0;
            for(int i=0;i<index;i++)
                if(DataApi.GetData<CrownHeroUpgradeCsvData>(ids[i]).Row==row)column++;
            return new Vector2Int(column,row);
        }
        public static Vector2Int Size(string[] ids)
        {
            if(!HasConfiguredRows(ids))
            {
                int columns=CrownHeroUpgradeChoiceView.Columns;
                int rows=(ids.Length+columns-1)/columns;
                return new Vector2Int(Mathf.Clamp(ids.Length,1,columns),Mathf.Max(1,rows));
            }

            var size=Vector2Int.one;
            for(int i=0;i<ids.Length;i++)
            {
                var cell=ConfiguredCell(ids,i);
                size.x=Mathf.Max(size.x,cell.x+1);
                size.y=Mathf.Max(size.y,cell.y+1);
            }
            return size;
        }

        private static bool HasConfiguredRows(string[] ids)=>
            Array.Exists(ids,static id=>DataApi.GetData<CrownHeroUpgradeCsvData>(id).Row>0);
    }
}
