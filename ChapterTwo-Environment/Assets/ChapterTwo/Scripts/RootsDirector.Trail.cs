using ThatNight.ChapterOne;
using UnityEngine;
using V=UnityEngine.Vector3;
using static ThatNight.ChapterTwo.VillageMotorbike;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        bool inForest,interviewing,discovered,calledOut;
        Transform ledger,shrineIncenseBowl,shrinePlantedIncenseRoot;
        Material shrineIncenseStemMat,shrineIncenseStickMat,shrineIncenseEmberMat;
        int plantedIncenseBatches;
        V WoodLine=>RoadPoint(-14,35);
        ForestDetailCell[] cells;
        V lastCellEye;
        V ForestStart=>DreamTrail(5);
        V Bank=>DreamTrail(7);
        Texture2D openIcon,grabIcon;

        Transform Memorial(Transform sala)
        {
            // Hide legacy wayside shelter AND hide any duplicate spirit house near the wedding house so the
            // grand Khmer Spirit House (រានព្រះភូមិ) belongs uniquely to this iconic Save Place!
            V origin=sala?sala.position:RoadPoint(57.4f,-92.2f);
            Quaternion rot=sala?sala.rotation:Quaternion.Euler(0f,12f,0f);
            if(sala)
            {
                for(int i=0;i<sala.childCount;i++)
                    sala.GetChild(i).gameObject.SetActive(false);
                origin=origin-sala.right*1.55f;
            }
            // Ground the Spirit House squarely onto the hillside terrain so it never sits artificially elevated!
            origin.y=SiteLayout.HillHeight(origin.x,origin.z);
            if(yard)
            {
                foreach(var tr in yard.GetComponentsInChildren<Transform>(true))
                    if(tr && tr.name.ToLowerInvariant().Contains("spirit house"))
                        tr.gameObject.SetActive(false);
            }

            // GRAND HIGH-DETAIL CAMBODIAN SPIRIT HOUSE SAVE SHRINE (រានព្រះភូមិ)
            // Lowered to authentic chest-height (~1.2m altar deck) so the player can clearly see the candles,
            // bronze incense bowl, and comfortably plant 3 lit Khmer incense sticks (ធូប ៣ សរសៃ) after saving!
            var root=Node(yard,"Cambodian Spirit House Save Shrine",origin);
            root.rotation=rot;

            Material Mat(Color c,float gloss=0.14f,float metal=0f,Color? emis=null)
            {
                var m=new Material(Shader.Find("Standard")){color=c};
                m.SetFloat("_Glossiness",gloss);
                m.SetFloat("_Metallic",metal);
                if(emis.HasValue){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",emis.Value);}
                villageMats.Add(m);
                return m;
            }
            var stone      = Mat(new Color(.26f,.24f,.23f),.14f);            // Carved weathered Angkor laterite
            var darkStone  = Mat(new Color(.18f,.17f,.17f),.18f);            // Dark stepped shrine base stone
            var agedWood   = Mat(new Color(.17f,.12f,.09f),.20f);            // Dark weathered Khmer hardwood
            var deckWood   = Mat(new Color(.23f,.16f,.115f),.22f);           // Carved dark-teak platform planks
            var roofTile   = Mat(new Color(.28f,.15f,.12f),.24f);            // Deep weathered terracotta roof tiles
            var ridgeTile  = Mat(new Color(.21f,.11f,.09f),.20f);            // Dark carved ridge crest
            var goldTrim   = Mat(new Color(.78f,.58f,.22f),.54f,.72f);       // Gilded Khmer temple accent & Chofa
            var shrineInner= Mat(new Color(.11f,.07f,.05f),.10f,0f,new Color(.95f,.52f,.16f)*0.55f);
            var brassBowl  = Mat(new Color(.56f,.42f,.20f),.50f,.68f);       // Traditional bronze incense bowl
            var ashMat     = Mat(new Color(.34f,.32f,.30f),.04f);
            var porcelain  = Mat(new Color(.88f,.86f,.82f),.55f);            // Twin white porcelain offering cups
            var pinkCandle = Mat(new Color(.78f,.24f,.34f),.30f);            // Ceremonial Khmer pink-crimson candles
            var flameGlow  = Mat(new Color(1f,.94f,.72f),.80f,0f,new Color(1f,.72f,.26f)*4.2f);
            var emberGlow  = Mat(new Color(1f,.30f,.08f),.20f,0f,new Color(1f,.28f,.05f)*3.8f);
            var incenseStem= Mat(new Color(.76f,.14f,.18f),.18f);            // Traditional red-dyed bamboo incense stem
            var incenseCoat= Mat(new Color(.56f,.44f,.30f),.08f);            // Aromatic Khmer sandalwood incense body
            var lotusPink  = Mat(new Color(.88f,.62f,.68f),.20f);
            var lotusLeaf  = Mat(new Color(.18f,.34f,.15f),.18f);
            shrineIncenseStemMat=incenseStem;
            shrineIncenseStickMat=incenseCoat;
            shrineIncenseEmberMat=emberGlow;
            plantedIncenseBatches=0;

            // Local -X faces the red dirt road! Orient shrine front smoothly toward the approaching player (-X)!
            var shrine=Node(root,"Rong Preah Phum",V.zero);
            shrine.localRotation=Quaternion.Euler(0f,90f,0f); // Local -Z faces the red dirt road!

            // 1. Grounded Multi-Stepped Angkor Stone Dais (sinks 2.2m into hill so ZERO floating!)
            Box(shrine,new V(0f,-1.16f,0f),new V(2.45f,2.30f,2.45f),stone);
            Box(shrine,new V(0f,.04f,0f),new V(2.15f,.10f,2.15f),darkStone);
            Box(shrine,new V(0f,.12f,0f),new V(1.62f,.08f,1.62f),stone);
            // 4 low carved corner stone bollards framing the sacred shrine dais
            foreach(int cx in new[]{-1,1})
            foreach(int cz in new[]{-1,1})
            {
                Box(shrine,new V(cx*.96f,.26f,cz*.96f),new V(.15f,.34f,.15f),darkStone);
                Box(shrine,new V(cx*.96f,.46f,cz*.96f),new V(.11f,.06f,.11f),goldTrim);
            }
            // Front stone approach step leading off the red dirt road (-Z)
            Box(shrine,new V(0f,-.40f,-1.38f),new V(1.36f,.88f,.42f),stone);
            Box(shrine,new V(0f,.06f,-1.38f),new V(1.40f,.05f,.46f),darkStone);

            // 2. Proportionate Sculpted Central Pedestal Pillar (comfortable chest-height shrine altar!)
            Box(shrine,new V(0f,.28f,0f),new V(.46f,.24f,.46f),darkStone);           // Stepped square pedestal foot
            Box(shrine,new V(0f,.44f,0f),new V(.35f,.08f,.35f),goldTrim);            // Gilded lotus collar base
            Box(shrine,new V(0f,.78f,0f),new V(.20f,.64f,.20f),agedWood);            // Sturdy dark hardwood post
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
            Box(house,new V(0f,.32f,0f),new V(.70f,.64f,.58f),agedWood);             // Core timber shrine chamber
            // Vertical timber paneling ribs & gilded corner pilasters
            foreach(int px in new[]{-1,1})
            foreach(int pz in new[]{-1,1})
            {
                Box(house,new V(px*.345f,.32f,pz*.285f),new V(.062f,.66f,.062f),deckWood);
                Box(house,new V(px*.345f,.62f,pz*.285f),new V(.078f,.045f,.078f),goldTrim);
            }
            for(int p=-2;p<=2;p++)
                Box(house,new V(p*.12f,.32f,.292f),new V(.024f,.58f,.016f),deckWood);

            // Recessed Golden-Rimmed Sacred Shrine Doorway (front -Z face!)
            Box(house,new V(0f,.29f,-.294f),new V(.32f,.44f,.026f),goldTrim);
            Box(house,new V(0f,.28f,-.302f),new V(.25f,.38f,.022f),shrineInner);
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
            // Center bronze incense bowl filled with ash + old weathered burnt stubs; fresh 3 lit sticks are planted when saving!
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
            shrineIncenseBowl=ash.transform;
            shrinePlantedIncenseRoot=Node(shrine,"PlantedIncenseSticks",new V(0f,1.34f,-.34f));
            // Two short weathered old red bamboo stubs from previous villagers
            foreach(int stub in new[]{-1,1})
            {
                var oldStub=Box(shrine,new V(stub*.036f,1.375f,-.325f),new V(.0042f,.075f,.0042f),incenseStem);
                oldStub.localEulerAngles=new V(6f,0f,-stub*10f);
            }

            // Twin Pink/Crimson Ceremonial Candles flanking the incense bowl with flickering golden flames!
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
                flame.transform.localPosition=new V(side*.19f,1.455f,-.36f);
                flame.transform.localScale=new V(.022f,.045f,.022f);
                flame.GetComponent<Renderer>().sharedMaterial=flameGlow;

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

            // Warm golden-amber candlelight & sacred shrine glow welcoming the player on the dark hill road!
            var candleGlow=Practical(shrine.TransformPoint(0f,1.52f,-.48f),new Color(1f,.66f,.26f),1.95f,8.5f);
            candleGlow.transform.SetParent(shrine,true);
            var roofAccent=Practical(shrine.TransformPoint(0f,2.70f,-.55f),new Color(1f,.72f,.36f),1.15f,10.5f);
            roofAccent.transform.SetParent(shrine,true);

            // Anchor returned as `ledger` right at the front offering altar so Focus.Save & Map pin target the Spirit House!
            var altarAnchor=Node(shrine,"SpiritHouseSaveAnchor",new V(0f,1.34f,-.34f));

            foreach(var r in root.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;

            return altarAnchor;
        }

        // Plant 3 freshly lit traditional Khmer incense sticks (ធូប ៣ សរសៃ) into the Spirit House ash bowl after saving!
        void PlantThreeIncenseSticksInBowl()
        {
            if(!shrinePlantedIncenseRoot||!shrineIncenseStemMat||!shrineIncenseStickMat||!shrineIncenseEmberMat)return;
            // Slight organic offset if the player saves multiple times so clusters never Z-fight
            int batch=plantedIncenseBatches++;
            float bx=(batch%3==0)?0f:(batch%3==1?-.018f:.018f);
            float bz=(batch/3%2==0)?0f:-.014f;
            for(int s=-1;s<=1;s++)
            {
                var holder=Node(shrinePlantedIncenseRoot,"LitIncenseStick_"+batch+"_"+(s+1),new V(bx+s*.013f,0f,bz+Mathf.Abs(s)*.004f));
                holder.localEulerAngles=new V(s*2.5f,batch*17f,-s*5.5f);
                // Red bamboo lower stem planted into the ash
                Box(holder,new V(0f,.045f,0f),new V(.0042f,.095f,.0042f),shrineIncenseStemMat);
                // Tan sandalwood incense upper body
                Box(holder,new V(0f,.155f,0f),new V(.0054f,.135f,.0054f),shrineIncenseStickMat);
                // Glowing lit orange-red ember tip
                Box(holder,new V(0f,.226f,0f),new V(.0076f,.011f,.0076f),shrineIncenseEmberMat);
                foreach(var r in holder.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        void SetupTrail()
        {
            DressGrove();
            var sala=System.Array.Find(yard.GetComponentsInChildren<Transform>(true),t=>t.name=="Wayside sala");
            ledger=Memorial(sala);
            cells=yard.GetComponentsInChildren<ForestDetailCell>(true);
            lastCellEye=Trailhead;
            inForest=false;
            GroundHillRoadProps();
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
                        var mat=new Material(mr.sharedMaterial){color=new Color(.52f,.49f,.43f)};
                        mat.SetFloat("_Glossiness",.08f);
                        villageMats.Add(mat);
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

        Quaternion roadSun;
        Color roadMoon;
        float roadReflection;
        FogMode roadFog;
        UnityEngine.Rendering.AmbientMode roadAmbient;
        // Match the original nightmare's silver moon, horizon and long sightline.
        void EnterGlade()
        {
            roadSun=sun.transform.rotation;
            roadMoon=sun.color;
            roadReflection=RenderSettings.reflectionIntensity;
            roadFog=RenderSettings.fogMode;
            roadAmbient=RenderSettings.ambientMode;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.fogMode=FogMode.Exponential;
            RenderSettings.reflectionIntensity=.10f;
            sun.transform.rotation=Quaternion.Euler(19,211,0);
            sun.color=new Color(.58f,.84f,.98f);
            sun.intensity=.48f;
            RenderSettings.ambientSkyColor=new Color(.095f,.155f,.205f);
            RenderSettings.ambientEquatorColor=new Color(.052f,.088f,.112f);
            RenderSettings.ambientGroundColor=new Color(.022f,.034f,.036f);
            RenderSettings.fogColor=new Color(.068f,.122f,.152f);
            cam.SetGrade(.26f,-.08f,1.16f);
        }

        void UpdateForest(V p)
        {
            bool nowInForest=p.z>45f || p.x<-26f;
            if(nowInForest!=inForest)
            {
                inForest=nowInForest;
                grade.forestMist=inForest?.32f:0;
                ApplyZonePerformance(inForest?PerfZone.DeepForest:PerfZone.VillageRoad);
                if(inForest)EnterGlade();
                else
                {
                    RenderSettings.fogMode=roadFog;
                    RenderSettings.ambientMode=roadAmbient;
                    RenderSettings.reflectionIntensity=roadReflection;
                    SetDay(0f);
                    sun.transform.rotation=roadSun;
                    sun.color=roadMoon;
                    RenderSettings.fogDensity=.0095f;
                    cam.SetGrade(.21f,-.12f,1.33f);
                }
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
                RenderSettings.fogDensity=Mathf.Lerp(Mathf.Lerp(.0018f,.0046f,Ramp(distance,305,340)),.041f,woods);
                sun.intensity=Mathf.Lerp(.48f,.055f,woods);
                RenderSettings.fogColor=Color.Lerp(new Color(.068f,.122f,.152f),new Color(.021f,.036f,.058f),woods);
                cam.SetGrade(Mathf.Lerp(.26f,.32f,woods),Mathf.Lerp(-.08f,-.14f,woods),Mathf.Lerp(1.16f,.94f,woods));
            }
            if(!sawTree && (range<62f || (worldTree && V.Distance(p,worldTree.position)<115f))) sawTree=true;
            if(!sawJewel && range<10f) sawJewel=true;
            if(!calledOut && range<16f)
            {
                calledOut=true;
                Say("Clue_Wait");
            }
        }

        // Skip long deep-forest walk straight onto the misty trail approaching the Giant Sacred World Tree
        void SkipToGiantTree()
        {
            if(!playing || !inForest) return;
            V dest=DreamTrail(6);
            V lookDir=worldTree.position+V.up*31-dest;
            Quaternion rot=lookDir.sqrMagnitude>.01f?Quaternion.LookRotation(lookDir.normalized):Quaternion.Euler(0,26,0);
            fade=0.85f;
            player.EnableAt(dest,rot,player.FlashlightOn);
            UpdateForest(dest);
            if(cells!=null)
            {
                foreach(var cell in cells)cell.SetVisible(dest);
                lastCellEye=dest;
            }
            Physics.SyncTransforms();
        }
    }
}
