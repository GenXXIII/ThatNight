Shader "ThatNight/ForestBark" {
 Properties {
  _MainTex("Bark",2D)="white"{}
  _BumpMap("Bark normal",2D)="bump"{}
  _RoughnessMap("Bark roughness",2D)="white"{}
  _BumpScale("Normal strength",Float)=1.35
  _Color("Bark tint",Color)=(.44,.42,.36,1)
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
  void surf(Input i,inout SurfaceOutputStandard o) {
   // Vertical bark mapping: U wraps horizontally around trunk, V runs vertically UP (worldPos.y).
   float3 wn=abs(WorldNormalVector(i,float3(0,0,1)));
   half wx=wn.x/(wn.x+wn.z+0.001);
   float2 uvZ=float2(i.worldPos.x*0.55,i.worldPos.y*0.32);
   float2 uvX=float2(i.worldPos.z*0.55,i.worldPos.y*0.32);
   float2 uv=lerp(uvZ,uvX,step(0.5,wx));

   half3 bark=tex2D(_MainTex,uv).rgb;
   half3 norm=UnpackScaleNormal(tex2D(_BumpMap,uv),_BumpScale);
   half rough=tex2D(_RoughnessMap,uv).g;
   half luma=dot(bark,half3(.299,.587,.114));

   // Subtle macro trunk variation so adjacent trees don't look identical.
   half trunkVar=0.82+0.34*sin(i.worldPos.x*0.17+i.worldPos.z*0.21)*cos(i.worldPos.y*0.23);

   // Damp tropical moss on upward-facing knots, shaded north/east side, and lower trunks.
   float3 worldN=WorldNormalVector(i,float3(0,0,1));
   half upMask=saturate(worldN.y*1.8+0.18);
   half sideMoss=saturate(-worldN.z*0.5+0.4)*saturate(1.0-(i.worldPos.y-18.0)*0.08);
   half mossNoise=sin(i.worldPos.x*0.65+i.worldPos.y*0.45)*cos(i.worldPos.z*0.58-i.worldPos.y*0.31)*0.5+0.5;
   half moss=saturate((upMask*0.7+sideMoss*0.55)*mossNoise*(1.15-luma*0.8))*_MossAmount;

   half3 col=lerp(bark*_Color.rgb*trunkVar,_MossColor.rgb,moss);
   o.Albedo=col*lerp(.76,1.10,luma);
   o.Normal=norm;
   // Matte weathered ancient bark & damp moss (no harsh plastic specular streaks on giant trunks).
   o.Smoothness=saturate(lerp((1.0-rough)*0.16,0.14,moss));
   o.Metallic=0;
   o.Occlusion=lerp(.55,1.0,saturate(luma*1.35));
   // Subtle soft silvery moonlight edge without bright white glare bands.
   half rim=pow(1.0-saturate(dot(normalize(o.Normal),normalize(i.viewDir))),4.2);
   o.Emission=half3(0.005,0.009,0.014)*rim;
   o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
