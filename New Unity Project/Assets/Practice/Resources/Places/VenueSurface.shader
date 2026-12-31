Shader "PULSE/Places/Daylit surfaces"
{
    Properties
    {
        _Grain ("Oak, limestone, plaster and weave", 2D) = "gray" {}
        _Print ("Lettering and illustration", 2D) = "white" {}
        _Bounce ("Baked daylight and contacts", 2D) = "white" {}
        _WingClipMin ("Field wing opening minimum", Vector) = (0, 0, 0, 0)
        _WingClipMax ("Field wing opening maximum", Vector) = (0, 0, 0, 0)
        _WingClipOn ("Field wing opening enabled", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            sampler2D _Grain, _Print, _Bounce;
            float4 _WingClipMin, _WingClipMax;
            float _WingClipOn;

            struct Input
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                float2 bounce : TEXCOORD1;
                fixed4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Output
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
                fixed4 tint : COLOR;
                SHADOW_COORDS(3)
                UNITY_FOG_COORDS(4)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Output vert(Input v)
            {
                Output o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = float4(v.uv, v.bounce);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.tint = v.color;
                TRANSFER_SHADOW(o)
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(Output i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // Each surface has one finish ID. All opaque finishes share one material.
                // The RGB values in the model and atlases are authored in display space.
                int finish = (int)floor(i.tint.a * 16.0h + .5h);
                half3 c = i.tint.rgb;
                float2 uv = i.uv.xy;
                float2 dx = ddx(uv), dy = ddy(uv);
                float2 lx = clamp(ddx(i.uv.zw), -.0018, .0018);
                float2 ly = clamp(ddy(i.uv.zw), -.0018, .0018);
                // Finish is constant across each triangle. Take derivatives before
                // branching so the grain keeps its filtered footprint at edges.
                half4 grain = 0;
                UNITY_BRANCH
                if ((finish >= 1 && finish <= 6) || (finish >= 11 && finish <= 14))
                    grain = tex2Dgrad(_Grain, uv, dx, dy) - .5h;
                half shine = 0;
                if (finish == 1) { c *= 1 + grain.r; shine = .055h; }
                else if (finish == 2) { c *= 1 + grain.g; shine = .09h; }
                else if (finish == 3) c *= 1 + grain.a;
                else if (finish == 4) { c *= 1 + grain.b; shine = .17h; }
                else if (finish == 5) { c *= 1 + .35h*grain.r; shine = .38h; }
                else if (finish == 6) c *= 1 + grain.b;
                else if (finish == 7) shine = .20h;
                else if (finish == 8 || finish == 9)
                {
                    c *= tex2Dgrad(_Print, uv, clamp(dx, -.002, .002), clamp(dy, -.002, .002)).rgb;
                    shine = finish == 8 ? .025h : 0.0h;
                }
                else if (finish == 11 || finish == 12)
                {
                    // Staggered floorboards and glazed tiles, with joints softened at oblique VR angles.
                    float2 size = finish == 11 ? float2(2.13, .21) : float2(.32, .16);
                    float2 cell = uv / size;
                    cell.x += floor(cell.y) * (finish == 11 ? .38197 : .5);
                    float2 joint = (.5 - abs(frac(cell) - .5)) * size;
                    float2 footprint = abs(dx) + abs(dy) + .0001;
                    float2 seam = saturate((.003 - joint) / footprint + .5) * saturate(.009 / footprint);
                    half contrast = frac(dot(floor(cell), float2(.71429, .42857))) - .5;
                    c *= 1 + (finish == 11 ? grain.r : grain.b) + .12 * contrast;
                    c *= 1 - max(seam.x, seam.y) * .28;
                    shine = finish == 11 ? .08h : .22h;
                }

                else if (finish == 13)
                {
                    // Saw-cut concrete. Keep seams fine up close and quiet near the horizon.
                    float2 dist = .5 - abs(frac(uv) - .5);
                    float2 width = abs(dx) + abs(dy) + .00001;
                    half2 joint = saturate((.0019 - dist) / width + .5) * saturate(.004 / width);
                    c *= (1 + .72h*grain.g + .63h*grain.b) * (1 - .21h*max(joint.x, joint.y));
                    shine = .13h;
                }
                else if (finish == 14)
                {
                    // Corrugated factory cladding. Fade the rib profile before it aliases in VR.
                    float rib = abs(frac(uv.x*6) - .5);
                    float width = 6*(abs(dx.x)+abs(dy.x)) + .0001;
                    half crown = saturate((.095 - rib) / width + .5);
                    half edge = saturate((.156 - rib) / width + .5) - crown;
                    c *= 1 + .66h*grain.b + (.096h*crown - .18h*edge)*saturate(.12 / width);
                    shine = .21h;
                }

                else if (finish == 15)
                {
                    // Authored snow compression and footprints, with fine grain near the viewer.
                    half fine = tex2Dgrad(_Grain, uv*39.5, dx*39.5, dy*39.5).b - .5h;
                    c *= tex2Dgrad(_Print, uv, dx, dy).rgb * (1 + .86h*fine);
                    shine = .115h;
                }

                // Large planes are lightmapped. Small props have irradiance baked into the vertex tint.
                if (i.uv.z > 0)
                    c *= 1.5h * tex2Dgrad(_Bounce, i.uv.zw, lx, ly).rgb;

                // Matte paint, cloth and luminous lettering have no reflection term.
                UNITY_BRANCH
                if (shine > 0)
                {
                    half3 n = normalize(i.normal);
                    half3 eye = normalize(_WorldSpaceCameraPos - i.world);
                    half3 ray = reflect(-eye, n);
                    half edge = saturate(1 - dot(n, eye));
                    half rim = edge * edge * edge;
                    half sky = smoothstep(-.18h, .65h, ray.y);
                    half sun = pow(saturate(dot(ray, _WorldSpaceLightPos0.xyz)), 46);
                    c += shine * (rim * (.16h + sky * .42h) + .07h * sky + .7h * sun);
                }
                if (finish != 9 && finish != 10)
                    c *= lerp(.69h, 1, SHADOW_ATTENUATION(i));
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    c = GammaToLinearSpace(c);
                #endif
                fixed4 finalColor = fixed4(c, 1);
                UNITY_APPLY_FOG(i.fogCoord, finalColor);
                // Optional opening for the runtime Field Skills Wing gateway.
                // Off by default, so every other finish keeps its full surface.
                if (_WingClipOn > .5 &&
                    i.world.x > _WingClipMin.x && i.world.y > _WingClipMin.y && i.world.z > _WingClipMin.z &&
                    i.world.x < _WingClipMax.x && i.world.y < _WingClipMax.y && i.world.z < _WingClipMax.z)
                    discard;
                return finalColor;
            }
            ENDCG
        }
    }
}
