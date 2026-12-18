using UnityEngine;
using V=UnityEngine.Vector3;
namespace ThatNight.ChapterTwo.Editor
{
    public static partial class InvestigationSet
    {
        static void Office()
        {
            CityFront();
            var blue=Mat("Ink blue plaster","233447",.12f);
            var copper=Mat("Burnished brass","b37637",.55f,.41f);
            var glow=Mat("Reading light","ffd896",.2f,0,null,1,2);
            var planks=SharedMat("Worn floorboards");
            var paper=Mat("Parchment","e1c396");
            var cord=Mat("Red cord","c8180c",.16f,0,null,1,.37f);
            // West bay, central passage, enclosed interview room, street-facing coffee terrace.
            Box("Underfloor",new V(0,-.128f,2),new V(14,.21f,12.6f),oak,true);
            for(int i=0;i<54;i++)
                Box("Floorboard",new V(0,-.016f,-4.2f+i*.233f),new V(14,.032f,.229f),i%6==1?teak:planks);
            Box("Ceiling",new V(0,3.44f,0),new V(14,.12f,8.55f),blue);
            foreach(int sign in new[]{-1,1}){
                float x=sign*6.94f;
                Box("Apron",new V(x,.39f,0),new V(.15f,.78f,8.6f),oak,true);
                Barrier(new V(x,2,0),new V(.2f,3,8.6f));
                Box("Sill",new V(x,.81f,0),new V(.36f,.08f,8.6f),copper);
                for(int i=-3;i<=3;i++)
                    Box("Steel jamb",new V(x,2,i*1.37f),new V(.21f,2.71f,.071f),ink);
                for(int i=0;i<26;i++)
                    Box("Wooden blind",new V(x,.9f+.098f*i,0),new V(.112f,.023f,8.6f),teak).localEulerAngles=V.forward*sign*22;
                for(int i=-2;i<=2;i++)
                    Box("Pull cord",new V(x-sign*.044f,2.11f,i*1.37f+.34f),new V(.014f,2.5f,.012f),brass);
                for(int i=-2;i<=2;i++){
                    V p=new V(sign*10,0,i*1.7f);
                    Box("Light well",p+V.up*1.7f,new V(.14f,3.4f,1.698f),i%2==0?blue:teak);
                    Box("Light panel",p+new V(-sign*.1f,2,0),new V(.05f,2.14f,1.37f),glow);
                }
                Lamp(new V(x-sign*.66f,2.16f,.19f),"ffae60",1.4f,4);
            }
            foreach(var span in new[]{(-4.62f,4.76f),(3.22f,7.6f)}){
                Box("Plaster",new V(span.Item1,1.68f,-4.2f),new V(span.Item2,3.4f,.16f),blue,true);
                Box("Skirting",new V(span.Item1,.14f,-4.08f),new V(span.Item2,.28f,.125f),oak);
            }
            Box("Transom",new V(-1.42f,2.92f,-4.2f),new V(1.72f,1,.18f),oak);
            Barrier(new V(-1.42f,1.2f,-4.2f),new V(1.72f,2.4f,.12f));
            // A pin board assembled out of individual case folders, contact prints and red string.
            void Board(V position,float angle,float width)
            {
                Transform b=Group("Witness timeline",position,group);
                b.localEulerAngles=V.up*angle;
                Box("Bevel",V.forward*.08f,new V(width+.15f,2.12f,.14f),oak,true,b);
                Box("Cork",V.zero,new V(width,1.98f,.054f),teak,false,b);
                V last=V.zero;
                for(int i=0;i<18;i++){
                    V q=new V((i%6-2.5f)*width*.157f+R(-.08f,.08f),(i/6-1)*.59f+R(-.08f,.08f),-.037f);
                    var note=Group("Statement",q,b);
                    note.localEulerAngles=V.forward*R(-11,11);
                    Box("Page",V.zero,new V(.343f,.458f,.007f),i%4==0?paper:linen,false,note);
                    if(i%3==0)Box("Negative",new V(0,.04f,-.01f),new V(.306f,.279f,.008f),glass,false,note);
                    else for(int row=0;row<8;row++)
                        Box("Ink",new V(-.026f,.126f-row*.039f,-.007f),new V(R(.12f,.245f),row==0?.02f:.006f,.003f),ink,false,note);
                    V pin=q+new V(0,.191f,-.049f);
                    Ball("Pin",pin,V.one*.052f,cord,b);
                    if(i>0&&i%4!=0)Rod("Link",last,pin,.009f,cord,b);
                    last=pin;
                }
                Box("Picture light",new V(0,1.1f,-.28f),new V(width*.78f,.056f,.081f),copper,false,b);
                Box("Strip",new V(0,1.06f,-.28f),new V(width*.76f,.019f,.05f),glow,false,b);
                Lamp(new V(0,.79f,-.71f),"ffcc84",1.3f,3.5f,b);
            }
            Board(new V(-4.53f,1.73f,-3.98f),180,3.93f);
            Board(new V(-4.9f,1.57f,3.75f),0,3.56f);
            Box("Sliding screen",new V(-4.82f,1.68f,3.99f),new V(4.35f,3.5f,.16f),blue,true);
            Box("Right wall",new V(3.72f,1.68f,3.99f),new V(6.58f,3.5f,.16f),blue,true);
            Box("Top track",new V(-1.07f,3.01f,3.99f),new V(3.16f,.82f,.18f),oak);
            for(int i=0;i<8;i++){
                float x=.48f+i*.13f;
                Box("Fluted screen",new V(x,1.68f,3.81f),new V(.052f,3.41f,.107f),copper);
            }
            // Shared reading island beside the opening to the terrace.
            Box("Reference table",new V(-3.97f,.882f,2.17f),new V(2.73f,.12f,1.19f),teak,true);
            foreach(int s in new[]{-1,1})
                Box("Trestle",new V(-3.97f+s,.44f,2.17f),new V(.11f,.88f,1),oak,true);
            for(int i=0;i<37;i++){
                V p=new V(-4.93f+i%5*.41f,.952f+.021f*(i/5),2.26f);
                Box("Evidence jacket",p,new V(.34f,.021f,.47f),i%3==0?paper:linen).localEulerAngles=V.up*R(-12,12);
            }
            for(int i=0;i<2;i++){
                V p=new V(-4.61f+1.38f*i,2.16f,2.14f);
                Rod("Cable",p,p+V.up*1.27f,.019f,ink);
                Drum("Bell",p,.47f,.15f,copper);
                Drum("Globe",p-V.up*.083f,.4f,.025f,glow);
                Lamp(p-V.up*.19f,"ffbd73",1.25f,3.2f);
            }
            d.fan=Group("Ceiling fan",new V(-2.25f,2.97f,-.35f),group);
            Drum("Motor",V.zero,.34f,.19f,steel,d.fan);
            Drum("Downrod",V.up*.26f,.051f,.5f,ink,d.fan);
            for(int i=0;i<3;i++){
                var r=Quaternion.Euler(0,i*120,0);
                Box("Paddle",r*V.forward*.65f,new V(.19f,.029f,1.1f),teak,false,d.fan).localRotation=r*Quaternion.Euler(0,0,11);
            }
            Interview(blue,copper,paper);
            WritingBay(paper,copper);
            Terrace(blue,copper);
        }

