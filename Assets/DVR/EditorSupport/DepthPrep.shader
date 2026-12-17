// Prepares a video frame for Depth Anything: ImageNet mean/std normalisation into a half-float target.
// Done here rather than in the model graph: fusing it with the imported ONNX model trips the
// Inference Engine 2.6 graph optimiser.
Shader "Hidden/DVR/DepthPrep"
{
    Properties { _MainTex ("Video", 2D) = "black" {} }

    SubShader
    {
        ZTest Always Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;

            float4 Frag(v2f_img input) : SV_Target
            {
                float3 rgb = tex2D(_MainTex, input.uv).rgb;
                return float4((rgb - float3(0.485, 0.456, 0.406)) / float3(0.229, 0.224, 0.225), 1);
            }
            ENDCG
        }
    }
}
