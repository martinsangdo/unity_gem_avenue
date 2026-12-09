Shader "Sunegg/Meadow Tint"
{
    Properties { _Color ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            half _CoastalWater;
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
                if (_CoastalWater>.5h)
                {
                    float2 p=i.coast;
                    float islandX=clamp(round((p.x+15)/35),0,2)*35-15;
                    float2 margin=abs(p-float2(islandX,0))-float2(15,23);
                    float shore=length(max(margin,0));
                    float ripple=sin(p.x*2.3+p.y*.87+_Time.y*1.5+sin(p.y*.71));
                    float swell=sin(shore*4-_Time.y*1.8+ripple*.65);
                    surface=lerp(half3(.21,.73,.71),half3(.075,.42,.58),smoothstep(0,12,shore));
                    surface+=.045*ripple+.23*smoothstep(.78,.98,swell)*(1-smoothstep(.3,4.5,shore));
                }
                return fixed4(lerp(surface, half3(.66,.84,.86), i.haze), 1);
            }
            ENDCG
        }
    }
}
