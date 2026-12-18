Shader "ThatNight/FamilyPrint"
{
    Properties { _MainTex ("Negative", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 frag(v2f_img input) : SV_Target
            {
                float2 uv=input.uv;
                float3 rgb=tex2D(_MainTex,uv).rgb;
                float l=dot(rgb,float3(.299,.587,.114));
                float2 d=uv-.5;
                float grain=frac(52.982*frac(dot(floor(uv*float2(1200,900)),float2(.06711,.00584))));
                float3 dye=lerp(rgb,l.xxx,.30)*float3(1.03,.96,.83);
                dye=dye*(.97-.52*dot(d,d))+float3(.066,.047,.029)+(grain-.5)*.05;
                return fixed4(dye,1);
            }
            ENDCG
        }
    }
}
