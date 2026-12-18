using UnityEngine;
using V=UnityEngine.Vector3;
namespace ThatNight.ChapterTwo.Editor
{
    public static partial class InvestigationSet
    {
        static void Terrace(Material blue, Material copper)
        {
            // Rear terrace overlooks the shophouses. Keep the sight lines between actors open.
            var enamel=Mat("Coffee enamel","25737a",.52f);
            var flint=Mat("Counter","27242a",.56f);
            Box("Parapet",new V(0,.32f,8.02f),new V(14,.62f,.28f),concrete,true);
            Barrier(new V(0,1,8.02f),new V(14,2,.25f));
            Rod("Handrail",new V(-7,1.07f,8),new V(7,1.07f,8),.075f,ink);
            for(int i=-10;i<=10;i++)Rod("Iron",new V(.69f*i,.61f,8),new V(.69f*i,1.07f,8),.034f,ink);
            Box("Pergola",new V(0,3.45f,6.19f),new V(14,.12f,4.73f),blue);
            for(int i=-2;i<=2;i++)
            {
                float x=i*3.43f;
                Box("Truss",new V(x,3.18f,6),new V(.11f,.39f,4.29f),steel);
                Box("Post",new V(x,1.66f,7.95f),new V(.133f,3.36f,.133f),ink);
                Rod("Brace",new V(x,2.28f,7.93f),new V(x,3.18f,7),.073f,ink);
            }
            Box("Espresso island",new V(-2.6f,.445f,7.07f),new V(3.94f,.89f,.734f),enamel,true);
            for(int i=0;i<32;i++)
                Box("Slat",new V(-4.47f+.12f*i,.45f,6.69f),new V(.085f,.817f,.039f),teak);
            Box("Black stone",new V(-2.6f,.916f,7.07f),new V(4.11f,.072f,.83f),flint);
            Rod("Foot rail",new V(-4.5f,.143f,6.51f),new V(-.7f,.143f,6.51f),.042f,copper);
            for(int i=0;i<3;i++){
                V p=new V(-4.1f+i*.36f,1.19f,7);
                Drum("Water boiler",p,.29f,.45f,i==0?steel:copper);
                Ball("Lid",p+V.up*.235f,new V(.32f,.079f,.32f),steel);
                Rod("Tap",p+V.back*.14f,p+V.back*.25f,.046f,ink);
            }
            Box("Machine",new V(-2.51f,1.215f,7.18f),new V(.79f,.51f,.445f),scarlet);
            Box("Drip tray",new V(-2.51f,.973f,6.91f),new V(.817f,.033f,.347f),steel);
            for(int i=-1;i<=1;i++)
            {
                V p=new V(-2.51f+.235f*i,1.32f,6.88f);
                Drum("Filter",p,.155f,.093f,steel);
                Rod("Filter handle",p,p+V.back*.163f,.033f,ink);
                Drum("Demitasse",p-V.up*.285f,.114f,.084f,linen);
            }
            d.coffeeMug=Group("Black coffee",new V(-1.46f,.952f,6.802f),group);
            Drum("Saucer",V.up*.009f,.201f,.016f,linen,d.coffeeMug);
            Drum("Porcelain",V.up*.074f,.119f,.117f,linen,d.coffeeMug);
            Drum("Coffee",V.up*.133f,.105f,.003f,oak,d.coffeeMug);
            Rod("Spoon",V.up*.056f,V.up*.23f,.009f,steel,d.coffeeMug);
            for(int i=0;i<9;i++){
                V Arc(float a)=>new V(-.055f-.046f*Mathf.Sin(a*Mathf.PI/9),.077f+.034f*Mathf.Cos(a*Mathf.PI/9),0);
                Rod("Handle",Arc(i),Arc(i+1),.011f,linen,d.coffeeMug);
            }
            for(int i=-1;i<=1;i++)
            {
                V p=new V(-2.58f+i*1.32f,2.4f,6.82f);
                Rod("Cord",p,p+V.up,.012f,ink);
                Ball("Shell",p,new V(.39f,.26f,.39f),copper);
                Ball("Bulb",p-V.up*.101f,V.one*.166f,bulb);
                Lamp(p-V.up*.212f,"ffcb8c",1.27f,3.57f);
            }
            for(int j=0;j<2;j++){
                V p=new V(4.82f,0,5.13f+j*1.83f);
                Drum("Cafe table",p+V.up*.86f,.87f,.048f,teak);
                Drum("Stem",p+V.up*.43f,.09f,.84f,ink);
                foreach(int s in new[]{-1,1})Drum("Stool",p+new V(.74f*s,.27f,0),.367f,.54f,oak);
                Barrier(p+V.up*.49f,new V(1.88f,.98f,.86f));
            }
            Lamp(new V(.19f,2.43f,5.06f),"ffe7bf",1.45f,4);
            var lit=Mat("Office windows","ffc771",.3f,0,null,1,.9f);
            for(int i=-6;i<=6;i++){
                float x=i*4.63f, z=R(17,23);
                int floors=rng.Next(2,5);
                Box("Shophouse",new V(x,1.6f*floors-.65f,z),new V(4.59f,3.2f*floors,6),i%3==0?blue:i%3==1?concrete:chalk);
                for(int j=0;j<floors;j++){
                    V p=new V(x,j*3.2f-.5f,z-3.11f);
                    Box("Gallery",p,new V(4.68f,.15f,1.87f),chalk);
                    for(int k=-1;k<=1;k++)
                        Box("Glazing",p+new V(k*1.24f,1.41f,0),new V(1.044f,2.23f,.13f),R(0,1)>.58f?lit:glass);
                    for(int k=-7;k<=7;k++)Box("Ironwork",p+new V(.303f*k,.54f,-.82f),new V(.035f,1.06f,.042f),ink);
                    Box("Rail",p+new V(0,1.06f,-.82f),new V(4.6f,.068f,.063f),ink);
                }
                if(i%2==0)plants.SpawnRealisticTree(group,"Street mango",new V(x,-.64f,11),R(6,10),i*61);
            }
            for(int i=0;i<5;i++)Rod("Street cable",new V(-23,2.9f+.11f*i,12),new V(23,3.8f+.16f*i,12),.023f,ink);
        }
    }
}
