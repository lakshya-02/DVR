// Temporal smoothing for the AI depth map: blends the newest estimate into the previous one.
Shader "Hidden/DVR/DepthBlend"
{
    Properties
    {
        _MainTex ("New depth", 2D) = "gray" {}
        _Previous ("Previous depth", 2D) = "gray" {}
        _Rate ("Blend rate", Range(0, 1)) = 0.35
    }

    SubShader
    {
        ZTest Always Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _MainTex, _Previous;
            float _Rate;

            fixed4 Frag(v2f_img input) : SV_Target
            {
                float fresh = tex2D(_MainTex, input.uv).r;
                float previous = tex2D(_Previous, input.uv).r;
                // A large jump everywhere usually means a scene cut: follow it quickly.
                float rate = abs(fresh - previous) > 0.35 ? 0.8 : _Rate;
                return lerp(previous, fresh, rate).xxxx;
            }
            ENDCG
        }
    }
}
