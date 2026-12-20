using UnityEngine;
using V=UnityEngine.Vector3;
namespace ThatNight.ChapterTwo.Editor
{
    public static partial class InvestigationSet
    {
        static void TreeClues()
        {
            // DressGrove places Bopha's original Chapter One necklace at this anchor.
            V mark=new V(10,.052f,2.55f);
            d.jewel=Group("The necklace",mark,group);
            Lamp(mark+new V(.18f,.36f,-.28f),"ffcf78",.92f,1.65f);
            Lamp(mark+new V(-1.3f,2.1f,1.0f),"76acff",2.0f,6.0f);
            Lamp(mark+new V(1.2f,1.9f,-.40f),"fff0cd",1.5f,4.2f);
        }
    }
}
