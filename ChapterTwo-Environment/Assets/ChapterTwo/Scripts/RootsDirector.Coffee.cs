using System.Collections;
using UnityEngine;
using static ThatNight.ChapterTwo.VillageMotorbike;
using V=UnityEngine.Vector3;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        static Transform RoundPart(Transform parent,string name,V center,float width,float height,Material finish)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            obj.name=name;
            SafeDestroy(obj.GetComponent<Collider>());
            obj.GetComponent<Renderer>().sharedMaterial=finish;
            var piece=obj.transform;
            piece.SetParent(parent,false);
            piece.localPosition=center;
            piece.localScale=new V(width,height*.5f,width);
            return piece;
        }

        // Revolve the porcelain profile through the lip and back down the inside.
        void OpenCup(Transform shell)
        {
            const int sides=48;
            Vector2[] profile={new(0,.016f),new(.047f,.016f),new(.053f,.023f),
                new(.06f,.128f),new(.059f,.133f),new(.055f,.133f),new(.054f,.128f),
                new(.048f,.031f),new(.042f,.026f),new(0,.026f)};
            var vertices=new V[profile.Length*sides];
            var uvs=new Vector2[profile.Length*sides];
            var triangles=new int[(profile.Length-1)*sides*6];
            int k=0;
            for(int j=0;j<profile.Length;j++)
            for(int i=0;i<sides;i++)
            {
                int a=j*sides+i,b=j*sides+(i+1)%sides;
                float angle=i*(Mathf.PI*2/sides);
                vertices[a]=new V(Mathf.Sin(angle)*profile[j].x,profile[j].y,Mathf.Cos(angle)*profile[j].x);
                uvs[a]=new Vector2(i/(float)sides*2f,j/(float)(profile.Length-1));
                if(j==0)continue;
                triangles[k++]=a-sides;triangles[k++]=b-sides;triangles[k++]=a;
                triangles[k++]=a;triangles[k++]=b-sides;triangles[k++]=b;
            }
            var mesh=new Mesh{name="Glazed coffee cup",vertices=vertices,uv=uvs,triangles=triangles};
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            gearMeshes.Add(mesh);
            shell.SetLocalPositionAndRotation(V.zero,Quaternion.identity);
            shell.localScale=V.one;
            shell.GetComponent<MeshFilter>().sharedMesh=mesh;
        }

        Transform[] steam;
        void CoffeeSteam()
        {
            if(steam==null)return;
            for(int i=0;i<steam.Length;i++)
            {
                float t=Mathf.Repeat(Time.time*.71f+i/(float)steam.Length,1);
                float w=.013f*Mathf.Sin(t*Mathf.PI);
                steam[i].localPosition=new V(.019f*Mathf.Sin(i*4+t*3),.127f+.16f*t,.015f*Mathf.Cos(i*2+t*4));
                steam[i].localScale=new V(w,w*3.3f,w);
            }
        }

        float brewReach;
        bool brewLeft;
        V brewGrip;
        FingerPose brewPose;

        V brewLean;
        float kettleRoll;
        void BrewHand()
        {
            float side=brewLeft?-1:1;
            V shoulder=CupSpot+new V(side*.18f,1.33f,.055f)+brewLean;
            bool spoon=brewPose==FingerPose.CoffeePinch;
            bool kettle=brewPose==FingerPose.Kettle;
            V direction=spoon?new V(-.48f,-.07f,1):kettle?new V(-.16f,.14f,1):new V(-side*.37f,-.3f,1);
            V dorsal=spoon?new V(.73f,.68f,0):new V(side,.42f,0);
            Quaternion grip=Quaternion.AngleAxis(kettle?kettleRoll:0,V.forward)*BipHandRotation(direction,dorsal);
            V offset=spoon||brewPose==FingerPose.Sachet?PinchOffset:new V(-.086f,.034f,0);
            V contact=brewGrip-grip*offset;
            float u=brewReach;
            V arc=new V(.043f*side,.065f,-.035f)*Mathf.Sin(u*Mathf.PI);
            V wrist=V.Lerp(CupSpot+new V(.26f*side,.94f,.10f),contact,u)+arc;
            V delta=wrist-shoulder;
            shoulder+=delta.normalized*Mathf.Clamp(delta.magnitude-.46f,0,.047f);
            V elbow=CupSpot+new V(.38f*side,1.01f,.013f)+brewLean*.5f;
            if(kettle)elbow+=new V(.132f,.055f,-.065f)*Ramp(kettleRoll,0,48);
            var rot=Quaternion.Slerp(BipHandRotation(V.forward-V.up*.6f,V.right*side),grip,Ramp(u,.16f,.91f));
            var pose=u>.75f?brewPose:u>.27f?FingerPose.OpenPalm:FingerPose.Relaxed;
            if(brewLeft)
            {
                leftArmActive=true;leftShoulderCam=view.transform.InverseTransformPoint(shoulder);
                leftElbowHintW=elbow;leftHandRotW=rot;leftHandTargetW=wrist;leftFingerPose=pose;
            }
            else
            {
                rightArmActive=true;rightShoulderCam=view.transform.InverseTransformPoint(shoulder);
                rightElbowHintW=elbow;rightHandRotW=rot;rightHandTargetW=wrist;rightFingerPose=pose;
            }
        }

        IEnumerator BrewCoffee(V eye,Transform spoon)
        {
            var bar=coffeeMug.parent;
            V spot=coffeeMug.position;
            var liquid=coffeeMug.Find("Coffee");
            var saucer=coffeeMug.Find("Saucer");
            saucer.SetParent(bar,true);
            spoon.SetParent(bar,true);
            OpenCup(coffeeMug.Find("Porcelain"));
            Show(liquid,false);
            V spoonRest=spot+new V(.183f,.008f,-.059f);
            spoon.SetPositionAndRotation(spoonRest,Quaternion.Euler(90,0,0));

            var sachet=Node(bar,"Instant coffee",V.zero);
            Box(sachet,new V(.022f,.043f,0),new V(.047f,.091f,.009f),incenseWrapMat);
            Box(sachet,new V(.022f,.046f,-.005f),new V(.043f,.032f,.001f),incenseGoldMat);
            for(int i=0;i<4;i++)
                Box(sachet,new V(.022f,.081f+i*.002f,0),new V(.046f,.001f,.01f),incenseGoldMat);
            V sachetRest=spot+new V(.088f,.007f,-.133f);
            sachet.SetPositionAndRotation(sachetRest,Quaternion.Euler(90,0,0));

            var kettle=Node(bar,"Enamel hot water kettle",V.zero);
            var enamel=bar.Find("Espresso island").GetComponent<Renderer>().sharedMaterial;
            RoundPart(kettle,"Enamel",V.up*.097f,.169f,.189f,enamel);
            RoundPart(kettle,"Steel foot",V.up*.01f,.174f,.019f,barrelMetal);
            RoundPart(kettle,"Lid",V.up*.195f,.176f,.014f,barrelMetal);
            RoundPart(kettle,"Knob",V.up*.209f,.041f,.019f,rubber);
            foreach(float h in new[]{.041f,.167f})Box(kettle,new V(.101f,h,0),new V(.065f,.024f,.027f),rubber);
            RoundPart(kettle,"Grip",new V(.133f,.104f,0),.03f,.15f,rubber);
            V tip=new(-.143f,.187f,0),basePoint=new(-.063f,.105f,0);
            var neck=RoundPart(kettle,"Spout",(tip+basePoint)*.5f,.038f,V.Distance(tip,basePoint),barrelMetal);
            neck.localRotation=Quaternion.FromToRotation(V.up,tip-basePoint);
            V kettleRest=spot+new V(.304f,0,.089f);
            kettle.position=kettleRest;
            UpgradeHierarchyRealisticPBR(kettle);
            UpgradeCoffeeMugPBR(coffeeMug);
            var stream=RoundPart(bar,"Pour",V.zero,.008f,.1f,liquid.GetComponent<Renderer>().sharedMaterial);
            Show(stream,false);
            void Pour(V source,float top,float width)
            {
                Show(stream,width>.0001f);
                V end=spot+V.up*top;
                stream.position=(source+end)*.5f;
                stream.up=(source-end).normalized;
                stream.localScale=new V(width,V.Distance(source,end)*.5f,width);
            }
            // The arm needs the full reach. The eyes follow a slower arc across the counter,
            // independent of wrist height and the short reach/release animation.
            V cupView=spot+V.up*.12f;
            V pourView=cupView+new V(.087f,.064f,0);
            void Frame(V gaze,float lean,float lens=22.5f)
            {
                // Move the torso over the counter before contact. Keep the feet planted.
                float weight=Ramp(brewReach,0,.91f);
                float far=Mathf.InverseLerp(.45f,.69f,V.Distance(brewGrip,CupSpot+V.up*1.33f));
                float side=brewLeft?-1:1;
                brewLean=new V(side*(.034f+.061f*far),-.042f-.07f*far,.045f+.087f*far)*weight;
                if(brewPose==FingerPose.CoffeePinch)
                    brewLean*=1-Ramp(brewGrip.y,1.08f,1.16f);
                Look(eye+new V(.046f,-.018f,.026f)*lean,gaze,lens);
                grade.focusRange=.52f;
            }
            brewLeft=true;brewPose=FingerPose.Cup;
            yield return Shot("05_TakeCup",3.10f,t=>{
                fade=1-Ramp(t,0,.23f);
                float move=Ramp(t,.26f,.78f);
                coffeeMug.position=spot+new V(-.209f*(1-move),.103f*Mathf.Sin(move*Mathf.PI),.04f*(1-move));
                brewGrip=coffeeMug.TransformPoint(-.093f,.075f,0);
                brewReach=Ramp(t,.06f,.26f)*(1-Ramp(t,.80f,1));
                float follow=Ramp(t,.11f,.92f);
                Frame(V.Lerp(cupView-V.right*.143f,cupView,follow),follow-1);
            });
            brewLeft=false;brewPose=FingerPose.Sachet;
            yield return Shot("MC_Off01",4.85f,t=>{
                float move=Ramp(t,.11f,.34f)*(1-Ramp(t,.79f,.95f));
                float pour=Ramp(t,.37f,.44f)*(1-Ramp(t,.72f,.78f));
                sachet.SetPositionAndRotation(V.Lerp(sachetRest,spot+V.up*.208f,move),
                    Quaternion.Euler(90*(1-move),0,move*(-32+3.5f*Mathf.Sin(t*36))));
                brewReach=Ramp(t,0,.14f)*(1-Ramp(t,.93f,1));
                brewGrip=sachet.TransformPoint(.024f,.064f,0);
                Pour(sachet.position,.031f,.0075f*pour);
                Show(liquid,t>.38f);
                liquid.position=spot+V.up*(.028f+.009f*Ramp(t,.38f,.76f));
                float pan=Ramp(t,0,.85f);
                Frame(V.Lerp(cupView,pourView,pan*.55f),pan*.5f);
            },null,.56f,continuous:true);
            var water=new Material(incenseSmokeMat){color=new Color(.75f,.89f,.94f,.52f)};
            water.SetFloat("_Glossiness",.97f);
            villageMats.Add(water);
            stream.GetComponent<Renderer>().sharedMaterial=water;
            var vapour=Node(coffeeMug,"Steam",V.zero);
            steam=new Transform[12];
            for(int i=0;i<steam.Length;i++)
            {
                var wisp=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(wisp.GetComponent<Collider>());
                wisp.GetComponent<Renderer>().sharedMaterial=incenseSmokeMat;
                steam[i]=wisp.transform;
                steam[i].SetParent(vapour,false);
                steam[i].localScale=V.zero;
            }
            Show(vapour,false);
            brewPose=FingerPose.Kettle;
            yield return Shot("MC_Off02",6.20f,t=>{
                float move=Ramp(t,.10f,.29f)*(1-Ramp(t,.81f,.95f));
                float tilt=Ramp(t,.22f,.36f)*(1-Ramp(t,.76f,.86f));
                kettleRoll=tilt*48;
                kettle.rotation=Quaternion.Euler(0,0,kettleRoll);
                kettle.position=V.Lerp(kettleRest,spot+V.up*.235f-kettle.rotation*tip,move)
                    +V.up*(.05f*Mathf.Sin(move*Mathf.PI));
                brewGrip=kettle.TransformPoint(.133f,.106f,0);
                brewReach=Ramp(t,0,.13f)*(1-Ramp(t,.94f,1));
                float fill=Ramp(t,.34f,.78f);
                Show(vapour,fill>.28f);
                liquid.position=spot+V.up*Mathf.Lerp(.037f,.122f,fill);
                Pour(kettle.TransformPoint(tip),liquid.position.y-spot.y,.0085f*Ramp(t,.33f,.38f)*(1-Ramp(t,.75f,.79f)));
                float pourViewWeight=Ramp(t,0,.38f)*(1-Ramp(t,.72f,1));
                Frame(V.Lerp(cupView,pourView,.55f+.45f*pourViewWeight),.5f+.5f*pourViewWeight,
                    22.5f-1.8f*pourViewWeight);
            },null,.56f,continuous:true);
            Show(stream,false);
            brewPose=FingerPose.CoffeePinch;
            yield return Shot("MC_Off03",3.15f,t=>{
                float move=Ramp(t,.16f,.65f);
                spoon.position=V.Lerp(spoonRest,spot+V.up*.159f+V.right*.019f,move)+V.up*(.183f*Mathf.Sin(move*Mathf.PI));
                spoon.rotation=Quaternion.Euler(90*(1-move),0,-13.5f*move);
                brewGrip=spoon.position+spoon.up*.066f;
                brewReach=Ramp(t,0,.16f);
                float settle=Ramp(t,.09f,.91f);
                Frame(V.Lerp(pourView,cupView,.45f+.55f*settle),.5f*(1-settle),22.5f+1.5f*settle);
            },null,continuous:true);
            brewLean=V.zero;
            brewReach=0;
            spoon.SetParent(coffeeMug,true);
            spoonWeight=1;
            Destroy(stream.gameObject);
        }
    }
}