        static void Interview(Material blue,Material copper,Material paper)
        {
            foreach(int s in new[]{-1,1}){
                float z=s*2.63f;
                Box("Acoustic panel",new V(1.4f,1.68f,z),new V(.18f,3.41f,3.06f),blue,true);
                for(int i=-6;i<=6;i++)
                    Box("Battens",new V(1.28f,1.68f,z+i*.225f),new V(.09f,3.39f,.082f),teak);
            }
            Box("Woven rug",new V(4.14f,.012f,.04f),new V(4.83f,.018f,5.84f),SharedMat("Cambodian Ikat silk Sampot Hol"));
            Box("Briefing table",new V(4.46f,.809f,.65f),new V(.99f,.13f,3.12f),oak,true);
            for(int s=-1;s<=1;s+=2)
                Box("Slab",new V(4.46f,.394f,.65f+1.31f*s),new V(.87f,.8f,.11f),teak,true);
            for(int i=0;i<6;i++)
                Box("Brief",new V(4.4f,.887f+.003f*i,1.15f),new V(.39f,.003f,.32f),i%2==0?paper:linen).localEulerAngles=V.up*R(-15,15);
            Box("Pendant",new V(4.46f,2.48f,.65f),new V(.29f,.112f,2.49f),copper);
            Box("Diffuser",new V(4.46f,2.41f,.65f),new V(.23f,.033f,2.4f),bulb);
            foreach(int s in new[]{-1,1}){
                Drum("Suspension",new V(4.46f,2.97f,.65f+s),.013f,1.01f,ink);
                Lamp(new V(4.46f,2.21f,.65f+s*.7f),"ffd59f",1.38f,4.7f);
                Plant(new V(4.32f+1.65f*s,0,3.06f),.68f);
            }
            Print("Art_AngkorWatHallway",new V(4.37f,1.94f,3.877f),2.87f,1.41f);
            Print("Flag_Cambodia",new V(4.37f,1.94f,-4.09f),2.4f,1.6f,180);
        }

