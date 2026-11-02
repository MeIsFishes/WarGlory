using BbxCommon.Ui;
namespace HighLevelWar
{
    public enum CrownUiGroup { Board=0,Pages=1,Modal=2 }
    public sealed class CrownUiScene : UiSceneBase<CrownUiGroup>
    {
        protected override void OnSceneInit()
        {
            foreach(CrownUiGroup group in System.Enum.GetValues(typeof(CrownUiGroup)))
            {
                var canvas=UiGroupWrapper.CreateUiGroupRoot(group);
                canvas.sortingOrder=-300+(int)group*100;
            }
        }
    }
}
