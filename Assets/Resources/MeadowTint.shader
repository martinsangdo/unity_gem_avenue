Shader "Sunegg/Meadow Tint"
{
    Properties
    {
        _Character ("Character fill", Range(0,1)) = 0
        _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local __ BIOME_GROUND MANGROVE_WATER TIDAL_WATER ASPEN_WATER
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            sampler2D _StoryBrush, _GroundShade;
            float4 _ShadeUV;
            half3 _KeyLight, _SkyFill;
            float3 _CourierFoot;
            half3 _StoryMist;
            float4 _ShellWake;
            float _TideFill;
            half _Character;
            #include "StoryMist.cginc"

            // Continuous, world-anchored colour variation. Filter out fine detail as
            // its footprint approaches a pixel so it stays stable while orbiting.
            float lattice(float2 cell)
            {
                float3 q=frac(cell.xyx*float3(.1031,.11369,.13787));
                q+=dot(q,q.yzx+19.19);
                return frac((q.x+q.y)*q.z);
            }

            float landscapeNoise(float2 p)
            {
                float2 cell=floor(p), u=frac(p);
                u=u*u*(3-2*u);
                return lerp(lerp(lattice(cell),lattice(cell+float2(1,0)),u.x),
                            lerp(lattice(cell+float2(0,1)),lattice(cell+1),u.x),u.y);
            }
            struct VertexOutput
            {
                float4 pos : SV_POSITION;
                half3 worldNormal : TEXCOORD0;
                fixed4 tint : COLOR;
                half haze : TEXCOORD1;
                float3 world : TEXCOORD2;
                float3 local : TEXCOORD3;
                half3 normal : TEXCOORD4;
                SHADOW_COORDS(5)
            };

            VertexOutput vert(appdata_full v)
            {
                VertexOutput o;
                o.tint=v.color;
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.local=v.vertex.xyz;
                o.normal=v.normal;
                o.haze=smoothstep(27,91,-UnityObjectToViewPos(v.vertex).z)*.54h;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.worldNormal=UnityObjectToWorldNormal(v.normal);
                TRANSFER_SHADOW(o);
                return o;
            }

            // Mirror within each painted quadrant. Sample using the unfolded
            // derivatives so the seams don't select a coarse mip while moving.
            half3 paint(VertexOutput i)
            {
                half3 c=i.tint.rgb;
                half3 n=abs(i.normal);
                float2 uv=n.y>=max(n.x,n.z) ? i.local.xz :
                    (n.x>n.z ? i.local.zy : i.local.xy);
                bool grass=c.g>c.r*1.025 && c.g>c.b*1.18;
                bool wood=c.r>c.g*1.19 && c.g>c.b*1.15 && c.r<.83;
                bool stone=max(c.r,max(c.g,c.b))-min(c.r,min(c.g,c.b))<.18 && c.r<.76;
                float2 tile=grass ? float2(0,1) : wood ? float2(1,1) :
                    stone ? float2(0,0) : float2(1,0);
                // Warp broad patches gently to break up mirrored motifs on long banks.
                uv+=.34*sin(uv.yx*.83+uv*.37);
                uv*=grass ? .23 : wood ? .48 : .32;
                float2 dx=ddx(uv),dy=ddy(uv);
                float2 atlas=tile*.5+.012+.476*abs(frac(uv*.5)*2-1);
                half value=tex2Dgrad(_StoryBrush,atlas,dx*.476,dy*.476).r;
                half mean=grass ? .502 : wood ? .545 : stone ? .55 : .663;
                half fade=1-smoothstep(.022,.105,max(length(dx),length(dy)));
                // Expose warm straw between grass blades and cool flecks in stone.
                half3 grain=grass ? half3(1.32,1.01,.72) : wood ? half3(1.08,1.13,1.24) :
                    stone ? half3(.96,.86,.79) : half3(.88,.95,1.10);
                return 1+(value-mean)*fade*grain;
            }

            // Give docks and overhanging roots a reflection of their shade on the water.
            half3 waterLight(half3 color,float2 p)
            {
                half cover=tex2D(_GroundShade,p*_ShadeUV.xy+_ShadeUV.zw).r;
                return color*lerp(half3(1,1,1),_KeyLight,.35h)*(1-cover*half3(.35,.28,.18));
            }

            fixed4 frag(VertexOutput i) : SV_Target
            {
                half3 surface=i.tint.rgb;
                #if defined(MANGROVE_WATER)
                {
                    float2 p=i.world.xz;
                    float t=_Time.y;
                    float bends=landscapeNoise(p*.21);
                    float flow=landscapeNoise(float2(p.x*.48+bends,p.y*1.35+t*.17));
                    float wave=sin(p.y*5.1+p.x*1.3+bends*8+flow*3+t*.85);
                    float fade=1-smoothstep(.06,.5,max(fwidth(p.x),fwidth(p.y)));
                    surface=lerp(half3(.105,.32,.32),half3(.27,.55,.49),bends*.65+flow*.35);
                    surface+=half3(.105,.13,.11)*smoothstep(.74,1,wave)*smoothstep(.53,.88,flow)*fade;
                    // Paired wavelets expand from the swimming turtle, below the crossing signs.
                    float2 offset=(p-_ShellWake.xy)*float2(.88,1);
                    float radius=length(offset);
                    float rings=sin(radius*10-t*4+flow);
                    surface+=half3(.24,.31,.25)*_ShellWake.z*fade*smoothstep(.67,.99,rings)
                        *(1-smoothstep(1.25,3.25,radius));
                    float mist=smoothstep(30,87,length(p-_WorldSpaceCameraPos.xz));
                    return fixed4(lerp(waterLight(surface,p),_StoryMist,StoryVeil(i.world-_CourierFoot,mist)),1);
                }
                #elif defined(ASPEN_WATER)
                {
                    float2 p=i.world.xz;
                    // Broad, still pools break into short glints near the wooded banks.
                    float shore=max(abs(p.x)-13.0,p.y-15.0);
                    float canopy=landscapeNoise(p*float2(.33,.13));
                    float bank=smoothstep(-4,5,shore+canopy*4);
                    float wind=sin(p.x*1.7+p.y*.84+_Time.y*.74);
                    float ripple=sin(p.y*7+p.x*.64+canopy*5+wind*1.36+_Time.y*.85);
                    float reflections=smoothstep(.34,.80,canopy+ripple*.045)*bank;
                    surface=lerp(half3(.22,.52,.54),half3(.38,.63,.59),canopy);
                    surface=lerp(surface,half3(.52,.56,.34),reflections*.69);
                    float fade=1-smoothstep(.08,.42,max(fwidth(p.x),fwidth(p.y)));
                    float glints=smoothstep(.88,.99,ripple)*smoothstep(.52,.75,canopy)*smoothstep(-.35,.83,wind)*fade;
                    surface+=half3(.21,.20,.14)*glints+fade*.026*wind;
                    float mist=smoothstep(26,75,length(p-_WorldSpaceCameraPos.xz));
                    return fixed4(lerp(waterLight(surface,p),_StoryMist,StoryVeil(i.world-_CourierFoot,mist)),1);
                }
                #elif defined(BIOME_GROUND)
                {
                    float2 p=i.world.xz;
                    float broad=landscapeNoise(p*.54);

                    surface*=1+.138*(broad-.5);
                }
                #elif defined(TIDAL_WATER)
                {
                    float2 p=i.world.xz;
                    // Interpolated seabed follows the real coves and the two tidal shortcuts.
                    float t=_Time.y;
                    float islandX=clamp(round((p.x+15)/35),0,2)*35-15;
                    float2 margin=abs(p-float2(islandX,0))-float2(15,23);
                    margin=lerp(margin,abs(p)-float2(27,15),i.tint.g);
                    float chop=landscapeNoise(p*.42+float2(.14*t,0));
                    float shore=length(max(margin,0)) + chop*1.5;
                    float detail=1-smoothstep(.065,.38,max(fwidth(p.x),fwidth(p.y)));
                    float swell=sin(shore*2.45+t*1.42+chop*4);
                    float crest=sin(p.y*5.4+p.x*1.07+chop*8-t*1.6);
                    float depth=i.tint.r+.085*_TideFill*(1-i.tint.g);
                    float lace=abs(depth-.68-.095*swell-.24*(chop-.5));
                    float foam=(1-smoothstep(.024,.117,lace))*(.34+.5*chop);
                    float glint=smoothstep(.89,.99,crest)*smoothstep(.46,.81,chop);
                    surface=lerp(half3(.19,.76,.74),half3(.07,.39,.62),smoothstep(0,13,shore));
                    surface+=half3(.19,.14,.08)*(1-smoothstep(.5,1,depth));
                    surface+=detail*(.025*swell+.032*crest+.23*glint);
                    surface=lerp(surface,half3(.93,1,.94),detail*foam);
                    float mist=smoothstep(33,96,length(p-_WorldSpaceCameraPos.xz));
                    return fixed4(lerp(waterLight(surface,p),_StoryMist,StoryVeil(i.world-_CourierFoot,mist)),1);
                }
                #endif
                #if !defined(TIDAL_WATER)
                    // Interpolate the normal before lighting so highlights travel
                    // continuously over cheeks, foliage and curved roofs.
                    half3 n=normalize(i.worldNormal);
                    half3 eye=normalize(_WorldSpaceCameraPos-i.world);
                    half3 sun=_WorldSpaceLightPos0.xyz;
                    half wrap=smoothstep(-.74h,1.0h,dot(n,sun));
                    half3 light=lerp(_SkyFill,_KeyLight,wrap);
                    // Reflected light on lower faces, with a neutral fill for courier outfits.
                    light+=half3(.092,.056,.029)*saturate(-n.y);
                    light=lerp(light,half3(.85,.86,.97)+.28*wrap,.55*_Character);
                    half edge=1-saturate(dot(n,eye));
                    half sheen=saturate(dot(n,normalize(eye+sun)));
                    sheen*=sheen;
                    sheen*=sheen;
                    sheen*=sheen;
                    half gray=dot(surface,half3(.25,.62,.13));
                    surface=lerp(gray.xxx,surface,1.14h);
                    #if defined(BIOME_GROUND)
                        surface*=paint(i);
                        half occlusion=tex2D(_GroundShade,i.world.xz*_ShadeUV.xy+_ShadeUV.zw).r;
                        // Leave steep walls and facades clear of the floor projection.
                        occlusion*=smoothstep(.45h,.90h,n.y);
                        half gloss=.012h;
                    #else
                        half gloss=lerp(.064h,.135h,_Character);
                    #endif
                    // Roll off the brightest values to retain shape on snow and cream fur.
                    surface*=light*(1+.065h*_Character);
                    surface-=.56h*max(surface-.84h,0);
                    surface+=gloss*sheen*sheen*half3(1,.96,.84);
                    half rim=edge*edge*saturate(n.y+.42)*(.25+gray);
                    surface+=rim*(.16h*_KeyLight+half3(.29,.18,.07)*_Character);
                    half shade=(1-SHADOW_ATTENUATION(i))*(1-.85h*_Character);
                    // Short, soft footprint follows decks, slopes and moving platforms
                    // even on devices without a real-time shadow map.
                    float3 offset=i.world-_CourierFoot;
                    offset.y*=1.8;
                    half contact=saturate(1-dot(offset,offset)*1.45);
                    #if defined(BIOME_GROUND)
                        shade+=occlusion*.41*(1-shade);
                    #endif
                    shade=max(shade,.83*contact*contact*(1-_Character));
                    surface*=1-shade*half3(.66,.57,.39);
                #endif
                // Keep the trail ahead clear and let distant low ground dissolve
                // into mist. The skyline remains visible above it.
                return fixed4(lerp(surface,_StoryMist,StoryVeil(i.world-_CourierFoot,i.haze)),1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
