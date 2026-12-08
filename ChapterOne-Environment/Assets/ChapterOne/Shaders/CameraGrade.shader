Shader "ThatNight/CameraGrade" {
 Properties {
  _MainTex("Scene", 2D) = "white" {}
  _Horror("Forest horror grade", Range(0, 1)) = 0
  _MistStrength("Volumetric Mist Strength", Range(0, 1)) = 0
  _MistColor("Mist Base Color", Color) = (0.09, 0.17, 0.21, 1)
  _MoonGlowColor("Moon Scatter Color", Color) = (0.36, 0.62, 0.72, 1)
  _MoonScreenPos("Moon Screen UV + Alignment", Vector) = (0.5, 0.68, 0.0, 0.0)
  _FocusDist("DoF Focus Distance", Float) = 6.0
  _FocusRange("DoF Sharp Range", Float) = 4.0
  _BokehStrength("DoF Bokeh Strength", Range(0, 1)) = 0.0
  _WarmthShift("Cinematic Warmth Shift", Range(-1, 1)) = 0.0
  _CinematicExposure("Cinematic Exposure", Range(0.4, 2.0)) = 1.0
  _FlashBoost("Camera Flash Boost", Range(0, 1)) = 0.0
 }
 SubShader {
  Cull Off ZWrite Off ZTest Always
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"

   sampler2D _MainTex;
   float4 _MainTex_TexelSize;
   UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
   float _Horror;
   float _MistStrength;
   float4 _MistColor;
   float4 _MoonGlowColor;
   float4 _MoonScreenPos; // xy = moon screen UV, z = moon forward alignment [0..1]
   float _FocusDist;
   float _FocusRange;
   float _BokehStrength;
   float _WarmthShift;
   float _CinematicExposure;
   float _FlashBoost;

   // Fast ACES Filmic curve (Narkowicz) — cinema-like highlight rolloff at near-zero GPU cost.
   float3 ACESFilm(float3 x) {
    return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14));
   }

   float Hash12(float2 p) {
    float3 p3 = frac(float3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
   }

   fixed4 frag(v2f_img i) : SV_Target {
    // Resident-Evil-style anamorphic lens edge chromatic stress on supernatural horror spikes
    // (zero cost in calm scenes; subtle radial RGB separation only toward outer frame edges).
    float3 c;
    if (_Horror > 0.01) {
     float2 edgeVec = i.uv - 0.5;
     float edgeMask = dot(edgeVec, edgeVec) * _Horror * 0.011;
     float2 caOff = edgeVec * edgeMask;
     c.r = tex2D(_MainTex, saturate(i.uv + caOff)).r;
     c.g = tex2D(_MainTex, i.uv).g;
     c.b = tex2D(_MainTex, saturate(i.uv - caOff)).b;
    } else {
     c = tex2D(_MainTex, i.uv).rgb;
    }

    float2 depthUV = i.uv;
    #if UNITY_UV_STARTS_AT_TOP
    if (_MainTex_TexelSize.y < 0) depthUV.y = 1.0 - depthUV.y;
    #endif
    float rawDepth = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, depthUV);
    float eyeDist = LinearEyeDepth(rawDepth);
    float depth01 = Linear01Depth(rawDepth);

    // Cinema Depth-of-Field / Rack Focus (8-tap Golden-Angle Bokeh Disk — zero cost when _BokehStrength == 0)
    if (_BokehStrength > 0.01) {
     float coc = saturate((abs(eyeDist - _FocusDist) - _FocusRange * 0.35) / max(0.35, _FocusRange));
     coc *= _BokehStrength;
     if (coc > 0.02) {
      float rad = coc * 4.2;
      float2 px = _MainTex_TexelSize.xy * rad;
      float3 acc = c;
      acc += tex2D(_MainTex, i.uv + float2( 1.00,  0.00) * px).rgb;
      acc += tex2D(_MainTex, i.uv + float2(-1.00,  0.00) * px).rgb;
      acc += tex2D(_MainTex, i.uv + float2( 0.00,  1.00) * px).rgb;
      acc += tex2D(_MainTex, i.uv + float2( 0.00, -1.00) * px).rgb;
      acc += tex2D(_MainTex, i.uv + float2( 0.71,  0.71) * px).rgb;
      acc += tex2D(_MainTex, i.uv + float2(-0.71,  0.71) * px).rgb;
      acc += tex2D(_MainTex, i.uv + float2( 0.71, -0.71) * px).rgb;
      acc += tex2D(_MainTex, i.uv + float2(-0.71, -0.71) * px).rgb;
      c = lerp(c, acc / 9.0, saturate(coc * 1.15));
     }
    }

    // Depth-based moonlit atmospheric volumetric scattering veil (Alan Wake 2 forest mist look!):
    // Keeps foreground (0-8m) dark & high-contrast while mid-to-far trees glow softly against teal mist.
    if (_MistStrength > 0.005) {
     // Smooth atmospheric depth curve: zero right near camera, lush misty separation from 10m -> 95m
     float mistDepth = smoothstep(7.5, 52.0, eyeDist) * (1.0 - 0.18 * step(0.999, depth01));

     // Subtle low-lying ground mist bias (denser in lower/mid frame where mist hugs the forest floor!)
     float heightBias = lerp(1.18, 0.72, smoothstep(0.18, 0.85, depthUV.y));

     // Moonlit volumetric backlit halo peeking through the distant trees
     float2 dMoon = (depthUV - _MoonScreenPos.xy) * float2(_ScreenParams.x / max(1.0, _ScreenParams.y), 1.0);
     float moonHalo = exp(-dot(dMoon, dMoon) * 4.2) * saturate(_MoonScreenPos.z);

     // Animated subtle wispy fog variation across screen so mist feels alive, never flat grey!
     float drift = sin(i.uv.x * 7.5 + _Time.y * 0.14) * cos(i.uv.y * 5.0 - _Time.y * 0.09);
     float wispMod = 0.90 + 0.10 * drift;

     float3 veilCol = lerp(_MistColor.rgb, _MoonGlowColor.rgb, moonHalo * 0.68);
     float veilAmt = saturate(mistDepth * heightBias * wispMod * _MistStrength * 0.62);
     c = lerp(c, veilCol, veilAmt);

     // Ethereal backlit moon scatter bloom through canopy gaps
     c += _MoonGlowColor.rgb * (moonHalo * smoothstep(14.0, 75.0, eyeDist) * _MistStrength * 0.22);
    }

    // Lightweight 8-tap soft cinematic bloom for glowing tungsten bulbs, lanterns, and moonlit mist
    // (threshold 0.90 eliminates orange rim halos on skin/silk/speakers while keeping lights luminous).
    float2 texel = _MainTex_TexelSize.xy * 3.0;
    float3 bloom = 0;
    bloom += max(0, tex2D(_MainTex, i.uv + float2(-texel.x, -texel.y)).rgb - 0.90);
    bloom += max(0, tex2D(_MainTex, i.uv + float2( texel.x, -texel.y)).rgb - 0.90);
    bloom += max(0, tex2D(_MainTex, i.uv + float2(-texel.x,  texel.y)).rgb - 0.90);
    bloom += max(0, tex2D(_MainTex, i.uv + float2( texel.x,  texel.y)).rgb - 0.90);
    float2 texel2 = texel * 1.9;
    bloom += max(0, tex2D(_MainTex, i.uv + float2( texel2.x, 0)).rgb - 0.92) * 0.55;
    bloom += max(0, tex2D(_MainTex, i.uv + float2(-texel2.x, 0)).rgb - 0.92) * 0.55;
    bloom += max(0, tex2D(_MainTex, i.uv + float2(0,  texel2.y)).rgb - 0.92) * 0.55;
    bloom += max(0, tex2D(_MainTex, i.uv + float2(0, -texel2.y)).rgb - 0.92) * 0.55;
    c += bloom * lerp(0.052, 0.082, _Horror);

    // Subtle exposure lift + cinematic exposure/warmth/flash before filmic tonemapping.
    float expMult = (_CinematicExposure > 0.05 ? _CinematicExposure : 1.0);
    c *= lerp(1.06, 1.12, _Horror) * expMult;
    if (abs(_WarmthShift) > 0.005) {
     float3 warmTint = float3(1.0 + _WarmthShift * 0.14, 1.0 + _WarmthShift * 0.04, 1.0 - _WarmthShift * 0.13);
     c *= warmTint;
    }
    c = ACESFilm(c);
    if (_FlashBoost > 0.005) {
     c = lerp(c, float3(1.0, 0.98, 0.94), _FlashBoost * 0.72);
    }

    // Horror night grade: cold slate-teal desaturated shadows, preserved warm lantern highlights.
    float luminance = dot(c, float3(.2126, .7152, .0722));
    float3 horror = lerp(luminance.xxx, c, 0.80);
    float shadowWeight = 1.0 - smoothstep(0.04, 0.52, luminance);
    horror *= lerp(float3(0.94, 1.02, 1.04), float3(0.80, 1.01, 1.08), shadowWeight);
    c = lerp(c, horror, _Horror);

    // Natural cinematic lens vignette.
    float2 uv = i.uv * 2.0 - 1.0;
    c *= 1.0 - lerp(0.14, 0.28, _Horror) * dot(uv, uv);

    // Very subtle animated film grain in shadows hides 8-bit banding cleanly without looking noisy.
    float grain = (Hash12(i.uv * _ScreenParams.xy + frac(_Time.y * 17.3)) - 0.5) * lerp(0.005, 0.009, _Horror) * (0.35 + shadowWeight * 0.65);
    c = saturate(c + grain);
    return float4(c, 1);
   }
   ENDCG
  }
 }
}