        static void WritingBay(Material paper, Material copper)
        {
            var desk=Group("Opharn / window bay",new V(-4.76f,0,-.79f),group);
            desk.localEulerAngles=V.up*-90;
            Box("Writing surface",new V(0,.74f,.724f),new V(2.38f,.075f,1.06f),oak,true,desk);
            Box("Leather inset",new V(.08f,.781f,.689f),new V(1.56f,.009f,.943f),Mat("Oxblood","562624"),false,desk);
            for(int s=-1;s<=1;s+=2){
                Box("Leg",new V(s,.37f,.72f),new V(.123f,.74f,1),teak,true,desk);
                Box("Inlay",new V(s*.734f,.787f,.71f),new V(.007f,.003f,.89f),brass,false,desk);
            }
            Drum("Stool",V.up*.47f,.468f,.12f,teak,desk);
            Drum("Stand",V.up*.21f,.093f,.426f,ink,desk);
            // 2006 field laptop with recessed keyboard, trackpad and an independently lit display.
            Box("Notebook computer",new V(0,.799f,.46f),new V(.446f,.026f,.326f),steel,false,desk);
            Box("Trackpad",new V(0,.813f,.344f),new V(.109f,.003f,.067f),glass,false,desk);
            for(int r=0;r<6;r++)for(int j=0;j<14;j++)
                Box("Key",new V(-.187f+.0286f*j,.818f,.412f+r*.031f),new V(.026f,.011f,.026f),ink,false,desk);
            Box("Lid",new V(0,.969f,.638f),new V(.446f,.32f,.021f),ink,false,desk);
            d.screen=Box("Panel",new V(0,.971f,.626f),new V(.416f,.278f,.004f),Mat("Phosphor","122834",.06f,0,null,1,.58f),false,desk);
            d.report=Group("Field log",new V(-.191f,1.088f,.621f),desk).gameObject.AddComponent<TextMesh>();
            d.report.fontSize=56;d.report.characterSize=.00318f;d.report.color=ColorOf("baf1e1");
            d.report.text="FIELD UNIT    /    06-118";
            d.files=Group("Writs",new V(-.477f,.81f,.51f),desk);
            for(int i=0;i<9;i++)
                Box("Receipts",V.up*(.003f*i),new V(.273f,.003f,.331f),i%3==0?paper:linen,false,d.files).localEulerAngles=V.up*R(-11,11);
            d.bag=Group("Canvas field bag",new V(-.91f,.98f,.49f),desk);
            Box("Leather",V.down*.039f,new V(.19f,.3f,.42f),oak,false,d.bag);
            Box("Flap",new V(-.1f,.038f,0),new V(.022f,.138f,.41f),teak,false,d.bag);
            Box("Catch",new V(-.117f,-.018f,0),new V(.02f,.05f,.054f),brass,false,d.bag);
            Rod("Strap",new V(0,.16f,-.09f),new V(0,.16f,.09f),.026f,oak,d.bag);
            foreach(int s in new[]{-1,1})Rod("Tab",new V(0,.16f,s*.09f),new V(0,.107f,s*.09f),.026f,oak,d.bag);
            d.frame=Group("Family keepsake",new V(.436f,.95f,.701f),desk);
            d.frame.localEulerAngles=V.up*26;
            Box("Walnut",new V(0,-.009f,.028f),new V(.354f,.313f,.037f),teak,false,d.frame);
            Box("Paper",new V(0,-.009f,.006f),new V(.327f,.284f,.007f),linen,false,d.frame);
            var stamp=Group("Print date",new V(.017f,-.122f,-.001f),d.frame).gameObject.AddComponent<TextMesh>();
            stamp.fontSize=45;stamp.characterSize=.0021f;stamp.color=ColorOf("774530");stamp.text="SVAY CHRUM   2001";
            d.frame=Part("Family photograph",V.up*.011f,new V(.302f,.2265f,1),Mat("Print stock","fff7ee",.16f),PrimitiveType.Quad,false,d.frame);
            Drum("Base",new V(.83f,.809f,.859f),.234f,.043f,copper,desk);
            Rod("Reading lamp",new V(.83f,.82f,.859f),new V(.83f,1.37f,.859f),.024f,copper,desk);
            Ball("Emerald glass",new V(.83f,1.38f,.81f),new V(.39f,.156f,.201f),Mat("Jade lamp","165344",.78f),desk);
            Lamp(new V(.756f,1.28f,.744f),"ffcc85",1.39f,1.43f,desk);
            Lamp(new V(.012f,1.02f,.5f),"72caff",.51f,.84f,desk);
        }
    }
}
