Shader "ThatNight/ForestBark" {
 Properties {
  _MainTex("Bark",2D)="white"{}
  _BumpMap("Bark normal",2D)="bump"{}
  _RoughnessMap("Bark roughness",2D)="white"{}
  _BumpScale("Normal strength",Float)=2.25
  _BarkTiling("Bark UV scale",Float)=1.0
  _Color("Bark tint",Color)=(0.88,0.85,0.78,1)
  _MossColor("Damp moss tint",Color)=(0.18,0.28,0.13,1)
  _MossAmount("Moss amount",Range(0,1))=0.34
 }
 SubShader {
  Tags {"RenderType"="Opaque"}
  CGPROGRAM
  #pragma surface surf Standard vertex:vert fullforwardshadows addshadow
  #pragma target 3.0
  #pragma multi_compile_instancing
  #include "UnityStandardUtils.cginc"

  sampler2D _MainTex,_BumpMap,_RoughnessMap;
  fixed4 _Color,_MossColor;
  half _BumpScale,_BarkTiling,_MossAmount;

  struct Input {
   float3 worldPos;
   float3 worldNormal;
   float3 viewDir;
   float3 localPos;
   INTERNAL_DATA
  };

  void vert(inout appdata_full v, out Input o) {
   UNITY_INITIALIZE_OUTPUT(Input, o);
   o.localPos = v.vertex.xyz;
  }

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

  void surf(Input i, inout SurfaceOutputStandard o) {
   float3 wn = abs(WorldNormalVector(i, float3(0, 0, 1)));
   half wx = pow(wn.x, 4.0) / (pow(wn.x, 4.0) + pow(wn.z, 4.0) + 0.0001);

   // Vertical triplanar mapping in object space with _BarkTiling so BOTH normal forest trees (_BarkTiling=1.0)
   // AND the 20x Colossal Sacred World Tree (_BarkTiling=0.12) show deep, bold, un-blurred cracked bark!
   float3 lp = i.localPos * max(0.02, _BarkTiling);
   float2 uvZ = float2(lp.x * 1.45, lp.y * 0.62);
   float2 uvX = float2(lp.z * 1.45, lp.y * 0.62);

   half3 barkTex = lerp(tex2D(_MainTex, uvZ).rgb, tex2D(_MainTex, uvX).rgb, wx);
   // Secondary macro bark plates + high-frequency detail layer keep both giant and normal trunks crisp at any distance!
   half3 barkMacro = lerp(tex2D(_MainTex, uvZ * 0.37 + float2(0.27, 0.41)).rgb,
                          tex2D(_MainTex, uvX * 0.37 + float2(0.27, 0.41)).rgb, wx);
   half3 barkDetail = lerp(tex2D(_MainTex, uvZ * 2.55 + float2(0.19, 0.73)).rgb,
                           tex2D(_MainTex, uvX * 2.55 + float2(0.19, 0.73)).rgb, wx);
   half macroLum = dot(barkMacro, half3(0.299, 0.587, 0.114));
   half detailLum = dot(barkDetail, half3(0.299, 0.587, 0.114));

   half3 normZ = UnpackScaleNormal(tex2D(_BumpMap, uvZ), _BumpScale);
   half3 normX = UnpackScaleNormal(tex2D(_BumpMap, uvX), _BumpScale);
   half3 texNorm = normalize(lerp(normZ, normX, wx));
   // Micro-scale detail normal pass so giant and small trunks stay tactile even 30 cm from camera
   half3 microZ = UnpackScaleNormal(tex2D(_BumpMap, uvZ * 2.65 + float2(0.19, 0.73)), _BumpScale * 0.55);
   half3 microX = UnpackScaleNormal(tex2D(_BumpMap, uvX * 2.65 + float2(0.19, 0.73)), _BumpScale * 0.55);
   half3 microNorm = normalize(lerp(microZ, microX, wx));
   half3 finalNorm = normalize(half3(texNorm.xy + microNorm.xy * 0.58, texNorm.z));

   half barkLum = dot(barkTex, half3(0.299, 0.587, 0.114));
   half trunkVar = (0.78 + 0.38 * macroLum) * (0.86 + 0.28 * detailLum);
   half3 barkCol = barkTex * _Color.rgb * trunkVar;

   // Subtle natural tropical moss on root flares, lower trunk crevices, and upward knots
   float3 worldN = WorldNormalVector(i, float3(0, 0, 1));
   half upMask = saturate(worldN.y * 1.85 + 0.08);
   half baseMoss = saturate(1.0 - max(0.0, lp.y) * 0.22);
   half mossNoise = lerp(vnoise(float2(lp.x * 1.4 + 5.2, lp.y * 0.9 + 3.1)),
                         vnoise(float2(lp.z * 1.4 + 5.2, lp.y * 0.9 + 3.1)), wx);
   half moss = saturate((upMask * 0.50 + baseMoss * 0.52) * smoothstep(0.42, 0.80, mossNoise)) * _MossAmount;

   o.Albedo = lerp(barkCol, _MossColor.rgb * lerp(0.75, 1.25, barkLum), moss);
   o.Normal = finalNorm;
   o.Smoothness = lerp(0.05, 0.10, moss);
   o.Metallic = 0;
   o.Occlusion = lerp(0.36, 1.0, smoothstep(0.08, 0.52, barkLum));

   half rim = pow(1.0 - saturate(dot(normalize(o.Normal), normalize(i.viewDir))), 4.8);
   o.Emission = half3(0.004, 0.007, 0.011) * rim;
   o.Alpha = 1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
