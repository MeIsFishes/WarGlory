using BbxCommon;
namespace HighLevelWar
{
    public sealed class CrownFrontEndComponent : EcsSingletonRawComponent
    {
        public CrownBattleStageStartupData Setup=CrownSetupRules.CreateDefault();
        public readonly ListenableVariable<int> SetupChanged=new(0);
        private readonly System.Collections.Generic.Dictionary<(long Palette,string Exclusion,int AvatarTile,UnityEngine.Vector4 Finish),UnityEngine.Material> dyes=new();
        public UnityEngine.Material DyeMaterial(string spriteName,int rgb,bool acted=false,CrownDyePass pass=CrownDyePass.Default,int avatarDyeTile=-1)
        {
            int profile=CrownPlayerColors.SourceProfile(spriteName);
            bool priest=spriteName.Contains("IMP_PRI") || spriteName.Contains("REP_PRI");
            long key=((long)profile<<24)|(uint)rgb|(acted?1L<<28:0)|(priest?1L<<37:0)|((long)pass<<38);
            var exclusion=CrownPlayerColors.DyeExclusion(spriteName);
            var cacheKey=(key,exclusion==null?string.Empty:spriteName,avatarDyeTile,CrownPlayerColors.UnitFinish(spriteName));
            if(dyes.TryGetValue(cacheKey,out var result))return result;
            // Edit Mode previews use the authored bootstrap; Instance would create an unconfigured engine.
            var engine=UnityEngine.Application.isPlaying?HighLevelWarGameEngine.Instance:
                UnityEngine.Object.FindObjectOfType<HighLevelWarGameEngine>(true);
            var template=engine==null?null:engine.UnitColorMaterial;
            if(template==null)throw new System.InvalidOperationException(BbxCommon.LocApi.GetLocText("CROWN_TEXT_0534"));
            result=new UnityEngine.Material(template){name="CrownDye_"+profile+"_"+rgb.ToString("X6")};
            result.SetColor("_TeamColor",CrownPlayerColors.Color(rgb));CrownPlayerColors.ConfigureSource(result,spriteName,exclusion);
            result.SetFloat("_Desaturation",acted?.75f:0);
            result.SetFloat("_PriestWhite",priest?1:0);
            if (avatarDyeTile >= 0)
            {
                var atlas = ResourceApi.LoadSprite("Crown_AvatarDyeMasks").texture;
                const int tileSize = 68;
                int columns = atlas.width / tileSize;
                float width = (float)tileSize / atlas.width, height = (float)tileSize / atlas.height;
                result.SetTexture("_AvatarMask", atlas);
                result.SetVector("_AvatarMaskRect", new UnityEngine.Vector4(
                    avatarDyeTile % columns * width, avatarDyeTile / columns * height, width, height));
            }
            // The building bit controls the occlusion ghost. Both unit passes
            // set the unit bit so the settlement markers respect their silhouette.
            if(pass!=CrownDyePass.Default)
            {
                bool ghost=pass==CrownDyePass.OccludedUnit;
                int unitBit=CrownSpriteOrder.UnitStencilBit,buildingBit=CrownSpriteOrder.BuildingStencilBit;
                result.SetInt("_Stencil",ghost?buildingBit|unitBit:unitBit);
                result.SetInt("_StencilComp",ghost?3:8);
                result.SetInt("_StencilOp",2);
                result.SetInt("_StencilReadMask",buildingBit);
                result.SetInt("_StencilWriteMask",ghost?unitBit:buildingBit|unitBit);
                result.EnableKeyword("UNITY_UI_ALPHACLIP");result.SetFloat("_UseUIAlphaClip",1);
                if(ghost)result.SetFloat("_SourceProfile",3);
            }
            dyes.Add(cacheKey,result);return result;
        }
        public string LoadError;
        public bool Loading;
        public bool OpenSetup;
        public int UiInputConsumedFrame=-1;
        public readonly int[] HotkeyPressedFrame=new int[8],HotkeyHeldFrame=new int[8];
        public CrownHotkeyBinding Hotkeys {get;private set;}
        protected override void OnSingletonAllocate()
        {
            SetupChanged.SetValue(0);
            System.Array.Fill(HotkeyPressedFrame,-1);System.Array.Fill(HotkeyHeldFrame,-1);
            Hotkeys??=new CrownHotkeyBinding(this);Hotkeys.SyncBindings();
        }
        public AudioHandle Music;
        public bool MusicStarted;
        protected override void OnSingletonCollect()
        {
            SetupChanged.MakeInvalid();SetupChanged.SetValue(0);Hotkeys?.Dispose();
            System.Array.Fill(HotkeyPressedFrame,-1);System.Array.Fill(HotkeyHeldFrame,-1);
            foreach(var dye in dyes.Values)
                if(UnityEngine.Application.isPlaying)UnityEngine.Object.Destroy(dye);else UnityEngine.Object.DestroyImmediate(dye);
            dyes.Clear();
            if(Music.IsValid)AudioApi.Stop(Music);AudioApi.StopGroup("CrownEffects");
            Music=default;MusicStarted=false;Setup=CrownSetupRules.CreateDefault();LoadError=null;Loading=false;OpenSetup=false;UiInputConsumedFrame=-1;
        }
    }
}
