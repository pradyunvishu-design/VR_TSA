Shader "Hidden/PULSE/Instrument Study"
{
    Properties { _MainTex ("Instrument print", 2D) = "white" {} }
    SubShader
    {
        Pass
        {
            Cull Off
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Varying { float4 pos:SV_POSITION; half3 normal:TEXCOORD0; float2 uv:TEXCOORD1; };
            Varying vert(appdata_base v)
            {
                Varying o;
                float3 p = mul(unity_ObjectToWorld, v.vertex).xyz;
                #if UNITY_UV_STARTS_AT_TOP
                    p.y = -p.y;
                #endif
                // The mesh has already been fitted to a unit tile, looking along +Z.
                #if defined(UNITY_REVERSED_Z)
                    p.z = .5 - .20*p.z;
                #else
                    p.z = .5 + .20*p.z;
                #endif
                o.pos = float4(p.xy*.88,p.z,1);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.texcoord.xy;
                return o;
            }
            half4 frag(Varying i):SV_Target
            {
                half3 n = normalize(i.normal);
                half rim = 1 - saturate(abs(n.z));
                half3 pigment = tex2D(_MainTex,i.uv).rgb;
                half key = saturate(dot(n,half3(-.48,.66,-.58)));
                half3 base = pigment * (.48 + .68*key) * half3(.82,1,1);
                return half4(base + half3(.02,.48,.58)*(.10 + .86*rim*rim),1);
            }
            ENDCG
        }
        // A shallow, illuminated stand behind the instrument, shared by both displays.
        Pass
        {
            Cull Off ZTest Always ZWrite Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex stand
            #pragma fragment light
            #include "UnityCG.cginc"
            struct Plane { float4 pos:SV_POSITION; float2 xy:TEXCOORD0; };
            Plane stand(uint id:SV_VertexID)
            {
                Plane o;
                o.xy=float2(id==1?3:-1,id==2?3:-1);
                o.pos=float4(o.xy,0,1);
                #if UNITY_UV_STARTS_AT_TOP
                    o.xy.y=-o.xy.y;
                #endif
                return o;
            }
            half4 light(Plane i):SV_Target
            {
                float2 p=i.xy;
                float r=length((p+float2(0,.69))*float2(1.28,5.8));
                half rim=1-smoothstep(.008,.046,abs(r-1));
                half arc=1-smoothstep(.008,.05,abs(r-.79));
                half halo=saturate(1-length(p));
                half glint=.85*rim+.28*arc;
                return half4(.13,.88,.98,saturate(glint+.26*saturate(1-r)+.18*halo*halo));
            }
            ENDCG
        }
    }
}
