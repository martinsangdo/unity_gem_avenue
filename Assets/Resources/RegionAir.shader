Shader "Sunegg/Region Air"
{
    Properties
    {
        _Tint ("Tint",Color)=(1,1,1,1)
        _Motion ("Drift and shape",Vector)=(0,1,.08,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float3 _CourierFoot;
            float4 _Motion;
            half4 _Tint;
            struct Output { float4 pos:SV_POSITION; half2 uv:TEXCOORD0; half fade:TEXCOORD1; };
            Output vert(appdata_base input)
            {
                Output o;
                float3 seed=input.vertex.xyz;
                float t=_Time.y*(.78+seed.y*.46);
                float sway=t*1.4+seed.x*34;
                float2 drift=float2(t*_Motion.x+.45*sin(sway),.63*cos(.73*sway));
                // Wrap at the invisible rim, with a clear space around the player.
                float2 offset=frac(seed.xz+(drift-_CourierFoot.xz)/36+.5)*36-18;
                float cycle=frac(seed.y+t*_Motion.y/6);
                float d=length(offset);
                float3 p=_CourierFoot+float3(offset.x,.35+cycle*6,offset.y);
                float4 view=mul(UNITY_MATRIX_V,float4(p,1));
                o.fade=.84*smoothstep(3,6,d)*(1-smoothstep(13,18,d))
                    *smoothstep(0,.16,min(cycle,1-cycle))*smoothstep(6,12,-view.z);
                float2 corner=input.texcoord.xy;
                float2 quad=corner*_Motion.z*float2(_Motion.w,1)*(.68+.64*seed.z);
                float s,c;
                sincos(sway+seed.z*8,s,c);
                view.xy+=float2(c*quad.x-s*quad.y,s*quad.x+c*quad.y);
                o.uv=corner;
                o.pos=mul(UNITY_MATRIX_P,view);
                return o;
            }
            fixed4 frag(Output i):SV_Target
            {
                half r=dot(i.uv,i.uv);
                return half4(_Tint.rgb,i.fade*(1-smoothstep(.16,1,r)));
            }
            ENDCG
        }
    }
}
