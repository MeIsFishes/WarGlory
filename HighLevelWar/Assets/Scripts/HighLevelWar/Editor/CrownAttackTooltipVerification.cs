using System;
using System.Collections.Generic;
using System.IO;
using BbxCommon;
using UnityEditor;

namespace HighLevelWar.Editor
{
    public static class CrownAttackTooltipVerification
    {
        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only");
            ResourceApi.Initialize();using var scope=new CrownVerificationDataScope();
            string language=LocApi.GetCurrentLanguage();var loader=LocApi.LoadCsvByNameFunction;int checks=0;
            var samples=new List<string>();
            void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);checks++;}
            try
            {
                if(LocApi.GetLanguageList().Count==0)new LocLanguageCsvData().ReadFromString("LocLanguageList",File.ReadAllText("Assets/Resources/Crown/Localization/LocLanguageList.csv"));
                LocApi.LoadCsvByNameFunction=ResourceApi.LoadLocKeyTable;LocApi.SetCurrentLanguage(null);
                foreach(string current in new[]{"zh_CN","en_US"})
                {
                    LocApi.SetCurrentLanguage(current);
                    foreach(var unit in DataApi.GetEnumerator<CrownUnitCsvData>())foreach(string id in unit.AttackIds)
                    {
                        var row=CrownAttributeRules.DescribeAttack(unit,id);var attack=new CrownAttackProfile(unit,id);
                        Check(!string.IsNullOrWhiteSpace(row.Name) && row.Name!=attack.Definition.DisplayNameKey,current+" missing attack name: "+id);
                        Check(!row.Basic.Contains("<b>") && !row.Basic.Contains("<size=") && !row.Sources.Contains("<b>"),"Only attack heading should be bold: "+id);
                        Check(!row.Basic.Contains('{') && !row.Sources.Contains('{'),"Unformatted description: "+id);
                        Check(row.Basic.Contains(attack.Minimum.ToString()) && row.Basic.Contains(attack.Maximum.ToString()),"Projected damage missing: "+id);
                    }
                    var state=new CrownBattleState{CurrentPlayer=0,Armies=new[]{new CrownArmyState(),new CrownArmyState()}};
                    var unitState=new CrownUnitState{Id=100,UnitId="Republic_CrossbowMilitia",Owner=0};CrownAttributeRules.Bind(state,unitState);
                    CrownAttributeRules.SetTemporary(unitState,new CrownAttributeSource{Id="tooltip:melee",Description="Melee training",AttackAllTags=ECrownAttackTag.Melee|ECrownAttackTag.Physical,
                        Changes=new List<CrownAttributeChange>{new(){Attribute=ECrownAttribute.DamageMin,Flat=2,Multiplier=1},new(){Attribute=ECrownAttribute.DamageMax,Flat=3,Multiplier=1}}});
                    var stats=CrownAttributeRules.ForUnit(unitState);
                    var dagger=CrownAttributeRules.DescribeAttack(stats,"Shared_Dagger_MeleeAttack");
                    Check(dagger.Sources.Contains("Melee training") && dagger.Sources.Contains("2 ~ 3"),"Melee source and paired attack increase missing");
                    Check(CrownAttributeRules.DescribeAttack(DataApi.GetData<CrownUnitCsvData>("Republic_CrossbowMilitia"),"Shared_Dagger_MeleeAttack").Sources.Length==0,"Empty bonus section should be omitted");
                    Check(CrownAttributeRules.DescribeAttack(DataApi.GetData<CrownUnitCsvData>("Shared_Priest"),"Shared_Priest_Healing").Sources.Length==0,"Healing should not inherit damage bonus factors");
                    samples.Add(current+"\n"+CrownAttributeRules.DescribeAttacks(stats));
                }
            }
            finally{LocApi.SetCurrentLanguage(language);LocApi.LoadCsvByNameFunction=loader;}
            return checks+" attack tooltip checks passed\n"+string.Join("\n\n",samples);
        }
    }
}
