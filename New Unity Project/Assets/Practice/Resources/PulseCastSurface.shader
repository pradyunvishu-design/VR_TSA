Shader "PULSE/Cast/Cloth and skin"
{
    Properties
    {
        _MainTex ("Baked real-time atlas", 2D) = "white" {}
        _Cutoff ("Hair and lash threshold", Range(0,1)) = 0.34
        _ArmLimit ("Sleeve limit", Float) = 2
        _Cold ("Hand pallor", Range(0,1)) = 0
        _OuterLayer ("Work and winter cover", Vector) = (0,0,0,0)
        [HideInInspector] _FocusFade ("Care focus", Range(0,1)) = 0
        _Reaction ("Facial reaction", Range(0,1)) = 0
        _Tint ("Material color", Color) = (1,1,1,1)
        _Jacket ("Upper fabric variation", Color) = (1,1,1,0)
        _Woven ("Woven dressing", Range(0,1)) = 0
        _Stain ("Absorbed stain", Range(0,1)) = 0
        _Fresh ("Fresh seepage", Range(0,1)) = 0
        _Pallor ("Cheek desaturation", Range(0,1)) = 0
        _Bounce ("Ambient fill", Color) = (0.23,0.22,0.21,1)
    }

    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
        LOD 200
        Cull Off

        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        half _Cutoff, _ArmLimit, _Cold;
        half _Reaction, _Woven, _Stain, _Fresh, _Pallor, _FocusFade;
        half4 _Bounce, _Tint, _Jacket, _OuterLayer;

        // Short opaque dither transition for spectators only. Both eyes, mesh
        // levels and the shadow pass use the same fade value.
        inline void FocusCoverage(float2 pixel)
        {
            if (_FocusFade > 0)
                clip(frac(52.982 * frac(dot(floor(pixel), float2(.06711056, .00583715)))) - _FocusFade);
        }

        // Both mesh levels use the same UV layout. UV1 is authored with the original
        // clothing weights so the treatment masks move with the actual arm and fingers.
        inline half4 ReadAtlas(float4 uv, half conceal)
        {
            half4 surface = tex2D(_MainTex, uv.xy);
            clip(min(.5h - conceal, min(surface.a - _Cutoff, _ArmLimit - (half)uv.z)));
            return surface;
        }
        ENDCG

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodynlightmap nodirlightmap novertexlight
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityLightingCommon.cginc"
            #include "AutoLight.cginc"

            struct Input
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 atlas : TEXCOORD0;
                float2 region : TEXCOORD1;
                float2 layer : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varying
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float3 world : TEXCOORD2;
                SHADOW_COORDS(3)
                UNITY_FOG_COORDS(4)
                half conceal : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varying vert(Input v)
            {
                Varying o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Varying, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = float4(v.atlas, v.region);
                o.conceal = dot(v.layer, _OuterLayer.xy);
                TRANSFER_SHADOW(o)
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            half4 frag(Varying i, half front : VFACE) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                FocusCoverage(i.pos.xy);
                half3 color = ReadAtlas(i.uv, i.conceal).rgb * _Tint.rgb;
                // Only the upper-garment quadrant is eligible for a colourway change.
                // Never recolour skin, shoes, eyes or treatment cues.
                half garment = step(.5h, i.uv.x) * step(.5h, i.uv.y) * _Jacket.a;
                half value = dot(color, half3(.299h,.587h,.114h));
                color = lerp(color, _Jacket.rgb * (.22h + value * .78h), garment);
                if (_Reaction > .001h)
                {
                    // Use the unwrapped cheeks from the supplied MPFB atlas. This stays
                    // attached to the face as the learner walks around the person.
                    float2 cheek = float2(i.uv.x - .592, abs(i.uv.y - .316) - .083);
                    float patch = 1 - smoothstep(.016, .052, length(cheek * float2(.92, 1.3)));
                    float2 cell = frac(cheek * float2(57, 60) + .4 * sin(cheek.yx * 80)) - .5;
                    float welts = 1 - smoothstep(.14, .36, length(cell));
                    float redness = patch * (.3 + .67 * welts) * _Reaction;
                    color += redness * half3(.20h, .012h, .026h);
                    color.gb *= 1 - redness * .27h;
                }
                if (_Pallor > .001h)
                {
                    float2 cheek = float2(i.uv.x - .592, abs(i.uv.y - .316) - .083);
                    half mask = 1 - smoothstep(.020, .077, length(cheek * float2(.92, 1.3)));
                    color = lerp(color, value.xxx * 1.08h, mask * _Pallor * .62h);
                }
                if (_Woven > .5h)
                {
                    float thread = i.uv.y * 38;
                    float weave = .033 * cos(thread * 6.283) * saturate(1 - 2*fwidth(thread));
                    color *= .96 + weave + .04 * cos(i.uv.y * 31.4);
                    if (_Stain > .001h)
                    {
                        // A fixed pattern in the sleeve UVs follows the arm through
                        // every pose. Only the wet centre changes with the pulse.
                        float2 p = (i.uv.xy - .5) * float2(2.14, 1);
                        float2 fibres = sin(p.yx * float2(48, 32) + p * 9);
                        p += .017 * fibres + .009 * sin(p.yx * 95 + fibres * 2);
                        p.x += .18 * p.y;
                        float radial = length(p);
                        float wick = length((p + float2(.048, .084)) * float2(1.55, .76));
                        float edge = min(radial, wick + .038) / max(.02h, _Stain);
                        float feather = max(.025, fwidth(edge));
                        half tint = (1 - smoothstep(.25 - feather, .39 + feather, edge)) * saturate(_Stain * 5);
                        half core = 1 - smoothstep(.105, .32, edge);
                        half wet = _Fresh * (1 - smoothstep(.02, .11 + .19 * _Fresh, edge));
                        half3 dye = lerp(half3(.47h,.175h,.14h), half3(.235h,.056h,.059h), core);
                        dye = lerp(dye, half3(.64h,.067h,.079h), wet);
                        color = lerp(color, dye * (.96h + weave), tint);
                    }
                }
                half3 cold = half3(.82h, .84h, .85h);
                color = lerp(color, cold, saturate(_Cold * i.uv.w) * .76h);
                half3 n = normalize(i.normal) * (front >= 0 ? 1 : -1);
                half3 eye = normalize(UnityWorldSpaceViewDir(i.world));
                half3 sun = normalize(UnityWorldSpaceLightDir(i.world));
                half wrap = saturate((dot(n, sun) + .22h) / 1.22h);
                half3 ambient = max(_Bounce.rgb, ShadeSH9(half4(n,1))) * lerp(.86h, 1.1h, n.y * .5h + .5h);
                half shadow = SHADOW_ATTENUATION(i);
                half3 lighting = min(ambient, .88h) + _LightColor0.rgb * wrap * shadow * .72h;
                half rim = (1 - saturate(dot(eye,n)));
                half4 output = half4(color * lighting + (.026h * rim * rim * wrap), 1);
                UNITY_APPLY_FOG(i.fogCoord, output);
                return output;
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing
            struct ShadowOut
            {
                V2F_SHADOW_CASTER;
                float4 uv : TEXCOORD2;
                half conceal : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            ShadowOut vertShadow(appdata_full v)
            {
                ShadowOut o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(ShadowOut, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.uv = float4(v.texcoord.xy, v.texcoord1.xy);
                o.conceal = dot(v.texcoord2.xy, _OuterLayer.xy);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 fragShadow(ShadowOut i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                FocusCoverage(i.pos.xy);
                ReadAtlas(i.uv, i.conceal);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback Off
}
