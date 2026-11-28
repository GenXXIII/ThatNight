Shader "ThatNight/ForestMist" {
 Properties {
  _MainTex("Soft Mist",2D)="white"{}
  _Color("Tint",Color)=(0.55,0.68,0.78,0.16)
 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Blend SrcAlpha OneMinusSrcAlpha
  ZWrite Off
  Cull Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   fixed4 _Color;
   struct appdata {
    float4 vertex:POSITION;
    float2 uv:TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct v2f {
    float4 pos:SV_POSITION;
    float2 uv:TEXCOORD0;
    UNITY_FOG_COORDS(1)
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   v2f vert(appdata v) {
    v2f o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v,o);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.uv=v.uv;
    UNITY_TRANSFER_FOG(o,o.pos);
    return o;
   }
   fixed4 frag(v2f i):SV_Target {
    UNITY_SETUP_INSTANCE_ID(i);
    fixed4 tex=tex2D(_MainTex,i.uv);
    fixed4 col=tex*_Color;
    UNITY_APPLY_FOG(i.fogCoord,col);
    return col;
   }
   ENDCG
  }
 }
}
