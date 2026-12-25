Shader "ThatNight/ForestFoliage" {
 Properties {
  _Color("Foliage tint",Color)=(0.92,0.96,0.88,1)
  _MainTex("Foliage Albedo (RGBA Cutout)",2D)="white"{}
  _BumpMap("Foliage Normal",2D)="bump"{}
  _BumpScale("Normal Strength",Range(0,2))=0.85
  _Cutoff("Alpha Cutoff",Range(0.05,0.95))=0.36
  _Wind("Wind movement (Disabled for FPS)",Range(0,0.3))=0.0
  _Translucency("Leaf Backlight",Range(0,1))=0.32
 }
 SubShader {
  Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
  Cull Off
  CGPROGRAM
  #pragma surface surf FoliageWrap alphatest:_Cutoff vertex:vert fullforwardshadows addshadow
  #pragma target 3.0
  #pragma multi_compile_instancing
  #include "UnityStandardUtils.cginc"

  sampler2D _MainTex, _BumpMap;
  fixed4 _Color;
  half _BumpScale, _Wind, _Translucency;

  half4 LightingFoliageWrap(SurfaceOutput s, half3 lightDir, half3 viewDir, half atten) {
   half ndl = dot(s.Normal, lightDir);
   half wrap = saturate((ndl + 0.62) / 1.62);
   half back = pow(saturate(dot(viewDir, -lightDir)), 2.5) * _Translucency;
   half3 h = normalize(lightDir + viewDir);
   half spec = pow(saturate(dot(s.Normal, h)), 18.0) * s.Specular * 0.22;
   half4 c;
   c.rgb = (s.Albedo * _LightColor0.rgb * (wrap + back) + _LightColor0.rgb * spec) * atten;
   c.a = s.Alpha;
   return c;
  }

  struct Input {
   fixed4 color : COLOR;
   float2 uv_MainTex;
   float3 worldPos;
  };

  void vert(inout appdata_full v) {
   // Static foliage (ZERO _Time wind animation for maximum CPU/GPU FPS!)
   // Softly align blade normals upward so 20cm square grass patches blend smoothly into the soil lighting.
   v.normal = normalize(lerp(v.normal, float3(0.0, 1.0, 0.0), 0.78));
  }

  void surf(Input i, inout SurfaceOutput o) {
   fixed4 tex = tex2D(_MainTex, i.uv_MainTex);
   half clumpVar = frac(sin(dot(floor(i.worldPos.xz * 0.45), float2(12.9898, 78.233))) * 43758.5453);
   half3 tintVar = lerp(half3(0.88, 0.96, 0.84), half3(1.10, 1.04, 0.84), clumpVar);
   // Natural root shading blends the bottom of 20cm grass smoothly into the dark brown soil underneath
   half rootAO = lerp(0.68, 1.12, saturate(i.uv_MainTex.y * 1.15));

   o.Albedo = tex.rgb * _Color.rgb * i.color.rgb * tintVar * rootAO;
   o.Normal = UnpackScaleNormal(tex2D(_BumpMap, i.uv_MainTex), _BumpScale);
   o.Specular = lerp(0.08, 0.28, saturate(i.uv_MainTex.y));
   o.Gloss = 0.24;
   o.Alpha = tex.a * _Color.a;
  }
  ENDCG
 }
 Fallback "Transparent/Cutout/Diffuse"
}
