// Projection screen. Letterboxes any aspect, picks each eye's half for side-by-side or top-bottom
// 3D files, and displaces the surface by an AI depth map so flat video gains real per-eye parallax.
Shader "DVR/Screen"
{
    Properties
    {
        _MainTex ("Video", 2D) = "black" {}
        _Depth ("Depth (near = 1)", 2D) = "gray" {}
        _Visible ("Picture visible", Float) = 0
        _ContentAspect ("Content aspect", Float) = 1.7778
        _ScreenAspect ("Screen aspect", Float) = 1.7778
        _Layout ("Layout: 0 mono, 1 side-by-side, 2 top-bottom", Float) = 0
        _DepthAmount ("Depth amount (local units)", Float) = 0
        _PopOut ("Pop-out bias", Range(-0.5, 0.5)) = 0.1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _Depth;
            float _Visible, _ContentAspect, _ScreenAspect, _Layout, _DepthAmount, _PopOut;

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Screen UV -> content UV with letterbox or pillarbox. Outside [0,1] means bars.
            float2 ContentUV(float2 uv)
            {
                float ratio = _ContentAspect / max(_ScreenAspect, 0.01);
                float2 scale = ratio > 1 ? float2(1, ratio) : float2(1 / ratio, 1);
                return (uv - 0.5) * scale + 0.5;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(Varyings, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 position = input.position.xyz;
                if (_DepthAmount > 0 && _Visible > 0.5 && _Layout < 0.5)
                {
                    float2 uv = saturate(ContentUV(input.uv));
                    // A blurred mip keeps outlines from tearing; near (1) moves toward the viewer.
                    float depth = tex2Dlod(_Depth, float4(uv, 0, 2)).r;
                    position += input.normal * ((depth - 0.5 + _PopOut) * _DepthAmount);   // normals face the viewer
                }
                output.position = UnityObjectToClipPos(float4(position, 1));
                output.uv = input.uv;
                return output;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                if (_Visible < 0.5) return fixed4(0.063, 0.055, 0.051, 1);
                float2 uv = ContentUV(input.uv);
                if (any(uv < 0) || any(uv > 1)) return fixed4(0, 0, 0, 1);
                float eye = unity_StereoEyeIndex;
                if (_Layout > 1.5) uv.y = uv.y * 0.5 + (1 - eye) * 0.5;   // top half = left eye
                else if (_Layout > 0.5) uv.x = uv.x * 0.5 + eye * 0.5;    // left half = left eye
                return fixed4(tex2D(_MainTex, uv).rgb, 1);
            }
            ENDCG
        }
    }
}
