using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public sealed class CrownSettlementMenuView : UiViewBase
    {
        public RectTransform Panel;
        public CanvasGroup Visibility;
        public GameObject StageFields;
        public UiList Stages;
        public ScrollRect StageScroll, SimulationScroll;
        public TMP_InputField MaxRoutes, StageName, Description, Food, Gold, Mutex;
        public TextMeshProUGUI Title, Capacity, Empty, Links, VisualName, Problem, Simulation, Effects;
        public Image Model;
        public Button DeleteStage;
        public Button Simulate, ResetSimulation, Apply, Back, EditEffects;
        public override Type GetControllerType()=>typeof(CrownSettlementMenuController);
    }
}
