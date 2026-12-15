Shader "Sakuya/Rhythm/FrozenUI"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FrozenTint ("Frozen tint", Color) = (0.72,0.84,1,1)
        _Silhouette ("Colored silhouette", Range(0,1)) = 0
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 local : TEXCOORD1; float4 screen : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            sampler2D _MainTex;
            fixed4 _Color, _TextureSampleAdd, _FrozenTint;
            float4 _ClipRect;
            float _RhythmFrozenStrength, _RhythmFrozenRadius, _RhythmFrozenGold, _Silhouette;
            float4 _RhythmFrozenCenter;
            float4 _RhythmFrozenAmber, _RhythmFrozenMid, _RhythmFrozenCream;
            v2f vert(appdata v)
            {
                v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.local = v.vertex; o.vertex = UnityObjectToClipPos(v.vertex); o.screen = ComputeScreenPos(o.vertex); o.uv = v.uv; o.color = v.color*_Color; return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = (tex2D(_MainTex,i.uv)+_TextureSampleAdd)*i.color;
                c.rgb = lerp(c.rgb,i.color.rgb,_Silhouette);
                float gray = dot(c.rgb,float3(0.299,0.587,0.114));
                float3 golden = lerp(_RhythmFrozenAmber.rgb,_RhythmFrozenMid.rgb,smoothstep(0.05,0.6,gray));
                golden = lerp(golden,_RhythmFrozenCream.rgb,smoothstep(0.6,1,gray));
                // Gold-only depth, measured from the clock in screen space.
                float2 screenUV = i.screen.xy/i.screen.w;
                float2 centerUV = _RhythmFrozenCenter.xy/_ScreenParams.xy;
                float2 farEdge = max(centerUV,1-centerUV);
                float radial = saturate(length((screenUV-centerUV)/max(farEdge,float2(0.001,0.001))));
                float depth = lerp(1.15,0.75,smoothstep(0,1,radial));
                // Preserve depth in shadows, easing it away from linen and white outlines.
                golden *= lerp(depth,1,smoothstep(0.5,1,gray));
                float3 frozen = lerp(gray*_FrozenTint.rgb,golden,saturate(_RhythmFrozenGold));
                c.rgb = lerp(c.rgb,frozen,saturate(_RhythmFrozenStrength) * (1-_Silhouette) * step(distance(i.screen.xy/i.screen.w*_ScreenParams.xy,_RhythmFrozenCenter.xy),_RhythmFrozenRadius));
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.local.xy,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a-0.001);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
