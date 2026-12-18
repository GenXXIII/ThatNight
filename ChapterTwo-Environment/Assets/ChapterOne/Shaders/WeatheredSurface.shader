Shader "ThatNight/WeatheredSurface" {
 Properties {
  _Color("Tint",Color)=(1,1,1,1)
  _MainTex("Color",2D)="white"{}
  _BumpMap("Normal",2D)="bump"{}
  _BumpScale("Normal strength",Float)=0.65
  _OcclusionMap("Occlusion",2D)="white"{}
  _RoughnessMap("Roughness",2D)="white"{}
  _Glossiness("Smoothness",Range(0,1))=0.15
  _RoughnessStrength("Roughness detail",Range(0,1))=0.65
  _Metallic("Metalness",Range(0,1))=0
  _Desaturate("Base map desaturation",Range(0,1))=0
  _MacroBreakup("World weathering breakup",Range(0,0.35))=0.10
 }
 SubShader {
  Tags {"RenderType"="Opaque"}
  LOD 250
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows addshadow
  #pragma target 3.0
  #pragma multi_compile_instancing
  #include "UnityStandardUtils.cginc"
  sampler2D _MainTex,_BumpMap,_OcclusionMap,_RoughnessMap;
  half _Glossiness,_RoughnessStrength,_Metallic,_BumpScale,_Desaturate,_MacroBreakup;
  fixed4 _Color;
  struct Input {
   float2 uv_MainTex;
   float3 worldPos;
   fixed4 color:COLOR;
  };
  void surf(Input IN,inout SurfaceOutputStandard o) {
   fixed4 c=tex2D(_MainTex,IN.uv_MainTex);
   half luma=dot(c.rgb,half3(.299,.587,.114));
   c.rgb=lerp(c.rgb,luma.xxx,_Desaturate)*_Color.rgb;
   // Smooth low-frequency weathering breakup (zero moire/aliasing).
   half wave=sin(IN.worldPos.x*.37+IN.worldPos.z*.29)*cos(IN.worldPos.y*.53-IN.worldPos.x*.19);
   half macro=1.0+wave*_MacroBreakup;
   o.Albedo=c.rgb*IN.color.rgb*macro;
   o.Normal=UnpackScaleNormal(tex2D(_BumpMap,IN.uv_MainTex),_BumpScale);
   o.Metallic=_Metallic;
   half roughSample=tex2D(_RoughnessMap,IN.uv_MainTex).g;
   half mapSmooth=1.0-roughSample;
   half microSmooth=saturate(_Glossiness*lerp(.70,1.35,luma));
   half blendedSmooth=lerp(microSmooth,saturate(mapSmooth*lerp(.45,1.15,_Glossiness+_Metallic*.45)),_RoughnessStrength*step(roughSample,.995));
   o.Smoothness=saturate(blendedSmooth+wave*0.03);
   o.Occlusion=saturate(tex2D(_OcclusionMap,IN.uv_MainTex).g*IN.color.a*lerp(.92,1.04,macro));
   o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
