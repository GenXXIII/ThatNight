Shader "ThatNight/ChapterTwo/RootBride"
{
    Properties
    {
        _MainTex ("Surface",2D)="white"{}
        [Toggle] _ConcealFace ("Keep face in shadow",Float)=1
        _BumpMap ("Relief",2D)="bump"{}
        [KeywordEnum(Face,Skin,Silk,Hair)] _Part("Part",Float)=0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="AlphaTest" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert addshadow
        #pragma target 3.0
        #pragma shader_feature_local _PART_FACE _PART_SKIN _PART_SILK _PART_HAIR
        #include "UnityStandardUtils.cginc"
        sampler2D _MainTex, _BumpMap;
        float _ConcealFace;
        struct Input
        {
            float2 uv_MainTex;
            float3 rest;
            float4 shade;
            float facing : VFACE;
        };
        void vert(inout appdata_full v,out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input,o);
            o.rest=v.texcoord2.xyz;
            o.shade=v.color;
            #if defined(_PART_SILK) || defined(_PART_HAIR)
            float wave=_Time.y*2.3+v.vertex.y*6+v.color.g*5;
            v.vertex.xz+=v.color.r*float2(.056*sin(wave),.043*sin(wave*.78+2));
            #endif
        }
        float grain(float2 p)
        {
            float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
            q+=dot(q,q.yzx+33.33);
            return frac((q.x+q.y)*q.z);
        }
        float noise(float2 p)
        {
            float2 i=floor(p),u=frac(p);
            u=u*u*(3-2*u);
            return lerp(lerp(grain(i),grain(i+float2(1,0)),u.x),
                        lerp(grain(i+float2(0,1)),grain(i+1),u.x),u.y);
        }
        float spot(float2 p,float2 scale) {p/=scale;return exp(-dot(p,p));}
        void surf(Input IN,inout SurfaceOutputStandard o)
        {
            float2 uv=IN.uv_MainTex;
            float3 albedo=tex2D(_MainTex,uv).rgb;
            o.Smoothness=.2;
            #if defined(_PART_FACE) || defined(_PART_SKIN)
                float2 p=IN.rest.xy;
                float grit=noise(p*325);
                float mottling=noise(p*54)*.7+grit*.3;
                float l=dot(albedo,float3(.32,.55,.13));
                float3 skin=(.08+l*.92)*float3(.73,.76,.74)*(.72+.48*mottling);
                #if defined(_PART_FACE)
                    float2 q=float2(abs(p.x),p.y);
                    float front=smoothstep(-.012,.025,IN.rest.z);
                    float socket=spot(q-float2(.032,1.61),float2(.027,.019));
                    float bruise=spot(p-float2(-.042,1.575),float2(.023,.033));
                    float lip=spot(q-float2(.006,1.546),float2(.021,.008));
                    float tear=abs(q.x-.032-.003*sin(p.y*160)-.003*(grit-.5));
                    float streak=(1-smoothstep(.0006,.004,tear))*smoothstep(1.543,1.60,p.y)*step(p.y,1.607);
                    float scar=abs(p.x+.043+(p.y-1.58)*.37+.003*sin(p.y*275)+.0035*(grit-.5));
                    float cut=(1-smoothstep(.0004,.0038,scar))*bruise;
                    skin=lerp(skin,skin*float3(.41,.21,.28),front*saturate(socket*1.6+bruise*.9+lip));
                    skin*=1-front*saturate(.76*streak+.76*socket+.47*lip);
                    skin=lerp(skin,float3(.098,.013,.011)*(.3+grit),front*saturate(cut*1.9));
                    skin*=1-.83*smoothstep(1.658,1.70,p.y);
                    o.Normal=UnpackScaleNormal(tex2D(_BumpMap,uv),.62);
                    if(_ConcealFace>.5)
                    {
                        skin=float3(.0008,.001,.0014);
                        o.Smoothness=0;
                    }
                #else
                    skin*=lerp(.63,1.,smoothstep(.01,.22,abs(p.x)));
                #endif
                o.Albedo=skin;
                o.Emission=skin*float3(.047,.069,.085);
            #elif defined(_PART_SILK)
                float2 flow=uv*float2(45,9);
                float stains=noise(flow)*.62+noise(flow*4)*.23+noise(flow*19)*.15;
                float edge=smoothstep(.58,1,uv.y);
                float soot=saturate(.27+edge*.59+1.1*(stains-.5)+.19*IN.shade.b);
                float rip=noise(uv*float2(194,11))*.74+noise(uv*float2(56,7))*.26;
                clip(rip+.25-.56*edge-.12*IN.shade.b);
                float3 linen=lerp(float3(.285,.30,.31),float3(.019,.016,.015),soot);
                o.Albedo=linen*(.72+.46*albedo.r);
                o.Emission=o.Albedo*float3(.041,.06,.081);
                o.Normal=UnpackScaleNormal(tex2D(_BumpMap,uv*float2(6,7)),.46);
                o.Smoothness=.16;
            #else
                float striation=.24+.76*noise(uv*float2(21,6));
                clip(striation-.21-.33*smoothstep(.60,1.,uv.y));
                o.Albedo=float3(.006,.007,.008)*striation*(.4+IN.shade.b);
                o.Smoothness=.13+.11*striation;
            #endif
            o.Normal.z*=IN.facing<0?-1:1;
            o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Standard"
}
