Shader "Sakuya/Illustration"
{
    Properties { _MainTex ("Illustration", 2D) = "white" {} _Color ("Tint", Color) = (1,1,1,1) _FixableOutline ("Fixable outline", Float) = 0 _FxUnlit ("Unlit FX", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination blend", Float) = 10
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 8
        _SoftFx ("Soft line", Float) = 0 _SoftDisc ("Soft shadow", Float) = 0
        _RoomFit ("Room fit", Float) = 0 _FixableBoard ("Fixable", Float) = 0
        _BoardAmbient ("Board ambient", Color) = (.60,.48,.38,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha [_DstBlend]
            // 板は既存の px クリップと描画順で重ねる。立った板の下半分が
            // 3D の卓上・床に埋まって欠けるのを防ぐ。
            ZTest [_ZTest]
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half4 color : COLOR; };
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _FixableOutline, _FxUnlit, _SoftFx, _SoftDisc, _RoomFit, _FixableBoard;
            float4 _BoardAmbient;
            CBUFFER_END
            float _StopOutlineAlpha, _StopOutlinePixels, _WorldStopped;
            int _RoomLightCount;
            // 板を外へ広げた部分で、Clamp テクスチャの端を引き延ばさない。
            half4 SampleBoard(float2 uv)
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(uv));
                c.a *= step(0,uv.x)*step(uv.x,1)*step(0,uv.y)*step(uv.y,1);
                return c;
            }
            float4 _RoomLightPositions[3], _RoomLightColors[3];
            float _RoomLightStrength, _RoomLightCap;
            Varyings vert(Attributes input) { Varyings o; o.positionCS = TransformObjectToHClip(input.positionOS.xyz); o.uv = input.uv; o.color = input.color; o.positionWS = TransformObjectToWorld(input.positionOS.xyz); return o; }
            half4 frag(Varyings input) : SV_Target
            {
                half4 color = SampleBoard(input.uv) * _Color * input.color;
                float3 lightTint = 0;
                for (int i = 0; i < min(_RoomLightCount, 3); i++)
                {
                    float attenuation = saturate(1 - distance(input.positionWS, _RoomLightPositions[i].xyz) / _RoomLightPositions[i].w);
                    lightTint += _RoomLightColors[i].rgb * attenuation * attenuation;
                }
                float fit = _RoomFit * (1-_FxUnlit);
                float preserve = _FixableBoard * _WorldStopped;
                float3 illumination = lerp(1, _BoardAmbient.rgb, fit) + min(lightTint * _RoomLightStrength, _RoomLightCap) * (1-_FxUnlit);
                color.rgb *= lerp(illumination, 1, preserve);
                color.a *= lerp(1, pow(saturate(1-abs(input.uv.y*2-1)),2), _SoftFx);
                color.a *= lerp(1, pow(saturate(1-length(input.uv*2-1)),2), _SoftDisc);
                if (_FixableOutline > 0 && _StopOutlineAlpha > 0)
                {
                    // UV の画面微分で、解像度・奥行きに依存しない実ピクセルの太さにする。
                    float2 dx = ddx(input.uv) * _StopOutlinePixels;
                    float2 dy = ddy(input.uv) * _StopOutlinePixels;
                    half outer = 0;
                    outer = max(outer,SampleBoard(input.uv+dx).a); outer = max(outer,SampleBoard(input.uv-dx).a);
                    outer = max(outer,SampleBoard(input.uv+dy).a); outer = max(outer,SampleBoard(input.uv-dy).a);
                    float2 da = (dx+dy)*.70710678, db = (dx-dy)*.70710678;
                    outer = max(outer,SampleBoard(input.uv+da).a); outer = max(outer,SampleBoard(input.uv-da).a);
                    outer = max(outer,SampleBoard(input.uv+db).a); outer = max(outer,SampleBoard(input.uv-db).a);
                    half outline = saturate(outer - SampleBoard(input.uv).a) * _StopOutlineAlpha * _Color.a;
                    half alpha = color.a + outline * (1-color.a);
                    color.rgb = (color.rgb*color.a + outline*(1-color.a)) / max(alpha,.00001);
                    color.a = alpha;
                }
                return color;
            }
            ENDHLSL
        }
    }
}
