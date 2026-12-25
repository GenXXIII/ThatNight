using System.Collections;
using System.Collections.Generic;
using ThatNight.ChapterOne;
using UnityEngine;
using V=UnityEngine.Vector3;
using Mode=ThatNight.ChapterTwo.Ch2AnimMode;
using Mood=ThatNight.ChapterTwo.Ch2Emotion;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        bool inCar;
        Transform wheelInView;
        float wheelRelease;
        static V RoadPoint(float x,float z)=>new V(x,SiteLayout.HillHeight(x,z)+.035f,z);
        static V Trailhead=>RoadPoint(47.96f,-147.68f);

        IEnumerator HighwayDrive()
        {
            Show(office,false);Show(road,false);Show(yard,false);
            cast.HideAllOfficeCast();cast.SetHeldProps(false,false,false);
            Show(cast.AuntMother.transform,false);
            Show(sedan,true);
            ApplyZonePerformance(PerfZone.Highway);
            foreach(var source in sedan.GetComponentsInChildren<Light>(true))source.enabled=true;

            var strip=new GameObject("Cambodian countryside highway set").transform;
            var mats=new List<Material>();
            Material MakeRoadMat(Color c,float gloss=0.18f,float emit=0f,string tex=null,float repeatX=1f,float repeatY=1f)
            {
                var m=new Material(Shader.Find("Standard")){color=c};
                m.SetFloat("_Glossiness",gloss);
                if(tex!=null)
                {
                    var t=Resources.Load<Texture2D>("ChapterTwo/Textures/"+tex);
                    if(t){m.mainTexture=t;m.mainTextureScale=new Vector2(repeatX,repeatY);}
                }
                if(emit>0f){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*emit);}
                mats.Add(m);
                return m;
            }
            Transform Part(string name,V pos,V scale,Material mat,PrimitiveType prim=PrimitiveType.Cube,Transform parent=null)
            {
                var go=GameObject.CreatePrimitive(prim);
                go.name=name;
                var col=go.GetComponent<Collider>();
                if(col)Destroy(col);
                go.transform.SetParent(parent?parent:strip,false);
                go.transform.localPosition=pos;
                go.transform.localScale=scale;
                var mr=go.GetComponent<Renderer>();
                mr.sharedMaterial=mat;
                mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                return go.transform;
            }

            V origin=new(4400f,0f,0f);
            strip.position=origin;

            // Authentic Cambodian countryside materials: worn highway asphalt, red laterite verge, flooded paddies, rice greens & golden stalks
            var asphalt=MakeRoadMat(new Color(.24f,.25f,.27f),.28f,0f,"Road_AsphaltHighway",2f,44f);
            var shoulder=MakeRoadMat(new Color(.42f,.24f,.15f),.08f,0f,"Road_RedLateriteDirt",2f,46f);
            var meadow=MakeRoadMat(new Color(.15f,.24f,.10f),.06f);
            var stripe=MakeRoadMat(new Color(.88f,.84f,.72f),.14f);
            var redMarker=MakeRoadMat(new Color(.76f,.16f,.12f),.18f);
            var poleMat=MakeRoadMat(new Color(.20f,.16f,.13f),.10f);
            var wireMat=MakeRoadMat(new Color(.08f,.08f,.09f),.2f);
            var lampMat=MakeRoadMat(new Color(1f,.78f,.44f),.4f,2.6f);
            var water=MakeRoadMat(new Color(.22f,.36f,.38f),.88f);
            var riceLush=MakeRoadMat(new Color(.24f,.48f,.14f),.14f,.06f);
            var riceGold=MakeRoadMat(new Color(.56f,.62f,.18f),.12f,.09f);
            var riceDeep=MakeRoadMat(new Color(.17f,.38f,.12f),.12f,.04f);
            var bundSoil=MakeRoadMat(new Color(.33f,.26f,.14f),.08f);
            var bundGrass=MakeRoadMat(new Color(.20f,.34f,.12f),.06f);
            var thatchRoof=MakeRoadMat(new Color(.38f,.30f,.18f),.06f);

            // Broad countryside floor + elevated Cambodian national highway embankment
            Part("Countryside plain",new V(0f,-.16f,130f),new V(320f,.12f,340f),meadow);
            Part("Road embankment L",new V(-6.4f,-.05f,130f),new V(5.2f,.14f,320f),shoulder);
            Part("Road embankment R",new V(6.4f,-.05f,130f),new V(5.2f,.14f,320f),shoulder);
            Part("Highway asphalt",new V(0f,-.01f,130f),new V(8.0f,.06f,320f),asphalt);
            Part("Edge line L",new V(-3.55f,.022f,130f),new V(.12f,.008f,310f),stripe);
            Part("Edge line R",new V(3.55f,.022f,130f),new V(.12f,.008f,310f),stripe);
            for(int i=0;i<40;i++)
                Part("Center dash",new V(0f,.023f,-12f+i*7.6f),new V(.14f,.008f,3.3f),stripe);

            // Cambodian red-and-white roadside kilometer / reflector bollards along both verges
            for(int i=0;i<18;i++)
            {
                float kz=-6f+i*16f;
                foreach(int s in new[]{-1,1})
                {
                    Part("Bollard base",new V(s*4.55f,.24f,kz),new V(.14f,.48f,.14f),stripe);
                    Part("Bollard cap",new V(s*4.55f,.52f,kz),new V(.145f,.14f,.145f),redMarker);
                }
            }

            // Locate real Chapter 1 sculpted jungle trees, shrubs & Cambodian stilt house template from scene
            Transform treeTpl=null,shrubTpl=null;
            if(road)
            {
                treeTpl=road.Find("Orchard");
                shrubTpl=road.Find("Hibiscus");
            }
            if(!treeTpl && office)
                foreach(var tr in office.GetComponentsInChildren<Transform>(true))
                    if(tr.name=="Street mango"||tr.name=="Street canopy"){treeTpl=tr;break;}
            var house=road?road.Find("Family house"):null;

            var ridgeHillMat=ChapterTwoRealisticNature.CreateGroundMaterial("HighwayRidge_Realistic",isMountainRidge:true);
            mats.Add(ridgeHillMat);
            ChapterTwoRealisticNature.TryGetSharedTreeAsset(treeTpl,out var sharedTreeMesh,out var sharedBarkMat,out var sharedLeafMat);

            // Unified ONE single tree asset (scaled big/small to minimize CPU overhead across entire game!)
            void SpawnUnifiedHighwayTree(V pos,float scaleXZ,float scaleY,float yaw)
            {
                if(!sharedTreeMesh || !sharedBarkMat || !sharedLeafMat)return;
                var tGo=new GameObject("Countryside tree");
                tGo.transform.SetParent(strip,false);
                tGo.transform.localPosition=pos;
                tGo.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
                tGo.transform.localScale=new V(scaleXZ,scaleY,scaleXZ);
                tGo.AddComponent<MeshFilter>().sharedMesh=sharedTreeMesh;
                var mr=tGo.AddComponent<MeshRenderer>();
                mr.sharedMaterials=new[]{sharedBarkMat,sharedLeafMat};
                mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            var rng=new System.Random(20064);
            float NextR(float lo,float hi)=>lo+(hi-lo)*(float)rng.NextDouble();

            // Wooden rural power poles with sagging lines & occasional warm roadside village lamps
            for(int i=0;i<15;i++)
            {
                float z=-10f+i*19.5f;
                Part("Power pole",new V(5.35f,3.4f,z),new V(.17f,6.8f,.17f),poleMat);
                Part("Crossbar",new V(5.35f,6.25f,z),new V(1.35f,.09f,.09f),poleMat);
                if(i<14)
                {
                    Part("Power line A",new V(4.85f,6.18f,z+9.75f),new V(.025f,.025f,19.5f),wireMat);
                    Part("Power line B",new V(5.85f,6.18f,z+9.75f),new V(.025f,.025f,19.5f),wireMat);
                }
                if(i%3==1)
                {
                    Part("Lamp arm",new V(4.55f,5.95f,z),new V(1.55f,.08f,.08f),poleMat);
                    Part("Lamp shade",new V(3.85f,5.84f,z),new V(.32f,.10f,.24f),lampMat);
                    if(i>=1 && i<=11)
                    {
                        var pl=new GameObject("Roadside lamp glow").AddComponent<Light>();
                        pl.transform.SetParent(strip,false);
                        pl.transform.localPosition=new V(3.85f,5.4f,z);
                        pl.type=LightType.Point;
                        pl.color=new Color(1f,.75f,.42f);
                        pl.intensity=2.2f;
                        pl.range=19f;
                    }
                }
            }

            // Vast scenic Cambodian rice paddies (flooded mirrors, lush emerald & golden stalks, earthen bunds),
            // stilt-house homesteads with warm glowing windows, tall sugar palms & tropical tree groves on BOTH sides!
            for(int side=-1;side<=1;side+=2)
            {
                // Longitudinal outer irrigation canal/ditch along the road edge
                Part("Roadside ditch water",new V(side*9.6f,-.07f,130f),new V(2.4f,.04f,310f),water);
                Part("Roadside grass verge",new V(side*11.4f,.06f,130f),new V(1.3f,.26f,310f),bundGrass);

                for(int i=0;i<11;i++)
                {
                    float z=i*26f-4f;
                    Material cropMat=(i+((side>0)?1:0))%3==0?riceGold:((i%2==0)?riceLush:riceDeep);

                    // Two depth tiers of rice paddies (near field & distant field) for rich Cambodian rural scale
                    Part("Near flooded paddy",new V(side*36f,-.02f,z),new V(47f,.03f,25.2f),water);
                    Part("Far flooded paddy",new V(side*92f,-.02f,z+4f),new V(62f,.03f,25.4f),water);

                    // Raised earthen paddy bunds (ភ្លឺស្រែ) separating each plot
                    Part("Cross bund",new V(side*62f,.14f,z-12.8f),new V(106f,.36f,.85f),bundSoil);
                    Part("Cross bund grass",new V(side*62f,.31f,z-12.8f),new V(106f,.06f,.68f),bundGrass);
                    Part("Mid divide bund",new V(side*60f,.14f,z),new V(.90f,.36f,26f),bundSoil);

                    // Lush planted rice rows emerging from the shimmering flooded paddy water (batched for 60 FPS)
                    int rows=8;
                    for(int r=0;r<rows;r++)
                    {
                        float rz=z-10.8f+r*3.08f;
                        float h=.28f+.14f*Mathf.Sin(r*2.9f+i*1.7f);
                        Part("Rice plot near",new V(side*36f,h*.5f,rz),new V(45.5f,h,1.65f),cropMat);
                        if(r%2==0)
                            Part("Rice plot far",new V(side*92f,h*.45f,rz+4f),new V(60f,h*.9f,2.6f),(i%2==0)?riceGold:riceLush);
                    }

                    // Unified countryside trees rising along the earthen paddy bunds (varied tall & compact scales!)
                    SpawnUnifiedHighwayTree(new V(side*NextR(14.5f,26f),0f,z-12.8f+NextR(-.6f,.6f)),NextR(.36f,.54f),NextR(.44f,.68f),NextR(0f,360f));
                    if(i%2==0)
                        SpawnUnifiedHighwayTree(new V(side*NextR(34f,58f),0f,z-12.8f+NextR(-.8f,.8f)),NextR(.44f,.66f),NextR(.52f,.78f),NextR(0f,360f));

                    // Cozy Cambodian wooden stilt houses nestled on raised earthen homesteads with orchard trees & glowing windows!
                    bool buildHomestead=(i+(side>0?1:0))%2==0;
                    if(buildHomestead && house)
                    {
                        bool nearRoad=(i%4==0);
                        float hx=side*(nearRoad?20.5f:44f+NextR(-6f,8f));
                        float hz=z+NextR(-4f,4f);
                        Part("Homestead earthen mound",new V(hx,.14f,hz),new V(18f,.44f,17f),shoulder);
                        var home=Instantiate(house,strip);
                        home.name="Countryside stilt house";
                        home.localPosition=new V(hx,.32f,hz);
                        home.localRotation=Quaternion.Euler(0f,side*90f+NextR(-14f,14f),0f);
                        float hScale=NextR(.64f,.76f);
                        home.localScale=V.one*hScale;
                        foreach(var c in home.GetComponentsInChildren<Collider>(true))Destroy(c);

                        // Warm amber evening light glowing inside the stilt house windows
                        Part("Warm window glow",new V(hx-side*5.2f*hScale,3.5f*hScale+.32f,hz+1.8f*hScale),
                            new V(.08f,.78f,1.15f),lampMat);
                        // Small rustic rice-granary / thatch shelter beside the homestead
                        Part("Rice shelter roof",new V(hx+side*6.2f,2.35f,hz-4.8f),new V(3.6f,.22f,2.9f),thatchRoof);
                        Part("Shelter post A",new V(hx+side*4.8f,1.15f,hz-3.7f),new V(.14f,2.3f,.14f),poleMat);
                        Part("Shelter post B",new V(hx+side*7.6f,1.15f,hz-3.7f),new V(.14f,2.3f,.14f),poleMat);

                        // Tropical shade trees framing the stilt house yard (mango / jungle trees)
                        if(treeTpl)
                        {
                            for(int t=0;t<3;t++)
                            {
                                var clone=Instantiate(treeTpl.gameObject,strip);
                                clone.SetActive(true);
                                clone.transform.localPosition=new V(hx+NextR(-8.5f,8.5f),.12f,hz+(t==0?-7.5f:(t==1?7.2f:NextR(-3f,4f))));
                                clone.transform.localRotation=Quaternion.Euler(0f,NextR(0f,360f),0f);
                                clone.transform.localScale=treeTpl.localScale*NextR(.85f,1.35f);
                                foreach(var c in clone.GetComponentsInChildren<Collider>(true))Destroy(c);
                            }
                        }
                    }

                    // Natural roadside tropical trees & hibiscus undergrowth along the highway edge
                    if(treeTpl && (i%2==1 || side<0))
                    {
                        var rTree=Instantiate(treeTpl.gameObject,strip);
                        rTree.SetActive(true);
                        rTree.transform.localPosition=new V(side*NextR(11.8f,15.5f),-.05f,z+NextR(-6f,6f));
                        rTree.transform.localRotation=Quaternion.Euler(0f,NextR(0f,360f),0f);
                        rTree.transform.localScale=treeTpl.localScale*NextR(.78f,1.18f);
                        foreach(var c in rTree.GetComponentsInChildren<Collider>(true))Destroy(c);
                    }
                    if(shrubTpl)
                    {
                        for(int b=0;b<2;b++)
                        {
                            var bush=Instantiate(shrubTpl.gameObject,strip);
                            bush.SetActive(true);
                            bush.transform.localPosition=new V(side*NextR(10.8f,13.5f),.08f,z-8f+b*13f+NextR(-2f,2f));
                            bush.transform.localRotation=Quaternion.Euler(0f,NextR(0f,360f),0f);
                            bush.transform.localScale=shrubTpl.localScale*NextR(.9f,1.5f);
                        }
                    }
                }
            }

            // Keep the horizon closed with sculpted realistic ridged mountain foothills (zero smooth cartoon spheres!).
            Part("Distant highway",new V(0,-.015f,367),new V(8,.06f,158),asphalt);
            Part("Distant fields",new V(0,-.16f,379),new V(320,.12f,160),meadow);
            var farHillMesh=ChapterTwoRealisticNature.BuildHighwayRidgeStripMesh(360f,90f,36f,64,16,301);
            var farHillGo=new GameObject("Distant mountain ridge");
            farHillGo.transform.SetParent(strip,false);
            farHillGo.transform.localPosition=new V(0f,0f,342f);
            farHillGo.AddComponent<MeshFilter>().sharedMesh=farHillMesh;
            farHillGo.AddComponent<MeshRenderer>().sharedMaterial=ridgeHillMat;
            foreach(int side in new[]{-1,1})
            {
                var sideHillMesh=ChapterTwoRealisticNature.BuildHighwayRidgeStripMesh(70f,340f,24f,14,56,side<0?407:509);
                var sideHillGo=new GameObject(side<0?"West foothills":"East foothills");
                sideHillGo.transform.SetParent(strip,false);
                sideHillGo.transform.localPosition=new V(side*124f,0f,140f);
                sideHillGo.AddComponent<MeshFilter>().sharedMesh=sideHillMesh;
                sideHillGo.AddComponent<MeshRenderer>().sharedMaterial=ridgeHillMat;
            }
            foreach(var mr in strip.GetComponentsInChildren<MeshRenderer>(true))
            {
                var ms=mr.sharedMaterials;
                if(ms!=null && ms.Length>=2 && sharedBarkMat && sharedLeafMat && ms[0] && ms[0].name.ToLowerInvariant().Contains("bark"))
                {
                    ms[0]=sharedBarkMat;
                    ms[1]=sharedLeafMat;
                    mr.sharedMaterials=ms;
                }
            }
            OptimizeHierarchy(strip,keepLargeShadows:false);
            CombineStaticGroup(strip);

            var charm=sedan.Find("Charm");
            var steering=sedan.Find("Steering");
            var wheels=System.Array.FindAll(sedan.GetComponentsInChildren<Transform>(),t=>t.name=="Wheel");
            Show(man.transform,false);

            void PlaceCar(float z,float time,float day)
            {
                SetDay(day);
                float steer=Mathf.Sin(time*.85f)*2.1f+Mathf.Sin(time*1.67f)*.5f;
                float ripple=Mathf.Sin(z*.78f)*.004f;
                sedan.position=origin+new V(1.55f,.022f+ripple,z);
                sedan.rotation=Quaternion.Euler(Mathf.Cos(z*.65f)*.18f,steer*.07f,0f);
                foreach(var wheel in wheels)wheel.localEulerAngles=V.right*(z*Mathf.Rad2Deg/.33f);
                steering.localEulerAngles=new V(-17f,0f,-steer*2.4f);
                charm.localEulerAngles=V.right*(-4f+Mathf.Sin(time*6.2f)*4.0f);
            }

            try
            {
                cam.SetGrade(.06f,.03f,1.12f);
                RenderSettings.fogDensity=.014f;
                sound.PlayCarHighwayAmbience(.38f);
                sound.PlayMysteryScore(.15f);
                void Travel(float seconds) => PlaceCar(8+seconds*(220/15.85f),seconds,
                    Mathf.Lerp(.58f,.31f,Ease(seconds/15.85f)));
                allowGlance=false;
                Show(man.transform,true);
                Travel(0);
                Place(man,sedan.TransformPoint(-.374f,0,-.3f),0,Mode.CarDriving);
                yield return Shot("26F_HighwayExterior",4.65f,t=>{
                    Travel(t*4.65f);
                    man.transform.SetPositionAndRotation(sedan.TransformPoint(-.374f,0,-.3f),sedan.rotation);
                    fade=1-Ramp(t,0,.16f);
                    Look(sedan.TransformPoint(-3.45f+.85f*t,1.65f+.45f*t,-6.6f),
                         sedan.TransformPoint(0,.87f,1.3f),30);
                });
                Show(man.transform,false);
                allowGlance=true;
                wheelInView=steering;wheelRelease=0;
                yield return Shot("26G_DriverCabin",6.5f,t=>{
                    Travel(4.65f+t*6.5f);
                    fade=0;
                    var eye=sedan.TransformPoint(-.374f,1.234f,-.258f);
                    float glanceRoad=Ramp(t,.26f,.34f)*(1-Ramp(t,.42f,.52f));
                    V aim=sedan.forward*12f+sedan.right*(glanceRoad*2.12f)-V.up*(1.83f-.63f*glanceRoad);
                    Look(eye,eye+aim,19.8f,0,.0025f);
                });
                wheelInView=null;
                allowGlance=false;
                yield return Shot("26H_Overhead",4.7f,t=>{
                    Travel(11.15f+t*4.7f);
                    V roof=sedan.position+V.up*1.4f;
                    float pull=Ramp(t,0,.91f);
                    V eye=roof+V.Lerp(new V(0,9,-5.7f),new V(0,24,-10),pull);
                    Look(eye,roof+V.forward*(.72f+1.45f*pull),Mathf.Lerp(27,23,pull));
                    fade=Ramp(t,.85f,1);
                });
            }
            finally
            {
                story.ClearCinematicSubtitle();
                skip=false;
                wheelInView=null;
                if(strip)Destroy(strip.gameObject);
                foreach(var m in mats)if(m)Destroy(m);
            }
        }

        // Keep unlit glass visible without changing materials shared with earlier scenes.
        // Always keep the Cambodian Spirit House Save Shrine lantern & candle glow lit so players can spot it!
        void Blackout(Transform root)
        {
            bool village=root==yard;
            Transform shrineRoot=village?root.Find("Cambodian Spirit House Save Shrine"):null;
            foreach(var source in root.GetComponentsInChildren<Light>(true))
            {
                if(shrineRoot && source.transform.IsChildOf(shrineRoot))continue;
                V p=source.transform.position;
                if(village && (p.z>=52 || p.x<=-26))continue;
                if(source.type!=LightType.Directional)source.enabled=false;
            }
            var block=new MaterialPropertyBlock();
            var materials=new List<Material>();
            foreach(var part in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(shrineRoot && part.transform.IsChildOf(shrineRoot))continue;
                if(village && (part.bounds.min.z>=52 || part.bounds.max.x<=-26))continue;
                part.GetSharedMaterials(materials);
                foreach(var mat in materials)
                {
                    if(!mat||!mat.HasProperty("_EmissionColor")||mat.GetColor("_EmissionColor").maxColorComponent<=0)continue;
                    part.GetPropertyBlock(block);
                    block.SetColor("_EmissionColor",Color.black);
                    part.SetPropertyBlock(block);
                    break;
                }
            }
        }

        void DressHillRoad()
        {
            if(!yard || yard.Find("Wooded hill road"))return;
            var parts=yard.GetComponentsInChildren<Transform>(true);
            // Use the forest's shared meshes, without copying the giant trees' colliders.
            var tree=System.Array.Find(parts,t=>t.name=="Deep Forest Jungle Tree");
            var fern=System.Array.Find(parts,t=>t.name=="Verge fern");
            var sala=System.Array.Find(parts,t=>t.name=="Wayside sala");
            if(!tree||!fern)return;
            var bank=new GameObject("Wooded hill road").transform;
            bank.SetParent(yard,false);
            var rng=new System.Random(4021);
            float Range(float min,float max)=>Mathf.Lerp(min,max,(float)rng.NextDouble());
            void Plant(Transform source,Vector2 p,float scale)
            {
                bool trunk=source==tree;
                if(p.y>-24 || SiteLayout.DistanceToHillRoad(p)<(trunk?5.8f:4.75f))return;
                if(sala && Vector2.Distance(p,new Vector2(sala.position.x,sala.position.z))<6)return;
                var plant=new GameObject(trunk?"Hill tree":"Hill fern");
                plant.layer=source.gameObject.layer;
                plant.transform.SetParent(bank,false);
                plant.transform.SetPositionAndRotation(RoadPoint(p.x,p.y)-V.up*(trunk?.32f:.14f),
                    Quaternion.Euler(0,Range(0,360),0));
                plant.transform.localScale=new V(scale,scale*Range(.83f,1.18f),scale);
                plant.AddComponent<MeshFilter>().sharedMesh=source.GetComponent<MeshFilter>().sharedMesh;
                var renderer=plant.AddComponent<MeshRenderer>();
                renderer.sharedMaterials=source.GetComponent<Renderer>().sharedMaterials;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
                if(!trunk)return;
                var bark=plant.AddComponent<CapsuleCollider>();
                bark.radius=.86f;
                bark.height=9;
                bark.center=V.up*4;
            }
            for(int side=-1;side<=1;side+=2)
            for(float t=Range(.002f,.021f);t<.85f;t+=Range(.025f,.046f))
            {
                Vector2 center=SiteLayout.RoadCenter(t);
                Vector2 along=(SiteLayout.RoadCenter(t+.01f)-SiteLayout.RoadCenter(t-.01f)).normalized;
                Vector2 outward=new Vector2(along.y,-along.x)*side;
                Plant(tree,center+outward*Range(6.4f,9.6f),Range(.43f,.74f));
                Plant(fern,center+outward*Range(5,6.5f)+along*Range(-2,2),Range(.48f,1.06f));
                Plant(fern,center+outward*Range(5.4f,7.4f)+along*Range(-2,2),Range(.53f,1.2f));
            }
        }

        IEnumerator HillRoad()
        {
            bool jumped=skip;
            atVillage=true;skip=false;fade=1;
            story.ClearCinematicSubtitle();sound.SilenceAll();effects.Stop();
            cast.HideAllOfficeCast();cast.SetHeldProps(false,false,false);
            Show(cast.AuntMother.transform,false);Show(man.transform,false);
            Show(office,false);Show(road,false);Show(yard,true);
            DressHillRoad();
            ApplyZonePerformance(PerfZone.VillageRoad);
            SetWoodlandNight();
            foreach(var cell in yard.GetComponentsInChildren<ForestDetailCell>(true))
                cell.SetVisible(Trailhead);
            Show(sedan,true);
            // Clear any prior Blackout emission overrides and keep headlights & cabin gauges bright while driving up the wedding road.
            foreach(var mr in sedan.GetComponentsInChildren<MeshRenderer>(true))
                mr.SetPropertyBlock(null);
            foreach(var lt in sedan.GetComponentsInChildren<Light>(true))
            {
                lt.enabled=true;
                if(lt.type==LightType.Spot)
                {
                    lt.intensity=3.4f;
                    lt.range=55f;
                    lt.spotAngle=58f;
                    lt.innerSpotAngle=30f;
                    lt.renderMode=LightRenderMode.ForcePixel;
                }
            }
            var charm=sedan.Find("Charm");
            var steering=sedan.Find("Steering");
            var wheels=System.Array.FindAll(sedan.GetComponentsInChildren<Transform>(),t=>t.name=="Wheel");
            void Braking(float t)
            {
                float distance=16.2f*t*(2-t);
                float progress=distance/16.2f;
                float load=Ease(t*3)*(1-Ease((t-.84f)*6.25f));
                sedan.position=RoadPoint(48.54f+.96f*Ease(progress),-164.2f+distance);
                sedan.rotation=Quaternion.Euler(.87f*load,20.37f*progress*(1-progress),0);
                foreach(var wheel in wheels)wheel.localEulerAngles=V.right*(distance*Mathf.Rad2Deg/.33f);
                steering.localEulerAngles=new V(-17,0,-18*Mathf.Sin(progress*2*Mathf.PI));
                charm.localEulerAngles=V.right*(-13*load+Mathf.Sin(t*18)*4);
                var eye=sedan.TransformPoint(-.374f,1.234f,-.258f+.036f*load);
                Look(eye,eye+sedan.forward*8+V.down*(1.22f+.12f*load),19.8f,0,.0045f*(1-t));
                fade=1-Ease(t*3);
            }
            if(!jumped)
            {
                allowGlance=true;
                wheelInView=steering;wheelRelease=0;
                sound.PlayCarDirtStop(.67f);
                yield return Shot("27_Windscreen",4.25f,Braking);
                if(skip){jumped=true;skip=false;}
            }
            Braking(1);
            sound.PlayWeddingEerieWind(.23f);
            surface=Surface.Dirt;
            if(!jumped)
            {
                // Mouse & WASD only — no E button prompt
                inCar=true;
                Cursor.lockState=CursorLockMode.Locked;
                Cursor.visible=false;
                V angles=view.transform.eulerAngles;
                float yaw=Mathf.DeltaAngle(0,angles.y),pitch=Mathf.DeltaAngle(0,angles.x),time=0;
                bool moveCleared=false;
                taskHint="Mouse   Look around       Left-Click or WASD   Step out";
                while(true)
                {
                    time+=Time.deltaTime;
                    if(Input.GetKeyDown(KeyCode.Escape))
                    {
                        Cursor.lockState=CursorLockMode.None;
                        Cursor.visible=true;
                    }
                    else if(Input.GetMouseButtonDown(0)&&Cursor.lockState!=CursorLockMode.Locked)
                    {
                        Cursor.lockState=CursorLockMode.Locked;
                        Cursor.visible=false;
                        yield return null;
                        continue;
                    }
                    if(Cursor.lockState==CursorLockMode.Locked)
                    {
                        yaw=Mathf.Clamp(yaw+Input.GetAxisRaw("Mouse X")*2.4f,-73,73);
                        pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*2.4f,-16,29);
                    }
                    charm.localEulerAngles=V.right*(Mathf.Sin(time*8+18)*4*Mathf.Exp(-time*2.3f));
                    view.transform.rotation=Quaternion.Euler(pitch,yaw,0);
                    if(review)
                    {
                        yield return new WaitForEndOfFrame();
                        cam.CaptureFrameNow("28_Parked",true);
                        break;
                    }
                    float moveMag=Mathf.Abs(Input.GetAxisRaw("Horizontal"))+Mathf.Abs(Input.GetAxisRaw("Vertical"));
                    if(moveMag<=.05f)moveCleared=true;
                    bool stepKey=Input.GetKeyDown(KeyCode.Space)||
                                 (Cursor.lockState==CursorLockMode.Locked&&Input.GetMouseButtonDown(0));
                    bool stepMove=moveMag>.1f&&(moveCleared?time>.12f:time>.45f);
                    if(stepKey||stepMove)break;
                    yield return null;
                }
                inCar=false;taskHint=null;
                sound.PlayCarDoorExit(.68f);
                V exitStart=view.transform.position;
                yield return Shot("29_Door",.9f,t=>{
                    wheelRelease=Ramp(t,0,.68f);
                    view.transform.position=exitStart+sedan.TransformVector(-.17f*Ease(t),.028f*Mathf.Sin(t*Mathf.PI),.053f*Ease(t));
                    view.transform.rotation=Quaternion.Euler(pitch+6*t,Mathf.Lerp(yaw,-64,Ease(t)),0);
                    fade=Ease(t);
                });
                if(!review)yield return new WaitForSeconds(.22f);
            }
            // Turn off all car headlights, cabin lamps, and dashboard glow once the player walks out of the car.
            Blackout(sedan);
            wheelInView=null;
            skip=false;
            Physics.SyncTransforms();
            fade=(jumped||review)?0f:1f;
        }
    }
}
