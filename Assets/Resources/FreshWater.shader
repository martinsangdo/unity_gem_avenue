Shader "Sunegg/Fresh Water"
{
    SubShader
    {
        Tags { "Queue"="Geometry+1" "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "StoryMist.cginc"
            float3 _CourierFoot;
            half3 _StoryMist, _KeyLight;
            struct Output
            {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                half4 tint:COLOR;
            };
            Output vert(appdata_full v)
            {
                Output o;
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                // Vertex alpha marks falling strands (0), splash (0.5), or still pool (1).
                if(v.color.a>.25 && v.color.a<.75)
                    o.world.y+=.072*sin(o.world.x*8+o.world.z*3+_Time.y*6);
                o.pos=UnityWorldToClipPos(o.world);
                o.tint=v.color;
                return o;
            }
            fixed4 frag(Output i):SV_Target
            {
                float3 p=i.world;
                float t=_Time.y;
                float phase;
                if(i.tint.a<.25)
                    phase=p.y*2.15+p.z*1.8+sin(p.x*9)+t*8;
                else
                    phase=p.z*6+p.x*1.4+sin(p.x*3+t*.8)-t*1.5;
                half detail=1-smoothstep(.35,2,fwidth(phase));
                half glint=smoothstep(.66,.99,sin(phase));
                half3 water=i.tint.rgb*lerp(half3(1,1,1),_KeyLight,.52h)+detail*(.035*sin(phase*.5)+glint*.17);
                half haze=smoothstep(27,91,-UnityWorldToViewPos(p).z)*.54h;
                return fixed4(lerp(water,_StoryMist,StoryVeil(p-_CourierFoot,haze)),1);
            }
            ENDCG
        }
    }
}
