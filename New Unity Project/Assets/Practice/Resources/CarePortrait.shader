Shader "Hidden/PULSE/Care Portrait"
{
    Properties { _MainTex ("Scene", 2D) = "white" {} }
    SubShader
    {
        ZWrite Off Cull Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        float _Strength, _FarEdge, _UseDepth;
        sampler2D _MainTex, _PulseSoft;
        float4 _MainTex_TexelSize;
        #if defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
        #else
            sampler2D _CameraDepthTexture;
        #endif

        float eyeDepth(float2 uv)
        {
            #if defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)
                return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv));
            #else
                return LinearEyeDepth(tex2D(_CameraDepthTexture,uv).r);
            #endif
        }

        half3 ring(sampler2D source, float2 uv, float2 d)
        {
            float2 a = d*float2(.92,.38), b = d*float2(-.38,.92);
            return .25 * (tex2D(source,uv+a).rgb + tex2D(source,uv-a).rgb +
                tex2D(source,uv+b).rgb + tex2D(source,uv-b).rgb);
        }
        half4 soften(v2f_img i) : SV_Target
        {
            return half4(ring(_MainTex,i.uv,abs(_MainTex_TexelSize.xy)*2.4),1);
        }
        half4 compose(v2f_img i) : SV_Target
        {
            float2 uv=i.uv;
            half4 sharp=tex2D(_MainTex,uv);
            float depth=eyeDepth(uv);
            float weight=smoothstep(_FarEdge,_FarEdge+1.25,depth)*_Strength;
            float2 d=abs(_MainTex_TexelSize.xy);
            half3 soft=.5*(ring(_PulseSoft,uv,4.8*d)+ring(_PulseSoft,uv,2.8*d*float2(1,-1)));
            half luma=dot(soft,half3(.2126,.7152,.0722));
            soft=lerp(soft,luma.xxx,.13)*half3(.78,.82,.85);
            return half4(lerp(sharp.rgb,soft,weight),sharp.a);
        }
        ENDCG
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment soften
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment compose
            ENDCG
        }
        Pass
        {
            ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma vertex curtain
            #pragma fragment shade
            struct Input { uint vertexID:SV_VertexID; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Result { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Result curtain(Input v)
            {
                Result o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Result,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float4 p=mul(UNITY_MATRIX_P,float4(0,0,-_FarEdge,1));
                p.xy=float2(v.vertexID==1?3:-1,v.vertexID==2?3:-1)*p.w;
                o.uv=.5+.5*p.xy/p.w;
                #if UNITY_UV_STARTS_AT_TOP
                    o.uv.y=1-o.uv.y;
                #endif
                o.pos=p;
                return o;
            }
            half4 shade(Result i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float fade=1;
                if (_UseDepth>.5) fade=smoothstep(_FarEdge,_FarEdge+1.75,eyeDepth(i.uv));
                return half4(.01,.038,.055,_Strength*.31*fade);
            }
            ENDCG
        }
    }
}
