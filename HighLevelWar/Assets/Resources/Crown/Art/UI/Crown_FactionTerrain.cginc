#ifndef CROWN_FACTION_TERRAIN_INCLUDED
#define CROWN_FACTION_TERRAIN_INCLUDED
            UNITY_DECLARE_TEX2DARRAY(_FactionTextures);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_FactionCells);
            float4 _FactionLayers[8];
            float4 _FactionFieldScales[8];
            float _NeutralTerrainLayers[8];
            float _FactionTextureEdge;
            float factionLod(float2 gradientX,float2 gradientY)
            {
                float2 dx=gradientX*_FactionTextureEdge,dy=gradientY*_FactionTextureEdge;
                return max(0,.5*log2(max(.0001,max(dot(dx,dx),dot(dy,dy)))));
            }
            float4 factionWeights(float2 q)
            {
                #if defined(CROWN_PLAYER_TERRITORY)
                return playerTerrainWeights(q);
                #else
                // Bilinear cell ownership is a one-cell transition, perturbed in common map space.
                // The same field serves every material so paths and meadow never choose different borders.
                float2 drift=float2(noise(q*2.1+13),noise(q*2.1+57))-.5;
                float4 weights=UNITY_SAMPLE_TEX2D_SAMPLER(_FactionCells,_FactionTextures,(q+drift*.16)/_MapSize.xy);
                // RGBA are four factions. Do not normalize away neutral ground at their boundaries.
                weights=smoothstep(0,1,weights);return weights/max(1,dot(weights,1));
                #endif
            }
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
            float3 factionField(float3 normal,float2 position,int terrain,float4 weights)
            {
                float4 mapping=_FactionLayers[terrain];
                if(all(mapping<0))return normal;
                // Evaluate gradients before the per-pixel faction branches or patch/phase jumps.
                float2 gradientX=ddx(position/2.8)*.32,gradientY=ddy(position/2.8)*.32;
                float3 result=normal;
                [unroll]for(int faction=0;faction<4;faction++)
                {
                    float scale=_FactionFieldScales[terrain][faction];
                    float lod=factionLod(gradientX*scale,gradientY*scale);
                    if(mapping[faction]>=0 && weights[faction]>.0001)
                        result+=(paintedFactionField(position*scale,mapping[faction],lod)-normal)*weights[faction];
                }
                return result;
            }
            float4 foliageFactionWeights(float2 origin)
            {
                // Blend complete groves using their source anchor, never cut a canopy along receiver cells.
                #if defined(CROWN_PLAYER_TERRITORY)
                // Object identity follows the committed source cell; only the continuous ground needs sub-cell competition.
                return UNITY_SAMPLE_TEX2D_SAMPLER(_FactionCells,_FactionTextures,(origin+.5)/_MapSize.xy);
                #else
                return factionWeights(origin+.5)*.5+(factionWeights(origin+float2(-.5,.5))+factionWeights(origin+float2(1.5,.5))+
                    factionWeights(origin+float2(.5,-.5))+factionWeights(origin+float2(.5,1.5)))*.125;
                #endif
            }
            float4 factionObject(float4 normal,float2 uv,int terrain,float4 weights,float2 gradientX,float2 gradientY)
            {
                float neutralLayer=_NeutralTerrainLayers[terrain];
                if(neutralLayer>=0)
                    normal=UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,float3(uv,neutralLayer),factionLod(gradientX,gradientY));
                float4 mapping=_FactionLayers[terrain];if(all(mapping<0))return normal;
                float4 baseColor=float4(normal.rgb*normal.a,normal.a),result=baseColor;
                [unroll]for(int faction=0;faction<4;faction++)
                    if(mapping[faction]>=0 && weights[faction]>.0001)
                    {
                        float4 replacement=UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,float3(uv,mapping[faction]),factionLod(gradientX,gradientY));replacement.rgb*=replacement.a;
                        result+=(replacement-baseColor)*weights[faction];
                    }
                return float4(result.rgb/max(result.a,.00001),result.a);
            }
#endif
