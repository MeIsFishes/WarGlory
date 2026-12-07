#ifndef CROWN_FACTION_TERRAIN_INCLUDED
#define CROWN_FACTION_TERRAIN_INCLUDED
            UNITY_DECLARE_TEX2DARRAY(_FactionTextures);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_FactionCells);
            float4 _FactionLayers[16];
            float4 _FactionFieldScales[16];
            float _NeutralTerrainLayers[8];
            float _FactionTextureEdge;
            float factionLod(float2 gradientX,float2 gradientY)
            {
                float2 dx=gradientX*_FactionTextureEdge,dy=gradientY*_FactionTextureEdge;
                return max(0,.5*log2(max(.0001,max(dot(dx,dx),dot(dy,dy)))));
            }
            struct FactionWeights { float4 packed; float extra; };
            float3 paintedFactionField(float2 mapPosition,float layer,float lod)
            {
                // Identical translated-patch recipe to paintedField: no tile outlines or mirrored diamonds.
                float2 p=mapPosition/2.8,origin=floor(p),blend=frac(p);blend=blend*blend*(3-2*blend);
                float3 result=0;
                [unroll]for(int y=0;y<=1;y++)[unroll]for(int x=0;x<=1;x++)
                {
                    float2 corner=float2(x,y),patch=origin+corner;
                    float2 phase=float2(hash21(patch+19),hash21(patch+73))-.5;
                    float2 uv=.5+(p-patch)*.32+phase*.28;
                    float weight=(x==0?1-blend.x:blend.x)*(y==0?1-blend.y:blend.y);
                    result+=UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,float3(uv,layer),lod).rgb*weight;
                }
                return result;
            }
            float3 factionField(float3 normal,float2 position,int terrain,FactionWeights weights,float lodBias)
            {
                float4 mapping=_FactionLayers[terrain];
                float extraLayer=_FactionLayers[terrain+8].x;
                if(all(mapping<0) && extraLayer<0)return normal;
                // Evaluate gradients before the per-pixel faction branches or patch/phase jumps.
                float2 gradientX=ddx(position/2.8)*.32,gradientY=ddy(position/2.8)*.32;
                float3 result=normal;
                [unroll]for(int faction=0;faction<5;faction++)
                {
                    float layer=faction==4?extraLayer:mapping[faction&3];
                    float weight=faction==4?weights.extra:weights.packed[faction&3];
                    if(layer>=0 && weight>.0001)
                    {
                        float scale=_FactionFieldScales[terrain+8*(faction/4)][faction&3];
                        float lod=max(0,factionLod(gradientX*scale,gradientY*scale)+lodBias);
                        result+=(paintedFactionField(position*scale,layer,lod)-normal)*weight;
                    }
                }
                return result;
            }
            float3 factionField(float3 normal,float2 position,int terrain,FactionWeights weights)
            {
                return factionField(normal,position,terrain,weights,0);
            }
            FactionWeights foliageFactionWeights(float2 origin)
            {
                // Object identity follows the committed source cell; only the continuous ground needs sub-cell competition.
                float2 uv=(origin+.5)/_MapSize.xy;
                FactionWeights weights;
                weights.packed=UNITY_SAMPLE_TEX2D_SAMPLER(_FactionCells,_FactionTextures,uv);
                weights.extra=UNITY_SAMPLE_TEX2D_SAMPLER(_BorderCells,_FactionTextures,float2(uv.x,(uv.y+2)/3)).g;
                return weights;
            }
            float4 factionObject(float4 normal,float2 uv,int terrain,FactionWeights weights,float2 gradientX,float2 gradientY)
            {
                float neutralLayer=_NeutralTerrainLayers[terrain];
                if(neutralLayer>=0)
                    normal=UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,float3(uv,neutralLayer),factionLod(gradientX,gradientY));
                float4 mapping=_FactionLayers[terrain];float extraLayer=_FactionLayers[terrain+8].x;
                if(all(mapping<0) && extraLayer<0)return normal;
                float4 baseColor=float4(normal.rgb*normal.a,normal.a),result=baseColor;
                [unroll]for(int faction=0;faction<5;faction++)
                {
                    float layer=faction==4?extraLayer:mapping[faction&3];
                    float weight=faction==4?weights.extra:weights.packed[faction&3];
                    if(layer>=0 && weight>.0001)
                    {
                        float4 replacement=UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,float3(uv,layer),factionLod(gradientX,gradientY));replacement.rgb*=replacement.a;
                        result+=(replacement-baseColor)*weight;
                    }
                }
                return float4(result.rgb/max(result.a,.00001),result.a);
            }
#endif
