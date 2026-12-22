// Procedural view through the apartment window: day / sunset / night sky, clouds, sun and moon,
// seasonal city palette, snowy roofs, blossom canopies, snowfall, petals, fireflies, leaves and autumn rain.
// Unlit URP shader. Colours, night amount, season and sun/moon positions are driven by WorldCycle.cs.
Shader "PCExpert/NightWindow"
{
    Properties
    {
        _SkyTop("Sky Top", Color) = (0.012, 0.022, 0.055, 1)
        _SkyHorizon("Sky Horizon", Color) = (0.17, 0.11, 0.15, 1)
        _CloudColor("Cloud Color", Color) = (0.04, 0.05, 0.09, 1)
        _CloudAmount("Cloud Amount", Range(0, 1)) = 0.35
        _SunColor("Sun Color (A = visibility)", Color) = (0, 0, 0, 0)
        _SunPos("Sun Position (x, y, size)", Vector) = (0.5, 0.7, 0.038, 0)
        _MoonColor("Moon Color (A = visibility)", Color) = (0, 0, 0, 0)
        _MoonPos("Moon Position (x, y, size)", Vector) = (0.72, 0.80, 0.028, 0)
        _Night("Night Amount", Range(0, 1)) = 0.8
        _Season("Season (0 winter, 1 spring, 2 summer, 3 autumn)", Float) = 0
        _FarColor("Far Skyline", Color) = (0.03, 0.04, 0.07, 1)
        _NearColor("Near Skyline", Color) = (0.02, 0.025, 0.045, 1)
        _RoofColor("Roofs and Canopies", Color) = (0.20, 0.27, 0.40, 1)
        _WindowGlass("Window Glass", Color) = (0.02, 0.03, 0.05, 1)
        _WindowLit("Lit Windows", Color) = (1.05, 0.74, 0.38, 1)
        _Precip("Snow / Petals / Leaves", Range(0, 1)) = 0.8
        _Rain("Rain Amount", Range(0, 1)) = 0.0
        _RainSpeed("Fall Speed", Float) = 0.42
        _Brightness("Brightness", Float) = 1.15
        _Aspect("Aspect (W/H)", Float) = 1.54
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _SkyTop;
                float4 _SkyHorizon;
                float4 _CloudColor;
                float _CloudAmount;
                float4 _SunColor;
                float4 _SunPos;
                float4 _MoonColor;
                float4 _MoonPos;
                float _Night;
                float _Season;
                float4 _FarColor;
                float4 _NearColor;
                float4 _RoofColor;
                float4 _WindowGlass;
                float4 _WindowLit;
                float _Precip;
                float _Rain;
                float _RainSpeed;
                float _Brightness;
                float _Aspect;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            float hash11(float p)
            {
                p = frac(p * 0.1031);
                p *= p + 33.33;
                p *= p + p;
                return frac(p);
            }

            float hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
                return frac(p.x * p.y);
            }

            float noise2(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm4(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += a * noise2(p);
                    p = p * 2.03 + float2(11.7, 5.3);
                    a *= 0.5;
                }
                return v;
            }

            // Sliding cell grid of round flakes (snow).
            float snowLayer(float2 p, float2 grid, float fallSpeed, float sway, float radius, float density, float seed, float t)
            {
                float2 g = float2(p.x * grid.x + sin(t * 0.35 + p.y * 5.0 + seed) * sway, p.y * grid.y + t * fallSpeed);
                float2 id = floor(g);
                float2 f = frac(g) - 0.5;
                float s = hash21(id + seed);
                float2 o = (float2(hash11(s * 93.0 + seed), hash11(s * 57.0 + seed)) - 0.5) * 0.62;
                return smoothstep(radius, radius * 0.12, length(f - o)) * step(density, s);
            }

            // Sliding cell grid of rotated ellipses (petals, leaves).
            float leafLayer(float2 p, float2 grid, float driftX, float fallSpeed, float sway, float density, float seed, float t, float size, out float tint)
            {
                float2 g = float2(p.x * grid.x + t * driftX + sin(p.y * 6.0 + t * 0.45 + seed) * sway, p.y * grid.y + t * fallSpeed);
                float2 id = floor(g);
                float2 f = frac(g) - 0.5;
                float s = hash21(id + seed);
                float2 o = (float2(hash11(s * 71.0 + seed), hash11(s * 113.0 + seed)) - 0.5) * 0.66;
                float2 q = f - o;
                float a = s * 6.2831 + t * (0.6 + s * 1.4);
                float ca = cos(a);
                float sa = sin(a);
                q = float2(q.x * ca - q.y * sa, q.x * sa + q.y * ca);
                float shape = smoothstep(size, size * 0.18, length(q * float2(1.0, 2.15)));
                tint = s;
                return shape * step(density, s);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv;
                float2 p = float2(uv.x * _Aspect, uv.y);
                float t = _Time.y;

                float night = _Night;
                float dayAmt = 1.0 - night;
                float season = _Season;
                float winterW = 1.0 - step(0.5, season);
                float springW = step(0.5, season) * (1.0 - step(1.5, season));
                float summerW = step(1.5, season) * (1.0 - step(2.5, season));
                float autumnW = step(2.5, season);

                // ---------------------------------------------------------- sky
                float skyT = saturate((uv.y - 0.06) / 0.94);
                float3 col = lerp(_SkyHorizon.rgb, _SkyTop.rgb, pow(skyT, 0.62));
                col += _SkyHorizon.rgb * 0.16 * exp(-skyT * 7.5);

                // clouds are evaluated first so the stars and the sun disc can hide behind them
                float2 cp = float2(p.x * 2.1 + t * 0.008, uv.y * 3.6);
                float cloudMask = smoothstep(0.50, 0.78, fbm4(cp)) * _CloudAmount * smoothstep(0.24, 0.56, uv.y);
                cloudMask = saturate(cloudMask);

                // stars
                float2 sp = p * float2(78.0, 62.0);
                float2 si = floor(sp);
                float2 sf = frac(sp) - 0.5;
                float starSeed = hash21(si + 3.3);
                float2 starOff = (float2(hash11(starSeed * 71.0), hash11(starSeed * 137.0)) - 0.5) * 0.55;
                float star = step(0.982, starSeed) * smoothstep(0.16, 0.02, length(sf - starOff)) * smoothstep(0.34, 0.68, uv.y);
                float twinkle = 0.55 + 0.45 * sin(t * (1.2 + starSeed * 30.0) + starSeed * 40.0);
                float starVis = smoothstep(0.40, 0.92, night) * (1.0 - cloudMask * 0.88);
                col += star * twinkle * starVis * float3(0.68, 0.80, 1.0) * 0.66;

                // sun
                float2 sunP = float2(_SunPos.x * _Aspect, _SunPos.y);
                float sunD = length(p - sunP) / max(_SunPos.z, 0.001);
                float sunDisc = smoothstep(1.0, 0.82, sunD);
                float sunHalo = exp(-sunD * 0.65) * 0.20 + exp(-sunD * 2.8) * 0.35;
                float3 sunAdd = _SunColor.rgb * _SunColor.a * (sunDisc * 1.10 + sunHalo * (1.0 - sunDisc));

                // moon
                float2 moonP = float2(_MoonPos.x * _Aspect, _MoonPos.y);
                float moonD = length(p - moonP) / max(_MoonPos.z, 0.001);
                float moonDisc = smoothstep(1.0, 0.86, moonD);
                float moonHalo = exp(-moonD * 0.55) * 0.22 + exp(-moonD * 2.2) * 0.12;
                float2 mc = (p - moonP) / max(_MoonPos.z, 0.001) - float2(0.30, 0.18);
                float crater = smoothstep(0.55, 0.22, length(mc)) * 0.16;
                float3 moonAdd = _MoonColor.rgb * _MoonColor.a * (moonDisc * (0.95 - crater) + moonHalo * (1.0 - moonDisc));

                col += sunAdd + moonAdd;

                // clouds overlay
                col = lerp(col, _CloudColor.rgb, cloudMask * 0.92);

                // ---------------------------------------------------------- far skyline
                float fx = p.x * 9.0;
                float fcell = floor(fx);
                float fh = 0.16 + 0.24 * hash11(fcell + 11.0);
                float farMask = step(uv.y, fh);
                float3 farCol = _FarColor.rgb * (0.82 + 0.36 * hash11(fcell + 4.0));
                col = lerp(col, farCol, farMask);

                float3 farRoofCol = lerp(_RoofColor.rgb, _SkyHorizon.rgb, 0.35);
                float fSnow = step(fh - 0.018, uv.y) * farMask * winterW;
                col = lerp(col, farRoofCol, fSnow);
                float fTop = fh + 0.016 + 0.012 * sin(fx * 8.0 + fcell * 1.7);
                float fCanopy = step(fh - 0.032, uv.y) * step(uv.y, fTop) * (1.0 - winterW);
                col = lerp(col, farRoofCol, fCanopy);

                // ---------------------------------------------------------- near skyline
                float nx = p.x * 5.6;
                float ncell = floor(nx);
                float nh = 0.09 + 0.29 * hash11(ncell + 31.0);
                float nearMask = step(uv.y, nh);
                float lx = frac(nx);
                float3 nearCol = _NearColor.rgb * (0.82 + 0.36 * hash11(ncell + 5.0));
                nearCol *= 0.86 + 0.22 * smoothstep(0.02, 0.06, abs(frac(lx * 3.0 + 0.17) - 0.5));
                col = lerp(col, nearCol, nearMask);

                // window grid: glass by day, warm/cool lights by night
                float2 wg = float2(lx * 4.0, uv.y * 36.0);
                float2 wid = floor(wg);
                float2 wf = frac(wg);
                float inside = step(0.24, wf.x) * step(wf.x, 0.76) * step(0.28, wf.y) * step(wf.y, 0.70);
                float occupied = step(0.60, hash21(wid + ncell * 17.3));
                float wrand = hash21(wid + 9.7);
                float3 wcol = lerp(_WindowLit.rgb, _WindowLit.rgb * float3(0.70, 0.85, 1.08), step(0.80, hash21(wid + 3.1)));
                float3 glassCol = _WindowGlass.rgb * (0.74 + 0.38 * wrand);
                float3 litCol = wcol * (0.72 + 0.30 * wrand);
                float3 winCol = lerp(glassCol, litCol, occupied * lerp(0.10, 1.0, night));
                col = lerp(col, winCol, inside * nearMask);

                // snowy roof caps in winter, leafy canopies with spring blossom in other seasons
                float nearSnow = step(nh - 0.020, uv.y) * nearMask * winterW;
                float snowShade = 0.88 + 0.12 * hash21(float2(floor(lx * 14.0), ncell));
                col = lerp(col, _RoofColor.rgb * snowShade, nearSnow);

                float topB = nh + 0.022 + 0.020 * sin(lx * 21.0 + ncell * 2.7) + 0.008 * sin(lx * 43.0 + ncell * 1.3);
                float canopy = step(nh - 0.055, uv.y) * step(uv.y, topB);
                float3 canopyCol = _RoofColor.rgb * (0.78 + 0.42 * hash21(float2(floor(lx * 9.0), ncell + 3.7)));
                float blossomCell = step(0.65, hash21(float2(floor(lx * 24.0), floor(uv.y * 64.0) + ncell)));
                float3 blossomCol = float3(0.86, 0.56, 0.68) * (0.42 + 0.58 * dayAmt);
                canopyCol = lerp(canopyCol, blossomCol, blossomCell * springW * 0.78);
                col = lerp(col, canopyCol, canopy * (1.0 - winterW));

                // ---------------------------------------------------------- seasonal particles
                // winter: snowflakes
                float snowAmt = snowLayer(p, float2(15.0, 11.0), 0.20, 0.30, 0.095, 0.58, 7.0, t) * 0.95;
                snowAmt += snowLayer(p, float2(24.0, 18.0), 0.30, 0.24, 0.085, 0.62, 19.0, t) * 0.75;
                snowAmt += snowLayer(p, float2(36.0, 26.0), 0.43, 0.18, 0.100, 0.66, 31.0, t) * 0.55;
                col += snowAmt * winterW * _Precip * float3(0.86, 0.92, 1.0) * (0.52 + 0.48 * dayAmt) * 0.85;

                // spring: blossom petals
                float tintP1, tintP2;
                float petals1 = leafLayer(p, float2(9.0, 7.0), 0.13, 0.12, 0.26, 0.62, 21.0, t, 0.15, tintP1);
                float petals2 = leafLayer(p, float2(15.0, 12.0), 0.19, 0.17, 0.20, 0.66, 47.0, t, 0.14, tintP2);
                float3 petalCol1 = lerp(float3(1.0, 0.66, 0.77), float3(1.0, 0.88, 0.90), tintP1) * (0.55 + 0.45 * dayAmt);
                float3 petalCol2 = lerp(float3(1.0, 0.72, 0.82), float3(1.0, 0.92, 0.93), tintP2) * (0.55 + 0.45 * dayAmt);
                col += (petals1 * petalCol1 * 0.92 + petals2 * petalCol2 * 0.62) * springW * _Precip * 0.90;

                // summer: pollen motes by day, fireflies by night
                float2 dg = float2(p.x * 10.0 + sin(t * 0.25 + uv.y * 6.0) * 0.32 + t * 0.02, uv.y * 7.0 + cos(t * 0.20 + uv.x * 4.0) * 0.22);
                float2 did = floor(dg);
                float2 df = frac(dg) - 0.5;
                float ds = hash21(did + 61.0);
                float2 dOff = (float2(hash11(ds * 43.0), hash11(ds * 91.0)) - 0.5) * 0.60;
                float dust = smoothstep(0.085, 0.015, length(df - dOff)) * step(0.70, ds);
                col += dust * summerW * _Precip * dayAmt * float3(1.0, 0.95, 0.78) * 0.45;

                float2 fg = float2(p.x * 8.0 + sin(t * 0.30 + uv.y * 5.0) * 0.36 + t * 0.02, uv.y * 6.0 + cos(t * 0.22 + uv.x * 3.0) * 0.26);
                float2 fid = floor(fg);
                float2 ff = frac(fg) - 0.5;
                float fs = hash21(fid + 91.0);
                float2 fOff = (float2(hash11(fs * 67.0), hash11(fs * 131.0)) - 0.5) * 0.60;
                float pulse = 0.45 + 0.55 * sin(t * (1.3 + fs * 2.4) + fs * 37.0);
                float firefly = smoothstep(0.09, 0.0, length(ff - fOff)) * step(0.78, fs) * pulse;
                col += firefly * summerW * _Precip * night * smoothstep(0.52, 0.30, uv.y) * float3(0.82, 1.0, 0.36) * 0.95;

                // autumn: falling leaves
                float tintL1, tintL2;
                float leaves1 = leafLayer(p, float2(7.0, 5.5), 0.17, 0.17, 0.34, 0.66, 33.0, t, 0.17, tintL1);
                float leaves2 = leafLayer(p, float2(11.0, 8.5), 0.23, 0.22, 0.28, 0.70, 59.0, t, 0.16, tintL2);
                float3 leafCol1 = lerp(float3(0.86, 0.30, 0.07), float3(0.94, 0.60, 0.12), tintL1);
                leafCol1 = lerp(leafCol1, float3(0.68, 0.15, 0.06), step(0.62, hash11(tintL1 * 37.0)) * 0.55) * (0.50 + 0.50 * dayAmt);
                float3 leafCol2 = lerp(float3(0.90, 0.42, 0.08), float3(0.96, 0.68, 0.16), tintL2) * (0.50 + 0.50 * dayAmt);
                col += (leaves1 * leafCol1 * 1.0 + leaves2 * leafCol2 * 0.70) * autumnW * _Precip * 0.90;

                // ---------------------------------------------------------- autumn rain on the glass
                float rx = p.x * 17.0;
                float rid = floor(rx);
                float rr = hash11(rid + 101.0);
                float rspeed = _RainSpeed * (0.55 + rr * 0.9);
                float ry = frac(uv.y + t * rspeed + rr * 5.0);
                float rlen = 0.22 + rr * 0.42;
                float rpx = abs(frac(rx + sin(ry * 16.0 + rid) * 0.09) - 0.5);
                float streak = smoothstep(0.075, 0.0, rpx) * smoothstep(0.0, 0.03, ry)
                    * pow(saturate(1.0 - ry / rlen), 1.6) * (0.35 + 0.65 * hash11(rid + 17.0));
                float3 rainCol = lerp(float3(0.34, 0.47, 0.68), float3(0.82, 0.90, 1.0), skyT * 0.6) * (0.70 + 0.30 * night);

                float rx2 = p.x * 37.0 + 3.7;
                float rid2 = floor(rx2);
                float rr2 = hash11(rid2 + 211.0);
                float ry2 = frac(uv.y + t * _RainSpeed * (0.8 + rr2 * 1.1) + rr2 * 3.0);
                float rlen2 = 0.12 + rr2 * 0.26;
                float rpx2 = abs(frac(rx2 + sin(ry2 * 22.0 + rid2) * 0.10) - 0.5);
                float streak2 = smoothstep(0.060, 0.0, rpx2) * smoothstep(0.0, 0.025, ry2)
                    * pow(saturate(1.0 - ry2 / rlen2), 1.5) * (0.25 + 0.75 * hash11(rid2 + 47.0));

                col += (streak * 0.24 + streak2 * 0.12) * _Rain * rainCol;

                float2 dpid = floor(p * float2(54.0, 62.0));
                float dropSeed = hash21(dpid + 57.0);
                float2 dfr = frac(p * float2(54.0, 62.0)) - 0.5;
                float drop = smoothstep(0.06, 0.0, length(dfr + float2((dropSeed - 0.5) * 0.4, (hash11(dropSeed * 91.0) - 0.5) * 0.4)))
                    * step(0.955, dropSeed);
                col += drop * _Rain * 0.24 * float3(0.62, 0.76, 0.95);

                // ---------------------------------------------------------- winter frost in the corners
                float edge = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
                float frostNoise = fbm4(float2(uv.x * 9.0 + 3.1, uv.y * 7.0 + 1.7));
                float frost = smoothstep(0.14, 0.0, edge) * smoothstep(0.38, 0.74, frostNoise + 0.30 * smoothstep(0.09, 0.0, edge));
                float3 frostCol = float3(0.72, 0.83, 0.96) * (0.60 + 0.40 * dayAmt);
                col = lerp(col, frostCol, frost * winterW * (0.34 + 0.22 * dayAmt));

                // ---------------------------------------------------------- glass sheen and frame vignette
                float sheen = smoothstep(0.22, 0.0, abs((uv.x - 0.5) * 0.85 + (uv.y - 0.45) * 0.52 + 0.18));
                col += sheen * (0.022 + 0.010 * dayAmt) * float3(0.70, 0.84, 1.0);
                float vg = smoothstep(0.78, 0.22, length((uv - 0.5) * float2(1.02, 0.96)));
                col *= lerp(0.64, 1.0, vg);

                return half4(col * _Brightness, 1.0);
            }
            ENDHLSL
        }
    }
}
