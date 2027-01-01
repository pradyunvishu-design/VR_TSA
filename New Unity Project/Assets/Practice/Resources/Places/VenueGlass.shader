Shader "PULSE/Places/Glazing"
{
    Properties
    {
        _WingClipMin ("Opening minimum", Vector) = (0,0,0,0)
        _WingClipMax ("Opening maximum", Vector) = (0,0,0,0)
        _WingClipOn ("Opening enabled", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            float4 _WingClipMin, _WingClipMax;
            float _WingClipOn;
            struct Input
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Output vert(Input v)
            {
                Output o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }
            fixed4 frag(Output i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (_WingClipOn > .5 && all(i.world > _WingClipMin.xyz) && all(i.world < _WingClipMax.xyz))
                    discard;
                half3 eye = normalize(_WorldSpaceCameraPos - i.world);
                half edge = 1 - saturate(abs(dot(normalize(i.normal), eye)));
                half squared = edge * edge;
                half grazing = squared * squared;
                half sky = smoothstep(-.3h, .6h, reflect(-eye, i.normal).y);
                return fixed4(lerp(half3(.33h, .48h, .48h), half3(.86h, .93h, 1), sky), .075h + .24h * grazing);
            }
            ENDCG
        }
    }
}
