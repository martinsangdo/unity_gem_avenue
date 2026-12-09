Shader "Sunegg/Meadow Tint"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local __ BIOME_GROUND MANGROVE_WATER TIDAL_WATER
            #include "UnityCG.cginc"
            fixed4 _Color;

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
            struct VertexOutput { float4 clip : SV_POSITION; half light : TEXCOORD0; fixed4 tint : COLOR; half haze : TEXCOORD1; float2 coast : TEXCOORD2; };
            VertexOutput vert(appdata_full v)
            {
                VertexOutput o;
                o.tint = v.color;
                o.coast = mul(unity_ObjectToWorld,v.vertex).xz;
                float depth = -UnityObjectToViewPos(v.vertex).z;
                o.haze = smoothstep(18, 68, depth) * .68h;
                o.clip = UnityObjectToClipPos(v.vertex);
                half3 normal = UnityObjectToWorldNormal(v.normal);
                o.light = 0.66h + 0.34h * saturate(dot(normal, normalize(half3(-0.4h,0.9h,-0.5h))));
                return o;
            }
            fixed4 frag(VertexOutput i) : SV_Target
            {
                half3 surface=i.tint.rgb*i.light;
                #if defined(MANGROVE_WATER)
                {
                    float2 p=i.coast;
                    float t=_Time.y;
                    float bends=landscapeNoise(p*.21);
                    float flow=landscapeNoise(float2(p.x*.48+bends,p.y*1.35+t*.17));
                    float wave=sin(p.y*5.1+p.x*1.3+bends*8+flow*3+t*.85);
                    float fade=1-smoothstep(.06,.5,max(fwidth(p.x),fwidth(p.y)));
                    surface=lerp(half3(.105,.32,.32),half3(.27,.55,.49),bends*.65+flow*.35);
                    surface+=half3(.105,.13,.11)*smoothstep(.74,1,wave)*smoothstep(.47,.77,flow)*fade;
                    float mist=smoothstep(30,87,length(p-_WorldSpaceCameraPos.xz));
                    return fixed4(lerp(surface,half3(.686,.867,.878),mist),1);
                }
                #elif defined(BIOME_GROUND)
                {
                    float2 p=i.coast;
                    float broad=landscapeNoise(p*.54);
                    float grain=landscapeNoise(p*6.5+float2(broad,broad));
                    float fade=1-smoothstep(.04,.24,max(fwidth(p.x),fwidth(p.y)));
                    surface*=.84+.30*broad+.15*(grain-.5)*fade;
                }
                #elif defined(TIDAL_WATER)
                {
                    float2 p=i.coast;
                    float islandX=clamp(round((p.x+15)/35),0,2)*35-15;
                    float2 margin=abs(p-float2(islandX,0))-float2(15,23);
                    float shore=max(0,length(max(margin,0)) + (landscapeNoise(p*.19)-.5)*2);
                    float ripple=sin(p.x*2.3+p.y*.87+_Time.y*1.5+sin(p.y*.71));
                    float swell=sin(shore*4-_Time.y*1.8+ripple*.65);
                    surface=lerp(half3(.21,.73,.71),half3(.075,.42,.58),smoothstep(0,12,shore));
                    float detail=1-smoothstep(.08,.45,max(fwidth(p.x),fwidth(p.y)));
                    surface+=detail*(.035*ripple+.16*smoothstep(.78,.98,swell)*(1-smoothstep(.3,4.5,shore)));
                }
                #endif
                return fixed4(lerp(surface, half3(.66,.84,.86), i.haze), 1);
            }
            ENDCG
        }
    }
}
