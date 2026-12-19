using System.Linq;
using ThatNight.ChapterOne;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace ThatNight.ChapterTwo.Editor
{
    public static partial class InvestigationSet
    {
        // Upgrade only the Chapter II additions. Keep every hand-positioned terrain and village object.
        public static void RefreshInvestigation()
        {
            var scene=EditorSceneManager.OpenScene(Path);
            d=Object.FindFirstObjectByType<RootsDirector>();
            rng=new System.Random(2006);
            Palette();
            Architecture();
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new System.IO.IOException(Path);
            AssetDatabase.SaveAssets();
        }

        static void Architecture()
        {
            var old=d.yard.Find("Investigation layout");
            if(old)Object.DestroyImmediate(old.gameObject);
            foreach(var t in d.yard.GetComponentsInChildren<Transform>(true))
            {
                if(!t)continue;
                switch(t.name)
                {
                    case "Roadside Forest Features":
                        // The combined decoration bounds span the whole climbing road.
                        if(t.TryGetComponent<BoxCollider>(out var bounds))bounds.enabled=false;
                        break;
                    case "Muddy footprints to forest":
                    case "Forest footprints to tree":
                    case "Wedding fruit procession offering display - Chhoeng Phle Chheu":
                        Object.DestroyImmediate(t.gameObject); break;
                    case "Entrance door left":
                    case "Entrance door right":
                    case "Bedroom door bridal":
                        t.localRotation=Quaternion.identity;
                        foreach(var col in t.GetComponentsInChildren<Collider>(true))col.enabled=true;
                        if(!t.GetComponentInChildren<Collider>(true))
                        {
                            var leaf=t.gameObject.AddComponent<BoxCollider>();
                            leaf.center=new V(.59f,1.12f,0);leaf.size=new V(1.17f,2.23f,.073f);
                        }
                        break;
                }
            }
            var yard=Group("Investigation layout",V.zero,d.yard);
            Roadside(yard);
            Reception(yard);
            Interior(yard);
            group=d.yard;
        }

        static V Verge(float t,float lateral)
        {
            var c=SiteLayout.RoadCenter(t);
            var tangent=(SiteLayout.RoadCenter(t+.01f)-SiteLayout.RoadCenter(t-.01f)).normalized;
            c+=new Vector2(tangent.y,-tangent.x)*lateral;
            return new V(c.x,SiteLayout.HillHeight(c.x,c.y),c.y);
        }

        static void Roadside(Transform parent)
        {
            group=Group("Power line to the hill",V.zero,parent);
            for(int side=-1;side<=1;side+=2)
            for(int i=0;i<12;i++)
            {
                V p=Verge(.029f+i*.026f,side*R(5.7f,8.5f));
                plants.SpawnRealisticTree(group,"Forest verge",p-V.up*.28f,R(7,12),i*127,false);
                plants.SpawnShrub(group,"Verge fern",p-V.up*.08f,R(1.1f,2.25f),i*92);
            }
            V last=V.zero;
            for(int i=0;i<7;i++)
            {
                float u=.10f+i*.134f;
                V p=Verge(u,-4.7f);
                Drum("Timber pole",p+V.up*2.68f,.17f,6.46f,bark);
                Box("Cross arm",p+V.up*5.49f,new V(1.63f,.116f,.13f),teak);
                Drum("Painted foot",p+V.up*.38f,.18f,1.1f,concrete);
                foreach(int side in new[]{-1,1})
                {
                    V hook=new V(.64f*side,5.66f,0);
                    Drum("Insulator",p+hook,.12f,.22f,glass);
                    if(i==0)continue;
                    V Cable(float t)=>V.Lerp(last,p,t)+hook-V.up*(3.1f*t*(1-t));
                    for(int j=0;j<6;j++)Rod("Cable",Cable(j/6f),Cable((j+1)/6f),.021f,ink);
                }
                if(i%2==0)
                {
                    Rod("Lamp arm",p+V.up*4.67f,p+new V(1.56f,4.85f,0),.069f,steel);
                    Ball("Enamel shade",p+new V(1.52f,4.78f,0),new V(.6f,.19f,.37f),ink);
                    Ball("Sodium lamp",p+new V(1.52f,4.7f,0),new V(.42f,.086f,.23f),bulb);
                    Lamp(p+new V(1.52f,4.46f,0),"ffb967",2.32f,12);
                }
                last=p;
            }
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<32;i++)
                {
                    if(side>0 && i>=7 && i<=12)continue;
                    V p=Verge(.086f+i*.025f,side*4.18f);
                    float lean=R(-.11f,.11f);
                    Rod("Split bamboo",p-V.up*.55f,p+new V(lean,R(.86f,1.24f),0),.095f,teak);
                    if(i==0||side>0&&i==13)continue;
                    V prev=Verge(.086f+(i-1)*.025f,side*4.18f);
                    foreach(float h in new[]{.42f,.79f})Rod("Fence rail",prev+V.up*h,p+V.up*h,.064f,oak);
                }
            }
            var rest=Group("Wayside sala",Verge(.322f,5.7f),parent);
            rest.localEulerAngles=V.up*12;
            group=rest;
            Roof(rest,3.1f,3.85f,2.78f,clay);
            Box("Foundation",new V(0,.04f,0),new V(3.28f,.35f,4.2f),concrete,true);
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
            {
                V p=new V(x*1.42f,0,z*1.79f);
                Box("Post",p+V.up*1.54f,new V(.14f,2.9f,.14f),teak,true);
                Box("Footing",p+V.up*.3f,new V(.29f,.5f,.29f),concrete);
                Rod("Knee brace",p+V.up*2.1f,p+new V(-x*.76f,2.87f,0),.093f,teak);
            }
            for(int z=-1;z<=1;z+=2)
                Box("Lintel",new V(0,2.89f,z*1.79f),new V(3.13f,.17f,.16f),oak);
            for(int i=0;i<6;i++)Box("Back slat",new V(1.42f,.79f+i*.19f,0),new V(.07f,.14f,3.5f),teak);
            Box("Waiting bench",new V(1,.68f,0),new V(.6f,.1f,3.42f),teak,true);
            foreach(int s in new[]{-1,1})Box("Bench legs",new V(1,.42f,s*1.46f),new V(.46f,.55f,.15f),oak);
            Rod("Cord",V.up*3.42f,V.up*2.52f,.02f,ink);
            Ball("Filament",V.up*2.48f,new V(.13f,.18f,.13f),bulb);
            Lamp(V.up*2.32f,"ffb569",1.9f,8);
        }
        static void Reception(Transform yard)
        {
            var f=Group("Interrupted reception",new V(0,20.88f,0),yard);
            group=f;
            var silk=SharedMat("Ceremonial crimson silk");
            var ivory=SharedMat("Ivory wedding cloth");
            // Offset the entrance table to frame the red envelope against pale cloth.
            var desk=Group("Welcome table",new V(-2.69f,0,-10.51f),f);
            Box("Tabletop",V.up*.84f,new V(2.24f,.093f,.87f),oak,true,desk);
            for(int s=-1;s<=1;s+=2)
                Box("Leg",new V(.96f*s,.42f,0),new V(.11f,.84f,.72f),teak,false,desk);
            Box("Drape",new V(0,.55f,-.44f),new V(2.24f,.69f,.04f),ivory,false,desk);
            Box("Runner",new V(.42f,.9f,0),new V(.51f,.018f,.9f),silk,false,desk);
            Box("Silk end",new V(.42f,.53f,-.47f),new V(.51f,.74f,.02f),silk,false,desk);
            for(int i=0;i<6;i++)
                Box("Unclaimed invitation",new V(R(-.84f,.09f),.895f+.005f*i,R(-.3f,.2f)),new V(.18f,.004f,.12f),i%2==0?linen:chalk,false,desk).localEulerAngles=V.up*R(-37,37);
            Print("Photo_CousinBopha",new V(-.79f,1.123f,.03f),.311f,.43f,11,desk);
            Box("Frame",new V(-.79f,1.123f,.066f),new V(.355f,.47f,.041f),brass,false,desk).localEulerAngles=V.up*11;
            for(int i=0;i<16;i++)
            {
                var p=new V(R(-2.6f,-.54f),.011f,R(-12.5f,-10.9f));
                Box("Rose petal",p,new V(.037f,.009f,.055f),i%3==0?ivory:silk).localEulerAngles=V.up*R(0,360);
            }
            for(int side=-1;side<=1;side+=2)
            {
                for(int j=0;j<4;j++)
                {
                    V p=new V(side*(3.83f+.18f*j),0,-8.4f+j*4.16f);
                    Box("Aisle post",p+V.up*1.92f,new V(.102f,3.84f,.102f),oak,true);
                    for(int k=0;k<6;k++)
                    {
                        float shift=(k-2.5f)*.079f;
                        var pleat=Box("Gathered silk",p+new V(shift,2.85f,.065f*Mathf.Sin(k*3.6f)),new V(.113f,2f,.116f),k==0||k==5?silk:ivory);
                        pleat.localEulerAngles=V.forward*(-shift*38);
                    }
                    Drum("Sash",p+V.up*1.91f,.29f,.2f,silk);
                    if(j==3)continue;
                    for(int k=0;k<9;k++)
                    {
                        V Curve(float u)=>p+new V(side*.18f*u,3.78f-2.6f*u*(1-u),4.16f*u);
                        Rod("Loose garland",Curve(k/9f),Curve((k+1)/9f),.068f,ivory);
                    }
                }
                Lamp(new V(side*4.5f,3.25f,-6),"89a7ce",.85f,10);
            }
            Lamp(new V(1.4f,4.2f,7.1f),"98baf0",1.1f,12f);
            Lamp(new V(-3.4f,3.57f,-12.63f),"eec798",.66f,6.3f);
        }

        static void Interior(Transform yard)
        {
            group=Group("Family room",SiteLayout.HousePosition,yard);
            group.localRotation=SiteLayout.HouseRotation;group.localScale=V.one*SiteLayout.HouseScale;
            Lamp(new V(-3.12f,4.27f,-1.87f),"92b2e3",.67f,8.5f);
            Lamp(new V(-4.63f,4.48f,4.95f),"91b8eb",.75f,6.2f);
            for(int s=-1;s<=1;s+=2)
            {
                Box("Door surround",new V(-3.75f+s*.69f,3.67f,.876f),new V(.12f,2.34f,.116f),oak);
                Box("Threshold trim",new V(-3.75f+s*.69f,4.66f,.802f),new V(.17f,.074f,.077f),brass);
            }
            Box("Header",new V(-3.75f,4.86f,.86f),new V(1.67f,.17f,.127f),teak);
            Box("Photograph frame",new V(-2.16f,3.97f,.8f),new V(.4f,.56f,.062f),oak);
            Print("Photo_CousinBopha",new V(-2.16f,3.97f,.762f),.35f,.485f);
            for(int i=0;i<3;i++)
                Box("Woven runner",new V(-1.71f,2.511f,-3.19f+.62f*i),new V(1.47f,.014f,.616f),SharedMat("Cambodian Ikat silk Sampot Hol"));
        }

    }
}
