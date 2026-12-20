Shader "ThatNight/ChapterTwo/AntiqueGold"
{
    Properties
    {
        _MainTex ("Hammered metal", 2D) = "white" {}
        _Color ("Gold", Color) = (1, .7, .25, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST;
            half4 _Color;
            struct Surface
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float3 world : TEXCOORD2;
            };
            Surface vert(appdata_base v)
            {
                Surface o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = TRANSFORM_TEX(v.texcoord,_MainTex);
                return o;
            }
            half4 frag(Surface i) : SV_Target
            {
                // The clearing has no reflection probe. Approximate the cool sky
                // above the canopy and the player's moving torch on the metal.
                half3 n = normalize(i.normal);
                half3 v = normalize(_WorldSpaceCameraPos.xyz-i.world);
                half3 r = reflect(-v,n);
                half grain = tex2D(_MainTex,i.uv).r;
                half sky = smoothstep(-.12,.24,r.y);
                half rim = pow(1-saturate(abs(dot(n,v))), 3);
                half beam = pow(saturate(dot(r,normalize(v+half3(-.36,.48,.18)))),24);
                half3 gold = _Color.rgb * half3(1.35,1.02,.54) * (.82+.47*grain);
                return half4(gold*(.38+.44*sky+.24*rim)+half3(1,.83,.46)*beam,1);
            }
            ENDCG
        }
    }
}
