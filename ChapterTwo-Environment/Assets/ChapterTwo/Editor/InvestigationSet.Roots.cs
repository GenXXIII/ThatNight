using UnityEngine;
using V=UnityEngine.Vector3;
namespace ThatNight.ChapterTwo.Editor
{
    public static partial class InvestigationSet
    {
        static void Lotus(Transform parent,float size)
        {
            var t=Group("Eight petal pendant",V.zero,parent);
            t.localScale=V.one*size;
            for(int i=0;i<8;i++)
            {
                var q=Quaternion.Euler(0,45*i,0);
                Ball("Petal",q*V.forward*.53f,new V(.31f,.25f,.82f),brass,t).localRotation=q;
            }
            Ball("Ruby cabochon",V.up*.16f,new V(.65f,.43f,.65f),Mat("Garnet","ce1921",.7f,.18f,null,1,.31f),t);
        }
        static void TreeClues()
        {
            d.leaves=new Transform[56];
            for(int i=0;i<d.leaves.Length;i++)
                d.leaves[i]=Ball("Leaf",new V(R(7,13),.023f,R(.2f,4)),new V(.087f,.013f,.19f),i%2==0?green:teak);

            // Detailed Golden Khmer Necklace (ខ្សែកមាស) resting by the Giant Tree roots
            V mark=new V(10,.052f,2.55f);
            d.jewel=Group("The necklace",mark,group);
            const int links=44;
            for(int i=0;i<links;i++)
            {
                float a0=i*(Mathf.PI*2f/links);
                float a1=(i+1)*(Mathf.PI*2f/links);
                // Natural teardrop necklace curve draped on the forest floor
                V Pt(float a)=>new V(Mathf.Sin(a)*0.072f, 0.006f+Mathf.Cos(a)*0.003f, Mathf.Cos(a)*0.105f);
                V p0=Pt(a0),p1=Pt(a1);
                Rod("Gold chain",p0,p1,.0055f,brass,d.jewel);
                if(i%2==0)Ball("Gold bead",p0,V.one*.009f,brass,d.jewel);
            }
            // Ornate Khmer lotus ruby pendant at the front tip of the necklace
            Lotus(Group("Necklace pendant",new V(0,.008f,-.112f),d.jewel),.026f);
            // Clasp at back
            Ball("Clasp",new V(0,.008f,.105f),new V(.015f,.010f,.015f),brass,d.jewel);

            d.cover=Group("Loose leaves and earth",mark,group);
            Ball("Earth mound",new V(0,-.038f,.055f),new V(.28f,.10f,.20f),soil,d.cover);
            for(int i=0;i<14;i++)Ball("Clod",new V(R(-.09f,.09f),R(-.005f,.018f),R(-.04f,.09f)),V.one*R(.012f,.038f),soil,d.cover);

            // Subtle moonlit glint over the golden necklace so the player clearly sees it by the Giant Tree!
            Lamp(mark+new V(.18f,.36f,-.28f),"ffcf78",.92f,1.65f);
            Lamp(mark+new V(-1.3f,2.1f,1.0f),"76acff",2.0f,6.0f);
            Lamp(mark+new V(1.2f,1.9f,-.40f),"fff0cd",1.5f,4.2f);
        }
    }
}
