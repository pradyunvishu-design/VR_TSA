Shader "PULSE/Gallery/Venue window"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Room", 2D) = "black" {}
        [NoScaleOffset] _Front ("Detail", 2D) = "black" {}
        _Depth ("Depth in metres and floor fade", Vector) = (.018,.043,.14,.32)
        _Parallax ("View shift", Range(0,1)) = 1
    }

    SubShader
    {
        // Object-space eye coordinates require a distinct local frame for each portal.
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _MainTex, _Front;
            float4 _Depth;
            float _Parallax;

            struct Vertex
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Interpolator
            {
                float4 position : SV_POSITION;
                float4 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Interpolator vert(Vertex v)
            {
                Interpolator o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.position = UnityObjectToClipPos(v.vertex);
                // The pane faces local -Z. Restore its authored scale and reference
                // vertical drift to a 1.70 m eye, 1.85 m below the pane's centre.
                const float2 metres = float2(2.12, 1.06);
                float3 eye = mul(unity_WorldToObject, float4(_WorldSpaceCameraPos, 1)).xyz;
                float2 slope = (eye.xy * metres + float2(0, 1.85)) / max(1.45, -eye.z);
                float2 limit = slope / float2(.70, .35);
                float2 drift = slope * rsqrt(1 + limit * limit) * saturate(_Parallax) / metres;
                // Paired Blender views include 4% spare image at each edge.
                float2 centre = .5 + (v.uv - .5) * .92;
                o.uv.xy = centre - drift * _Depth.x;
                o.uv.zw = centre - drift * _Depth.y;
                return o;
            }

            half4 frag(Interpolator i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 detail = tex2D(_Front, i.uv.xy);
                // The room contains real contact shadows. Keep the ground under
                // the front furniture at its depth before revealing the far wall.
                float weight = smoothstep(_Depth.z, _Depth.w, i.uv.y);
                half3 room = tex2D(_MainTex, lerp(i.uv.xy, i.uv.zw, weight)).rgb;
                return half4(lerp(room, detail.rgb, detail.a), 1);
            }
            ENDCG
        }
    }

    Fallback Off
}
