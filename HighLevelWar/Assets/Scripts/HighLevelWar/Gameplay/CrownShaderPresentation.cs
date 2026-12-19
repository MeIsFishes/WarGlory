using System;
using System.Collections.Generic;
using BbxCommon;
using UnityEngine;
using UnityEngine.Rendering;

namespace HighLevelWar
{
    /// <summary>Read-only material and property overrides submitted by a presentation Task.</summary>
    public sealed class CrownShaderPresentation
    {
        internal const string ConfigTaskKey="CrownShaderFromConfig";
        private const string ConfigBlackboardKey="Crown.Shader.Config";
        [Serializable]
        private sealed class Property
        {
            public string name;
            public float[] values;
            [NonSerialized] public int Id;
            [NonSerialized] public ShaderPropertyType Type;
        }

        [Serializable]
        private sealed class Settings
        {
            public string material;
            public float duration, reactionSeconds, chargeSeconds, afterglowSeconds;
            public float width = 1, height = 1, opacity = 1, verticalOffset;
            public bool replaceFrames, useHealingOpacity, useImpactAudio;
            public Property[] properties;
        }

        private static readonly Dictionary<string,CrownShaderPresentation> parsed=new(StringComparer.Ordinal);
        private static readonly HashSet<string> rendererProperties=new(StringComparer.Ordinal)
        {"_Playback","_Impact","_ImpactAge","_BeamSpan","_Reaction","_ReactionRect","_ReactionLayout","_ReactionTex","_Flash","_Seed","_MainTex","_Color"};
        private readonly Settings settings;
        public Material Material { get; }
        public float Duration=>settings.duration;
        public float ReactionSeconds=>settings.reactionSeconds;
        public float ChargeSeconds=>settings.chargeSeconds;
        public float AfterglowSeconds=>settings.afterglowSeconds;
        public Vector2 Size=>new(settings.width,settings.height);
        public float Opacity=>settings.opacity;
        public float VerticalOffset=>settings.verticalOffset;
        public bool ReplaceFrames=>settings.replaceFrames;
        public bool UseHealingOpacity=>settings.useHealingOpacity;
        public bool UseImpactAudio=>settings.useImpactAudio;

        private CrownShaderPresentation(Settings settings)
        {
            this.settings=settings;
            if(string.IsNullOrWhiteSpace(settings.material) || !Positive(settings.width) || !Positive(settings.height) ||
                !CrownProjectileStyle.Finite(settings.verticalOffset) || !NonNegative(settings.duration) || !NonNegative(settings.reactionSeconds) ||
                !NonNegative(settings.chargeSeconds) || !NonNegative(settings.afterglowSeconds) ||
                !NonNegative(settings.opacity) || settings.opacity>1)
                throw new ArgumentException("Invalid Shader presentation size, time, opacity or material");
            var path=settings.material;
            int separator=path.LastIndexOf('/');
            if(separator<=0 || separator==path.Length-1)throw new ArgumentException("Invalid Shader material path: "+path);
            var name=path.Substring(separator+1);
            Material=Array.Find(ResourceApi.LoadNativeMaterials(path.Substring(0,separator)),m=>m.name==name)
                ?? throw new ArgumentException("Missing Shader material: "+path);
            var names=new HashSet<string>(StringComparer.Ordinal);
            foreach(var property in settings.properties??Array.Empty<Property>())
            {
                if(property==null || string.IsNullOrEmpty(property.name) || rendererProperties.Contains(property.name) || !names.Add(property.name))
                    throw new ArgumentException("Missing, duplicated or renderer-owned Shader property: "+property?.name);
                var shader=Material.shader;
                int index=shader.FindPropertyIndex(property.name);
                if(index<0)throw new ArgumentException(path+": unknown Shader property "+property.name);
                property.Type=shader.GetPropertyType(index);
                int length=property.Type switch
                {
                    ShaderPropertyType.Float or ShaderPropertyType.Range or ShaderPropertyType.Int=>1,
                    ShaderPropertyType.Color or ShaderPropertyType.Vector=>4,
                    _=>0
                };
                if(length==0 || property.values?.Length!=length || Array.Exists(property.values,v=>!CrownProjectileStyle.Finite(v)) ||
                    property.Type==ShaderPropertyType.Int && (property.values[0]!=Math.Truncate(property.values[0]) ||
                        (double)property.values[0]>int.MaxValue || property.values[0]<int.MinValue))
                    throw new ArgumentException(path+": invalid values for Shader property "+property.name);
                property.Id=Shader.PropertyToID(property.name);
            }
        }

        private static bool NonNegative(float value)=>CrownProjectileStyle.Finite(value) && value>=0;
        private static bool Positive(float value)=>NonNegative(value) && value>0;

        public void Apply(MaterialPropertyBlock block)
        {
            foreach(var property in settings.properties??Array.Empty<Property>())
            {
                var v=property.values;
                if(property.Type==ShaderPropertyType.Color)block.SetColor(property.Id,new Color(v[0],v[1],v[2],v[3]));
                else if(property.Type==ShaderPropertyType.Vector)block.SetVector(property.Id,new Vector4(v[0],v[1],v[2],v[3]));
                else if(property.Type==ShaderPropertyType.Int)block.SetInteger(property.Id,(int)v[0]);
                else block.SetFloat(property.Id,v[0]);
            }
        }

        internal static CrownShaderPresentation Parse(string config)
        {
            if(string.IsNullOrWhiteSpace(config))throw new ArgumentException("Missing Shader Task Config");
            if(parsed.TryGetValue(config,out var result) && result.Material!=null)return result;
            var settings=new Settings();
            JsonUtility.FromJsonOverwrite(config,settings);
            result=new CrownShaderPresentation(settings);
            parsed[config]=result;
            return result;
        }

        public static CrownShaderPresentation Resolve(string taskKey)
            =>Resolve(taskKey,null);

        public static CrownShaderPresentation Resolve(string taskKey,string config)
        {
            if(string.IsNullOrWhiteSpace(taskKey))
            {
                if(string.IsNullOrWhiteSpace(config))return null;
                taskKey=ConfigTaskKey;
            }
            var context=TaskApi.CreateContext<TaskContextCrownAnimationEvent>();
            try
            {
                if(!string.IsNullOrWhiteSpace(config))context.SetBlackBoardObjectValue(ConfigBlackboardKey,config);
                if(TaskApi.RunImmediate(taskKey,context)!=ETaskRunState.Succeeded || context.ShaderPresentation==null)
                    throw new InvalidOperationException("Shader Task must submit one configuration: "+taskKey);
                return context.ShaderPresentation;
            }
            finally{context.CollectToPool();}
        }
    }

    [TaskComment("读取 JSON 字符串并提交一个战斗 Shader 表现配置")]
    public sealed class TaskOnceCrownShader : TaskOnceBase
    {
        public string Config;
        public enum EField { Config }
        protected override void RegisterFields()=>RegisterField(EField.Config,Config,(f,c)=>Config=ReadString(f,c));
        protected override EOnceState OnExecute()
        {
            var context=(TaskContextCrownAnimationEvent)TaskContext;
            if(context.ShaderPresentation!=null)throw new InvalidOperationException("Shader presentation already submitted");
            context.ShaderPresentation=CrownShaderPresentation.Parse(Config);
            return EOnceState.Succeeded;
        }
        protected override void OnTaskCollect()=>Config=null;
    }
}
