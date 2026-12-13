#ifndef CROWN_BOARD_SHADOW_INCLUDED
#define CROWN_BOARD_SHADOW_INCLUDED
sampler2D _CrownBoardShadowMask;
float _CrownBoardShadowActive;

float3 applyBoardShadow(float3 color,float4 screenPosition,float receiver)
{
    [branch] if(_CrownBoardShadowActive<.5 || receiver<=0)return color;
    float strength=tex2Dproj(_CrownBoardShadowMask,UNITY_PROJ_COORD(screenPosition)).r;
    return lerp(color,float3(.06,.09,.12),strength*receiver);
}
#endif
