using System;
using BbxCommon.Ui;
using TMPro;
using UnityEngine;

namespace HighLevelWar
{
    internal sealed class CrownTextSizing
    {
        private readonly TextMeshProUGUI[] texts;
        private readonly float[] original;
        private bool applied;
        public CrownTextSizing(UiViewBase view)
        {
            texts=view.GetComponentsInChildren<TextMeshProUGUI>(true);original=new float[texts.Length];
            for(int i=0;i<texts.Length;i++)original[i]=texts[i].fontSize;
        }
        public bool Apply(Func<TextMeshProUGUI,float,float> baseSize=null)
        {
            if(applied)return false;
            applied=true;
            for(int i=0;i<texts.Length;i++)if(texts[i]!=null)
                texts[i].fontSize=(baseSize==null?original[i]:baseSize(texts[i],original[i]));
            return true;
        }
    }
    // A controller extension, not a second UI lifecycle or a component on a View.
    public abstract class CrownUiControllerBase<TView> : UiControllerBase<TView> where TView : UiViewBase
    {
        private CrownTextSizing typography;
        private Func<TextMeshProUGUI,float,float> baseSize;
        private UiLocText[] localizedLabels;

        protected sealed override void OnUiInit()
        {
            OnCrownInit();
            typography=new CrownTextSizing(m_View);baseSize=TypographyBaseSize;
            localizedLabels=m_View.GetComponentsInChildren<UiLocText>(true);
        }
        protected sealed override void OnUiShow(){RefreshLocalizedLabels();ApplyTypography();OnCrownShow();}
        protected void RefreshLocalizedLabels()
        {
            if(localizedLabels!=null)foreach(var label in localizedLabels)
                if(label!=null && !string.IsNullOrEmpty(label.LocKey))label.SetLocText(label.LocKey);
        }
        protected sealed override void OnUiUpdate(float deltaTime){OnCrownUpdate(deltaTime);}
        protected sealed override void OnUiDestroy()
        {
            OnCrownDestroy();typography=null;baseSize=null;
        }
        private void ApplyTypography()
        {
            if(typography!=null && typography.Apply(baseSize))OnTypographyChanged();
        }
        protected virtual float TypographyBaseSize(TextMeshProUGUI text,float original)=>original;
        protected virtual void OnTypographyChanged(){}
        protected virtual void OnCrownInit(){}
        protected virtual void OnCrownShow(){}
        protected virtual void OnCrownUpdate(float deltaTime){}
        protected virtual void OnCrownDestroy(){}
    }
}
