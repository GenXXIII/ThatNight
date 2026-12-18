using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using static ThatNight.ChapterTwo.VillageMotorbike;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        Transform torchGrip,torchLens,pistolGrip,reach,typeLeft,typeRight;
        readonly Dictionary<Transform,Transform> arms=new();
        Material steel,rubber,sleeve,lensGlow;
        Mesh curled,open,tapHand,armMesh;
        Material handTone;
        float reachAmount,typeRaise;
        Vector2 handLag;

        // Bake Opharn's own hand in wrist space. The left grip mirrors the same pose.
        Mesh HandMesh(SkinnedMeshRenderer skin,float curl)
        {
            man.PoseGrip(curl);
            var baked=new Mesh();
            skin.BakeMesh(baked);
            var vertices=baked.vertices;
            var wrist=man.RightHandBone;
            var matrix=wrist.worldToLocalMatrix*skin.transform.localToWorldMatrix;
            var triangles=new List<int>();
            for(int i=0;i<vertices.Length;i++)
            {
                var v=matrix.MultiplyPoint3x4(vertices[i]);
                vertices[i]=new V(-v.y,v.z,-v.x);
            }
            var indices=baked.GetTriangles(0);
            var weights=skin.sharedMesh.boneWeights;
            var bones=skin.bones;
            bool Inside(int i)
            {
                Transform bone=bones[weights[i].boneIndex0];
                return bone.IsChildOf(wrist)||bone==wrist.parent&&vertices[i].z>-.055f;
            }
            for(int i=0;i<indices.Length;i+=3)
            {
                if(!Inside(indices[i])||!Inside(indices[i+1])||!Inside(indices[i+2]))continue;
                triangles.Add(indices[i]);triangles.Add(indices[i+1]);triangles.Add(indices[i+2]);
            }
            baked.vertices=vertices;baked.subMeshCount=1;baked.SetTriangles(triangles,0);
            baked.RecalculateNormals();baked.RecalculateTangents();
            baked.bounds=new Bounds(V.forward*.03f,V.one*.54f);
            return baked;
        }

        void BuildHands()
        {
            steel=new Material(Shader.Find("Standard")){color=new Color(.16f,.17f,.18f)};
            steel.SetFloat("_Metallic",.52f);
            rubber=new Material(steel){color=new Color(.062f,.068f,.074f)};
            sleeve=new Material(Shader.Find("Standard")){color=new Color(.38f,.218f,.15f)};
            sleeve.SetFloat("_Glossiness",.19f);
            armMesh=Forearm();
            sleeve.SetFloat("_Metallic",0);
            var skin=System.Array.Find(man.GetComponentsInChildren<SkinnedMeshRenderer>(true),s=>s.bones.Length>=40);
            Place(man,V.zero,0,Ch2AnimMode.IdleOffice);
            handTone=new Material(skin.sharedMaterial);
            handTone.SetFloat("_Glossiness",.16f);
            handTone.DisableKeyword("_EMISSION");
            open=HandMesh(skin,3);
            tapHand=HandMesh(skin,22);
            curled=HandMesh(skin,53);
            Transform Hand(string name,Mesh mesh)
            {
                var grip=Node(view.transform,name,V.zero);
                grip.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                grip.gameObject.AddComponent<MeshRenderer>().sharedMaterial=handTone;
                var arm=Node(view.transform,name+" / forearm",V.zero);
                arm.gameObject.AddComponent<MeshFilter>().sharedMesh=armMesh;
                arm.gameObject.AddComponent<MeshRenderer>().sharedMaterial=sleeve;
                arms.Add(grip,arm);
                Show(grip,false);Show(arm,false);
                return grip;
            }
            typeLeft=Hand("Left typing",open);typeLeft.localScale=new V(-1,1,1);
            typeRight=Hand("Right typing",open);
            reach=Hand("Reach",open);
            pistolGrip=Hand("Service pistol",curled);
            var gun=Node(pistolGrip,"Glock",new V(-.042f,-.038f,.08f));
            Box(gun,new V(0,.025f,0),new V(.034f,.119f,.048f),rubber,13);
            Box(gun,new V(0,-.032f,-.013f),new V(.037f,.009f,.053f),steel,13);
            Box(gun,new V(0,.079f,.053f),new V(.035f,.029f,.182f),rubber);
            Box(gun,new V(0,.104f,.059f),new V(.033f,.028f,.193f),steel);
            Box(gun,new V(0,.12f,.144f),new V(.004f,.006f,.009f),rubber);
            foreach(int sign in new[]{-1,1})
            {
                Box(gun,new V(.009f*sign,.121f,-.029f),new V(.011f,.007f,.01f),rubber);
                for(int i=0;i<8;i++)Box(gun,new V(.0166f*sign,.104f,-.03f+.004f*i),new V(.001f,.025f,.002f),rubber,9);
            }
            Box(gun,new V(0,.044f,.067f),new V(.014f,.04f,.006f),steel);
            Box(gun,new V(0,.025f,.05f),new V(.014f,.006f,.04f),steel);
            torchGrip=Hand("Torch hand",curled);
            torchGrip.localScale=new V(-1,1,1);
            var torch=Node(torchGrip,"Flashlight",new V(-.044f,-.02f,.081f));
            torch.localEulerAngles=new V(0,90,0);
            void Ring(float z,float radius,float length,Material mat)
            {
                var ring=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.GetComponent<Collider>().enabled=false;
                ring.transform.SetParent(torch,false);
                ring.transform.localPosition=V.forward*z;
                ring.transform.localRotation=Quaternion.Euler(90,0,0);
                ring.transform.localScale=new V(radius,length*.5f,radius);
                ring.GetComponent<Renderer>().sharedMaterial=mat;
            }
            Ring(0,.047f,.22f,rubber);
            Ring(.117f,.074f,.076f,steel);
            for(int j=0;j<4;j++)Ring(.095f+.016f*j,.078f,.006f,rubber);
            lensGlow=new Material(Shader.Find("Standard")){color=new Color(1f,.96f,.86f)};
            lensGlow.EnableKeyword("_EMISSION");
            lensGlow.SetColor("_EmissionColor",new Color(1f,.93f,.78f)*2.4f);
            var lensRing=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lensRing.GetComponent<Collider>().enabled=false;
            lensRing.transform.SetParent(torch,false);
            lensRing.transform.localPosition=V.forward*.156f;
            lensRing.transform.localRotation=Quaternion.Euler(90,0,0);
            lensRing.transform.localScale=new V(.064f,.003f,.064f);
            lensRing.GetComponent<Renderer>().sharedMaterial=lensGlow;
            torchLens=lensRing.transform;
            view.nearClipPlane=.035f;
        }

        static Mesh Forearm()
        {
            const int segments=20;
            float[] radius={.027f,.033f,.031f,.035f,.045f,.052f,.051f,.048f};
            var v=new V[segments*radius.Length];var faces=new List<int>();
            for(int j=0;j<radius.Length;j++)
            for(int i=0;i<segments;i++)
            {
                float a=2*Mathf.PI*i/segments;
                int k=j*segments+i,next=j*segments+(i+1)%segments;
                float r=radius[j]*(1+.034f*Mathf.Sin(3*a+j*.32f));
                v[k]=new V(Mathf.Cos(a)*r,Mathf.Sin(a)*r*.87f,j/(radius.Length-1f));
                if(j>0)faces.AddRange(new[]{k-segments,next-segments,k,k,next-segments,next});
            }
            var mesh=new Mesh{name="Bare forearm"};
            mesh.vertices=v;mesh.triangles=faces.ToArray();mesh.RecalculateNormals();return mesh;
        }

        void Arms()
        {
            bool both=player.Sidearm&&player.FlashlightOn;
            foreach(var pair in arms)
            {
                var hand=pair.Key;
                var arm=pair.Value;
                Show(arm,hand.gameObject.activeSelf);
                if(!arm.gameObject.activeSelf)continue;
                bool left=hand==torchGrip||hand==typeLeft;
                V wrist=hand.TransformPoint(new V(-.012f,-.018f,.012f));
                V elbow;
                if(hand==typeLeft||hand==typeRight)
                {
                    elbow=DeskPoint(left?-.24f:.24f,.82f,-.08f);
                }
                else if(stirring)
                {
                    elbow=view.transform.TransformPoint(.27f,-.34f,-.02f);
                }
                else if(hand==torchGrip && both)
                {
                    // Harries crossed-wrist brace: left forearm sweeps naturally from left shoulder under the right wrist
                    elbow=view.transform.TransformPoint(-.32f,-.35f,-.04f);
                }
                else if(hand==pistolGrip)
                {
                    elbow=view.transform.TransformPoint(.28f,-.34f,-.02f);
                }
                else
                {
                    elbow=view.transform.TransformPoint(left?-.28f:.28f,-.36f,.02f);
                }
                V axis=elbow-wrist;
                if(axis.sqrMagnitude<.0001f)axis=-view.transform.forward;
                arm.SetPositionAndRotation(wrist,Quaternion.LookRotation(axis,view.transform.up));
                arm.localScale=new V(1,1,axis.magnitude*1.38f);
            }
        }

        void LateUpdate()
        {
            if(!reach)return;
            DeskHands();
            bool equipped=playing&&!visiting&&!diaryUI.IsOpen&&panel==Panel.None&&!interviewing;
            bool touching=dragging!=Focus.None||handling!=Focus.None||reachAmount>.001f;
            bool both=player.Sidearm&&player.FlashlightOn;
            bool sight=equipped&&!touching&&(reviewAim||player.Aiming);
            aim=Mathf.MoveTowards(aim,sight?1:0,Time.deltaTime*5.2f);
            float u=Ease(aim);
            float sprintFov=playing&&player.Pace>4.2f&&!sight?4.5f:0f;
            if(playing&&!showingLead)view.fieldOfView=Mathf.Lerp(view.fieldOfView,Mathf.Lerp(63+sprintFov,44,u),1f-Mathf.Exp(-10f*Time.deltaTime));
            Show(pistolGrip,equipped&&!touching&&player.Sidearm&&!showingLead);
            Show(torchGrip,equipped&&!touching&&player.FlashlightOn&&!showingLead);

            // Organic mouse-turn inertia lag + figure-8 walking sway + breathing
            float dt=Mathf.Min(Time.deltaTime,.05f);
            Vector2 targetLag=Vector2.ClampMagnitude(-player.LookDelta*0.0045f*(1f-u*0.65f),0.026f);
            handLag=Vector2.Lerp(handLag,targetLag,1f-Mathf.Exp(-10f*dt));
            float stride=Mathf.Clamp01(player.Pace*.38f);
            float bob=player.WalkBobPhase;
            float swayAmt=(1f-u*0.72f);
            V sway=new V(.011f*Mathf.Sin(bob),.010f*Mathf.Cos(bob*2f),.006f*Mathf.Cos(bob))*stride*swayAmt;
            V breath=new V(.0016f*Mathf.Sin(Time.time*1.35f),.0028f*Mathf.Sin(Time.time*2.1f),0f)*(1f-u*0.6f);
            V lag=new V(handLag.x,handLag.y,0f);

            // Right hand: Service pistol held firmly forward
            V grip=V.Lerp(new V(.112f,-.145f,.455f),new V(.042f,-.084f,.515f),u)+sway+breath+lag;
            pistolGrip.localPosition=grip;
            pistolGrip.localRotation=Quaternion.Euler(
                Mathf.Lerp(5.5f,0f,u)+handLag.y*120f,
                Mathf.Lerp(-4.5f,0f,u)-handLag.x*160f,
                Mathf.Lerp(-3.5f,0f,u)+handLag.x*90f);

            // Left hand: Harries technique when paired with pistol (crossed underneath right wrist, reverse/icepick flashlight grip)
            if(both)
            {
                V harriesOffset=V.Lerp(new V(-.068f,-.058f,-.032f),new V(-.054f,-.051f,-.026f),u);
                torchGrip.localPosition=grip+harriesOffset;
                torchGrip.localRotation=Quaternion.Euler(
                    Mathf.Lerp(-7f,-3.5f,u)+handLag.y*100f,
                    Mathf.Lerp(82f,86f,u)-handLag.x*140f,
                    Mathf.Lerp(-26f,-21f,u));
            }
            else
            {
                torchGrip.localPosition=new V(-.215f,-.148f,.405f)+sway+breath+lag;
                torchGrip.localRotation=Quaternion.Euler(-14f+handLag.y*110f,81f-handLag.x*140f,-8f);
            }

            if(torchLens && player.FlashlightOn)
            {
                V lensCam=view.transform.InverseTransformPoint(torchLens.position);
                player.AlignBeam(lensCam);
            }
            else
            {
                player.AlignBeam(both?new V(.05f,-.14f,.54f):new V(-.16f,-.13f,.55f));
            }
            float shade=atVillage&&!visiting?(player.FlashlightOn?.54f:.36f):.88f;
            handTone.color=new Color(shade,shade*.95f,shade*.92f);
            sleeve.color=new Color(.52f,.305f,.203f)*shade;
            Gesture();Arms();
        }

        void ReleaseHands()
        {
            foreach(var resource in new Object[]{open,curled,tapHand,armMesh,handTone,steel,rubber,sleeve,lensGlow})if(resource)Destroy(resource);
        }
    }
}
