Shader "Sakuya/TimeStop"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            float4 _StopCircle; // xy:時計、z:半径、w:幅。距離の単位は画面高さ。
            float4 _StopColor, _StopSilver;
            float4 _StopParams; // exposure, lift, distortion, rim brightness
            float4 _StopEdge; // rim width, transitioning, aspect, unused
            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 delta = (uv - _StopCircle.xy) * float2(_StopEdge.z, 1);
                float distanceToClock = length(delta);
                float edge = distanceToClock - _StopCircle.z;
                float band = saturate(1 - abs(edge) / _StopCircle.w) * _StopEdge.y;
                float2 direction = delta / max(distanceToClock, .00001);
                float2 shifted = saturate(uv + direction / float2(_StopEdge.z, 1) * band * _StopParams.z);
                half4 original = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, shifted);
                half luminance = dot(original.rgb, half3(.2126, .7152, .0722));
                half3 tint = lerp(_StopColor.rgb,half3(1,1,1),smoothstep(_StopSilver.x,_StopSilver.y,luminance)*_StopSilver.z);
                half3 silver = (luminance * _StopParams.x + _StopParams.y) * tint;
                float mask = (1 - smoothstep(-_StopEdge.x, _StopEdge.x, edge)) * step(.00001, _StopCircle.z);
                half3 color = lerp(original.rgb, silver, mask);
                color += _StopColor.rgb * (1 - smoothstep(0, _StopEdge.x, abs(edge))) * _StopParams.w * _StopEdge.y;
                return half4(color, original.a);
            }
            ENDHLSL
        }
    }
}
