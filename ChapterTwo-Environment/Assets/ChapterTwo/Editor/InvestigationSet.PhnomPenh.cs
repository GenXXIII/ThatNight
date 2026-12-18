using UnityEngine;
using V=UnityEngine.Vector3;
namespace ThatNight.ChapterTwo.Editor
{
    public static partial class InvestigationSet
    {
        // Original Phnom Penh street frontage. The back of the ground floor opens onto the new courtyard.
        static void CityFront()
        {
            var room=group;
            group=Group("Phnom Penh  |  Investigation Department",new V(0,0,-6),room);
            var floor=Mat("Terrazzo","e3dfd2",.6f,.06f,"Office_FloorTile",7);
            var facade=Mat("Sandstone","b7ac98");var nav=Mat("Midnight","1e3046");
            var window=Mat("Evening windows","c29662",.76f,.14f,null,1,.63f);
            Box("Forecourt",new V(0,-.76f,0),new V(142,.26f,128),Mat("Wet paving","77787b",.69f,.12f,"Road_AsphaltHighway",9));
            Box("Foundation",new V(0,-.33f,0),new V(30,.65f,20),concrete);
            Box("Tiled floor",new V(0,-.056f,0),new V(30,.06f,20),floor);
            for(int i=0;i<5;i++)Box("Tread",new V(2,-.065f-i*.126f,-10.2f-i*.37f),new V(7,.13f,.39f),facade);
            for(int level=0;level<3;level++)
            {
                float y=level*3.62f;
                Box("Slab",new V(0,y+3.56f,0),new V(30.7f,.24f,20.65f),facade);
                for(int side=-1;side<=1;side+=2)
                {
                    if(level==0 && side>0) continue;
                    for(int i=0;i<10;i++)
                    {
                        float x=-13.5f+i*3;
                        if(level==0&&side<0&&i>=4&&i<=6)continue;
                        float z=side*10;
                        Box("Spandrel",new V(x,y+.55f,z),new V(3,1.1f,.28f),facade);
                        Box("Lintel",new V(x,y+3.21f,z),new V(3,.6f,.31f),facade);
                        Box("Pier",new V(x-1.41f,y+1.84f,z),new V(.32f,3.45f,.45f),concrete);
                        if(level>0)Box("Pane",new V(x,y+2,z),new V(2.84f,1.9f,.08f),R(0,1)>.34f?window:glass);
                        for(int j=0;j<3;j++)Box("Mullion",new V(x-1.12f+j*.91f,y+2,z+side*.074f),new V(.047f,1.92f,.08f),ink);
                        Box("Rail",new V(x,y+2.51f,z+side*.08f),new V(3,.045f,.07f),ink);
                    }
                    for(int i=0;i<5;i++)
                    {
                        float z=-8+4*i;
                        Box("Side sill",new V(15*side,y+.41f,z),new V(.3f,.82f,4),chalk);
                        Box("Side pier",new V(15*side,y+1.8f,z-2),new V(.28f,3.6f,.42f),concrete);
                        Box("Side frame",new V(15*side,y+2,z),new V(.12f,3,.07f),ink);
                        if(level>0)Box("Side windows",new V(15*side,y+2,z),new V(.08f,2.4f,4),glass);
                    }
                }
            }
            for(int i=0;i<8;i++) Box("Facade fin",new V(-14.8f+i*4.22f,5.42f,-10.3f),new V(.31f,10.84f,.49f),concrete);
            Box("Parapet",new V(0,11.03f,-10.1f),new V(30.8f,.88f,1.2f),facade);
            Box("Portico",new V(2,3.26f,-12),new V(11,.37f,4.65f),concrete);
            Box("Signboard",new V(2,4.45f,-13.98f),new V(10.6f,2.13f,.4f),nav);
            Print("Sign_InvestigationDept",new V(2,4.45f,-14.2f),10.42f,2.02f,0,null,.52f);
            for(int j=0;j<4;j++)
            {
                float x=-1.6f+j*2.45f;
                Drum("Downlight",new V(x,3.056f,-12.5f),.29f,.04f,bulb);
                Lamp(new V(x,2.85f,-12.6f),"ffc87d",1.8f,5);
            }
            foreach(int i in new[]{-1,1})
            {
                Box("Portico column",new V(2+i*4.26f,1.2f,-13.34f),new V(.69f,3.85f,.69f),concrete);
                Box("Door frame",new V(2+i*1.63f,1.55f,-10),new V(.15f,3.1f,.3f),ink);
                Plant(new V(2+i*4,-.63f,-14.22f),1.65f);
                for(int k=0;k<5;k++)Plant(new V(2+i*(5.25f+k*1.29f),-.63f,-11.49f),1.3f);
            }
            Drum("Pole",new V(-7,3.53f,-13),.084f,8.34f,steel);
            Print("Flag_Cambodia",new V(-5.64f,6.75f,-13.05f),2.7f,1.72f,0,null,.22f);
            Box("Guard booth",new V(-8,-.04f,-18),new V(3,1.18f,2.45f),chalk);
            Box("Guard canopy",new V(-8,2.23f,-18),new V(3.42f,.25f,2.8f),facade);
            foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
                Box("Booth frame",new V(-8+1.43f*x,1.3f,-18+z*1.16f),new V(.086f,1.75f,.086f),ink);
            Lamp(new V(-8,1.91f,-18),"ffca88",2,4);
            for(int i=0;i<4;i++)
            {
                V p=new V(-6+i*.84f,-.63f,-19.4f);
                Box("Cone foot",p,new V(.32f,.05f,.32f),ink);
                for(int j=0;j<4;j++) Drum("Cone",p+V.up*(.079f+j*.128f),.241f-j*.051f,.13f,j==2?linen:scarlet);
            }
            for(int i=0;i<18;i++)plants.SpawnRealisticTree(group,"Street canopy",new V(i%2==0?R(-27,-17):R(17,27),-.6f,R(-20,20)),R(9,15),R(0,360),false);

            foreach(int s in new[]{-1,1})
            {
                for(int i=0;i<9;i++){
                    var p=new V(s*R(29,41),0,-21+i*7);
                    Box("City block",p,new V(9,R(12,31),6.93f),concrete);
                    Box("Perimeter",new V(s*21,.32f,-21+i*7),new V(.32f,2,7),chalk);
                    for(int k=0;k<4;k++)Box("Street windows",p+new V(-4.57f*s,1.97f+3*k,0),new V(.18f,1.66f,5.64f),glass);
                }
                Box("Column trim",new V(2+s*4.26f,-.405f,-13.34f),new V(.81f,.47f,.78f),ink);
                Box("Reception bench",new V(s*4,.29f,-5.8f),new V(.65f,.58f,3.52f),teak);
                Box("Counter",new V(s*6,.53f,-2.3f),new V(3.6f,1.06f,.84f),oak);
                Box("Marble",new V(s*6,1.09f,-2.3f),new V(3.75f,.06f,.96f),linen);
                for(int i=0;i<4;i++){
                    var p=new V(s*5,3.35f,-8+2.8f*i);
                    Box("Diffuser",p,new V(1.16f,.088f,.34f),bulb);
                    Lamp(p-V.up*.27f,"ffe7c1",1.3f,6.8f);
                }
            }
            Lamp(new V(1.4f,1.4f,-14.8f),"ffba6e",2.23f,6.14f);
            Lamp(new V(-4.14f,1.47f,-16.1f),"ffc487",1.43f,6.14f);
            group=room;
        }
    }
}
