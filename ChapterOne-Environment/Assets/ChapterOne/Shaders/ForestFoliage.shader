Shader "ThatNight/ForestFoliage" {
 Properties {
  _Color("Fern tint",Color)=(.42,.62,.34,1)
  _Wind("Wind movement",Range(0,.3))=.065
 }
 SubShader {
  Tags {"RenderType"="Opaque"}
  Cull Off
  CGPROGRAM
  #pragma surface surf FoliageWrap vertex:vert fullforwardshadows
  #pragma target 3.0
  #pragma multi_compile_instancing

  fixed4 _Color;
  float _Wind;

  // Translucent wrap lighting for Built-in ForwardBase + ForwardAdd (Spot/Flashlight):
  // never goes pitch black under flashlight or grazing moonlight!
  half4 LightingFoliageWrap(SurfaceOutput s, half3 lightDir, half3 viewDir, half atten) {
   half ndl = dot(s.Normal, lightDir);
   half wrap = saturate(0.76 + 0.24 * ndl);
   half3 h = normalize(lightDir + viewDir);
   half spec = pow(saturate(dot(s.Normal, h)), 16.0) * s.Specular * 0.42;
   half4 c;
   c.rgb = (s.Albedo * _LightColor0.rgb * wrap + _LightColor0.rgb * spec) * atten;
   c.a = s.Alpha;
   return c;
  }

  struct Input {
   fixed4 color:COLOR;
   float2 uv_MainTex;
   float3 worldPos;
  };

  void vert(inout appdata_full v) {
   float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
   float gust=sin(w.x*.22+w.z*.16+_Time.y*1.25)+0.35*sin(w.x*.65-w.z*.48+_Time.y*2.7);
   v.vertex.x+=gust*_Wind*v.texcoord.y;
   v.vertex.z+=cos(w.z*.29+w.x*.14+_Time.y*.95)*_Wind*.65*v.texcoord.y;
   // Upward-hemisphere foliage normals (Sons of the Forest / AAA foliage technique)
   // eliminate broken tangent-space black shading under spotlights & flashlights!
   v.normal=normalize(float3(v.vertex.x*0.35, 1.0, v.vertex.z*0.35));
  }

  void surf(Input i,inout SurfaceOutput o) {
   half tip=saturate(i.uv_MainTex.y);
   half clumpVar=sin(i.worldPos.x*0.37+i.worldPos.z*0.41)*0.5+0.5;
   half3 tintVar=lerp(half3(0.84,1.06,0.82),half3(1.16,1.12,0.78),clumpVar);
   o.Albedo=_Color.rgb*i.color.rgb*tintVar*lerp(half3(.78,.86,.72),half3(1.35,1.42,1.14),tip);
   o.Specular=lerp(0.20,0.55,tip);
   o.Gloss=0.35;
   o.Emission=half3(0.010,0.020,0.012)*tip;
   o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
