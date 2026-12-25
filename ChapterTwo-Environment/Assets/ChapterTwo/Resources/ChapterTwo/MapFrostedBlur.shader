Shader "ThatNight/MapFrostedBlur"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _OrigTex ("Original", 2D) = "white" {}
        _BlurOffset ("Blur Offset", Float) = 1.5
        _BlurMix ("Blur Mix", Range(0, 1)) = 1.0
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        // Pass 0: Dual-Kawase Downsample (5-tap weighted box)
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragDown
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _BlurOffset;

            fixed4 fragDown(v2f_img i) : SV_Target
            {
                float2 off = _MainTex_TexelSize.xy * _BlurOffset;
                half3 sum = tex2D(_MainTex, i.uv).rgb * 4.0h;
                sum += tex2D(_MainTex, i.uv + float2(-off.x, -off.y)).rgb;
                sum += tex2D(_MainTex, i.uv + float2( off.x, -off.y)).rgb;
                sum += tex2D(_MainTex, i.uv + float2(-off.x,  off.y)).rgb;
                sum += tex2D(_MainTex, i.uv + float2( off.x,  off.y)).rgb;
                return fixed4(sum * 0.125h, 1.0h);
            }
            ENDCG
        }

        // Pass 1: Dual-Kawase Tent Upsample (8-tap silky blur)
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragUp
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _BlurOffset;

            fixed4 fragUp(v2f_img i) : SV_Target
            {
                float2 off = _MainTex_TexelSize.xy * _BlurOffset;
                half3 sum = 0.0h;
                sum += tex2D(_MainTex, i.uv + float2(-off.x * 2.0,  0.0)).rgb;
                sum += tex2D(_MainTex, i.uv + float2( off.x * 2.0,  0.0)).rgb;
                sum += tex2D(_MainTex, i.uv + float2( 0.0, -off.y * 2.0)).rgb;
                sum += tex2D(_MainTex, i.uv + float2( 0.0,  off.y * 2.0)).rgb;
                sum += tex2D(_MainTex, i.uv + float2(-off.x, -off.y)).rgb * 2.0h;
                sum += tex2D(_MainTex, i.uv + float2( off.x, -off.y)).rgb * 2.0h;
                sum += tex2D(_MainTex, i.uv + float2(-off.x,  off.y)).rgb * 2.0h;
                sum += tex2D(_MainTex, i.uv + float2( off.x,  off.y)).rgb * 2.0h;
                return fixed4(sum * (1.0h / 12.0h), 1.0h);
            }
            ENDCG
        }

        // Pass 2: Final tent upsample + smooth blend with sharp original frame
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragComposite
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _OrigTex;
            float4 _MainTex_TexelSize;
            float _BlurOffset;
            float _BlurMix;

            fixed4 fragComposite(v2f_img i) : SV_Target
            {
                float2 off = _MainTex_TexelSize.xy * _BlurOffset;
                half3 blurred = 0.0h;
                blurred += tex2D(_MainTex, i.uv + float2(-off.x * 2.0,  0.0)).rgb;
                blurred += tex2D(_MainTex, i.uv + float2( off.x * 2.0,  0.0)).rgb;
                blurred += tex2D(_MainTex, i.uv + float2( 0.0, -off.y * 2.0)).rgb;
                blurred += tex2D(_MainTex, i.uv + float2( 0.0,  off.y * 2.0)).rgb;
                blurred += tex2D(_MainTex, i.uv + float2(-off.x, -off.y)).rgb * 2.0h;
                blurred += tex2D(_MainTex, i.uv + float2( off.x, -off.y)).rgb * 2.0h;
                blurred += tex2D(_MainTex, i.uv + float2(-off.x,  off.y)).rgb * 2.0h;
                blurred += tex2D(_MainTex, i.uv + float2( off.x,  off.y)).rgb * 2.0h;
                blurred *= (1.0h / 12.0h);

                half3 sharp = tex2D(_OrigTex, i.uv).rgb;
                return fixed4(lerp(sharp, blurred, saturate(_BlurMix)), 1.0h);
            }
            ENDCG
        }
    }
}
