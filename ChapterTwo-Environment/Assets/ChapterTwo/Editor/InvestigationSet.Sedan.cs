using UnityEngine;
using UnityEditor;
using V=UnityEngine.Vector3;
namespace ThatNight.ChapterTwo.Editor
{
    public static partial class InvestigationSet
    {
        static void Sedan()
        {
            var paint=Mat("Petrol enamel","31465a",.74f,.37f);
            var tyre=Mat("Rubber","11151a",.09f);
            var gauge=Mat("Amber instrument","ffc066",.18f,0,null,1,1.02f);
            var tail=Mat("Rear light","a71409",.3f,0,null,1,.68f);
            var cabin=Mat("Padded dash","1c1e22",.2f);
            Box("Chassis",new V(0,.409f,0),new V(1.74f,.253f,4.13f),paint);
            Box("Bonnet",new V(0,.721f,1.367f),new V(1.77f,.319f,1.392f),paint).localEulerAngles=V.right*4;
            Box("Grille",new V(0,.623f,2.051f),new V(1.09f,.226f,.06f),ink);
            Box("Boot",new V(0,.728f,-1.52f),new V(1.75f,.402f,1.02f),paint);
            Box("Roof",new V(0,1.578f,-.296f),new V(1.58f,.065f,1.447f),paint);
            for(int s=-1;s<=1;s+=2)
            {
                Rod("A pillar",new V(s*.84f,.849f,.983f),new V(.75f*s,1.555f,.358f),.089f,cabin);
                Rod("C pillar",new V(s*.84f,.85f,-1.6f),new V(.75f*s,1.555f,-.947f),.142f,paint);
                Box("B pillar",new V(s*.8f,1.192f,-.538f),new V(.074f,.753f,.126f),paint);
                Box("Door",new V(s*.854f,.696f,-.118f),new V(.092f,.512f,2.59f),paint);
                Box("Trim",new V(s*.85f,.951f,-.118f),new V(.117f,.074f,2.56f),ink);
                Box("Mirror",new V(s*.954f,1.06f,.471f),new V(.244f,.136f,.134f),paint);
                Box("Glass",new V(s*.954f,1.06f,.4f),new V(.217f,.118f,.007f),glass);
                Box("Rear lights",new V(s*.627f,.764f,-2.04f),new V(.41f,.144f,.06f),tail);
                Box("Lamp",new V(s*.632f,.723f,2.035f),new V(.396f,.152f,.065f),bulb);
                var lamp=Group("Dipped beam",new V(s*.64f,.762f,2.16f),group).gameObject.AddComponent<Light>();
                lamp.type=LightType.Spot;lamp.spotAngle=52;lamp.innerSpotAngle=27;
                lamp.color=ColorOf("ffe3af");lamp.intensity=2.14f;lamp.range=41;
                lamp.transform.localEulerAngles=new V(5.6f,4*s,0);
                Box("Seat back",new V(s*.379f,.863f,-.57f),new V(.552f,.681f,.175f),cabin);
                Ball("Headrest",new V(s*.379f,1.22f,-.579f),new V(.368f,.325f,.222f),ink);
                foreach(int end in new[]{-1,1})
                {
                    V p=new V(s*.816f,.325f,end*1.37f);
                    var wheel=Group("Wheel",p,group);
                    Drum("Tyre",V.zero,.661f,.204f,tyre,wheel).localEulerAngles=V.forward*90;
                    Drum("Hub",V.right*.108f*s,.424f,.018f,steel,wheel).localEulerAngles=V.forward*90;
                    for(int i=0;i<6;i++)Box("Spoke",V.right*.119f*s,new V(.009f,.341f,.043f),glass,false,wheel).localEulerAngles=V.right*30*i;
                }
            }
            Box("Fascia",new V(0,.806f,.691f),new V(1.718f,.288f,.425f),cabin);
            Box("Veneer",new V(0,.838f,.472f),new V(1.67f,.059f,.015f),oak);
            Box("Instrument cowl",new V(-.376f,.93f,.542f),new V(.537f,.155f,.163f),tyre);
            Print("Car_DashboardCluster",new V(-.375f,.914f,.451f),.459f,.154f);
            var dial=group.Find("Car_DashboardCluster").GetComponent<Renderer>();
            var m=Mat("Running instruments","ffffff",.14f,0,"Car_DashboardCluster",1,.61f);
            m.SetTexture("_EmissionMap",m.mainTexture);EditorUtility.SetDirty(m);dial.sharedMaterial=m;
            for(int i=0;i<9;i++) Box("Vent",new V(.126f,.922f-i*.008f,.464f),new V(.308f,.004f,.031f),glass);
            Box("Radio",new V(.12f,.789f,.447f),new V(.299f,.091f,.037f),ink);
            Box("Tuning strip",new V(.12f,.805f,.426f),new V(.173f,.016f,.003f),gauge);
            for(int s=-1;s<=1;s+=2) Rod("Dial",new V(.12f+.115f*s,.79f,.44f),new V(.12f+.115f*s,.79f,.411f),.032f,steel);
            var wheelRoot=Group("Steering",new V(-.375f,.891f,.296f),group);
            V Rim(int i)=>Quaternion.AngleAxis(i*9f,V.forward)*V.up*.182f;
            for(int i=0;i<40;i++)Rod("Leather rim",Rim(i),Rim(i+1),.033f,cabin,wheelRoot);
            foreach(int i in new[]{11,20,29})Rod("Spoke",V.zero,Rim(i),.042f,ink,wheelRoot);
            Ball("Horn",V.zero,new V(.186f,.126f,.075f),ink,wheelRoot);
            Box("Mirror frame",new V(.009f,1.434f,.451f),new V(.313f,.087f,.037f),tyre);
            Box("Rear glass",new V(.009f,1.434f,.43f),new V(.299f,.072f,.009f),glass);
            var charm=Group("Charm",new V(.005f,1.398f,.443f),group);
            Rod("Thread",V.zero,V.down*.139f,.003f,scarlet,charm);
            Box("Medallion",V.down*.149f,new V(.024f,.031f,.008f),brass,false,charm).localEulerAngles=V.forward*45;
            for(int i=-2;i<=2;i++) Rod("Tassel",V.down*.164f,new V(i*.003f,-.211f,.002f),.003f,scarlet,charm);
            Lamp(new V(-.36f,1.132f,.199f),"e3a167",.72f,1.29f);
            var body=group.gameObject.AddComponent<BoxCollider>();
            body.center=new V(0,.78f,0);body.size=new V(1.84f,1.5f,4.18f);
        }
    }
}
