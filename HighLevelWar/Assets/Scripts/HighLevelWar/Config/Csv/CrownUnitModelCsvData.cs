using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;

namespace HighLevelWar
{
    /// <summary>One model selection rule and its complete action routing contract.</summary>
    public sealed class CrownUnitModelCsvData : CsvDataBase<CrownUnitModelCsvData>
    {
        public string Id, UnitId, VisualId, PortraitKey, ConditionTask, MoveVisualId;
        public string IdleGroup, MoveGroup, HitGroup, DeathGroup, DisplayNameKey;
        public Color TossTint=Color.white;
        public string[] DeathSoundKeys=Array.Empty<string>();
        public int Priority;
        public string MovementOverride;
        public int HpOverride=-1,ArmorOverride=-1,MoveOverride=-1;
        public string[] AttackIdsOverride;
        public ECrownUnitTag AddedTags;
        public TaskBlackboardInjection Blackboard;
        public readonly Dictionary<string, string> ActionGroups = new(StringComparer.Ordinal);
        public sealed class Module
        {
            public readonly string Id, SpritePrefix;
            public readonly string[] AttackIds;
            public readonly string RespondTo, ResponseSprite;
            private readonly Dictionary<string,string> m_Frames=new(StringComparer.Ordinal);

            internal Module(string spec)
            {
                var fields=spec.Split(':');
                if(fields.Length is <3 or >4 || string.IsNullOrWhiteSpace(fields[0]) || string.IsNullOrWhiteSpace(fields[1]))
                    throw new ArgumentException("Invalid model module: "+spec);
                Id=fields[0];SpritePrefix=fields[1];AttackIds=fields[2].Split('|');
                if(fields.Length==4)
                {
                    var response=fields[3].Split('=');
                    if(response.Length!=2 || string.IsNullOrWhiteSpace(response[0]) || string.IsNullOrWhiteSpace(response[1]))
                        throw new ArgumentException("Invalid module response: "+spec);
                    RespondTo=response[0];
                    ResponseSprite=SpritePrefix+"-"+response[1];
                }
            }

