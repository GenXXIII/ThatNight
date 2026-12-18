Shader "ThatNight/ForestMist" {
 Properties {
  _MainTex("Soft Mist", 2D) = "white" {}
  _Color("Tint", Color) = (0.28, 0.46, 0.54, 0.24)
  _MoonColor("Moon Backlight", Color) = (0.62, 0.86, 0.98, 1.0)
  _MoonDir("Moon World Direction", Vector) = (-0.5, 0.35, -0.78, 0)
  _SoftFactor("Depth Softness", Range(0.05, 3.0)) = 0.35
  _NearFadeStart("Near Fade Start", Float) = 2.0
  _NearFadeEnd("Near Fade End", Float) = 8.5
 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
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
   UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
   fixed4 _Color;
   fixed4 _MoonColor;
   float4 _MoonDir;
   float _SoftFactor;
   float _NearFadeStart;
   float _NearFadeEnd;

   struct appdata {
    float4 vertex : POSITION;
    float2 uv : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };

   struct v2f {
    float4 pos : SV_POSITION;
    float2 uv : TEXCOORD0;
    float4 projPos : TEXCOORD1;
    float3 worldPos : TEXCOORD2;
    UNITY_FOG_COORDS(3)
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };

   v2f vert(appdata v) {
    v2f o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    float4 wp = mul(unity_ObjectToWorld, v.vertex);
    o.worldPos = wp.xyz;
    o.pos = UnityWorldToClipPos(wp.xyz);
    o.uv = v.uv;
    o.projPos = ComputeScreenPos(o.pos);
    COMPUTE_EYEDEPTH(o.projPos.z);
    UNITY_TRANSFER_FOG(o, o.pos);
    return o;
   }

   fixed4 frag(v2f i) : SV_Target {
    UNITY_SETUP_INSTANCE_ID(i);
    fixed4 tex = tex2D(_MainTex, i.uv);

    // 1. Soft depth-buffer intersection fade so mist feathers seamlessly over ground, grass, and tree trunks
    float sceneZ = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.projPos)));
    float partZ = i.projPos.z;
    float softFade = saturate(_SoftFactor * (sceneZ - partZ));

    // 2. Smooth near-camera fade so large mist sheets never pop right in front of the lens
    float nearFade = smoothstep(_NearFadeStart, _NearFadeEnd, partZ);

    // 3. Gentle far distance fade so mist merges naturally into exponential distance fog
    float farFade = 1.0 - smoothstep(42.0, 88.0, partZ);

    // 4. Moonlit Mie forward-scattering halo when looking toward the moon through the trees
    float3 viewDir = normalize(i.worldPos - _WorldSpaceCameraPos);
    float3 moonToCam = normalize(-_MoonDir.xyz);
    float scatter = pow(saturate(dot(viewDir, moonToCam)), 3.2);
    float3 mistRgb = lerp(_Color.rgb, _MoonColor.rgb, scatter * 0.55);

    fixed4 col = fixed4(mistRgb, tex.a * _Color.a * softFade * nearFade * farFade);
    UNITY_APPLY_FOG(i.fogCoord, col);
    return col;
   }
   ENDCG
  }
 }
}
