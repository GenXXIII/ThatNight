Shader "ThatNight/RealCarPaint"
{
    Properties
    {
        _Color ("Paint Tint", Color) = (0.76, 0.84, 0.90, 1)
        _MainTex ("Weathered Paint Albedo", 2D) = "white" {}
        _BumpMap ("Paint & Scratch Normal", 2D) = "bump" {}
        _BumpScale ("Paint Relief", Range(0.0, 2.5)) = 0.85
        _DustTex ("Cambodian Road Dust Albedo", 2D) = "white" {}
        _DustBump ("Road Dust Normal", 2D) = "bump" {}
        _DustTint ("Road Dust Tint", Color) = (0.48, 0.31, 0.19, 1)
        _DustHeight ("Lower Dust Splash Height", Range(0.1, 1.2)) = 0.62
        _DustAmount ("Road Dust Strength", Range(0.0, 1.0)) = 0.72
        _Metallic ("Paint Metallic", Range(0.0, 1.0)) = 0.44
        _Glossiness ("Paint Smoothness", Range(0.0, 1.0)) = 0.48
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 250

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        #pragma multi_compile_instancing

        sampler2D _MainTex;
        sampler2D _BumpMap;
        sampler2D _DustTex;
        sampler2D _DustBump;

        fixed4 _Color;
        fixed4 _DustTint;
        half _BumpScale;
        half _DustHeight;
        half _DustAmount;
        half _Metallic;
        half _Glossiness;

        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
            float3 worldNormal;
            fixed4 color : COLOR; // R = AO, G = extra dust mask (wheel arches/rockers), B = wear
            INTERNAL_DATA
        };

        float hash21(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }

        float vnoise(float2 p)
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

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float2 uvPaint = IN.uv_MainTex * 2.2;
            float2 uvDust  = IN.uv_MainTex * 3.4;

            fixed3 paintTex = tex2D(_MainTex, uvPaint).rgb * _Color.rgb;
            fixed3 dustTex  = tex2D(_DustTex, uvDust).rgb * _DustTint.rgb;

            // Organic Cambodian red-laterite road-dust splatter along lower rockers, wheel arches & lower valance only!
            float sp1 = vnoise(IN.uv_MainTex * 6.5 + float2(2.3, 9.1));
            float sp2 = vnoise(IN.uv_MainTex * 18.0 + float2(13.7, 4.2));
            float splatter = sp1 * 0.62 + sp2 * 0.38;

            // Keep upper hood/roof/doors authentic weathered painted steel; concentrate dust realistically down low!
            float lowerMask = smoothstep(0.22, 0.88, IN.color.g + (splatter - 0.52) * 0.42);
            float dustMask = saturate(lowerMask * _DustAmount);
            float topFilm = saturate((splatter - 0.55) * 0.14);
            dustMask = saturate(max(dustMask, topFilm));

            // Micro-wear oxidation variation across painted steel panels
            float wear = lerp(0.90, 1.08, vnoise(IN.uv_MainTex * 2.8 + float2(5.1, 1.7)));
            fixed3 col = lerp(paintTex * wear, dustTex, dustMask);

            // Crevice / wheel-well / door-gap AO baked into vertex color R
            float ao = lerp(0.38, 1.0, IN.color.r);
            o.Albedo = col * ao;

            // Fine subtle automotive paint micro-grain + light scratches (NEVER crinkly stone!) + gritty dust only down low
            float3 nPaint = UnpackScaleNormal(tex2D(_BumpMap, uvPaint), _BumpScale);
            float3 nDust  = UnpackScaleNormal(tex2D(_DustBump, uvDust), 0.42);
            o.Normal = normalize(lerp(nPaint, nDust, dustMask * 0.65));

            // Dusty areas turn matte dry earth; painted sheet-metal keeps authentic weathered metallic sheen
            o.Metallic = lerp(_Metallic, 0.03, dustMask);
            o.Smoothness = lerp(_Glossiness * lerp(0.84, 1.06, sp2), 0.10, dustMask);
            o.Occlusion = ao;
            o.Alpha = 1.0;
        }
        ENDCG
    }
    FallBack "Standard"
}
