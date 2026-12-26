Shader "ThatNight/WildGrassBlade" {
 Properties {
  _Color("Grass tint",Color)=(0.94,0.96,0.88,1)
  _MainTex("Real wild grass blade texture",2D)="white"{}
  _BumpMap("Grass blade vein normal",2D)="bump"{}
  _BumpScale("Normal strength",Range(0,2.5))=1.25
  _DryTint("Dry wild forest straw tint",Color)=(0.86,0.74,0.44,1)
  _Translucency("Blade backlight",Range(0,1))=0.34
 }
 SubShader {
  Tags { "RenderType"="Opaque" "IgnoreProjector"="True" }
  Cull Off
  CGPROGRAM
  #pragma surface surf GrassBladeWrap vertex:vert fullforwardshadows nolightmap nodirlightmap nodynlightmap nometa
  #pragma target 3.0
  #pragma multi_compile_instancing
  #include "UnityStandardUtils.cginc"

  sampler2D _MainTex, _BumpMap;
  fixed4 _Color, _DryTint;
  half _BumpScale, _Translucency;

  half4 LightingGrassBladeWrap(SurfaceOutput s, half3 lightDir, half3 viewDir, half atten) {
   half ndl = dot(s.Normal, lightDir);
   half wrap = saturate((ndl + 0.62) / 1.62);
   half back = pow(saturate(dot(viewDir, -lightDir)), 2.6) * _Translucency;
   half3 h = normalize(lightDir + viewDir);
   half spec = pow(saturate(dot(s.Normal, h)), 18.0) * s.Specular * 0.22;
   half4 c;
   c.rgb = (s.Albedo * _LightColor0.rgb * (wrap + back) + _LightColor0.rgb * spec) * atten;
   c.a = 1.0;
   return c;
  }

  struct Input {
   fixed4 color : COLOR;
   float2 uv_MainTex;
   float3 worldPos;
  };

  float gbHash21(float2 p) {
   p = frac(p * float2(127.1, 311.7));
   p += dot(p, p + 34.23);
   return frac(p.x * p.y);
  }

  float gbNoise(float2 p) {
   float2 i = floor(p);
   float2 f = frac(p);
   f = f * f * (3.0 - 2.0 * f);
   return lerp(
    lerp(gbHash21(i), gbHash21(i + float2(1, 0)), f.x),
    lerp(gbHash21(i + float2(0, 1)), gbHash21(i + float2(1, 1)), f.x),
    f.y);
  }

  void vert(inout appdata_full v) {
   // 100% STATIC (ZERO _Time wind animation for maximum CPU/GPU FPS!)
   // Preserve ~52% of each curved 3D blade's natural normal for crisp wild forest grass depth.
   v.normal = normalize(lerp(v.normal, float3(0.0, 1.0, 0.0), 0.48));
  }

  void surf(Input i, inout SurfaceOutput o) {
   // Sample REAL photographic wild forest grass blade texture & botanical vein normal map!
   half h = saturate(i.uv_MainTex.y);
   fixed3 bladeTex = tex2D(_MainTex, i.uv_MainTex).rgb;
   half3 bladeNorm = UnpackScaleNormal(tex2D(_BumpMap, i.uv_MainTex), _BumpScale);

   // World-space macro organic meadow/forest variation (lush shaded forest olive <-> warm sun-dried wild golden patches)
   half macroDry = gbNoise(i.worldPos.xz * 0.068 + float2(4.3, 11.7));
   half patchHue = gbNoise(i.worldPos.xz * 0.19 + float2(31.4, 9.2));
   half clumpVar = gbNoise(i.worldPos.xz * 0.45 + float2(19.1, 2.8));

   // Deep earthy root ambient occlusion blends grass roots organically into brown forest soil
   half rootAO = lerp(0.42, 1.14, smoothstep(0.0, 0.74, h));
   half3 lushTone = bladeTex * lerp(half3(0.84, 0.96, 0.82), half3(1.08, 1.04, 0.84), patchHue);
   half3 tinted = lerp(lushTone, bladeTex * _DryTint.rgb * 1.18, smoothstep(0.42, 0.86, macroDry) * 0.54);
   half3 col = tinted * i.color.rgb * _Color.rgb * lerp(0.82, 1.18, clumpVar) * rootAO;

   o.Albedo = col;
   o.Normal = bladeNorm;
   o.Specular = lerp(0.05, 0.28, h);
   o.Gloss = 0.24;
   o.Alpha = 1.0;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
