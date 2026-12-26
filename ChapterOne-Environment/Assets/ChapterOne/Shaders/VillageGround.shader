Shader "ThatNight/VillageGround" {
 Properties {
  _Color("Earth tint",Color)=(0.92,0.82,0.72,1)
  _MainTex("Packed earth & soil",2D)="white"{}
  _BumpMap("Earth normal",2D)="bump"{}
  _GrassTex("Organic dry loam & litter",2D)="white"{}
  _GrassBump("Loam normal",2D)="bump"{}
  _RockTex("Cliff rock",2D)="gray"{}
  _RockBump("Cliff rock normal",2D)="bump"{}
  _TileScale("World texture scale",Float)=0.50
  _GrassTint("Woodland humus tint",Color)=(0.56,0.44,0.33,1)
  _DryGrassTint("Dry soil grit tint",Color)=(0.68,0.54,0.38,1)
  _SoilPatchStrength("Exposed soil patches",Range(0,1))=0.80
  _RockSlopeStart("Cliff rock slope start",Range(0.05,0.85))=0.22
 }
 SubShader {
  Tags {"RenderType"="Opaque"}
  LOD 250
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows addshadow
  #pragma target 3.0
  #pragma multi_compile_instancing
  #include "UnityStandardUtils.cginc"

  sampler2D _MainTex,_BumpMap,_GrassTex,_GrassBump,_RockTex,_RockBump;
  fixed4 _Color,_GrassTint,_DryGrassTint;
  half _TileScale,_SoilPatchStrength,_RockSlopeStart;

  struct Input {
   float3 worldPos;
   float3 worldNormal;
   fixed4 color : COLOR;
   INTERNAL_DATA
  };

  float vgHash21(float2 p) {
   p = frac(p * float2(127.1, 311.7));
   p += dot(p, p + 34.23);
   return frac(p.x * p.y);
  }

  float vgNoise(float2 p) {
   float2 i = floor(p);
   float2 f = frac(p);
   f = f * f * (3.0 - 2.0 * f);
   float a = vgHash21(i);
   float b = vgHash21(i + float2(1.0, 0.0));
   float c = vgHash21(i + float2(0.0, 1.0));
   float d = vgHash21(i + float2(1.0, 1.0));
   return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
  }

  float vgFbm(float2 p) {
   float v = 0.0;
   v += vgNoise(p) * 0.56;
   v += vgNoise(p * 2.13 + float2(7.3, 13.1)) * 0.30;
   v += vgNoise(p * 4.47 + float2(21.7, 5.9)) * 0.14;
   return v;
  }

  void surf(Input IN, inout SurfaceOutputStandard o) {
   float3 wnAbs = abs(WorldNormalVector(IN, float3(0,0,1)));
   float slope = saturate(1.0 - wnAbs.y);
   float2 xz = IN.worldPos.xz;

   // Crisp dual-scale UVs with rotated secondary octave -> real rich pebbled brown earth with ZERO tiling!
   float2 uv = xz * _TileScale;
   float2 uvBig = float2(xz.x * 0.17 - xz.y * 0.11, xz.x * 0.11 + xz.y * 0.17);
   float2 uvMicro = xz * (_TileScale * 2.35) + float2(0.37, 0.61);
   float2 uvSlope = (wnAbs.x > wnAbs.z ? IN.worldPos.zy : IN.worldPos.xy) * (_TileScale * 0.52);

   half macroVar = vgFbm(xz * 0.095 + float2(3.1, 9.7));
   half patchNoise = vgFbm(xz * 0.28 + float2(19.4, 4.2));
   half fineBreak = vgNoise(xz * 1.45 + float2(2.7, 15.3));

   // 1. Rich realistic earthy dark-brown soil (pebbles, dry twigs, organic dirt) — ZERO smooth green painted spots!
   //    All visible grass comes from our real 3D 20cm square grass carpet built cleanly on top of this soil.
   fixed3 soilFine = tex2D(_MainTex, uv).rgb;
   fixed3 soilMacro = tex2D(_MainTex, uvBig).rgb;
   fixed3 soilMicro = tex2D(_MainTex, uvMicro).rgb;
   fixed3 soil = lerp(soilFine, soilFine * (soilMacro * 1.38 + 0.34), 0.48) * _Color.rgb;
   soil *= lerp(0.86, 1.14, dot(soilMicro, half3(0.299, 0.587, 0.114)));
   soil *= lerp(half3(0.76, 0.72, 0.67), half3(1.14, 1.06, 0.96), macroVar);

   // Subtle natural dry-earth vs darker woodland loam grain variation (purely earthy brown, NEVER green blotches!)
   half loamMask = smoothstep(0.32, 0.74, patchNoise * 0.65 + fineBreak * 0.35);
   fixed3 darkHumus = soil * half3(0.74, 0.68, 0.61);
   fixed3 warmEarth = soil * half3(1.06, 0.98, 0.89);
   fixed3 albedo = lerp(darkHumus, warmEarth, loamMask);

   // Subtle warm laterite gravel brightness on worn rural dirt roadbed (vertex alpha)
   albedo = lerp(albedo, soil * half3(1.24, 1.03, 0.84) + half3(0.028, 0.015, 0.008), IN.color.a * 0.74);

   // 2. Steep-slope triplanar fractured cliff rock (hills, mountain ridges & road cuts!)
   fixed3 rockXZ = tex2D(_RockTex, uv * 0.46).rgb;
   fixed3 rockSide = tex2D(_RockTex, uvSlope * 0.62).rgb;
   fixed3 rockCol = lerp(rockXZ, rockSide, smoothstep(0.14, 0.40, slope));
   rockCol *= lerp(half3(0.76, 0.77, 0.74), half3(1.16, 1.14, 1.08), macroVar);
   half rockBlend = smoothstep(_RockSlopeStart, _RockSlopeStart + 0.22, slope + (patchNoise - 0.5) * 0.16);
   albedo = lerp(albedo, rockCol, rockBlend);

   // 3. Subtle deep-forest shaded soil darkening outside the wedding clearing (pure crisp soil, NO green moss blotches!)
   float nearWeddingWorld = 1.0 - smoothstep(1400.0, 1750.0, abs(xz.x));
   float forest = nearWeddingWorld * smoothstep(42.0, 92.0, length(xz - float2(0.0, 15.0))) * smoothstep(0.14, 0.75, IN.color.g);
   albedo = lerp(albedo, albedo * half3(0.84, 0.80, 0.76), forest * 0.42 * (1.0 - rockBlend));

   // 4. Dampness (drainage swale mud, wheel-rut moisture, shaded hollows)
   half dampness = saturate(IN.color.b + forest * smoothstep(0.55, 0.88, 1.0 - loamMask) * 0.24);
   albedo *= lerp(1.0, 0.58, dampness);

   o.Albedo = albedo * lerp(0.68, 1.04, IN.color.r);

   // 5. Crisp multi-scale PBR normal maps (micro + macro soil relief + triplanar cliff rock)
   half3 nSoil = UnpackScaleNormal(tex2D(_BumpMap, uv), 1.42);
   half3 nMicro = UnpackScaleNormal(tex2D(_BumpMap, uvMicro), 0.62);
   half3 nEarth = normalize(half3(nSoil.xy + nMicro.xy * 0.55, nSoil.z));
   half3 nRock = UnpackScaleNormal(tex2D(_RockBump, uvSlope * 0.62), 1.50);
   o.Normal = normalize(lerp(nEarth, nRock, rockBlend));

   half drySmooth = lerp(0.07, 0.15, rockBlend);
   o.Smoothness = lerp(drySmooth, 0.38, dampness * smoothstep(0.28, 0.74, 1.0 - fineBreak));
   o.Metallic = 0;
   o.Occlusion = lerp(0.60, 1.0, IN.color.r) * lerp(0.86, 1.04, loamMask);
   o.Alpha = 1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
