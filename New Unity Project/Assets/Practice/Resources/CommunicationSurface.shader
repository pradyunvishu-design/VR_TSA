// Personal controls only. Never assign this to equipment, room signage or a patient.
Shader "PULSE/Personal controls"
{
    Properties
    {
        [PerRendererData] _MainTex ("Glyphs and images", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _TextureSampleAdd ("Alpha-only font offset", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Overlay+120" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Present
            #pragma fragment Paint
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Input
            {
                float4 vertex: POSITION;
                float4 tint: COLOR;
                float2 uv: TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Surface
            {
                float4 position: SV_POSITION;
                half4 tint: COLOR0;
                float2 uv: TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            half4 _Color, _TextureSampleAdd;
            sampler2D _MainTex;
            Surface Present(Input v)
            {
                Surface o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Surface,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.position=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                o.tint=v.tint*_Color;
                return o;
            }
            half4 Paint(Surface i): SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return (tex2D(_MainTex,i.uv)+_TextureSampleAdd)*i.tint;
            }
            ENDCG
        }
    }
}
