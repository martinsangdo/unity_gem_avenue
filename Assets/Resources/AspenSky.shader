Shader "Sunegg/Aspen Sky"
{
    Properties { _MainTex ("Painted cloud band", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half3 _StoryMist;
            struct SkyVertex { float4 clip : SV_POSITION; float3 direction : TEXCOORD0; };
            SkyVertex vert(appdata_base v)
            {
                SkyVertex o;
                o.clip=UnityObjectToClipPos(v.vertex);
                o.direction=v.vertex.xyz;
                return o;
            }
            fixed4 frag(SkyVertex i) : SV_Target
            {
                float3 ray=normalize(i.direction);
                float longitude=atan2(ray.x,ray.z)*.15915494+.5;
                // Four mirrored spans close the panorama without a wrap seam.
                float u=abs(frac(longitude*2+.21)*2-1);
                float v=saturate(.48+ray.y*1.54);
                half3 sky=tex2D(_MainTex,float2(u,v)).rgb;
                return fixed4(lerp(_StoryMist,sky,smoothstep(-.19,.045,ray.y)*.91),1);
            }
            ENDCG
        }
    }
}
