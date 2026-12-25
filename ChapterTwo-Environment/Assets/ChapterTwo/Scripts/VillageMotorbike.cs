using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace ThatNight.ChapterTwo
{
    // Metres, +Z forward. Each wheel rotates independently about its axle.
    internal sealed class VillageMotorbike
    {
        public readonly Transform root, left, right;
        readonly Transform front, rear, stand;
        readonly AudioSource motor;
        readonly Light beam;
        readonly List<Material> finishes = new();
        readonly List<Mesh> geometry = new();
        readonly Material rubber, chrome, paint, alloy, leather, trim, lens, tail;
        internal readonly Material paper, velvet;
        public VillageMotorbike(Transform parent, Material basis)
        {
            root = Node(parent, "Village 110", V.zero);
            rubber = Finish("Tyres", "202125", .22f);
            chrome = Finish("Chrome", "c7cbcd", .82f, .62f);
            alloy = Finish("Cast aluminium", "74777c", .42f, .35f);
            paint = Finish("Midnight lacquer", "193052", .74f, .34f);
            leather = Finish("Saddle", "302c2e", .31f);
            trim = Finish("Pinstripe", "d2a259", .58f, .34f);
            lens = Finish("Glass", "fff1ca", .9f);
            tail = Finish("Stop lamp", "9b1915", .8f);
            velvet = Finish("Mulberry velvet", "832233", .25f);
            paper = Finish("Ivory", "eddfb9", .26f);
            Material Finish(string name,string hex,float smooth,float metal=0)
            {
                ColorUtility.TryParseHtmlString("#"+hex, out var color);
                var mat = new Material(Shader.Find("Standard") ?? basis.shader) {name=name, color=color};
                mat.SetFloat("_Glossiness",smooth);
                mat.SetFloat("_Metallic",metal);
                finishes.Add(mat);
                return mat;
            }

            front = Wheel(.63f);
            rear = Wheel(-.61f);
            // Pressed frame and curved step-through leg shield.
            Oval(root,new V(0,.58f,-.36f),new V(.30f,.30f,.81f),paint,-7);
            Oval(root,new V(0,.72f,-.36f),new V(.325f,.14f,.84f),leather,-5);
            Oval(root,new V(0,.665f,-.36f),new V(.32f,.045f,.83f),chrome,-5);
            Rod(root,new V(0,.4f,-.13f),new V(0,.8f,.42f),.105f,paint);
            Oval(root,new V(0,.655f,.315f),new V(.33f,.58f,.145f),paper,28);
            Oval(root,new V(0,.68f,.36f),new V(.21f,.57f,.14f),paint,28);
            Oval(root,new V(0,.29f,-.095f),new V(.32f,.24f,.35f),alloy);
            for(int i=0;i<7;i++)
                Oval(root,new V(0,.32f,.04f+i*.024f),new V(.22f,.17f,.014f),i%2==0?chrome:alloy);
            for(int s=-1;s<=1;s+=2)
            {
                float x=.085f*s;
                Rod(root,new V(x,.30f,.63f),new V(x,.81f,.45f),.034f,chrome);
                Rod(root,new V(x,.30f,.63f),new V(x,.55f,.54f),.049f,alloy);
                Rod(root,new V(x,.31f,-.61f),new V(x,.28f,-.08f),.055f,alloy);
                Rod(root,new V(x,.31f,-.61f),new V(x,.64f,-.49f),.042f,chrome);
                for(int i=0;i<9;i++)
                    Oval(root,new V(x,.39f+i*.021f,-.581f+i*.0076f),new V(.064f,.014f,.064f),rubber,20);
                Oval(root,new V(s*.15f,.56f,-.37f),new V(.012f,.031f,.52f),trim,-8);
                Rod(root,new V(.12f*s,.235f,.012f),new V(.253f*s,.235f,.012f),.037f,rubber);
                Rod(root,new V(.11f*s,.30f,-.1f),new V(.172f*s,.30f,-.1f),.18f,chrome);
                Rod(root,new V(0,.94f,.414f),new V(s*.35f,.97f,.307f),.028f,chrome);
                Rod(root,new V(s*.22f,.96f,.347f),new V(s*.36f,.974f,.30f),.039f,rubber);
                Rod(root,new V(s*.20f,.96f,.37f),new V(s*.33f,1.2f,.39f),.011f,chrome);
                Oval(root,new V(s*.33f,1.2f,.39f),new V(.145f,.084f,.053f),rubber);
                Oval(root,new V(s*.33f,1.2f,.37f),new V(.133f,.073f,.023f),chrome);
                Oval(root,new V(s*.118f,.94f,.515f),new V(.073f,.081f,.056f),trim);
            }
            Rod(root,new V(.105f,.25f,.15f),new V(.18f,.18f,-.28f),.042f,alloy);
            Rod(root,new V(.18f,.18f,-.28f),new V(.18f,.285f,-.87f),.092f,chrome);
            Rod(root,new V(.18f,.285f,-.87f),new V(.18f,.29f,-.89f),.061f,rubber);
            Rod(root,new V(0,.79f,.43f),new V(0,.94f,.42f),.14f,paint);
            Oval(root,new V(0,.94f,.43f),new V(.35f,.19f,.25f),paint);
            Oval(root,new V(0,.947f,.53f),new V(.225f,.142f,.075f),chrome);
            Oval(root,new V(0,.947f,.55f),new V(.201f,.117f,.056f),lens);
            Oval(root,new V(0,.625f,-.79f),new V(.218f,.105f,.09f),tail);
            Box(root,new V(0,.51f,-.833f),new V(.18f,.12f,.014f),paper,15);
            stand=Node(root,"Side stand",new V(-.09f,.22f,-.17f));
            Rod(stand,V.zero,new V(-.18f,-.19f,-.07f),.023f,alloy);
            left=Node(root,"Clutch",new V(-.28f,.976f,.31f));
            right=Node(root,"Throttle",new V(.28f,.976f,.31f));
            beam=Node(root,"Low beam",new V(0,.95f,.62f)).gameObject.AddComponent<Light>();
            beam.type=LightType.Spot; beam.range=27; beam.intensity=5; beam.spotAngle=49;
            beam.color=new Color(1,.81f,.51f);beam.transform.localEulerAngles=V.right*9;
            motor=root.gameObject.AddComponent<AudioSource>();
            motor.clip=Resources.Load<AudioClip>("ChapterTwo/Audio/Foley/Underbone");
            motor.loop=true;motor.spatialBlend=.75f;motor.minDistance=3;
            Consolidate(front); Consolidate(rear); Consolidate(root);
        }

        public static Transform Node(Transform parent,string name,V pos)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false); t.localPosition=pos;return t;
        }
        static Transform Part(Transform p,PrimitiveType type,V pos,V scale,Material m,float pitch=0)
        {
            var g=GameObject.CreatePrimitive(type);
            var col=g.GetComponent<Collider>();
            if(col){ col.enabled=false; if(Application.isPlaying)Object.Destroy(col); else Object.DestroyImmediate(col); }
            g.transform.SetParent(p,false);g.transform.localPosition=pos;g.transform.localScale=scale;
            g.transform.localRotation=Quaternion.Euler(pitch,0,0);
            g.GetComponent<Renderer>().sharedMaterial=m;
            return g.transform;
        }
        public static Transform Box(Transform p,V pos,V scale,Material m,float pitch=0)
            =>Part(p,PrimitiveType.Cube,pos,scale,m,pitch);
        static void Oval(Transform p,V pos,V scale,Material m,float pitch=0)
            =>Part(p,PrimitiveType.Sphere,pos,scale,m,pitch);
        static void Rod(Transform p,V a,V b,float diameter,Material m)
        {
            var t=Part(p,PrimitiveType.Cylinder,(a+b)*.5f,new V(diameter,(b-a).magnitude*.5f,diameter),m);
            t.localRotation=Quaternion.FromToRotation(V.up,b-a);
        }
        Transform Wheel(float z)
        {
            var hub=Node(root,"Spoked wheel",new V(0,.301f,z));
            Ring(hub,.26f,.041f,.046f,rubber);
            Ring(hub,.219f,.013f,.035f,chrome);
            Ring(hub,.234f,.004f,.035f,alloy);
            Rod(hub,V.left*.073f,V.right*.073f,.13f,alloy);
            for(int i=0;i<32;i++)
            {
                var spin=Quaternion.AngleAxis(i*11.25f,V.right);
                Rod(hub,spin*new V(i%2==0?.034f:-.034f,.049f,.036f),spin*V.up*.218f,.004f,chrome);
            }
            var fender=Node(root,"Mudguard",hub.localPosition);
            Ring(fender,.332f,.013f,.07f,paint,z>0?1.04f:1.32f);
            return hub;
        }
        void Ring(Transform p,float radius,float depth,float width,Material m,float arc=Mathf.PI)
        {
            const int n=56,k=12;
            var v=new V[(n+1)*k];var normals=new V[v.Length];var tri=new int[n*k*6];
            for(int i=0;i<=n;i++)
            for(int j=0;j<k;j++)
            {
                float a=(2f*i/n-1)*arc,b=2*Mathf.PI*j/k;
                V y=new V(0,Mathf.Cos(a),Mathf.Sin(a));
                int t=i*k+j;
                v[t]=y*(radius+depth*Mathf.Cos(b))+V.right*(width*Mathf.Sin(b));
                normals[t]=(y*(Mathf.Cos(b)/depth)+V.right*(Mathf.Sin(b)/width)).normalized;
                if(i==n)continue;
                int u=i*k+(j+1)%k,h=t*6;
                tri[h]=t;tri[h+1]=t+k;tri[h+2]=u;tri[h+3]=u;tri[h+4]=t+k;tri[h+5]=u+k;
            }
            var mesh=new Mesh{vertices=v,normals=normals,triangles=tri};
            geometry.Add(mesh);
            var t0=Node(p,m.name,V.zero);
            t0.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t0.gameObject.AddComponent<MeshRenderer>().sharedMaterial=m;
        }
        void Consolidate(Transform parent)
        {
            var groups=new Dictionary<Material,List<CombineInstance>>();
            foreach(var mf in parent.GetComponentsInChildren<MeshFilter>())
            {
                if(parent==root&&(mf.transform.IsChildOf(front)||mf.transform.IsChildOf(rear)||mf.transform.IsChildOf(stand)))continue;
                var mat=mf.GetComponent<Renderer>().sharedMaterial;
                if(!groups.TryGetValue(mat,out var list)) groups[mat]=list=new();
                list.Add(new CombineInstance{mesh=mf.sharedMesh,transform=parent.worldToLocalMatrix*mf.transform.localToWorldMatrix});
                mf.gameObject.SetActive(false);Object.Destroy(mf.gameObject);
            }
            foreach(var g in groups)
            {
                var mesh=new Mesh{name=g.Key.name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                mesh.CombineMeshes(g.Value.ToArray());geometry.Add(mesh);
                var part=Node(parent,g.Key.name,V.zero);
                part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=g.Key;
            }
        }
        public void Ride(float metres,float speed,float braking,float darkness=1)
        {
            if(!motor.isPlaying)motor.Play();
            beam.intensity=Mathf.Lerp(.12f,2.6f,darkness);
            motor.pitch=.67f+speed*.089f;motor.volume=.24f+.017f*speed;
            front.localRotation=rear.localRotation=Quaternion.AngleAxis(metres*Mathf.Rad2Deg/.301f,V.right);
            stand.localEulerAngles=V.right*68;
            Glow(lens,new Color(2,1.65f,.96f));
            Glow(tail,new Color(.48f+braking*1.35f,.02f,.01f));
        }
        static void Glow(Material m,Color color)
        {
            m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color);
        }
        public void Park()
        {
            motor.Stop();beam.enabled=false;Glow(lens,Color.black);Glow(tail,Color.black);
            stand.localRotation=Quaternion.identity;
            root.localRotation*=Quaternion.Euler(0,0,7);
            var body=root.gameObject.AddComponent<BoxCollider>();
            body.center=new V(0,.46f,0);body.size=new V(.52f,.91f,1.78f);
        }
        public void Dispose()
        {
            foreach(var m in finishes)Object.Destroy(m);
            foreach(var m in geometry)Object.Destroy(m);
        }
    }
}
