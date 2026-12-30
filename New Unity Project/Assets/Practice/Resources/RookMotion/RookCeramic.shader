Shader "PULSE/ROOK/Ceramic"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Character palette", 2D) = "white" {}
        _BadgeLight ("Heart and optic lamp", Range(0, 1)) = 0.27
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "UnityLightingCommon.cginc"

            sampler2D _MainTex;
            half _BadgeLight;

            struct Input
            {
                float4 vertex : POSITION;
                half3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Surface
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 view : TEXCOORD2;
                half3 lamp : TEXCOORD3;
                UNITY_FOG_COORDS(4)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Surface Vertex(Input v)
            {
                Surface o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Surface, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.clip = UnityObjectToClipPos(v.vertex);
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.uv = v.uv;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.view = UnityWorldSpaceViewDir(world);
                o.lamp = UnityWorldSpaceLightDir(world);
                UNITY_TRANSFER_FOG(o, o.clip);
                return o;
            }

            half4 Fragment(Surface i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 paint = tex2D(_MainTex, i.uv).rgb;
                half3 n = normalize(i.normal);
                half3 v = normalize(i.view);
                half3 l = i.lamp * rsqrt(max(0.0001h, dot(i.lamp, i.lamp)));
                half3 h = v + l;
                h *= rsqrt(max(0.0001h, dot(h, h)));
                // The only green swatches in the original palette belong to
                // the heart and central lamp. White ceramic stays unlit by them.
                half mint = saturate((paint.g - max(paint.r, paint.b) - 0.06h) * 8.0h);
                half3 fill = 0.37h + 0.39h * saturate(ShadeSH9(half4(n, 1.0h)));
                half diffuse = saturate((dot(n, l) + 0.18h) * 0.85h);
                half fresnel = 1.0h - saturate(dot(n, v));
                half3 key = min(_LightColor0.rgb, 1.4h);
                half3 color = paint * (fill + key * diffuse * 0.50h + mint * _BadgeLight);
                color += key * 0.105h * pow(saturate(dot(n, h)), 36.0h);
                color += half3(0.040h, 0.065h, 0.073h) * fresnel * fresnel;
                half4 result = half4(color, 1.0h);
                UNITY_APPLY_FOG(i.fogCoord, result);
                return result;
            }
            ENDCG
        }
    }
    FallBack Off
}
