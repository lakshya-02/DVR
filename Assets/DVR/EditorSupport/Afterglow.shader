Shader "DVR/Afterglow"
{
    Properties { _Beat ("Beat", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Input { float4 pos:POSITION; float3 normal:NORMAL; float4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Output { float4 pos:SV_POSITION; half3 rgb:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            half _Beat;
            Output vert(Input v)
            {
                Output o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.pos);
                float3 n = UnityObjectToWorldNormal(v.normal);
                float3 view = normalize(WorldSpaceViewDir(v.pos));
                half rim = pow(1 - saturate(abs(dot(n,view))), 3);
                half key = saturate(dot(n,normalize(float3(-.48,.86,-.54))));
                half back = saturate(dot(n,normalize(float3(.6,.55,.6))));
                half3 light = half3(.21,.18,.32) + key * half3(1,.85,.68) + back * half3(.28,.6,.9);
                half3 lit = v.color.rgb * light + rim * half3(.055,.085,.15);
                o.rgb = lerp(lit, v.color.rgb * (.86 + .28 * _Beat), v.color.a);
                return o;
            }
            half4 frag(Output i):SV_Target { return half4(i.rgb,1); }
            ENDCG
        }
    }
}
