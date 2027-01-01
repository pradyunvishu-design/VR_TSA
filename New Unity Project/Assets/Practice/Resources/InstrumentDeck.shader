Shader "PULSE/Instrument deck"
{
    Properties
    {
        _MainTex ("Station lettering", 2D) = "white" {}
        _Focus ("Left and right targets", Vector) = (-1,-1,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+1" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma multi_compile_fwdbase nolightmap nodynlightmap nodirlightmap novertexlight
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "UnityLightingCommon.cginc"
            sampler2D _MainTex;
            float4 _Focus;
            struct App {
                float4 vertex:POSITION;
                float4 uv:TEXCOORD0;
                float4 detail:TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Vary {
                float4 pos:SV_POSITION;
                float4 uv:TEXCOORD0;
                float4 detail:TEXCOORD1;
                SHADOW_COORDS(2)
                UNITY_FOG_COORDS(3)
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Vary vert(App v) {
                Vary o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Vary,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                o.detail=v.detail;
                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            float rect(float2 p,float2 extent,float r) {
                float2 q=abs(p)-extent+r;
                return min(max(q.x,q.y),0)+length(max(0,q))-r;
            }
            half4 frag(Vary i):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p=i.uv.xy, size=i.uv.zw;
                float kind=i.detail.x, slot=i.detail.y;
                float2 cell=float2(fmod(i.detail.z,4),floor(i.detail.z/4));
                float aa=max(.0005,fwidth(p.x)+fwidth(p.y))*.5;
                half active=1-step(.35,min(abs(slot-_Focus.x),abs(slot-_Focus.y)));
                float edge=-rect(p,size,min(.043,min(size.x,size.y)*.32));
                clip(edge);
                half3 ink=half3(.063,.145,.196);
                half3 sea=half3(.23,.82,.73);
                half3 c;
                if(kind>1.5) {
                    float2 uv=cell+float2(.5,.5)+float2(.48,-.46)*p/size;
                    uv*=float2(.25,.125);
                    uv.y=1-uv.y;
                    c=tex2D(_MainTex,uv).rgb;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    c=LinearToGammaSpace(c);
                    #endif
                    c+=active*half3(.025,.13,.13);
                } else if(kind>.5) {
                    // Rolled metal lip, inset seal and a ribbed silicone floor.
                    half3 base=half3(.239,.332,.383);
                    half3 floorTone=lerp(base,half3(.48,.60,.63),i.detail.w);
                    float2 bed=p-float2(0,size.y*.23);
                    float inset=-rect(bed,size*float2(.73,.59),min(.048,size.y*.45));
                    float ridges=sin(540*bed.y)*saturate(1-aa*180);
                    half3 tray=floorTone*(.81+.19*smoothstep(0,.022,inset)+.023*ridges);
                    tray+=.055*bed.y/size.y;
                    float2 shadow=bed/float2(.16,.114);
                    tray*=1-.28*saturate(1-dot(shadow,shadow));
                    c=lerp(ink,tray,smoothstep(-aa,aa,inset));
                    c+=.115*saturate(1-abs(inset+.004)/(.002+aa));
                    c=lerp(half3(.053,.095,.115),c,smoothstep(.004-aa,.009+aa,edge));
                    float band=saturate(1-abs(edge-.014)/(.003+active*.005+aa));
                    c=lerp(c,lerp(half3(.42,.55,.58),sea,active),band);
                    // Twin tabs make hover readable without relying on colour alone.
                    float tab=abs(p.x)-size.x*.85;
                    if(abs(tab)<(.006+active*.006) && abs(bed.y)<size.y*(.18+.25*active))
                        c=lerp(half3(.28,.55,.57),sea,active);
                    c+=active*half3(.012,.12,.10);
                } else {
                    c=half3(.275,.392,.421)+.048*p.y;
                    float2 dots=abs(frac(p*27)-.5);
                    c+=.054*(1-smoothstep(.045,.1,length(dots)))*saturate(1-aa*105);
                    // Four flush fasteners at the rolled edges.
                    float2 fastener=abs(p)-(size-.042);
                    float bolt=length(fastener);
                    if (bolt<.015)
                        c=bolt>.012 || abs(fastener.x-fastener.y)<.002 ? ink : half3(.64,.72,.74);
                    c*=.64+.36*smoothstep(0,.026,edge);
                    float rail=saturate(1-abs(edge-.017)/(.004+aa));
                    c+=rail*.23;
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                c=GammaToLinearSpace(c);
                #endif
                half3 lighting=clamp(ShadeSH9(half4(0,1,0,1))+
                    _LightColor0.rgb*saturate(_WorldSpaceLightPos0.y)*SHADOW_ATTENUATION(i),.55,1.18);
                half4 result=half4(c*lerp(lighting,half3(1,1,1),kind>1.5?.84:.39),1);
                UNITY_APPLY_FOG(i.fogCoord,result);
                return result;
            }
            ENDCG
        }
    }
}
