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
                // Neutral bounce keeps printed markings legible on dark and white stock.
                half bounce = saturate(.5 + .5*n.y);
                half3 pigment = tex2D(_MainTex,i.uv).rgb;
                half key = saturate(dot(n,half3(-.48,.66,-.58)));
                half3 paint = pigment * (.44 + .56*key + .14*bounce);
                half edge = pow(1 - saturate(abs(n.z)),3);
                return half4(paint + edge*.065,1);
            }
            ENDCG
        }
    }
}
