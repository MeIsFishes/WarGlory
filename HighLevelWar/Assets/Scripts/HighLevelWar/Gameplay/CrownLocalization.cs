using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    public static class CrownLocalization
    {
        private const string Preference="Crown.Language";
        private static readonly System.Text.RegularExpressions.Regex MessageToken=
            new System.Text.RegularExpressions.Regex(@"\[loc:(CROWN_[A-Za-z0-9_]+)\]",System.Text.RegularExpressions.RegexOptions.CultureInvariant);
        public static string Token(string key)=>"[loc:"+key+"]";
        public static string ResolveMessage(string message)=>string.IsNullOrEmpty(message)?message:
            MessageToken.Replace(message,match=>LocApi.GetLocText(match.Groups[1].Value));
        public static string EventName(string id) => LocApi.GetLocText(EventKey(id));
        public static string EventKey(string id) => id switch
        {
            CrownEventKind.AreaCreated => "CROWN_AREA_CREATE",
            CrownEventKind.AreaInjected => "CROWN_AREA_INJECT",
            CrownEventKind.AreaBurst => "CROWN_AREA_BURST",
            CrownEventKind.AreaDamage => "CROWN_AREA_DAMAGE",
            CrownEventKind.AreaHeal => "CROWN_AREA_HEAL",
            CrownEventKind.Blocked => "CROWN_TEXT_0016",
            CrownEventKind.Move => "CROWN_TEXT_0018",
            CrownEventKind.Captured => "CROWN_TEXT_0019",
            CrownEventKind.CaptureProgress => "CROWN_TEXT_0020",
            CrownEventKind.Neutralized => "CROWN_TEXT_0021",
            CrownEventKind.Depart => "CROWN_TEXT_0023",
            CrownEventKind.Death => "CROWN_TEXT_0060",
            CrownEventKind.Heal => "CROWN_TEXT_0061",
            CrownEventKind.Attack => "CROWN_TEXT_0112",
            CrownEventKind.Counter => "CROWN_TEXT_0113",
            CrownEventKind.Scatter => "CROWN_TEXT_0114",
            CrownEventKind.ScatterMiss => "CROWN_TEXT_0115",
            CrownEventKind.ResearchStarted => "CROWN_TEXT_0116",
            CrownEventKind.ResearchCompleted => "CROWN_TEXT_0117",
            CrownEventKind.Alchemy => "CROWN_TEXT_0118",
            CrownEventKind.Festival => "CROWN_TEXT_0119",
            CrownEventKind.CapitalUpgrade => "CROWN_TEXT_0120",
            CrownEventKind.BuildStarted => "CROWN_CONSTRUCTION_Started",
            CrownEventKind.BuildCancelled => "CROWN_CONSTRUCTION_Cancelled",
            CrownEventKind.BuildCompleted => "CROWN_CONSTRUCTION_Completed",
            CrownEventKind.Demolish => "CROWN_CONSTRUCTION_Demolished",
            CrownEventKind.Command => "CROWN_TEXT_0141",
            _ => id
        };
        public static void Initialize()
        {
            string language=PlayerPrefs.GetString(Preference,"zh_CN");
            SetLanguage(language=="en_US"?"en_US":"zh_CN",false);
        }
        public static void SetLanguage(string language,bool save=true)
        {
            if(language!="zh_CN" && language!="en_US")throw new System.ArgumentException("Unsupported language",nameof(language));
            LocApi.SetCurrentLanguage(language);
            if(save){PlayerPrefs.SetString(Preference,language);PlayerPrefs.Save();}
        }
    }
}
