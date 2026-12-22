Shader "ThatNight/ChapterTwoSky" {
 Properties {_Day("Day",Range(0,1))=0}
 SubShader {
  Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
  Cull Off ZWrite Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct appdata {float4 vertex:POSITION;};
   struct v2f {float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
   float _Day;
   v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.dir=v.vertex.xyz;return o;}

   float hash21(float2 p){
    p=frac(p*float2(123.34,456.21));
    p+=dot(p,p+45.32);
    return frac(p.x*p.y);
   }
   float vnoise(float2 p){
    float2 i=floor(p),f=frac(p);
    float2 u=f*f*f*(f*(f*6.0-15.0)+10.0);
    return lerp(
     lerp(hash21(i),hash21(i+float2(1,0)),u.x),
     lerp(hash21(i+float2(0,1)),hash21(i+float2(1,1)),u.x),
     u.y);
   }
   float fbm(float2 p){
    float2x2 rot=float2x2(0.8,-0.6,0.6,0.8);
    float v=0.0,a=0.5;
    v+=a*vnoise(p); p=mul(rot,p)*2.03+float2(17.1,9.4); a*=0.5;
    v+=a*vnoise(p); p=mul(rot,p)*2.07+float2(-8.3,14.2); a*=0.5;
    v+=a*vnoise(p); p=mul(rot,p)*2.05+float2(5.7,-11.6); a*=0.5;
    v+=a*vnoise(p);
    return v;
   }

   fixed4 frag(v2f i):SV_Target {
    float3 d=normalize(i.dir);
    float h=saturate(d.y);
    float3 night=lerp(float3(.018,.034,.048),float3(.006,.014,.026),pow(h,.45));
    // Crisp bright sunny daytime blue sky with airy pale sunlit horizon
    float3 day=lerp(float3(.76,.85,.92),float3(.28,.50,.76),pow(h,.52));

    float2 skyUV=d.xz/(max(.08,d.y)+.38)*2.0+float2(_Time.y*0.0025,_Time.y*0.0012);
    float c1=fbm(skyUV);
    float c2=fbm(skyUV*2.3+float2(c1*1.1,-c1*0.7));
    float cloud=smoothstep(0.40,0.76,c1*0.65+c2*0.35)*smoothstep(0.0,0.18,h);

    // Warm sunlit sky glow from upper right-front matching directional sun
    float3 sunDir=normalize(float3(0.46, 0.58, -0.67));
    float sDot=saturate(dot(d,sunDir));
    float sunGlow=(pow(sDot, 5.0)*0.16 + pow(sDot, 36.0)*0.22) * _Day;

    // Preserve Chapter 2's iconic eerie full moon & stars when _Day is near 0 (night / forest)
    float3 moonDir=normalize(float3(0.60, 0.24, 0.76));
    float mDot=saturate(dot(d,moonDir));
    float moonDisc=smoothstep(0.9850, 0.9888, mDot);
    float limbDark=smoothstep(0.9850, 0.9965, mDot);
    float3 moonRight=normalize(cross(float3(0,1,0), moonDir));
    float3 moonUp=cross(moonDir, moonRight);
    float2 moonLocal=float2(dot(d, moonRight), dot(d, moonUp))*11.0;
    float maria1=fbm(moonLocal*1.6+float2(2.3,4.7));
    float maria2=fbm(moonLocal*3.8-float2(5.1,1.9));
    float lunarDetail=smoothstep(0.24, 0.78, maria1*0.72 + maria2*0.28);
    float3 moonSurface=lerp(float3(0.46,0.64,0.74), float3(0.86,0.95,0.98), lunarDetail) * lerp(0.76, 1.0, limbDark);
    float innerHalo=pow(mDot, 46.0)*0.42;
    float outerAura=pow(mDot, 10.0)*0.18 + pow(mDot, 3.2)*0.055;
    float silverLining=cloud*pow(mDot, 6.0)*0.22*(1.0-_Day);

    float3 nightCloud=float3(.022,.042,.058);
    float3 dayCloud=float3(.96,.97,.99);
    float3 color=lerp(night + cloud*nightCloud + silverLining, lerp(day, dayCloud, cloud*0.78) + sunGlow*float3(1.0,0.97,0.90), _Day);

    float nightFactor=saturate(1.0 - _Day * 1.45);
    float cloudOcclude=1.0-cloud*0.42;
    color+=(moonDisc*moonSurface*0.95 + innerHalo*float3(0.62,0.84,0.92) + outerAura*float3(0.28,0.52,0.68))*nightFactor*cloudOcclude;

    float2 starCoord=d.xz/(d.y+0.25)*135.0;
    float2 starCell=floor(starCoord);
    float2 starLocal=frac(starCoord)-0.5;
    float starRnd=hash21(starCell);
    float starDot=smoothstep(0.18,0.02,length(starLocal));
    float star=step(0.986,starRnd)*starDot*smoothstep(0.15,0.5,h)*(1.0-cloud)*(1.0-smoothstep(0.94,0.99,mDot))*nightFactor;
    color+=star*float3(0.55,0.68,0.84);

    return float4(color,1);
   }
   ENDCG
  }
 }
}
