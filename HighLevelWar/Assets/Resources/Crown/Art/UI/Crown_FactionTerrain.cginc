#ifndef CROWN_FACTION_TERRAIN_INCLUDED
#define CROWN_FACTION_TERRAIN_INCLUDED
            UNITY_DECLARE_TEX2DARRAY(_FactionTextures);
            UNITY_DECLARE_TEX2D_NOSAMPLER(_FactionCells);
            float4 _FactionLayers[16];
            float4 _FactionFieldScales[16];
            float4 _FactionRoadTextureDirections[CROWN_FACTION_COUNT+1];
            float _NeutralTerrainLayers[8];
            float _FactionTextureEdge;
            float factionLod(float2 gradientX,float2 gradientY)
            {
                float2 dx=gradientX*_FactionTextureEdge,dy=gradientY*_FactionTextureEdge;
                return max(0,.5*log2(max(.0001,max(dot(dx,dx),dot(dy,dy)))));
            }
            struct FactionWeights { float4 packed; float2 extra; };
            float neutralFactionWeight(FactionWeights weights)
            {
                return saturate(1-dot(weights.packed,1)-dot(weights.extra,1));
            }
            float3 paintedFactionField(float2 mapPosition,float layer,float lod,float3 brush,float3 direction,bool roadMaterial)
            {
                // Keep grain and brick joints legible by narrowing the overlap
                // of road patches. Other terrain keeps the broad ground blend.
                float2 p=mapPosition/2.8,origin=floor(p),blend=frac(p);blend=blend*blend*(3-2*blend);
                float2 turn=float2(1,0);
                float2 reverseTurn=turn;
                float reverseWeight=0;
                [branch]if(direction.z>.001)
                {
                    // Rotate the sample coordinates before reading color, so a
                    // partially aligned patch does not show two sets of joints.
                    float angle=.5*atan2(direction.y,direction.x);
                    sincos(angle*direction.z,turn.y,turn.x);
                    reverseWeight=(1-smoothstep(-1,-.72,direction.x))*.5;
                    if(reverseWeight>.001)
                    {
                        float alternateAngle=angle+(angle<0?3.14159265:-3.14159265);
                        sincos(alternateAngle*direction.z,reverseTurn.y,reverseTurn.x);
                    }
                }
                float3 result=0;
                float totalWeight=0;
                [unroll]for(int y=0;y<=1;y++)[unroll]for(int x=0;x<=1;x++)
                {
                    float2 corner=float2(x,y),patch=origin+corner;
                    float2 phase=float2(hash21(patch+19),hash21(patch+73))-.5;
                    float2 center=.5+phase*.28;
                    float2 offset=brushOffset(p-patch,brush)*.32;
                    float weight=(x==0?1-blend.x:blend.x)*(y==0?1-blend.y:blend.y);
                    if(roadMaterial)weight*=weight;
                    float2 rotated=float2(dot(offset,float2(turn.x,-turn.y)),dot(offset,turn.yx));
                    float3 color=UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,float3(center+rotated,layer),lod).rgb;
                    [branch]if(reverseWeight>.001)
                    {
                        float2 alternate=float2(dot(offset,float2(reverseTurn.x,-reverseTurn.y)),dot(offset,reverseTurn.yx));
                        float3 opposite=UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,float3(center+alternate,layer),lod).rgb;
                        color=lerp(color,opposite,reverseWeight);
                    }
                    result+=color*weight;
                    totalWeight+=weight;
                }
                return result/totalWeight;
            }
            float3 factionField(float3 normal,float2 position,int terrain,FactionWeights weights,float lodBias,float3 brush,float2 roadAxis)
            {
                float4 mapping=_FactionLayers[terrain];
                float2 extraLayers=_FactionLayers[terrain+8].xy;
                if(all(mapping<0) && all(extraLayers<0))return normal;
                // Evaluate gradients before the per-pixel faction branches or patch/phase jumps.
                float2 gradientX=brushOffset(ddx(position/2.8),brush)*.32;
                float2 gradientY=brushOffset(ddy(position/2.8),brush)*.32;
                float confidence=length(roadAxis);
                float2 path=roadAxis/max(.0001,confidence);
                float3 result=normal;
                [unroll]for(int faction=0;faction<CROWN_FACTION_COUNT;faction++)
                {
                    float layer=faction<4?mapping[faction&3]:extraLayers[faction&1];
                    float weight=faction<4?weights.packed[faction&3]:weights.extra[faction&1];
                    if(layer>=0 && weight>.0001)
                    {
                        float scale=_FactionFieldScales[terrain+8*(faction/4)][faction&3];
                        float lod=max(0,factionLod(gradientX*scale,gradientY*scale)+lodBias);
                        float4 artwork=_FactionRoadTextureDirections[faction];
                        // Both axes use the doubled-angle representation. Rotate
                        // the patch from the path axis into the artwork's axis.
                        float2 turn=float2(dot(artwork.xy,path),dot(artwork.xy,float2(-path.y,path.x)));
                        float3 direction=float3(turn,artwork.z*smoothstep(.12,.85,confidence));
                        result+=(paintedFactionField(position*scale,layer,lod,brush,direction,terrain==1)-normal)*weight;
                    }
                }
                return result;
            }
            float3 factionField(float3 normal,float2 position,int terrain,FactionWeights weights,float lodBias,float3 brush)
            {
                return factionField(normal,position,terrain,weights,lodBias,brush,float2(0,0));
            }
            float3 factionField(float3 normal,float2 position,int terrain,FactionWeights weights,float lodBias)
            {
                return factionField(normal,position,terrain,weights,lodBias,identityBrush);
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
                weights.extra=UNITY_SAMPLE_TEX2D_SAMPLER(_BorderCells,_FactionTextures,float2(uv.x,(uv.y+2)/3)).gb;
                return weights;
            }
            float4 factionObject(float4 normal,float2 uv,int terrain,FactionWeights weights,float2 gradientX,float2 gradientY)
            {
                float neutralLayer=_NeutralTerrainLayers[terrain];
                if(neutralLayer>=0)
                    normal=UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,float3(uv,neutralLayer),factionLod(gradientX,gradientY));
                float4 mapping=_FactionLayers[terrain];float2 extraLayers=_FactionLayers[terrain+8].xy;
                if(all(mapping<0) && all(extraLayers<0))return normal;
                float4 baseColor=float4(normal.rgb*normal.a,normal.a),result=baseColor;
                [unroll]for(int faction=0;faction<CROWN_FACTION_COUNT;faction++)
                {
                    float layer=faction<4?mapping[faction&3]:extraLayers[faction&1];
                    float weight=faction<4?weights.packed[faction&3]:weights.extra[faction&1];
                    if(layer>=0 && weight>.0001)
                    {
                        float4 replacement=UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,float3(uv,layer),factionLod(gradientX,gradientY));replacement.rgb*=replacement.a;
                        result+=(replacement-baseColor)*weight;
                    }
                }
                return float4(result.rgb/max(result.a,.00001),result.a);
            }
#endif
