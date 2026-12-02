Shader "ThatNight/KhmerCharacterCloth"
{
    Properties
    {
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _Color ("Base Tint", Color) = (1,1,1,1)
        _TopColor ("Top / Blouse / Jacket Silk Color", Color) = (1,1,1,1)
        _BottomColor ("Bottom / Sampot / Trousers Color", Color) = (1,1,1,1)
        _SkinTone ("Skin Warmth Multiplier", Color) = (1,1,1,1)
        _ClothMode ("Mode (0=FemaleBody, 1=MaleBody, 2=SampotSkirt)", Float) = 0
        _ClothBlend ("Outfit Recolor Strength", Range(0,1)) = 0
        _Glossiness ("Smoothness", Range(0,1)) = 0.25
        _Metallic ("Metallic", Range(0,1)) = 0.04
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        #pragma multi_compile_instancing

        sampler2D _MainTex;
        fixed4 _Color;
        fixed4 _TopColor;
        fixed4 _BottomColor;
        fixed4 _SkinTone;
        half _ClothMode;
        half _ClothBlend;
        half _Glossiness;
        half _Metallic;

        struct Input
        {
            float2 uv_MainTex;
        };

        // Recolors woven cloth while preserving folds, shadow creases, and highlights
        half3 RecolorCloth(half3 baseRgb, half3 targetRgb, half lumaBoost)
        {
            half luma = dot(baseRgb, half3(0.299, 0.587, 0.114));
            half detail = saturate(lerp(0.32, 1.38, saturate(luma * lumaBoost)));
            return targetRgb * detail;
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 tex = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            half3 rgb = tex.rgb;
            half luma = dot(rgb, half3(0.299, 0.587, 0.114));

            // Protect shimmering Khmer gold embroidery, buttons, collar trim, and woven gold diamonds
            half goldWarmth = smoothstep(0.18, 0.36, rgb.r - rgb.b) * smoothstep(0.10, 0.26, rgb.g - rgb.b) * smoothstep(0.38, 0.62, luma);
            half clothFactor = _ClothBlend * (1.0 - goldWarmth * 0.92);

            float u = IN.uv_MainTex.x;
            float v = IN.uv_MainTex.y;

            if (_ClothMode > 1.5)
            {
                // Mode 2: 3D Skinned Sampot Hol skirt (pure fabric, zero skin)
                half3 recolored = RecolorCloth(rgb, _BottomColor.rgb, 1.95);
                rgb = lerp(rgb, recolored, clothFactor);
            }
            else if (_ClothMode > 0.5)
            {
                // Mode 1: Male Body UV mask (hands bottom corners, neck center box, shoes bottom mid, trousers top corners)
                bool isHands = (v < 0.19) && (u < 0.22 || u > 0.78);
                bool isNeck  = (u > 0.415 && u < 0.585 && v > 0.445 && v < 0.595);
                bool isShoe  = (v < 0.305) && ((u >= 0.205 && u <= 0.32) || (u >= 0.68 && u <= 0.795));
                bool isPants = (v > 0.555) && (u < 0.315 || u > 0.685);

                if (isHands || isNeck)
                {
                    rgb *= _SkinTone.rgb;
                }
                else if (isPants)
                {
                    half3 recolored = RecolorCloth(rgb, _BottomColor.rgb, 2.65);
                    rgb = lerp(rgb, recolored, clothFactor);
                }
                else if (!isShoe)
                {
                    half3 recolored = RecolorCloth(rgb, _TopColor.rgb, 1.38);
                    rgb = lerp(rgb, recolored, clothFactor);
                }
            }
            else
            {
                // Mode 0: Female Body UV mask (bottom half skirt, top outer arms skin, top center neck skin, rest blouse)
                bool isLowerSkirt = (v < 0.458);
                bool isArmsSkin   = (!isLowerSkirt) && (u < 0.205 || u > 0.795);
                bool isNeckSkin   = (u > 0.385 && u < 0.615 && v > 0.462 && v < 0.675);

                if (isLowerSkirt)
                {
                    half3 recolored = RecolorCloth(rgb, _BottomColor.rgb, 2.05);
                    rgb = lerp(rgb, recolored, clothFactor);
                }
                else if (isArmsSkin || isNeckSkin)
                {
                    rgb *= _SkinTone.rgb;
                }
                else
                {
                    half3 recolored = RecolorCloth(rgb, _TopColor.rgb, 1.78);
                    rgb = lerp(rgb, recolored, clothFactor);
                }
            }

            o.Albedo = saturate(rgb);
            o.Metallic = lerp(_Metallic, 0.55, goldWarmth * 0.5);
            o.Smoothness = saturate(lerp(_Glossiness, 0.72, goldWarmth * 0.55));
            o.Alpha = tex.a;
        }
        ENDCG
    }
    FallBack "Standard"
}
