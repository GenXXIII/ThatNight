using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;
using V=UnityEngine.Vector3;

namespace ThatNight.ChapterTwo.Editor
{
    // Only the skeleton and underlying human anatomy are shared with the older apparition.
    // All rest positions below are in metres in the unscaled, forward-facing character space.
    public static class RootBrideBuilder
    {
        const string Root="Assets/ChapterTwo/";
        const string Prefabs=Root+"Resources/ChapterTwo/Prefabs/";
        const string SkinPath="Assets/ChapterOne/Characters/Mother/";
        const string Weave="Assets/ChapterOne/Textures/Fabric035/Fabric035_1K-JPG_";

        static T Store<T>(T value,string path) where T:Object
        {
            value.name=System.IO.Path.GetFileNameWithoutExtension(path);
            var existing=AssetDatabase.LoadAssetAtPath<T>(path);
            if(!existing){AssetDatabase.CreateAsset(value,path);return value;}
            EditorUtility.CopySerialized(value,existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(value);
            return existing;
        }

        static Material Surface(string kind,string texture=null,string normal=null)
        {
            var m=new Material(Shader.Find("ThatNight/ChapterTwo/RootBride")){name="Root Bride "+kind};
            m.SetFloat("_Part",Array.IndexOf(new[]{"Face","Skin","Silk","Hair"},kind));
            m.EnableKeyword("_PART_"+kind.ToUpperInvariant());
            if(texture!=null)m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(texture);
            if(normal!=null)m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
            return Store(m,Root+"Materials/RootBride"+kind+".mat");
        }

        [MenuItem("THAT NIGHT/Chapter 2/Rebuild Big Tree ghost")]
        public static void Build()
        {
            var model=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+"VeiledWoman.prefab"));
            try
            {
                model.name="RootBride";
                var skins=model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var body=skins.Single(s=>s.bones.Length>40&&s.sharedMesh.subMeshCount==3);
                foreach(var skin in skins)if(skin!=body)Object.DestroyImmediate(skin.gameObject);
                Sculpt(body);
                var cloth=new Layer(model,"Torn wedding dress");
                Dress(cloth);
                cloth.Finish(Surface("Silk",Weave+"Color.jpg",Weave+"NormalGL.jpg"));
                var hair=new Layer(model,"Tangled hair");
                Hair(hair);
                hair.Finish(Surface("Hair"));
                PrefabUtility.SaveAsPrefabAsset(model,Prefabs+"RootBride.prefab");
                AssetDatabase.SaveAssets();
            }
            finally{Object.DestroyImmediate(model);}
        }

