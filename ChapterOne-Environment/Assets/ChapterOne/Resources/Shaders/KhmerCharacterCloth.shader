Shader "ThatNight/KhmerCharacterCloth"
{
    Properties
    {
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Range(0,2)) = 0.85
        _Color ("Base Tint", Color) = (1,1,1,1)
        _TopColor ("Top / Blouse / Jacket Silk Color", Color) = (1,1,1,1)
        _BottomColor ("Bottom / Sampot / Trousers Color", Color) = (1,1,1,1)
        _SkinTone ("Skin Warmth Multiplier", Color) = (1,1,1,1)
        _ClothMode ("Mode (0=FemaleBody, 1=MaleBody, 2=SampotSkirt, 3=HeadFace)", Float) = 0
        _ClothBlend ("Outfit Recolor Strength", Range(0,1)) = 0
        _SilkSheen ("Cambodian Silk Fresnel Sheen", Range(0,1)) = 0.28
        _Glossiness ("Smoothness", Range(0,1)) = 0.28
        _Metallic ("Metallic", Range(0,1)) = 0.04
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 250

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        #pragma multi_compile_instancing

        sampler2D _MainTex;
        sampler2D _BumpMap;
        half _BumpScale;
        fixed4 _Color;
        fixed4 _TopColor;
        fixed4 _BottomColor;
        fixed4 _SkinTone;
        half _ClothMode;
        half _ClothBlend;
        half _SilkSheen;
        half _Glossiness;
        half _Metallic;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_BumpMap;
            float3 viewDir;
        };

        half3 RecolorCloth(half3 baseRgb, half3 targetRgb, half lumaBoost)
        {
            half luma = dot(baseRgb, half3(0.299, 0.587, 0.114));
            half detail = saturate(lerp(0.36, 1.34, saturate(luma * lumaBoost)));
            return targetRgb * detail;
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 tex = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            half3 rgb = tex.rgb;
            half luma = dot(rgb, half3(0.299, 0.587, 0.114));

            // Apply sculpted 2048x2048 PBR normal map (restores real facial anatomy & cloth wrinkles!)
            o.Normal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_BumpMap), _BumpScale);

            half ndv = saturate(dot(normalize(IN.viewDir), o.Normal));
            half fresnel = pow(1.0 - ndv, 3.0);

            if (_ClothMode > 2.5)
            {
                // Mode 3: Human Head / Face with warm skin tint & subtle living subsurface skin sheen
                rgb *= _SkinTone.rgb;
                half skinGlow = smoothstep(0.16, 0.45, luma);
                o.Albedo = saturate(rgb);
                o.Emission = rgb * (fresnel * 0.08 * skinGlow);
                o.Metallic = 0.0;
                o.Smoothness = lerp(0.14, 0.30, skinGlow);
                o.Alpha = tex.a;
                return;
            }

            // Protect shimmering Khmer gold embroidery, buttons, collar filigree & woven gold brocade
            half goldWarmth = smoothstep(0.16, 0.34, rgb.r - rgb.b) * smoothstep(0.09, 0.24, rgb.g - rgb.b) * smoothstep(0.36, 0.62, luma);
            half clothFactor = _ClothBlend * (1.0 - goldWarmth * 0.90);

            float u = IN.uv_MainTex.x;
            float v = IN.uv_MainTex.y;
            half isCloth = 1.0;

            if (_ClothMode > 1.5)
            {
                // Mode 2: 3D Skinned Sampot Hol skirt (rich woven Cambodian silk)
                half3 recolored = RecolorCloth(rgb, _BottomColor.rgb, 1.85);
                rgb = lerp(rgb, recolored, clothFactor);
            }
            else if (_ClothMode > 0.5)
            {
                // Mode 1: Male Body UV mask (hands bottom corners, shoes bottom mid, full-length trousers upper+lower sides)
                bool isHands = (v < 0.21) && (u < 0.22 || u > 0.78);
                bool isShoe  = (v < 0.31) && ((u >= 0.205 && u <= 0.33) || (u >= 0.67 && u <= 0.795));
                bool isPants = (v >= 0.575) && (u < 0.315 || u > 0.685);

                if (isHands)
                {
                    rgb *= _SkinTone.rgb;
                    isCloth = 0.0;
                }
                else if (isPants)
                {
                    half3 recolored = RecolorCloth(rgb, _BottomColor.rgb, 2.05);
                    rgb = lerp(rgb, recolored, clothFactor);
                }
                else if (!isShoe)
                {
                    half3 recolored = RecolorCloth(rgb, _TopColor.rgb, 1.32);
                    rgb = lerp(rgb, recolored, clothFactor);
                }
                else
                {
                    isCloth = 0.0;
                }
            }
            else
            {
                // Mode 0: Female Body UV mask (full-length silk blouse across entire center torso + sleeves; Sampot below waist/sides)
                bool isLowerSkirt = (v < 0.23) || (v < 0.458 && (u < 0.312 || u > 0.688));
                bool isArmsSkin   = (v >= 0.458) && (u < 0.205 || u > 0.795);
                bool isVNeckSkin  = (u > 0.456 && u < 0.544 && v > 0.478 && v < 0.556);

                if (isLowerSkirt)
                {
                    half3 recolored = RecolorCloth(rgb, _BottomColor.rgb, 1.95);
                    rgb = lerp(rgb, recolored, clothFactor);
                }
                else if (isArmsSkin || isVNeckSkin)
                {
                    rgb *= _SkinTone.rgb;
                    isCloth = 0.0;
                }
                else
                {
                    half3 recolored = RecolorCloth(rgb, _TopColor.rgb, 1.55);
                    rgb = lerp(rgb, recolored, clothFactor);
                }
            }

            // Cambodian handwoven silk anisotropic-feel Fresnel sheen on fabric surfaces
            half3 silkTint = lerp(rgb * 1.25 + half3(0.08, 0.07, 0.04), half3(1.0, 0.88, 0.48), goldWarmth);
            rgb = lerp(rgb, silkTint, fresnel * _SilkSheen * isCloth);

            o.Albedo = saturate(rgb);
            o.Metallic = lerp(_Metallic, 0.62, goldWarmth * 0.55);
            o.Smoothness = saturate(lerp(_Glossiness, 0.76, goldWarmth * 0.60));
            o.Alpha = tex.a;
        }
        ENDCG
    }
    FallBack "Standard"
}
