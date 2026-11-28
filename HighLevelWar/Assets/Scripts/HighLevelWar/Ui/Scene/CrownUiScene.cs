using BbxCommon.Ui;
namespace HighLevelWar
{
    public enum CrownUiGroup { Board=0,Pages=1,Modal=2 }
    public sealed class CrownUiScene : UiSceneBase<CrownUiGroup>
    {
        public static int GetSortingOrder(CrownUiGroup group)=>-300+(int)group*100;

        protected override void OnSceneInit()
        {
            foreach(CrownUiGroup group in System.Enum.GetValues(typeof(CrownUiGroup)))
            {
                var canvas=UiGroupWrapper.CreateUiGroupRoot(group);
                canvas.sortingOrder=GetSortingOrder(group);
            }
        }
    }
}
