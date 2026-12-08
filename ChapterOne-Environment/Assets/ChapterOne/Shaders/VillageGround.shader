Shader "ThatNight/VillageGround" {
 Properties {
  _Color("Earth tint",Color)=(0.76,0.69,0.57,1)
  _MainTex("Packed earth",2D)="white"{}
  _BumpMap("Earth normal",2D)="bump"{}
  _GrassTex("Leaf litter and grass",2D)="white"{}
  _GrassBump("Grass normal",2D)="bump"{}
  _TileScale("World texture scale",Float)=0.4
 }
 SubShader {
  Tags {"RenderType"="Opaque"}
  LOD 250
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows addshadow
  #pragma target 3.0
  #pragma multi_compile_instancing
  #include "UnityStandardUtils.cginc"
  sampler2D _MainTex,_BumpMap,_GrassTex,_GrassBump;
  fixed4 _Color;half _TileScale;
  // Vertex channels: local shade, vegetation, moisture, foot/vehicle wear.
  struct Input {
   float3 worldPos;
   float3 worldNormal;
   fixed4 color : COLOR;
   INTERNAL_DATA
  };
  void surf(Input IN,inout SurfaceOutputStandard o) {
   float3 wn = abs(WorldNormalVector(IN, float3(0,0,1)));
   float slope = saturate(1.0 - wn.y);
   float2 uv = IN.worldPos.xz * _TileScale;
   float2 uvSlope = (wn.x > wn.z ? IN.worldPos.zy : IN.worldPos.xy) * (_TileScale * 0.72);
   fixed3 soilFlat = tex2D(_MainTex, uv).rgb;
   fixed3 soilSide = tex2D(_MainTex, uvSlope).rgb * half3(0.86, 0.80, 0.72);
   fixed3 soil = lerp(soilFlat, soilSide, smoothstep(0.18, 0.55, slope));
   fixed3 broad = tex2D(_MainTex, uv * .137 + float2(.23, .61)).rgb;
   half detail = dot(broad, half3(.299, .587, .114));
   soil *= lerp(.76, 1.18, detail);
   soil = lerp(soil, dot(soil, half3(.299, .587, .114)).xxx, .20) * _Color.rgb;
   fixed3 grassFlat = tex2D(_GrassTex, uv * .83).rgb * half3(.44, .55, .32);
   fixed3 grassSide = tex2D(_GrassTex, uvSlope * .95).rgb * half3(.38, .48, .28);
   fixed3 grass = lerp(grassFlat, grassSide, smoothstep(0.22, 0.60, slope));
   half blend = saturate(IN.color.g + (detail - .5) * .22);
   fixed3 albedo = lerp(soil, grass, blend);

   // Rich dark damp forest floor (wet humus, mossy patches, dark leaf litter) outside compound —
   // masked by IN.color.g so painted red-brown dirt roads (G=0) stay true soil with soft grassy shoulders all the way down the hill!
   float forest=smoothstep(40,85,length(IN.worldPos.xz-float2(0,15)))*smoothstep(0.18,0.85,IN.color.g);
   half macroPatch=sin(IN.worldPos.x*0.14+IN.worldPos.z*0.11)*cos(IN.worldPos.z*0.17-IN.worldPos.x*0.09)*0.5+0.5;
   half breakup=saturate(broad.r*0.7+macroPatch*0.3);
   fixed3 darkMoss=grass*half3(.42,.52,.36);
   fixed3 wetHumus=soil*half3(.46,.42,.34);
   fixed3 forestFloor=lerp(darkMoss,wetHumus,smoothstep(.25,.72,breakup));
   albedo=lerp(albedo,forestFloor,forest*.90);

   half dampness=saturate(IN.color.b+forest*smoothstep(0.38,0.78,1.0-breakup)*0.55);
   albedo*=lerp(1,.58,dampness);
   albedo*=lerp(1,1.12,IN.color.a);
   o.Albedo=albedo*lerp(.70,1,IN.color.r);

   half bumpBoost=lerp(1.0,1.28,forest);
   o.Normal=normalize(lerp(UnpackScaleNormal(tex2D(_BumpMap,uv),.88*bumpBoost),UnpackScaleNormal(tex2D(_GrassBump,uv*.83),1.02*bumpBoost),blend));
   // Wet damp mud & mossy forest hollows catch realistic moonlight & flashlight sheen.
   o.Smoothness=lerp(.07,.48,dampness*smoothstep(.28,.75,1.0-detail));
   o.Metallic=0;
   o.Occlusion=lerp(.54,1,IN.color.r)*lerp(1.0,lerp(0.75,1.05,breakup),forest);
   o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
