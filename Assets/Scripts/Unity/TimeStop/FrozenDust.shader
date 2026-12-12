Shader "Sakuya/FrozenDust"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 positionOS:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct V { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; float4 screen:TEXCOORD1; };
            CBUFFER_START(UnityPerMaterial)
            float4 _StopDustCircle; float4 _Twinkle; half4 _DustColor;
            CBUFFER_END
            V Vert(A i) { V o; o.positionCS=TransformObjectToHClip(i.positionOS.xyz); o.uv=i.uv; o.color=i.color; o.screen=ComputeScreenPos(o.positionCS); return o; }
            half4 Frag(V i):SV_Target
            {
                float2 screen=i.screen.xy/i.screen.w;
                float2 delta=(screen-_StopDustCircle.xy)*float2(_StopDustCircle.w,1);
                clip(_StopDustCircle.z-length(delta));
                float disc=saturate(1-dot(i.uv*2-1,i.uv*2-1));
                float twinkle=1-_Twinkle.y*(.5+.5*sin(_Time.y*_Twinkle.x*6.2831853+i.screen.x*173));
                return half4(_DustColor.rgb,i.color.a*disc*twinkle);
            }
            ENDHLSL
        }
    }
}
