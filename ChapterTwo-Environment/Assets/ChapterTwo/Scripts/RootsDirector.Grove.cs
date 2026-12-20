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
            villageMats.AddRange(props.AllMaterials);
            chain=pendant.parent;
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
            BuildTreeRootPot(axis);
            RegisterManagedLights(glade);
            foreach(var lamp in glade.GetComponentsInChildren<Light>(true))
                if(lamp.range<2)lamp.renderMode=LightRenderMode.ForcePixel;
        }

        Transform treePot;

        // Half-buried cracked antique Khmer clay pot from Bopha's diary (ក្អមដីបុរាណ)
        // placed along the moonlit root approach to reward investigating around the giant tree.
        void BuildTreeRootPot(V axis)
        {
            if(treePot)Destroy(treePot.gameObject);
            V right=V.Cross(V.up,axis);
            // Position along the approach from the glade toward the eastern root fork (~13.5m before the necklace)
            V potPos=jewel.position-axis*12.5f-right*4.2f;
            potPos.y=SiteLayout.HillHeight(potPos.x,potPos.z)+.01f;
            treePot=new GameObject("Buried Khmer Clay Pot").transform;
            treePot.SetParent(glade,true);
            treePot.position=potPos;
            treePot.rotation=Quaternion.LookRotation(axis,V.up);

            Material ClayMat(Color c,float gloss)
            {
                var m=new Material(Shader.Find("Standard")){color=c};
                m.SetFloat("_Glossiness",gloss);
                villageMats.Add(m);
                return m;
            }
            var clay=ClayMat(new Color(.34f,.21f,.14f),.18f);
            var darkClay=ClayMat(new Color(.18f,.11f,.08f),.10f);
            var soil=ClayMat(new Color(.14f,.10f,.07f),.05f);
            var silk=ClayMat(new Color(.76f,.68f,.54f),.12f);

            // Disturbed earth mound where Bopha dug up the buried pot
            var mound=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mound.name="DisturbedSoil";
            mound.GetComponent<Collider>().enabled=false;
            mound.transform.SetParent(treePot,false);
            mound.transform.localPosition=new V(0f,.02f,0f);
            mound.transform.localScale=new V(.76f,.15f,.68f);
            mound.GetComponent<Renderer>().sharedMaterial=soil;

            // Half-buried tilted antique clay jar (open and empty)
            var body=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name="ClayPotBody";
            body.GetComponent<Collider>().enabled=false;
            body.transform.SetParent(treePot,false);
            body.transform.localPosition=new V(0f,.14f,0f);
            body.transform.localEulerAngles=new V(18f,24f,-14f);
            body.transform.localScale=new V(.34f,.30f,.34f);
            body.GetComponent<Renderer>().sharedMaterial=clay;

            var neck=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            neck.name="ClayPotRim";
            neck.GetComponent<Collider>().enabled=false;
            neck.transform.SetParent(body.transform,false);
            neck.transform.localPosition=new V(0f,.46f,0f);
            neck.transform.localScale=new V(.62f,.22f,.62f);
            neck.GetComponent<Renderer>().sharedMaterial=clay;

            var hollow=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hollow.name="ClayPotInterior";
            hollow.GetComponent<Collider>().enabled=false;
            hollow.transform.SetParent(body.transform,false);
            hollow.transform.localPosition=new V(0f,.54f,0f);
            hollow.transform.localScale=new V(.48f,.08f,.48f);
            hollow.GetComponent<Renderer>().sharedMaterial=darkClay;

            // Cast-aside cracked clay lid resting in the dirt beside the pot
            var potLid=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            potLid.name="ClayPotLid";
            potLid.GetComponent<Collider>().enabled=false;
            potLid.transform.SetParent(treePot,false);
            potLid.transform.localPosition=new V(.28f,.06f,-.16f);
            potLid.transform.localEulerAngles=new V(12f,38f,16f);
            potLid.transform.localScale=new V(.22f,.025f,.22f);
            potLid.GetComponent<Renderer>().sharedMaterial=clay;

            // Torn strip of Bopha's bridal silk snagged near the roots pointing toward the necklace
            var ribbon=GameObject.CreatePrimitive(PrimitiveType.Cube);
            ribbon.name="TornBridalSilk";
            ribbon.GetComponent<Collider>().enabled=false;
            ribbon.transform.SetParent(treePot,false);
            ribbon.transform.localPosition=new V(.16f,.055f,.28f);
            ribbon.transform.localEulerAngles=new V(6f,32f,-4f);
            ribbon.transform.localScale=new V(.07f,.008f,.34f);
            ribbon.GetComponent<Renderer>().sharedMaterial=silk;

            // Subtle moonlit glint over the disturbed pot so it catches the eye while investigating the giant tree
            var glint=Practical(potPos+V.up*.55f,new Color(.76f,.88f,1f),.72f,3.6f);
            glint.transform.SetParent(treePot,true);
            glint.renderMode=LightRenderMode.ForcePixel;

            foreach(var r in treePot.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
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
                beads[i].localPosition=Link(Mathf.PI+Mathf.Lerp(-1.49f,1.49f,i/13f));
            pendant.localPosition=new V(0,-.107f-.019f*taut,0);
        }
    }
}
