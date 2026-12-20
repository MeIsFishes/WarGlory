using System;
using UnityEngine;
namespace HighLevelWar
{
    public enum CrownHotkey { Cancel,PanUp,PanDown,PanLeft,PanRight,NextUnit,Focus,EndTurn }
    public enum CrownBattleDisplayMode { Standard=0,HideUnitUi=1,HideUnitUiAndGrid=2 }
    [Serializable] public sealed class CrownPreferenceData
    {
        // Identity settings have no front-end controls yet; battle entry takes a snapshot.
        public string PlayerName,PlayerPortraitKey;
        public float Master=1,Music=.65f,Effects=.85f,PanSpeed=650,ZoomSpeed=1;
        public int Resolution=1;
        public bool Fullscreen=true,Shake=true,ReduceUiMotion;
        public float Flash=1;
        public CrownBattleDisplayMode BattleDisplayMode;
        public KeyCode[] Keys={KeyCode.Escape,KeyCode.W,KeyCode.S,KeyCode.A,KeyCode.D,KeyCode.Q,KeyCode.F,KeyCode.Space};
    }
    public static class CrownPreferences
    {
        private const string Storage="Crown.Preferences.v1";
        private static CrownPreferenceData current;
        public static CrownPreferenceData Current
        {
            get
            {
                if(current!=null)return current;
                try{current=JsonUtility.FromJson<CrownPreferenceData>(PlayerPrefs.GetString(Storage,""));}catch(ArgumentException){}
                if(current==null || current.Keys==null || current.Keys.Length<8)current=new CrownPreferenceData();
                if(current.Keys.Length>8)Array.Resize(ref current.Keys,8);
                Normalize(current);
                return current;
            }
        }
        public static bool Pressed(CrownHotkey action)=>BbxCommon.EcsApi.GetSingletonRawComponent<CrownFrontEndComponent>()?.HotkeyPressedFrame[(int)action]==Time.frameCount;
        public static bool Held(CrownHotkey action)=>BbxCommon.EcsApi.GetSingletonRawComponent<CrownFrontEndComponent>()?.HotkeyHeldFrame[(int)action]==Time.frameCount;
        internal static bool BattleDetailsHeld=>Application.isFocused && (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt));
        internal static void CycleBattleDisplayMode()
        {
            Current.BattleDisplayMode=Current.BattleDisplayMode switch
            {
                CrownBattleDisplayMode.Standard=>CrownBattleDisplayMode.HideUnitUi,
                CrownBattleDisplayMode.HideUnitUi=>CrownBattleDisplayMode.HideUnitUiAndGrid,
                _=>CrownBattleDisplayMode.Standard
            };
            Save();
        }
        public static void Normalize(CrownPreferenceData p)
        {
            p.Master=FiniteRange(p.Master,0,1,1);p.Music=FiniteRange(p.Music,0,1,.65f);p.Effects=FiniteRange(p.Effects,0,1,.85f);
            p.PanSpeed=FiniteRange(p.PanSpeed,350,1100,650);p.ZoomSpeed=FiniteRange(p.ZoomSpeed,.5f,2,1);
            p.Flash=FiniteRange(p.Flash,0,1,1);
            p.Resolution=Mathf.Clamp(p.Resolution,0,2);
            if(!Enum.IsDefined(typeof(CrownBattleDisplayMode),p.BattleDisplayMode))
                p.BattleDisplayMode=CrownBattleDisplayMode.Standard;
            var defaults=new CrownPreferenceData().Keys;
            if(p.Keys==null || p.Keys.Length!=defaults.Length){p.Keys=defaults;return;}
            for(int i=0;i<p.Keys.Length;i++)
                if(p.Keys[i]==KeyCode.None || p.Keys[i]>=KeyCode.Mouse0 || !Enum.IsDefined(typeof(KeyCode),p.Keys[i]) || Array.IndexOf(p.Keys,p.Keys[i])!=i){p.Keys=defaults;return;}
            // Tab is reserved for the battlefield display. Preserve all other legacy bindings.
            int tabIndex=Array.IndexOf(p.Keys,KeyCode.Tab);
            if(tabIndex<0)return;
            var replacement=defaults[tabIndex];
            if(Array.IndexOf(p.Keys,replacement)>=0)
            {
                replacement=KeyCode.Alpha0;
                while(Array.IndexOf(p.Keys,replacement)>=0)replacement++;
            }
            p.Keys[tabIndex]=replacement;
        }
        private static float FiniteRange(float value,float min,float max,float fallback)=>float.IsNaN(value)||float.IsInfinity(value)?fallback:Mathf.Clamp(value,min,max);
        public static void Save(){Normalize(Current);PlayerPrefs.SetString(Storage,JsonUtility.ToJson(Current));PlayerPrefs.Save();AudioListener.volume=Current.Master;}
        public static void Reset(bool preserveDisplay=false)
        {
            var previous=preserveDisplay?Current:null;current=new CrownPreferenceData();
            if(previous!=null){current.Resolution=previous.Resolution;current.Fullscreen=previous.Fullscreen;}
            Save();
        }
        public static void ApplyDisplay()
        {
            PreviewDisplay(Current.Resolution,Current.Fullscreen);Save();
        }
        // A candidate is not saved until the player confirms that it is usable.
        public static void PreviewDisplay(int resolution,bool fullscreen)
        {
            resolution=Mathf.Clamp(resolution,0,2);
            int width=resolution==0?1280:resolution==2?2560:1920;
            Screen.SetResolution(width,width*9/16,fullscreen);
        }
    }
    // A scoped registration owner for the framework hotkey API; input sampling remains in InputSystem.
    public sealed class CrownHotkeyBinding : IDisposable
    {
        private readonly CrownFrontEndComponent owner;
        private readonly KeyCode[] registeredKeys=new KeyCode[8];
        private readonly Action[] pressed=new Action[8],held=new Action[8];
        public CrownHotkeyBinding(CrownFrontEndComponent owner)
        {
            this.owner=owner;
            for(int i=0;i<registeredKeys.Length;i++)
            {
                int index=i;
                pressed[i]=()=>owner.HotkeyPressedFrame[index]=Time.frameCount;
                held[i]=()=>owner.HotkeyHeldFrame[index]=Time.frameCount;
            }
        }
        public void SyncBindings()
        {
            var keys=CrownPreferences.Current.Keys;
            for(int i=0;i<registeredKeys.Length;i++)
            {
                if(keys[i]==registeredKeys[i])continue;
                Unregister(i);
                registeredKeys[i]=keys[i];
                BbxCommon.InputApi.RegisterHotkey(pressed[i],BbxCommon.InputApi.EHotkeyType.Independent,(int)keys[i]);
                BbxCommon.InputApi.RegisterHotkey(held[i],BbxCommon.InputApi.EHotkeyType.IndependentAndEveryFrame,(int)keys[i]);
                owner.HotkeyPressedFrame[i]=owner.HotkeyHeldFrame[i]=-1;
            }
        }
        private void Unregister(int index)
        {
            if(registeredKeys[index]==KeyCode.None)return;
            BbxCommon.InputApi.UnregisterHotkey(pressed[index],BbxCommon.InputApi.EHotkeyType.Independent,(int)registeredKeys[index]);
            BbxCommon.InputApi.UnregisterHotkey(held[index],BbxCommon.InputApi.EHotkeyType.IndependentAndEveryFrame,(int)registeredKeys[index]);
            registeredKeys[index]=KeyCode.None;
        }
        public void Dispose()
        {
            for(int i=0;i<registeredKeys.Length;i++)Unregister(i);
        }
    }

}
