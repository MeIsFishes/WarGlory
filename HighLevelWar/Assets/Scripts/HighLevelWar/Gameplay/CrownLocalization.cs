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
            "区域创建" => "CROWN_AREA_CREATE",
            "区域注入" => "CROWN_AREA_INJECT",
            "区域爆炸" => "CROWN_AREA_BURST",
            "区域伤害" => "CROWN_AREA_DAMAGE",
            "区域治疗" => "CROWN_AREA_HEAL",
            "遭遇阻挡" => "CROWN_TEXT_0016",
            "移动" => "CROWN_TEXT_0018",
            "占领完成" => "CROWN_TEXT_0019",
            "占领进度" => "CROWN_TEXT_0020",
            "村庄中立" => "CROWN_TEXT_0021",
            "撤离" => "CROWN_TEXT_0023",
            "死亡" => "CROWN_TEXT_0060",
            "治疗" => "CROWN_TEXT_0061",
            "攻击" => "CROWN_TEXT_0112",
            "反击" => "CROWN_TEXT_0113",
            "散射" => "CROWN_TEXT_0114",
            "散射落空" => "CROWN_TEXT_0115",
            "开始研发" => "CROWN_TEXT_0116",
            "研发完成" => "CROWN_TEXT_0117",
            "炼金术" => "CROWN_TEXT_0118",
            "村庄庆典" => "CROWN_TEXT_0119",
            "主城升级" => "CROWN_TEXT_0120",
            "开始建造" => "CROWN_CONSTRUCTION_Started",
            "取消建造" => "CROWN_CONSTRUCTION_Cancelled",
            "建筑完成" => "CROWN_CONSTRUCTION_Completed",
            "建筑拆除" => "CROWN_CONSTRUCTION_Demolished",
            "指挥能力" => "CROWN_TEXT_0141",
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
