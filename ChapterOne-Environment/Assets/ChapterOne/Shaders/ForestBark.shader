Shader "ThatNight/ForestBark" {
 Properties {
  _MainTex("Bark",2D)="white"{}
  _BumpMap("Bark normal",2D)="bump"{}
  _RoughnessMap("Bark roughness",2D)="white"{}
  _BumpScale("Normal strength",Float)=1.45
  _Color("Bark tint",Color)=(.46,.42,.35,1)
  _MossColor("Damp moss tint",Color)=(.12,.22,.10,1)
  _MossAmount("Moss amount",Range(0,1))=0.48
 }
 SubShader {
  Tags {"RenderType"="Opaque"}
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows addshadow
  #pragma target 3.0
  #pragma multi_compile_instancing
  #include "UnityStandardUtils.cginc"

  sampler2D _MainTex,_BumpMap,_RoughnessMap;
  fixed4 _Color,_MossColor;
  half _BumpScale,_MossAmount;

  struct Input {
   float3 worldPos;
   float3 worldNormal;
   float3 viewDir;
   INTERNAL_DATA
  };

  float hash21(float2 p) {
   p = frac(p * float2(123.34, 456.21));
   p += dot(p, p + 45.32);
   return frac(p.x * p.y);
  }

  float vnoise(float2 p) {
   float2 i = floor(p);
   float2 f = frac(p);
   f = f * f * (3.0 - 2.0 * f);
   float a = hash21(i);
   float b = hash21(i + float2(1.0, 0.0));
   float c = hash21(i + float2(0.0, 1.0));
   float d = hash21(i + float2(1.0, 1.0));
   return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
  }

  // Chunky, realistic vertical rainforest hardwood bark heightfield (bold bark plates + deep V-fissures, zero grainy sparkle!)
  float barkHeight(float s, float y) {
   float warp = (vnoise(float2(s * 0.45, y * 0.18)) - 0.5) * 1.45;
   float sw = s + warp;

   // 1. Bold primary vertical bark plates & deep furrowed crevices
   float n1 = vnoise(float2(sw * 1.25, y * 0.24));
   float ridge1 = 1.0 - abs(n1 * 2.0 - 1.0);
   ridge1 = pow(saturate(ridge1), 1.35);

   // 2. Medium jagged bark splits & secondary ridges
   float n2 = vnoise(float2(sw * 2.85 + 3.7, y * 0.58 + 1.9));
   float ridge2 = 1.0 - abs(n2 * 2.0 - 1.0);
   ridge2 = pow(saturate(ridge2), 1.55);

   // 3. Cross-cracks breaking long ridges into natural overlapping hardwood bark scales
   float crossBreak = vnoise(float2(sw * 1.75 + 9.1, y * 1.95 + 2.3));
   float plateCrack = smoothstep(0.16, 0.45, crossBreak);

   // 4. Subtle medium-fine rough bark texture (anti-aliased, never sandpapery)
   float grain = vnoise(float2(sw * 6.2, y * 3.4));

   return saturate((ridge1 * 0.58 + ridge2 * 0.30) * lerp(0.52, 1.0, plateCrack) + grain * 0.12);
  }

  // Evaluate both height and (dH/ds, dH/dy) cleanly on a single projection plane
  float3 barkSample(float s, float y) {
   const float eps = 0.06;
   float hC = barkHeight(s, y);
   float hS = barkHeight(s + eps, y);
   float hY = barkHeight(s, y + eps);
   return float3(hC, (hC - hS) / eps, (hC - hY) / eps);
  }

  void surf(Input i, inout SurfaceOutputStandard o) {
   float3 wn = abs(WorldNormalVector(i, float3(0, 0, 1)));
   half wx = pow(wn.x, 4.0) / (pow(wn.x, 4.0) + pow(wn.z, 4.0) + 0.0001);

   float y = i.worldPos.y;
   float2 uvZ = float2(y * 0.34, i.worldPos.x * 0.62);
   float2 uvX = float2(y * 0.34, i.worldPos.z * 0.62);

   // True value-blended triplanar sampling (ZERO diagonal stretching or seam smear!)
   half3 woodTex = lerp(tex2D(_MainTex, uvZ).rgb, tex2D(_MainTex, uvX).rgb, wx);
   half3 normZ = UnpackScaleNormal(tex2D(_BumpMap, uvZ), _BumpScale);
   half3 normX = UnpackScaleNormal(tex2D(_BumpMap, uvX), _BumpScale);
   half3 texNorm = normalize(lerp(normZ, normX, wx));
   half rough = lerp(tex2D(_RoughnessMap, uvZ).g, tex2D(_RoughnessMap, uvX).g, wx);

   float3 bZ = barkSample(i.worldPos.x, y);
   float3 bX = barkSample(i.worldPos.z, y);
   float3 b = lerp(bZ, bX, wx);
   float hC = b.x;

   half creviceMask = smoothstep(0.18, 0.80, hC);
   half flakeHighlight = smoothstep(0.64, 0.94, hC);

   half knotZ = vnoise(float2(i.worldPos.x * 0.45 + 11.4, y * 0.32 + 7.2));
   half knotX = vnoise(float2(i.worldPos.z * 0.45 + 11.4, y * 0.32 + 7.2));
   half knotNoise = lerp(knotZ, knotX, wx);
   half trunkVar = (0.82 + 0.24 * sin(i.worldPos.x * 0.17 + i.worldPos.z * 0.21) * cos(y * 0.23)) * lerp(0.84, 1.12, knotNoise);

   // Deep dark crevices -> earthy weathered brown ridges -> warm natural outer bark (zero pale/white spots!)
   half3 darkCrevice = woodTex * _Color.rgb * half3(0.28, 0.24, 0.20);
   half3 ridgeBark   = woodTex * _Color.rgb * half3(1.08, 1.00, 0.90);
   half3 warmRidge   = woodTex * _Color.rgb * half3(1.20, 1.08, 0.94);
   half3 barkCol     = lerp(darkCrevice, ridgeBark, creviceMask);
   barkCol           = lerp(barkCol, warmRidge, flakeHighlight * 0.45) * trunkVar;

   // Damp tropical moss on roots, lower trunks, and upward-facing knots
   float3 worldN = WorldNormalVector(i, float3(0, 0, 1));
   half upMask = saturate(worldN.y * 1.85 + 0.16);
   half baseMoss = saturate(1.0 - (y - 20.5) * 0.14);
   half sideMoss = saturate(-worldN.z * 0.45 + 0.38) * saturate(1.0 - (y - 18.0) * 0.06);
   half mossZ = vnoise(float2(i.worldPos.x * 0.48 + 5.2, y * 0.42 + 3.1));
   half mossX = vnoise(float2(i.worldPos.z * 0.48 + 5.2, y * 0.42 + 3.1));
   half moss = saturate((upMask * 0.65 + baseMoss * 0.55 + sideMoss * 0.45) * smoothstep(0.34, 0.76, lerp(mossZ, mossX, wx))) * _MossAmount;

   o.Albedo = lerp(barkCol, _MossColor.rgb * lerp(0.65, 1.15, hC), moss);

   // Crisp, smooth-filtered 3D bark ridge relief (deep grooves without salt-and-pepper noise!)
   half2 procSlope = half2(b.y * 0.58, b.z * 0.44) * lerp(1.0, 0.45, moss);
   o.Normal = normalize(half3(texNorm.x + procSlope.x, texNorm.y + procSlope.y, texNorm.z));

   o.Smoothness = saturate(lerp((1.0 - rough) * 0.08, 0.12, moss));
   o.Metallic = 0;
   o.Occlusion = lerp(0.30, 1.0, creviceMask);

   half rim = pow(1.0 - saturate(dot(normalize(o.Normal), normalize(i.viewDir))), 4.5);
   o.Emission = half3(0.004, 0.007, 0.011) * rim;
   o.Alpha = 1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