        static float Bell(float d,float r)=>Exp(-d*d/(r*r));
        static float S(float x,float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,x));

        static void Sculpt(SkinnedMeshRenderer body)
        {
            var m=Object.Instantiate(body.sharedMesh);
            m.name="Root Bride anatomy";
            var v=m.vertices;
            var rest=Array.ConvertAll(v,p=>body.transform.TransformPoint(p));
            foreach(int i in m.GetTriangles(1).Distinct())
            {
                V p=rest[i];
                float x=Abs(p.x),y=p.y;
                float front=S(p.z,-.018f,.031f);
                float cheek=Bell(x-.043f,.025f)*Bell(y-1.57f,.031f);
                float socket=Bell(x-.031f,.023f)*Bell(y-1.612f,.019f);
                p.z-=front*(.009f*cheek+.006f*socket);
                p.x*=1-.13f*Bell(y-1.535f,.046f);
                p.y-=front*(.013f*(1-S(y,1.54f,1.549f))+.004f*Bell(x-.022f,.01f)*Bell(y-1.546f,.01f));
                p.y+=.003f*Bell(y-1.625f,.009f)*Bell(x-.019f,.024f);
                v[i]=body.transform.InverseTransformPoint(p);
            }
            // Remove the original scalp cards and geometry hidden inside the long skirt.
            var skin=m.GetTriangles(0);
            var kept=new List<int>();
            for(int i=0;i<skin.Length;i+=3)
            {
                V p=(rest[skin[i]]+rest[skin[i+1]]+rest[skin[i+2]])/3;
                if(p.y<1.25f&&Abs(p.x)<.176f&&p.y>.19f)continue;
                kept.Add(skin[i]);kept.Add(skin[i+1]);kept.Add(skin[i+2]);
            }
            m.vertices=v;m.SetUVs(2,rest);m.subMeshCount=2;m.SetTriangles(kept,0);
            m.RecalculateNormals();m.RecalculateTangents();
            body.sharedMesh=Store(m,Root+"Meshes/RootBrideAnatomy.asset");
            body.sharedMaterials=new[]{Surface("Skin","Assets/ChapterOne/Gameplay/Textures/GhostKhmerBody_Color.png"),
                Surface("Face",SkinPath+"f001_head_color.tga",SkinPath+"f001_head_normal.tga")};
            body.name="Hollow cheeks and weathered skin";
        }

        sealed class Layer
        {
            readonly List<V> points=new();
            readonly List<int> faces=new();
            readonly List<Vector2> uv=new();
            readonly List<Color> shade=new();
            readonly List<BoneWeight> weights=new();
            readonly Transform[] bones;
            readonly SkinnedMeshRenderer renderer;

            public Layer(GameObject model,string name)
            {
                var all=model.GetComponentsInChildren<Transform>(true);
                bones=new[]{"Bip01","Bip01 Spine","Bip01 Spine1","Bip01 Spine2","Bip01 Neck","Bip01 Head"}
                    .Select(n=>all.Single(t=>t.name==n)).ToArray();
                renderer=new GameObject(name).AddComponent<SkinnedMeshRenderer>();
                renderer.transform.SetParent(model.transform,false);
            }
            public void Point(V p,float u,float v,float binding,Color data,int row,bool connect)
            {
                int a=Clamp(FloorToInt(binding),0,4);
                float w=Clamp01(binding-a);
                weights.Add(w>.5f?new BoneWeight{boneIndex0=a+1,weight0=w,boneIndex1=a,weight1=1-w}
                    :new BoneWeight{boneIndex0=a,weight0=1-w,boneIndex1=a+1,weight1=w});
                int k=points.Count;
                points.Add(p);uv.Add(new Vector2(u,v));shade.Add(data);
                if(!connect)return;
                faces.Add(k-row-1);faces.Add(k-1);faces.Add(k);
                faces.Add(k-row-1);faces.Add(k);faces.Add(k-row);
            }

            public void Finish(Material mat)
            {
                var m=new Mesh{name=renderer.name};
                m.SetVertices(points);m.SetUVs(0,uv);m.SetColors(shade);m.SetTriangles(faces,0);
                m.boneWeights=weights.ToArray();
                m.bindposes=bones.Select(b=>b.worldToLocalMatrix*renderer.transform.localToWorldMatrix).ToArray();
                m.RecalculateNormals();m.RecalculateTangents();
                renderer.bones=bones;renderer.rootBone=bones[0];
                renderer.sharedMesh=Store(m,Root+"Meshes/"+mat.name+".asset");
                renderer.sharedMaterial=mat;
                renderer.localBounds=new Bounds(new V(0,.05f,0),new V(3,3,3));
                renderer.updateWhenOffscreen=true;
            }
        }

        static float Binding(float h)=>S(h,.91f,1.07f)+S(h,1.07f,1.18f)+S(h,1.18f,1.31f);
        static void Dress(Layer layer)
        {
            const int count=120;
            // Inner lining and a wider, split overskirt with independent folds.
            for(int skirt=0;skirt<2;skirt++)
            for(int j=0;j<=54;j++)
            for(int i=0;i<=count;i++)
            {
                float u=(float)i/count,t=j/54f,a=2*PI*u;
                float c=Cos(a),s=Sin(a);
                float start=skirt==0?1.469f:1.066f+.052f*s;
                float end=.024f+.04f*Sin(9*a)+.019f*Cos(23*a)+skirt*(.081f+.115f*Pow(Abs(Sin(7*a)),7));
                float h=Lerp(start,end,t),flare=1-S(h,0,1.04f);
                float shoulders=S(h,1.32f,1.47f);
                float pleat=Sin(18*a+2*Sin(a*4+h*3)+h*4)+.42f*Sin(a*36-h*3);
                float fold=pleat*(.005f+.018f*flare);
                float rx=.153f+.036f*Bell(h-1.345f,.092f)+.042f*Bell(h-.92f,.14f)+.145f*flare;
                float rz=.138f+.023f*Bell(h-1.31f,.075f)+.046f*Bell(h-.93f,.147f)+.145f*flare;
                float width=Lerp(rx,.079f,shoulders)+fold+.028f*skirt;
                float depth=Lerp(rz,.083f,shoulders)+fold+.026f*skirt;
                float train=Pow(flare,3);
                V p=new V(s*width-.11f*train+.031f*Sin(9*h)*flare,h,
                    c*depth-.025f-.035f*shoulders-train*(.12f+.62f*Max(0,-c)));
                layer.Point(p,u,t,Binding(h),new Color(flare*.77f,u,.18f*skirt),count+1,j>0&&i>0);
            }
            // Unravelling strips loop from the shoulders, with a torn edge and frayed ends.
            for(int side=-1;side<=1;side+=2)
            for(int k=0;k<9;k++)
            for(int j=0;j<=38;j++)
            for(int i=0;i<=4;i++)
            {
                float t=j/38f,u=i/4f,phase=k*2.4f+side;
                float span=(.29f+.205f*Sin(phase))*(side>0?1.15f:.86f);
                float w=(u-.5f)*(.035f+.045f*Cos(k*.7f)*Cos(k*.7f))*(1-.88f*t*t);
                float curl=phase+8*t;
                V p=new V(side*(.114f+span*Sin(PI*t)+.102f*t+w*Cos(curl)),
                    1.405f-.095f*k/9f-t*(.18f+.57f*Abs(Sin(phase)))+.24f*Sin(t*7+phase)*t+w*Sin(curl),
                    -.061f+.115f*Cos(phase)-.29f*t+.13f*Sin(5*t+phase)*t+w);
                layer.Point(p,(u+k)*.067f,t,Lerp(3,1,t),new Color(t,Abs(Sin(phase)),.9f),5,j>0&&i>0);
            }
        }

        static void Hair(Layer layer)
        {
            var rng=new System.Random(1927);
            float Rand()=>(float)rng.NextDouble();
            // Continuous underlayer follows the skull. The outer locks can separate
            // under motion without exposing the face through a gap in the fringe.
            for(int j=0;j<=28;j++)
            for(int i=0;i<=80;i++)
            {
                float t=j/28f,u=i/80f,a=(u-.5f)*PI*1.47f;
                float d=t*(.38f+.034f*Sin(9*a)+.023f*Cos(17*a));
                float arc=Sqrt(1-Pow(1-Clamp01(d/.115f),2));
                float width=.001f+.105f*arc+.029f*S(d,.17f,.38f);
                float z=-.055f+Cos(a)*(.004f+.14f*arc+.018f*S(d,.15f,.35f));
                V p=new V(Sin(a)*width,1.746f-d,z+.002f*Sin(24*a+7*t));
                layer.Point(p,u*9,t*.55f,5-S(d,.26f,.38f),new Color(0,0,.22f),81,i>0&&j>0);
            }
            // Swept clumps and narrow flyaways fall across both eyes.
            const int locks=286;
            for(int k=0;k<locks;k++)
            {
                float a=2*PI*k/locks,side=Sin(a),front=Cos(a);
                bool fringe=front>.51f,fly=k%4==0;

                float w=(fly?.0012f:.006f)*(1+Rand());
                float length=.61f+.45f*Rand()-(fringe?.17f:0);
                float phase=Rand()*6.28f,amplitude=(fly?.046f:.021f)*(.5f+Rand());
                for(int j=0;j<=34;j++)
                for(int i=0;i<=2;i++)
                {
                    float u=i*.5f,t=j/34f,d=t*length;
                    float arc=Sqrt(1-Pow(1-Clamp01(d/.121f),2));
                    float radius=.008f+.104f*arc+.082f*S(d,.18f,.45f);
                    float swing=S(d,.09f,.52f);
                    float x=side*radius+amplitude*(.39f*Sin(phase+12*t)+.66f*Sin(5*t+phase))*swing;
                    float z=-.055f+front*(radius+.042f*arc)+.02f*Sin(phase+t*12)*swing;
                    float width=w*(1-Pow(t,3))*(2*u-1);
                    float stray=.003f*Sin(phase+33*t)+.008f*Sin(phase+t*7);
                    V p=new V(x+front*width+stray,1.748f-d+.004f*Cos(phase),z-side*width);
                    p+=new V(side,0,front)*(.002f*(1-Abs(u*2-1)));
                    float binding=5-S(d,.22f,.34f)-S(d,.29f,.44f)-2*S(d,.43f,.87f);
                    layer.Point(p,u,t,binding,new Color(.42f*swing,phase*.15f,.6f+.32f*Sin(phase)),3,j>0&&i>0);
                }
            }
        }
    }
}
