using ThatNight.ChapterOne;
using UnityEngine;
using V=UnityEngine.Vector3;
using static ThatNight.ChapterTwo.VillageMotorbike;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        bool inForest,interviewing,discovered,calledOut;
        Transform ledger,shrinePlantedIncenseRoot;
        V WoodLine=>RoadPoint(-14,35);
        ForestDetailCell[] cells;
        V lastCellEye;
        V ForestStart=>DreamTrail(5);
        V Bank=>DreamTrail(7);
        Texture2D openIcon,grabIcon;

        static float SampleTerrainOnly(float x,float z)
        {
            float mh=SiteLayout.HillHeight(x,z);
            var hits=Physics.RaycastAll(new V(x,mh+12f,z),V.down,28f,~0,QueryTriggerInteraction.Ignore);
            float best=mh;
            bool found=false;
            for(int i=0;i<hits.Length;i++)
            {
                var tr=hits[i].transform;
                if(tr && tr.name.StartsWith("Terrain Region Chunk") && (!found || hits[i].point.y>best))
                {
                    best=hits[i].point.y;
                    found=true;
                }
            }
            return best;
        }

        static void ComputeSpiritHousePose(out V origin,out Quaternion rot)
        {
            // Tuck the slim single-pillar Spirit House snugly against the right-side roadside fence (lat = +3.36m,
            // with the continuous fence right behind it at lat = +4.05m) so the road stays wide and natural!
            const float u=0.325f;
            var c=SiteLayout.RoadCenter(u);
            var tan=(SiteLayout.RoadCenter(u+.01f)-SiteLayout.RoadCenter(u-.01f)).normalized;
            var right=new Vector2(tan.y,-tan.x);
            var p2=c+right*3.36f;
            origin=new V(p2.x,SampleTerrainOnly(p2.x,p2.y),p2.y);
            float roadYaw=Mathf.Atan2(tan.x,tan.y)*Mathf.Rad2Deg;
            rot=Quaternion.Euler(0f,roadYaw,0f);
        }

        Transform Memorial(Transform sala)
        {
            ComputeSpiritHousePose(out V origin,out Quaternion rot);
            var existingShrine=yard?yard.Find("Cambodian Spirit House Save Shrine"):null;
            if(existingShrine)
            {
                if(existingShrine.Find("SpiritHouse_V6"))
                {
                    existingShrine.SetPositionAndRotation(origin,rot);
                    // Ensure runtime Blackout never left the save shrine dark or dimmed
                    foreach(var lt in existingShrine.GetComponentsInChildren<Light>(true))
                    {
                        if(!lt)continue;
                        lt.enabled=true;
                        lt.renderMode=LightRenderMode.ForcePixel;
                    }
                    foreach(var mr in existingShrine.GetComponentsInChildren<MeshRenderer>(true))
                        if(mr)mr.SetPropertyBlock(null);
                    shrinePlantedIncenseRoot=existingShrine.Find("Rong Preah Phum/PlantedIncenseSticks");
                    var existingAnchor=existingShrine.Find("Rong Preah Phum/SpiritHouseSaveAnchor");
                    if(existingAnchor)return existingAnchor;
                }
                existingShrine.gameObject.SetActive(false);
                existingShrine.name="Cambodian Spirit House Save Shrine_Old";
                SafeDestroy(existingShrine.gameObject);
            }
            // Hide legacy wayside shelter AND hide any duplicate spirit house near the wedding house so the
            // grand Khmer Spirit House (រានព្រះភូមិ) belongs uniquely to this iconic Save Place!
            if(sala)
            {
                for(int i=0;i<sala.childCount;i++)
                    sala.GetChild(i).gameObject.SetActive(false);
            }
            if(yard)
            {
                foreach(var tr in yard.GetComponentsInChildren<Transform>(true))
                    if(tr && tr.name.ToLowerInvariant().Contains("spirit house"))
                        tr.gameObject.SetActive(false);
            }

            // AUTHENTIC RURAL CAMBODIAN SPIRIT HOUSE SAVE SHRINE (រានព្រះភូមិ)
            // Compact single-pillar roadside shrine tucked cleanly against the fence at chest height (~1.2m altar deck)
            // so the player can clearly see the offerings and comfortably plant 3 lit incense sticks (ធូប ៣ សរសៃ)!
            var root=Node(yard,"Cambodian Spirit House Save Shrine",origin);
            root.rotation=rot;
            Node(root,"SpiritHouse_V6",V.zero);

            Material Mat(Color c,float gloss=0.14f,float metal=0f,string matName=null)
            {
                var m=new Material(Shader.Find("Standard")){color=c};
                if(!string.IsNullOrEmpty(matName))m.name=matName;
                m.SetFloat("_Glossiness",gloss);
                m.SetFloat("_Metallic",metal);
                if(Application.isPlaying)villageMats.Add(m);
                return m;
            }
            var stone      = Mat(new Color(.26f,.24f,.23f),.14f,0f,"ShrineStone");
            var darkStone  = Mat(new Color(.18f,.17f,.17f),.18f,0f,"ShrineStoneDark");
            var agedWood   = Mat(new Color(.17f,.12f,.09f),.20f,0f,"ShrineAgedWood");
            var deckWood   = Mat(new Color(.23f,.16f,.115f),.22f,0f,"ShrineDeckWood");
            var roofTile   = Mat(new Color(.28f,.15f,.12f),.24f,0f,"ShrineRoofTile");
            var ridgeTile  = Mat(new Color(.21f,.11f,.09f),.20f,0f,"ShrineRidgeTile");
            var goldTrim   = Mat(new Color(.78f,.58f,.22f),.54f,.72f,"ShrineGoldTrim");
            var shrineInner= Mat(new Color(.18f,.10f,.05f),.10f,0f,"ShrineAgedWoodInner");
            shrineInner.EnableKeyword("_EMISSION");
            shrineInner.SetColor("_EmissionColor",new Color(.20f,.09f,.025f));
            var brassBowl  = Mat(new Color(.56f,.42f,.20f),.50f,.68f,"ShrineBrassBowl");
            var ashMat     = Mat(new Color(.34f,.32f,.30f),.04f,0f,"ShrineAsh");
            var porcelain  = Mat(new Color(.88f,.86f,.82f),.55f,0f,"ShrinePorcelain");
            var pinkCandle = Mat(new Color(.78f,.24f,.34f),.30f,0f,"ShrineCandle");
            var lotusPink  = Mat(new Color(.88f,.62f,.68f),.20f,0f,"ShrineLotusPink");
            var lotusLeaf  = Mat(new Color(.18f,.34f,.15f),.18f,0f,"ShrineLotusLeaf");

            // Local -X faces the red dirt road! Orient shrine front smoothly toward the approaching player (-X)!
            var shrine=Node(root,"Rong Preah Phum",V.zero);
            shrine.localRotation=Quaternion.Euler(0f,90f,0f); // Local -Z faces the red dirt road!

            // 1. Slim Grounded Pedestal Pillar planted directly into the roadside soil (no wide concrete slab!)
            Box(shrine,new V(0f,-.26f,0f),new V(.42f,.72f,.42f),darkStone);          // Compact buried stone footing (y=-0.62..+0.10)
            Box(shrine,new V(0f,.14f,0f),new V(.32f,.07f,.32f),goldTrim);            // Slim gilded lotus base collar
            Box(shrine,new V(0f,.62f,0f),new V(.20f,.94f,.20f),agedWood);            // Sturdy dark hardwood post
            // Decorative carved capital collar + 4 angled Khmer support brackets under the offering deck
            Box(shrine,new V(0f,1.11f,0f),new V(.34f,.08f,.34f),goldTrim);
            for(int b=0;b<4;b++)
            {
                float a=b*90f*Mathf.Deg2Rad;
                var br=Box(shrine,new V(Mathf.Cos(a)*.23f,1.02f,Mathf.Sin(a)*.23f),new V(.072f,.29f,.072f),agedWood);
                br.localEulerAngles=new V(Mathf.Sin(a)*40f,0f,-Mathf.Cos(a)*40f);
            }

            // 3. Carved Hardwood Offering Deck (1.16m x 1.16m at y=1.18m chest height) with Miniature Perimeter Rail
            Box(shrine,new V(0f,1.18f,0f),new V(1.16f,.09f,1.16f),deckWood);
            Box(shrine,new V(0f,1.23f,0f),new V(1.06f,.02f,1.06f),agedWood);
            // Delicate raised perimeter wooden rail + miniature corner posts around the offering terrace
            float ry=1.34f,re=.53f;
            foreach(int s in new[]{-1,1})
            {
                Box(shrine,new V(0f,ry,s*re),new V(1.08f,.030f,.030f),agedWood);
                Box(shrine,new V(s*re,ry,0f),new V(.030f,.030f,1.08f),agedWood);
                foreach(int s2 in new[]{-1,1})
                    Box(shrine,new V(s*re,1.285f,s2*re),new V(.040f,.12f,.040f),agedWood);
            }
            // Mid-rail miniature spindles
            for(int m=-2;m<=2;m++)
            {
                if(m==0)continue;
                Box(shrine,new V(m*.19f,1.285f,.53f),new V(.025f,.105f,.025f),agedWood);
                Box(shrine,new V(.53f,1.285f,m*.19f),new V(.025f,.105f,.025f),agedWood);
                Box(shrine,new V(-.53f,1.285f,m*.19f),new V(.025f,.105f,.025f),agedWood);
            }

            // 4. High-Detail Miniature Khmer Spirit House Chamber (sits back slightly to leave front offering altar!)
            var house=Node(shrine,"Spirit House Sanctuary",new V(0f,1.24f,.10f));
            // Leave a recessed opening in the front wall for the sanctuary lamp.
            Box(house,new V(0,.32f,.10f),new V(.70f,.64f,.38f),agedWood);
            Box(house,new V(0,.28f,-.095f),new V(.25f,.38f,.01f),shrineInner);
            foreach(int side in new[]{-1,1})
            {
                Box(house,new V(side*.2375f,.32f,-.19f),new V(.225f,.64f,.20f),agedWood);
                Box(house,new V(side*.1425f,.28f,-.298f),new V(.035f,.38f,.02f),goldTrim);
            }
            Box(house,new V(0,.045f,-.19f),new V(.25f,.09f,.20f),agedWood);
            Box(house,new V(0,.555f,-.19f),new V(.25f,.17f,.20f),agedWood);
            Box(house,new V(0,.075f,-.298f),new V(.32f,.03f,.02f),goldTrim);
            Box(house,new V(0,.485f,-.298f),new V(.32f,.03f,.02f),goldTrim);

            // Soft warm sanctuary lantern hanging under the front eave: gentle ForcePixel amber glow
            // so players spot the Save Shrine in the dark without flooding the surrounding hillside.
            var amber=Mat(new Color(.94f,.62f,.24f),.30f);
            amber.EnableKeyword("_EMISSION");
            amber.SetColor("_EmissionColor",new Color(2.05f,1.02f,.24f));
            RoundPart(house,"Lamp hanger",new V(0,.542f,-.405f),.012f,.276f,brassBowl);
            RoundPart(house,"Lamp cap",new V(0,.405f,-.405f),.112f,.021f,goldTrim);
            RoundPart(house,"Lamp glass",new V(0,.332f,-.405f),.084f,.125f,amber);
            RoundPart(house,"Lamp base",new V(0,.26f,-.405f),.098f,.02f,brassBowl);
            var lamp=Node(house,"Sanctuary light",new V(0,.33f,-.46f)).gameObject.AddComponent<Light>();
            lamp.type=LightType.Point;
            lamp.color=new Color(1f,.64f,.26f);
            lamp.intensity=1.45f;
            lamp.range=6.2f;
            lamp.renderMode=LightRenderMode.ForcePixel;
            lamp.shadows=LightShadows.None;

            // Vertical timber paneling ribs & gilded corner pilasters
            foreach(int px in new[]{-1,1})
            foreach(int pz in new[]{-1,1})
            {
                Box(house,new V(px*.345f,.32f,pz*.285f),new V(.062f,.66f,.062f),deckWood);
                Box(house,new V(px*.345f,.62f,pz*.285f),new V(.078f,.045f,.078f),goldTrim);
            }
            for(int p=-2;p<=2;p++)
                Box(house,new V(p*.12f,.32f,.292f),new V(.024f,.58f,.016f),deckWood);

            // Miniature golden Khmer arch pediment above the doorway
            var archL=Box(house,new V(-.09f,.52f,-.306f),new V(.20f,.034f,.028f),goldTrim);
            archL.localEulerAngles=new V(0f,0f,28f);
            var archR=Box(house,new V(.09f,.52f,-.306f),new V(.20f,.034f,.028f),goldTrim);
            archR.localEulerAngles=new V(0f,0f,-28f);

            // 5. Multi-Tiered Sculpted Khmer Clay-Tile Roof with Ribbed Tiles & Curved Chofa Horns (ជហ្វា)!
            foreach(int side in new[]{-1,1})
            {
                var lowPitch=Box(house,new V(0f,.78f,side*.24f),new V(1.06f,.065f,.58f),roofTile);
                lowPitch.localEulerAngles=new V(side*30f,0f,0f);
                for(int r=-6;r<=6;r++)
                {
                    var rib=Box(house,new V(r*.078f,.81f,side*.25f),new V(.026f,.030f,.56f),ridgeTile);
                    rib.localEulerAngles=new V(side*30f,0f,0f);
                }
                var hiPitch=Box(house,new V(0f,1.04f,side*.12f),new V(.94f,.055f,.34f),ridgeTile);
                hiPitch.localEulerAngles=new V(side*42f,0f,0f);
            }
            foreach(int gx in new[]{-1,1})
            {
                Box(house,new V(gx*.44f,.86f,0f),new V(.045f,.30f,.52f),agedWood);
                Box(house,new V(gx*.455f,.94f,0f),new V(.038f,.22f,.30f),goldTrim);
                var chofa=Box(house,new V(gx*.48f,1.24f,0f),new V(.045f,.28f,.045f),goldTrim);
                chofa.localEulerAngles=new V(0f,0f,-gx*24f);
            }
            Box(house,new V(0f,1.15f,0f),new V(.98f,.075f,.095f),ridgeTile);
            Box(house,new V(0f,1.195f,0f),new V(.96f,.032f,.052f),goldTrim);

            // 6. Iconic Khmer Offerings on the Front Altar Ledge (at reachable chest height!)
            // Center bronze incense bowl filled with ash; fresh 3 lit sticks are planted when saving!
            var pot=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pot.name="IncenseBowl";
            pot.GetComponent<Collider>().enabled=false;
            pot.transform.SetParent(shrine,false);
            pot.transform.localPosition=new V(0f,1.29f,-.34f);
            pot.transform.localScale=new V(.155f,.052f,.155f);
            pot.GetComponent<Renderer>().sharedMaterial=brassBowl;
            var ash=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ash.name="IncenseAsh";
            ash.GetComponent<Collider>().enabled=false;
            ash.transform.SetParent(shrine,false);
            ash.transform.localPosition=new V(0f,1.338f,-.34f);
            ash.transform.localScale=new V(.132f,.008f,.132f);
            ash.GetComponent<Renderer>().sharedMaterial=ashMat;
            shrinePlantedIncenseRoot=Node(shrine,"PlantedIncenseSticks",new V(0f,1.34f,-.34f));
            // Lit ceremonial candles with soft warm flames flank the incense bowl.
            var flameMat=Mat(new Color(1f,.82f,.42f),.1f);
            flameMat.EnableKeyword("_EMISSION");
            flameMat.SetColor("_EmissionColor",new Color(2.35f,1.28f,.32f));
            foreach(int side in new[]{-1,1})
            {
                var holder=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                holder.GetComponent<Collider>().enabled=false;
                holder.transform.SetParent(shrine,false);
                holder.transform.localPosition=new V(side*.19f,1.265f,-.36f);
                holder.transform.localScale=new V(.055f,.022f,.055f);
                holder.GetComponent<Renderer>().sharedMaterial=brassBowl;

                var candle=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                candle.name="CeremonialCandle";
                candle.GetComponent<Collider>().enabled=false;
                candle.transform.SetParent(shrine,false);
                candle.transform.localPosition=new V(side*.19f,1.35f,-.36f);
                candle.transform.localScale=new V(.028f,.085f,.028f);
                candle.GetComponent<Renderer>().sharedMaterial=pinkCandle;

                var flame=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                flame.name="CandleFlame";
                flame.GetComponent<Collider>().enabled=false;
                flame.transform.SetParent(shrine,false);
                flame.transform.localPosition=new V(side*.19f,1.452f,-.36f);
                flame.transform.localScale=new V(.022f,.042f,.022f);
                flame.GetComponent<Renderer>().sharedMaterial=flameMat;

                // Twin small white porcelain tea/water offering cups outside the candles
                var cup=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cup.name="OfferingCup";
                cup.GetComponent<Collider>().enabled=false;
                cup.transform.SetParent(shrine,false);
                cup.transform.localPosition=new V(side*.35f,1.285f,-.35f);
                cup.transform.localScale=new V(.072f,.045f,.072f);
                cup.GetComponent<Renderer>().sharedMaterial=porcelain;
            }

            // Sculpted pink lotus blossom offering on a green lotus leaf pad
            var leaf=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            leaf.GetComponent<Collider>().enabled=false;
            leaf.transform.SetParent(shrine,false);
            leaf.transform.localPosition=new V(-.36f,1.252f,-.15f);
            leaf.transform.localScale=new V(.15f,.008f,.15f);
            leaf.GetComponent<Renderer>().sharedMaterial=lotusLeaf;
            for(int p=0;p<6;p++)
            {
                float a=p*60f*Mathf.Deg2Rad;
                var petal=Box(shrine,new V(-.36f+Mathf.Cos(a)*.032f,1.285f,-.15f+Mathf.Sin(a)*.032f),new V(.032f,.052f,.015f),lotusPink);
                petal.localEulerAngles=new V(26f,-p*60f,0f);
            }

            // Anchor returned as `ledger` right at the front offering altar so Focus.Save & Map pin target the Spirit House!
            var altarAnchor=Node(shrine,"SpiritHouseSaveAnchor",new V(0f,1.34f,-.34f));

            foreach(var r in root.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;

            return altarAnchor;
        }

        void SetupTrail()
        {
            DressGrove();
            // Only the imported tree rig gets this dimmer night balance.
            foreach(var lamp in yard.GetComponentsInChildren<Light>(true))
            {
                if(lamp.name=="Sacred Tree Moonbeam Overhead")lamp.intensity=.34f;
                if(lamp.name=="Sacred Glade Ghost Moonpool")lamp.intensity=.24f;
            }
            var sala=System.Array.Find(yard.GetComponentsInChildren<Transform>(true),t=>t.name=="Wayside sala");
            ledger=Memorial(sala);
            cells=yard.GetComponentsInChildren<ForestDetailCell>(true);
            lastCellEye=Trailhead;
            inForest=false;
            GroundHillRoadProps();
            BuildRoadsideFenceColliders();
        }

        // Replace both tangled legacy roadside fences (Chapter 1's sparse Batch 0091 chord fence and
        // Chapter 2's partial Split bamboo/Fence rail) with ONE clean, continuous, curve-hugging
        // dark-hardwood roadside fence along BOTH sides of the hill road (t=0.06..0.87), snapping every
        // post strictly to 'Terrain Region Chunk' with solid waist-height colliders (FenceCol_V6).
        void BuildRoadsideFenceColliders()
        {
            if(!yard)return;

            // 1. Grab the authentic Dark hardwood material from Batch 0091, then hide BOTH old overlapping
            //    legacy fence sets so zero tangled double-rails or buried chords remain!
            Material fenceWoodMat=null;
            var legacyFenceBatch=yard.Find("09 RENDER BATCHES - generated performance geometry/Batch 0091 - Dark hardwood");
            if(legacyFenceBatch)
            {
                var mr=legacyFenceBatch.GetComponent<MeshRenderer>();
                if(mr)fenceWoodMat=mr.sharedMaterial;
                legacyFenceBatch.gameObject.SetActive(false);
            }
            var powerLine=yard.Find("Investigation layout/Power line to the hill");
            if(powerLine)
            {
                for(int i=0;i<powerLine.childCount;i++)
                {
                    var ch=powerLine.GetChild(i);
                    if(ch.name=="Split bamboo" || ch.name=="Fence rail" || ch.name=="Fence barrier")
                        ch.gameObject.SetActive(false);
                }
            }

            // 2. Keep the Spirit House collider strictly around its slim central pedestal post so the chest-high
            //    altar anchor (Focus.Save) and front incense-planting stance are 100% unobstructed!
            var shrineObj=yard.Find("Cambodian Spirit House Save Shrine");
            if(shrineObj)
            {
                var sbc=shrineObj.GetComponent<BoxCollider>();
                if(!sbc)sbc=shrineObj.gameObject.AddComponent<BoxCollider>();
                sbc.center=new V(0f,.48f,0f);
                sbc.size=new V(.52f,1.00f,.52f);
            }

            var existing=yard.Find("RoadsideFenceColliders");
            if(existing)
            {
                if(existing.Find("FenceCol_V7"))return;
                existing.gameObject.SetActive(false);
                existing.name="RoadsideFenceColliders_Old";
                SafeDestroy(existing.gameObject);
            }
            var root=Node(yard,"RoadsideFenceColliders",V.zero);
            Node(root,"FenceCol_V7",V.zero);

            static V VergePoint(float t,float lateral)
            {
                var c=SiteLayout.RoadCenter(t);
                var tangent=(SiteLayout.RoadCenter(t+.01f)-SiteLayout.RoadCenter(t-.01f)).normalized;
                c+=new Vector2(tangent.y,-tangent.x)*lateral;
                return new V(c.x,SampleTerrainOnly(c.x,c.y),c.y);
            }

            // Waist-to-chest barrier height (ground - 1.00m to ground + 1.20m):
            // Impossible to step over (stepOffset = 0.35m, no jump), yet safely below eye height (1.62m)
            // so standing at the fence never triggers camera/hand obstruction or blocks sightlines!
            void SpanBarrier(string name,V a,V b,float thickness=.78f,float height=2.20f)
            {
                V diff=b-a;
                V flat=V.ProjectOnPlane(diff,V.up);
                float len=flat.magnitude;
                if(len<.05f)return;
                var go=new GameObject(name);
                go.transform.SetParent(root,false);
                go.transform.position=(a+b)*.5f+V.up*.10f;
                go.transform.rotation=Quaternion.LookRotation(flat.normalized,V.up);
                var bc=go.AddComponent<BoxCollider>();
                bc.size=new V(thickness,height,len+.52f);
            }

            if(!fenceWoodMat)
            {
                fenceWoodMat=new Material(Shader.Find("Standard")){name="RoadsideTimberWood",color=new Color(.17f,.12f,.085f)};
                fenceWoodMat.SetFloat("_Glossiness",.16f);
                if(Application.isPlaying)villageMats.Add(fenceWoodMat);
            }

            var fenceVisuals=Node(root,"RoadsideTimberFence",V.zero);
            void PlacePost(V groundPt)
            {
                var post=GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name="TimberFencePost";
                SafeDestroy(post.GetComponent<Collider>());
                post.transform.SetParent(fenceVisuals,false);
                // Sunk 0.44m into the ground up to 1.04m above ground -> zero floating posts on any slope!
                post.transform.position=groundPt+V.up*.30f;
                post.transform.localScale=new V(.115f,1.48f,.115f);
                var pr=post.GetComponent<Renderer>();
                pr.sharedMaterial=fenceWoodMat;
                pr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            void PlaceRailsAndCollider(string colName,V a,V b)
            {
                SpanBarrier(colName,a,b);
                V diff=b-a;
                float len=diff.magnitude;
                if(len<.05f)return;
                V mid=(a+b)*.5f;
                float midBump=Mathf.Max(0f,SampleTerrainOnly(mid.x,mid.z)-mid.y);
                Quaternion rot=Quaternion.LookRotation(diff.normalized,V.up);
                foreach(float h in new[]{.44f,.82f})
                {
                    var rail=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    rail.name="TimberFenceRail";
                    SafeDestroy(rail.GetComponent<Collider>());
                    rail.transform.SetParent(fenceVisuals,false);
                    rail.transform.SetPositionAndRotation(mid+V.up*(h+midBump*.55f),rot);
                    rail.transform.localScale=new V(.068f,.072f,len+.06f);
                    var rr=rail.GetComponent<Renderer>();
                    rr.sharedMaterial=fenceWoodMat;
                    rr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }

            // 3. Bottom approach road flanks (from southern road start t=0.00 up to fence start t=0.060)
            const float fenceStartT=0.060f;
            const float fenceEndT=0.870f;
            const float fenceLat=4.05f;
            const int fenceSegments=44;
            for(int side=-1;side<=1;side+=2)
            {
                V p0=VergePoint(0.00f,side*fenceLat);
                V p1=VergePoint(0.03f,side*fenceLat);
                V p2=VergePoint(fenceStartT,side*fenceLat);
                SpanBarrier("RoadFlankCol",p0,p1);
                SpanBarrier("RoadFlankCol",p1,p2);
            }

            // 4. ONE continuous, curve-following, terrain-grounded solid timber fence along BOTH sides
            //    of the entire hill road — running seamlessly behind the Spirit House (which sits cleanly
            //    in front at lat=+2.55m) with ZERO gaps, ZERO overlaps, and ZERO hillside detours!
            for(int side=-1;side<=1;side+=2)
            {
                V prev=VergePoint(fenceStartT,side*fenceLat);
                PlacePost(prev);
                for(int i=1;i<=fenceSegments;i++)
                {
                    float t=Mathf.Lerp(fenceStartT,fenceEndT,i/(float)fenceSegments);
                    V curr=VergePoint(t,side*fenceLat);
                    PlacePost(curr);
                    PlaceRailsAndCollider("RoadFenceCol",prev,curr);
                    prev=curr;
                }
            }

            // 5. Connect the top end of the right-side road fence cleanly to the right police barricade corner
            //    and solidify outer police tape perimeters.
            float y0=SiteLayout.HillElevation-.12f;
            V rightRoadEnd=VergePoint(fenceEndT,fenceLat);
            SpanBarrier("RightTopCornerJoin",rightRoadEnd,new V(18.5f,y0,-15.5f),.78f,2.20f);

            SpanBarrier("PoliceFenceLFront",new V(-18.5f,y0,-15.5f),new V(-4.35f,y0,-15.5f),.68f,2.20f);
            SpanBarrier("PoliceFenceRFront",new V(4.35f,y0,-15.5f),new V(18.5f,y0,-15.5f),.68f,2.20f);
            SpanBarrier("PoliceFenceLSide",new V(-18.5f,y0,-15.5f),new V(-18.5f,y0,-3.0f),.68f,2.20f);
            SpanBarrier("PoliceFenceRSide",new V(18.5f,y0,-15.5f),new V(18.5f,y0,-3.0f),.68f,2.20f);
            foreach(var tr in yard.GetComponentsInChildren<Transform>(true))
            {
                if(tr && tr.name=="Police barricade" && !tr.GetComponent<BoxCollider>())
                {
                    var bc=tr.gameObject.AddComponent<BoxCollider>();
                    bc.center=new V(0f,.65f,0f);
                    bc.size=new V(2.08f,1.30f,.55f);
                }
            }
        }

        // Fix floating roadside boulders and overly bright pole bases on the Hill Road (runtime + scene safe)
        void GroundHillRoadProps()
        {
            if(!yard)return;
            foreach(var tr in yard.GetComponentsInChildren<Transform>(true))
            {
                if(!tr)continue;
                string n=tr.name;
                if(n=="Painted foot")
                {
                    // Sink limewash base cleanly into sloped bank and soften harsh white glow
                    V p=tr.position;
                    float h=SiteLayout.HillHeight(p.x,p.z);
                    tr.position=new V(p.x,h+.38f,p.z);
                    var mr=tr.GetComponent<Renderer>();
                    if(mr && mr.sharedMaterial)
                    {
                        var mat=new Material(mr.sharedMaterial){name="GroundedPaintedFoot",color=new Color(.52f,.49f,.43f)};
                        mat.SetFloat("_Glossiness",.08f);
                        if(Application.isPlaying)villageMats.Add(mat);
                        mr.sharedMaterial=mat;
                    }
                }
                else if(n=="Timber pole")
                {
                    V p=tr.position;
                    float h=SiteLayout.HillHeight(p.x,p.z);
                    tr.position=new V(p.x,h+2.68f,p.z);
                }
                else if(n.Contains("Rock")||n.Contains("Boulder")||n.Contains("Stone"))
                {
                    V p=tr.position;
                    if(p.z<-18f && p.z>-168f && p.x>12f && p.x<75f)
                    {
                        float h=SiteLayout.HillHeight(p.x,p.z);
                        if(p.y>h+0.12f)
                            tr.position=new V(p.x,h-0.22f,p.z);
                    }
                }
            }
        }

        // Same moon, fog and ambient light from the car to the forest. Only the
        // clearing around the sacred tree opens up to a longer sightline.
        void SetWoodlandNight()
        {
            SetDay(0);
            grade.forestMist=.13f;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.fogMode=FogMode.Exponential;
            RenderSettings.reflectionIntensity=.05f;
            sun.transform.rotation=Quaternion.Euler(22,211,0);
            sun.color=new Color(.62f,.84f,.99f);
            SetWoodlandDepth(1,0);
        }

        void SetWoodlandDepth(float woods,float clearing)
        {
            // Balanced eerie moonlit horror darkness: darker and moodier while keeping silhouettes and rooms readable.
            RenderSettings.ambientSkyColor=new Color(.078f,.118f,.162f)*Mathf.Lerp(1f,1.42f,woods);
            RenderSettings.ambientEquatorColor=new Color(.048f,.068f,.095f)*Mathf.Lerp(1f,1.42f,woods);
            RenderSettings.ambientGroundColor=new Color(.024f,.032f,.045f)*Mathf.Lerp(1f,1.42f,woods);
            RenderSettings.fogDensity=Mathf.Lerp(Mathf.Lerp(.0016f,.0042f,clearing),.026f,woods);
            sun.intensity=Mathf.Lerp(.14f,.19f,woods);
            RenderSettings.fogColor=Color.Lerp(new Color(.038f,.065f,.098f),new Color(.052f,.084f,.122f),woods);
            cam.SetGrade(.19f,-.10f,1.36f);
        }

        void UpdateForest(V p)
        {
            bool nowInForest=p.z>45f || p.x<-26f;
            if(nowInForest!=inForest)
            {
                inForest=nowInForest;
                ApplyZonePerformance(inForest?PerfZone.DeepForest:PerfZone.VillageRoad);
                if(!inForest)SetWoodlandNight();
                sound.SetDreadDrone(inForest?.22f:.13f);
            }
            if(cells!=null && (lastCellEye-p).sqrMagnitude>64f)
            {
                foreach(var cell in cells)cell.SetVisible(p);
                lastCellEye=p;
            }
            float range=V.Distance(p,jewel.position);
            if(inForest)
            {
                float distance=V.Distance(p,worldTree.position);
                float woods=Ramp(distance,335,420);
                view.farClipPlane=Mathf.Lerp(490f,160f,woods);
                SetWoodlandDepth(woods,Ramp(distance,305,340));
            }
            if(!sawTree && (range<62f || (worldTree && V.Distance(p,worldTree.position)<115f))) sawTree=true;
            if(!sawJewel && range<10f) sawJewel=true;
            if(!calledOut && range<10.5f && !story.IsPlaying)
            {
                calledOut=true;
                Say("Clue_Wait");
            }
        }

        void SkipToGiantTree()
        {
            V dest=jewel.position-GroveAxis*3.34f;
            dest.y=SiteLayout.HillHeight(dest.x,dest.z);
            var target=jewel.position;
            fade=1;
            story.ClearCinematicSubtitle();
            pendingApproachFocus=focus=Focus.None;
            player.EnableAt(dest,Quaternion.LookRotation(target-dest-V.up*ChapterTwoFirstPersonController.EyeHeight),true);
            studied.Add(Focus.Necklace);
            UpdateForest(view.transform.position);
            Physics.SyncTransforms();
        }
    }
}
