using ThatNight.ChapterOne;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        // Use the imported Chapter One map in place. The axis runs from the
        // nightmare's stopping point through the open bay between its roots.
        V GroveAxis=>V.ProjectOnPlane(worldTree.position-ChapterOneDirector.SacredTreeGhostPos,V.up).normalized;
        static V DreamTrail(int index)
        {
            Vector2 point=ChapterOneDirector.ForestNightmareTrail[index];
            return new V(point.x,SiteLayout.HillHeight(point.x,point.y),point.y);
        }

        void DressGrove()
        {
            var existingChain=jewel?jewel.Find("HeroAntiqueNecklace"):null;
            if(existingChain)
            {
                chain=existingChain;
                pendant=chain.Find("GoldPendant") ?? (chain.childCount>0?chain.GetChild(0):chain);
                chainRest=chain.rotation;
                for(int i=0;i<beads.Length;i++)beads[i]=chain.Find("ChainLink_"+i);
                strand=chain.GetComponent<LineRenderer>();
                if(strand && pendant)DrapeChain(0);
                managedLights.RemoveAll(x=>x.light && x.light.transform.IsChildOf(glade));
                return;
            }

            // The low eastern fork touches the soil 36 m beyond the original
            // ghost mark. Move only the evidence, leaving the water and tree intact.
            V axis=GroveAxis;
            V mark=ChapterOneDirector.SacredTreeGhostPos+axis*34.5f+V.Cross(V.up,axis)*15.8f;
            mark.y=SiteLayout.HillHeight(mark.x,mark.z)+.009f;
            glade.position+=mark-jewel.position;
            // Older authored scenes still contain the covered lotus prop.
            Show(cover,false);
            if(leaves!=null)foreach(var leaf in leaves)Show(leaf,false);
            foreach(Transform old in jewel)Show(old,false);

            // This is the same factory called when Bopha runs into the forest.
            var props=new ThatNight.ChapterOne.Cinematic.CinematicPropFactory();
            pendant=props.AttachHeroAntiqueNecklace(jewel);
            var gold=Resources.Load<Shader>("ChapterTwo/AntiqueGold");
            if(gold)props.AntiqueGold.shader=props.BrightGold.shader=gold;
            if(Application.isPlaying)villageMats.AddRange(props.AllMaterials);
            chain=pendant.parent;
            chain.name="HeroAntiqueNecklace";
            pendant.name="GoldPendant";
            chain.localPosition=V.zero;
            chain.rotation=Quaternion.LookRotation(V.up,Quaternion.AngleAxis(-23,V.up)*axis);
            chainRest=chain.rotation;
            for(int i=0;i<beads.Length;i++)beads[i]=chain.Find("ChainLink_"+i);

            // Connect the collarbone beads with a fine thread on the exposed back half.
            strand=chain.gameObject.AddComponent<LineRenderer>();
            strand.useWorldSpace=false;
            strand.generateLightingData=true;
            strand.loop=true;
            strand.positionCount=56;
            strand.widthMultiplier=.0026f;
            strand.sharedMaterial=props.AntiqueGold;
            DrapeChain(0);
            managedLights.RemoveAll(x=>x.light && x.light.transform.IsChildOf(glade));
            // The flashlight is the only local key at the roots. Old clue lights
            // flood the ground and can displace the spot from the forward lighting pass.
            foreach(var lamp in glade.GetComponentsInChildren<Light>(true))lamp.enabled=false;
        }

        Transform chain,pendant;
        Quaternion chainRest;
        LineRenderer strand;
        readonly Transform[] beads=new Transform[14];

        void DrapeChain(float taut)
        {
            V Link(float a)
            {
                float s=Mathf.Sin(a),c=Mathf.Cos(a);
                float slack=1-taut;
                return new V(s*(.028f+slack*(.054f+.011f*Mathf.Sin(3*a)))+.021f*slack*s*s,
                    .105f*c+.019f*c*taut,slack*.0016f*Mathf.Sin(5*a));
            }
            for(int i=0;i<strand.positionCount;i++)
                strand.SetPosition(i,Link(2*Mathf.PI*i/strand.positionCount));
            for(int i=0;i<beads.Length;i++)
                if(beads[i])beads[i].localPosition=Link(Mathf.PI+Mathf.Lerp(-1.49f,1.49f,i/13f));
            if(pendant)pendant.localPosition=new V(0,-.107f-.019f*taut,0);
        }
    }
}