            // Module frames use the same registered canvas and pose suffix as the source clip.
            internal string SpriteKey(string frame)
            {
                if(m_Frames.TryGetValue(frame,out var key))return key;
                int split=frame.LastIndexOf('-');
                if(split<1)throw new ArgumentException("Missing module pose suffix: "+frame);
                return m_Frames[frame]=SpritePrefix+frame.Substring(split);
            }
        }
        public Module[] Modules {get;private set;}=Array.Empty<Module>();
        internal int ModuleIndex(string attackId)
        {
            for(int i=0;i<Modules.Length;i++)
                if(Array.IndexOf(Modules[i].AttackIds,attackId)>=0)return i;
            return -1;
        }
        public override string GetDataGroup() => "Crown";
        public override string[] GetTableNames() => new[] { "CrownUnitModelCsvData" };
        public override EDataLoad GetDataLoadType() => EDataLoad.Override;
        protected override void ReadLine()
        {
            Id=GetStringFromKey(nameof(Id)); UnitId=GetStringFromKey(nameof(UnitId));
            VisualId=GetStringFromKey(nameof(VisualId)); PortraitKey=GetStringFromKey(nameof(PortraitKey));
            if(!string.IsNullOrEmpty(GetStringFromKey(nameof(TossTint),"")))
                TossTint=ParseColorFromKey(nameof(TossTint),Color.white);
            var modules=GetStringFromKey(nameof(Modules),"");
            if(!string.IsNullOrWhiteSpace(modules))
                Modules=Array.ConvertAll(modules.Split(';'),spec=>new Module(spec));
            ConditionTask=GetStringFromKey(nameof(ConditionTask)); Priority=ParseIntFromKey(nameof(Priority));
            Blackboard=ParseTaskBlackboardInjectionFromKey(nameof(Blackboard));
            MoveVisualId=GetStringFromKey(nameof(MoveVisualId));
            MovementOverride=GetStringFromKey(nameof(MovementOverride));
            HpOverride=ReadOverride(nameof(HpOverride));
            ArmorOverride=ReadOverride(nameof(ArmorOverride));
            MoveOverride=ReadOverride(nameof(MoveOverride));
            AddedTags=CrownTaskInputs.Tags(GetStringFromKey(nameof(AddedTags),""));
            string attacks=GetStringFromKey(nameof(AttackIdsOverride),null);
            if(!string.IsNullOrWhiteSpace(attacks))
            {
                AttackIdsOverride=attacks.Split(';');
                var ids=new HashSet<string>(StringComparer.Ordinal);
                foreach(string id in AttackIdsOverride)
                    if(string.IsNullOrWhiteSpace(id) || !ids.Add(id))
                        throw new ArgumentException("Invalid model attack override: "+Id);
            }
            if(!string.IsNullOrEmpty(MovementOverride) && !Enum.TryParse<CrownMovement>(MovementOverride,out _))
                throw new ArgumentException("Invalid model movement override: "+Id);
            IdleGroup=GetStringFromKey(nameof(IdleGroup)); MoveGroup=GetStringFromKey(nameof(MoveGroup));
            HitGroup=GetStringFromKey(nameof(HitGroup),"");
            DeathGroup=GetStringFromKey(nameof(DeathGroup),"");
            DisplayNameKey=GetStringFromKey(nameof(DisplayNameKey),null);
            // Older override tables stored the name in the condition blackboard.
            if(DisplayNameKey==null)
                foreach(var entry in Blackboard.Entries)
                    if(entry.Key==nameof(DisplayNameKey))DisplayNameKey=entry.StringValue;
            DisplayNameKey=DisplayNameKey?.Trim();
            DeathSoundKeys=GetStringFromKey(nameof(DeathSoundKeys),"").Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries);
            var deathKeys=new HashSet<string>(StringComparer.Ordinal);
            for(int i=0;i<DeathSoundKeys.Length;i++)
            {
                DeathSoundKeys[i]=DeathSoundKeys[i].Trim();
                if(string.IsNullOrEmpty(DeathSoundKeys[i]) || !deathKeys.Add(DeathSoundKeys[i]))
                    throw new ArgumentException("Invalid or duplicate model death sound: "+Id);
            }
            foreach(var mapping in GetStringFromKey(nameof(ActionGroups)).Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries))
            {
                var pair=mapping.Split('=');
                if(pair.Length!=2 || string.IsNullOrWhiteSpace(pair[0]) || string.IsNullOrWhiteSpace(pair[1]) || ActionGroups.ContainsKey(pair[0]))
                    throw new ArgumentException("Invalid model action mapping: "+Id);
                ActionGroups.Add(pair[0],pair[1]);
            }
            if(string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(UnitId) || string.IsNullOrWhiteSpace(VisualId) ||
                string.IsNullOrWhiteSpace(PortraitKey) || Priority<0 || string.IsNullOrWhiteSpace(IdleGroup) ||
                !string.IsNullOrEmpty(MoveVisualId) && string.IsNullOrWhiteSpace(MoveGroup) ||
                Priority==0 && !string.IsNullOrEmpty(ConditionTask) || HpOverride< -1 || HpOverride==0 ||
                ArmorOverride< -1 || MoveOverride< -1)
                throw new ArgumentException("Invalid unit model rule: "+Id);
            DataApi.SetData(Id,this);
        }

        private int ReadOverride(string key)
        {
            string value=GetStringFromKey(key,null);
            return string.IsNullOrWhiteSpace(value)?-1:int.Parse(value,System.Globalization.CultureInfo.InvariantCulture);
        }

        public string Group(string requested,bool allowMissing=false)
        {
            string result=requested switch
            {
                "Idle"=>IdleGroup, "Move"=>MoveGroup, "Hit"=>HitGroup, "Death"=>DeathGroup,
                _=>ActionGroups.TryGetValue(requested,out var mapped)?mapped:null
            };
            if(string.IsNullOrEmpty(result) && !allowMissing)throw new InvalidOperationException("Model action is not configured: "+Id+" / "+requested);
            return result;
        }
    }
}
