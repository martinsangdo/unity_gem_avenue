Shader "Sunegg/Orchard"
{
    Properties
    {
        _MainTex ("Surface", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _Coverage ("MSAA coverage", Float) = 0
        _Cutoff ("Leaf cutout", Range(0,1)) = .45
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        AlphaToMask [_Coverage]
        CGPROGRAM
        #pragma surface surf Lambert keepalpha addshadow noforwardadd nolightmap finalcolor:OrchardMist
        #include "../StoryMist.cginc"
        sampler2D _MainTex;
        half4 _Color;
        half _Cutoff;
        float3 _CourierFoot;
        half3 _StoryMist;
        struct Input { float2 uv_MainTex; float3 worldPos; };

        // Match MeadowTint's distance veil so plants stay attached to the fading island.
        void OrchardMist(Input IN, SurfaceOutput o, inout fixed4 color)
        {
            float3 delta=IN.worldPos-_CourierFoot;
            half haze=smoothstep(27,91,-UnityWorldToViewPos(IN.worldPos).z)*.54h;
            // Use partial sample coverage only along the clipped leaf boundary.
            color.a=saturate(.5h+(o.Alpha-_Cutoff)*2.5h);
            color.rgb=lerp(color.rgb,_StoryMist,StoryVeil(delta,haze));
        }
        void surf(Input IN, inout SurfaceOutput o)
        {
            half4 tex=tex2D(_MainTex,IN.uv_MainTex);
            clip(tex.a-_Cutoff);
            o.Albedo=tex.rgb*_Color.rgb*.74;
            o.Emission=tex.rgb*_Color.rgb*.32+half3(.022,.049,.072);
            o.Alpha=tex.a;
        }
        ENDCG
    }
}
