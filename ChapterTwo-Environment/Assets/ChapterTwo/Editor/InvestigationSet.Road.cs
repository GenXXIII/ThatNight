using UnityEngine;
using V=UnityEngine.Vector3;
namespace ThatNight.ChapterTwo.Editor
{
    public static partial class InvestigationSet
    {
        static void Roof(Transform f,float w,float length,float height,Material tile)
        {
            float run=w*.5f+.67f;
            foreach(int side in new[]{-1,1})
            {
                var slab=Box("Pitch",new V(side*run*.5f,height+run*.25f,0),new V(run*1.122f,.175f,length+1.56f),tile,false,f);
                slab.localEulerAngles=V.forward*(-side*26.565f);
                foreach(int end in new[]{1,-1})
                    Rod("Bargeboard",new V(0,height+run*.5f,end*(length/2+.78f)),new V(side*run,height,end*(length/2+.78f)),.155f,teak,f);
            }
            Box("Ridge",new V(0,height+run*.5f,0),new V(.21f,.22f,length+1.75f),tile,false,f);
        }
        // A tiny daylight set for the 2001 family print.
        static void Road()
        {
            Box("Lawn",new V(21,-.21f,12),new V(67,.4f,80),soil);
            V centre=RootsDirector.CanalPoint(12);
            var h=Object.Instantiate(Load<GameObject>(Shared+"Prefabs/House.prefab"),group).transform;
            h.name="Family house";
            h.localPosition=centre+V.right*16;
            h.localRotation=Quaternion.Euler(0,87,0);
            h.localScale=V.one*.74f;
            foreach(var c in h.GetComponentsInChildren<MonoBehaviour>(true))if(c)Object.DestroyImmediate(c);
            foreach(var l in h.GetComponentsInChildren<Light>(true))l.enabled=false;
            foreach(var c in h.GetComponentsInChildren<Collider>(true))c.enabled=false;
            for(int i=-4;i<=4;i++)
            {
                plants.SpawnRealisticTree(group,"Orchard",centre+new V(27,0,3*i),R(6,10),i*52,false);
                if(i!=0)plants.SpawnShrub(group,"Hibiscus",centre+new V(8.8f,0,i*1.64f),.82f,i*17);
            }
        }
    }
}
