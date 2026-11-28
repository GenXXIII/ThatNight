Shader "ThatNight/CameraGrade" {
 Properties {
  _MainTex("Scene",2D)="white"{}
  _Horror("Forest horror grade",Range(0,1))=0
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
   float _Horror;

   // Fast ACES Filmic curve (Narkowicz) — cinema-like highlight rolloff at near-zero GPU cost.
   float3 ACESFilm(float3 x) {
    return saturate((x*(2.51*x+0.03))/(x*(2.43*x+0.59)+0.14));
   }

   float Hash12(float2 p) {
    float3 p3=frac(float3(p.xyx)*0.1031);
    p3+=dot(p3,p3.yzx+33.33);
    return frac((p3.x+p3.y)*p3.z);
   }

   fixed4 frag(v2f_img i):SV_Target {
    float3 c=tex2D(_MainTex,i.uv).rgb;
    // Lightweight 4-tap diagonal bloom for lanterns, bulbs, and moon highlights.
    float2 texel=_MainTex_TexelSize.xy*3.2;
    float3 bloom=0;
    bloom+=max(0,tex2D(_MainTex,i.uv+float2(-texel.x,-texel.y)).rgb-0.72);
    bloom+=max(0,tex2D(_MainTex,i.uv+float2( texel.x,-texel.y)).rgb-0.72);
    bloom+=max(0,tex2D(_MainTex,i.uv+float2(-texel.x, texel.y)).rgb-0.72);
    bloom+=max(0,tex2D(_MainTex,i.uv+float2( texel.x, texel.y)).rgb-0.72);
    c+=bloom*lerp(0.065,0.095,_Horror);

    // Subtle exposure lift before filmic tonemapping so shadows stay readable without washing out.
    c=ACESFilm(c*lerp(1.06,1.12,_Horror));

    // Horror night grade: desaturated cool shadows, preserved warm lantern highlights.
    float luminance=dot(c,float3(.2126,.7152,.0722));
    float3 horror=lerp(luminance.xxx,c,0.78);
    float shadowWeight=1.0-smoothstep(0.05,0.55,luminance);
    horror*=lerp(float3(0.95,1.01,1.02),float3(0.84,1.00,1.06),shadowWeight);
    c=lerp(c,horror,_Horror);

    // Natural lens vignette.
    float2 uv=i.uv*2.0-1.0;
    c*=1.0-lerp(0.14,0.25,_Horror)*dot(uv,uv);

    // Very subtle animated film grain in shadows hides 8-bit banding cleanly without looking noisy.
    float grain=(Hash12(i.uv*_ScreenParams.xy+frac(_Time.y*17.3))-0.5)*lerp(0.005,0.009,_Horror)*(0.35+shadowWeight*0.65);
    c=saturate(c+grain);
    return float4(c,1);
   }
   ENDCG
  }
 }
}
