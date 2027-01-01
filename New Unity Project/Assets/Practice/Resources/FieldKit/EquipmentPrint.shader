Shader "PULSE/Field equipment"
{
    Properties { _MainTex ("Printed surfaces", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodynlightmap nodirlightmap novertexlight
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "UnityLightingCommon.cginc"
            #include "AutoLight.cginc"
            sampler2D _MainTex;
            struct Vertex
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                float2 finish : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Fragment
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float3 world : TEXCOORD2;
                SHADOW_COORDS(3)
                UNITY_FOG_COORDS(4)
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Fragment vert(Vertex v)
            {
                Fragment o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Fragment,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = float4(v.uv, v.finish);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.world = mul(unity_ObjectToWorld,v.vertex).xyz;
                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(Fragment i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 n = normalize(i.normal);
                half3 light = normalize(UnityWorldSpaceLightDir(i.world));
                half3 eye = normalize(UnityWorldSpaceViewDir(i.world));
                half3 colour = tex2D(_MainTex,i.uv.xy).rgb;
                half rough = saturate(i.uv.z);
                half gloss = 1 - rough;
                half direct = saturate((dot(light,n) + .12h) * .89h);
                half3 ambient = clamp(ShadeSH9(half4(n,1)), .22h, .72h);
                half3 bounce = ambient * (.93h + n.y*.13h);
                half3 sun = _LightColor0.rgb * SHADOW_ATTENUATION(i);
                half glossAngle = saturate(dot(n, normalize(light+eye)));
                half highlight = pow(max(glossAngle,.001h), 7 + 102*gloss*gloss);
                half rim = 1 - saturate(dot(eye,n));
                half spec = highlight * gloss * gloss * .35h;
                // Broad overhead strip reflections follow the view on moulded
                // and brushed surfaces. Woven materials keep a soft grazing sheen.
                half3 refl = reflect(-eye,n);
                half strip = saturate(1 - abs(refl.y - .56h) * (3 + 5 * gloss));
                half brdf = gloss * gloss;
                half3 studio = half3(.81h,.93h,1) * (.032h + strip*strip*.21h);
                half3 diffuse = bounce + sun * direct * .75h;
                // Compress the top of the lighting range so the print survives in snow.
                half3 excess = max(0, diffuse - .91h);
                diffuse -= excess * (.74h * excess / (.14h + excess));
                half3 paint = colour * diffuse;
                paint += spec * min(sun,1.3h) + studio * brdf;
                paint += rim * rim * (gloss * .098h + rough * rough * colour * .17h);
                // Only the practice phone screen has a modest self-lit contribution.
                half4 result = half4(lerp(paint,colour,saturate(i.uv.w)),1);
                UNITY_APPLY_FOG(i.fogCoord,result);
                return result;
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Shadow
            {
                V2F_SHADOW_CASTER;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Shadow vert(appdata_base v)
            {
                Shadow o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Shadow,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o);
                return o;
            }
            half4 frag(Shadow i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
}
