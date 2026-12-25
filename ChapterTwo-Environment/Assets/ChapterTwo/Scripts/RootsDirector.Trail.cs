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
                if(existingShrine.Find("SpiritHouse_V13_KhmerOpenFront"))
                {
                    existingShrine.SetPositionAndRotation(origin,rot);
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

            // AUTHENTIC ABANDONED KHMER ONE-LEG OPEN-FRONT SPIRIT HOUSE (រានព្រះភូមិឈើចាស់ជើងមួយ)
            // Single rugged hand-hewn hardwood pillar with 4 flush flared Khmer corbel struts, faded tied spirit cloth sash,
            // individually warped weathered planks, wide-open sanctuary with weathered clapboard back & side walls,
            // traditional tiered Khmer fish-scale clay-tile roof, and offerings placed cleanly INSIDE the shrine!
            var root=Node(yard,"Cambodian Spirit House Save Shrine",origin);
            root.rotation=rot;
            Node(root,"SpiritHouse_V13_KhmerOpenFront",V.zero);

            var wed=ChapterTwoRealisticNature.LoadWeddingHousePalette(yard);

            Material MakeAbandonedPbr(string matName,string pbrBase,Color tint,float bumpScale,float gloss=0.05f,float metal=0f)
            {
                var sh=Shader.Find("ThatNight/WeatheredSurface") ?? Shader.Find("Standard");
                var m=new Material(sh){name="AbandonedShrine_"+matName,color=tint,enableInstancing=true};
                var cTex=ChapterTwoRealisticNature.LoadPbrTex(pbrBase+"_Color");
                var nTex=ChapterTwoRealisticNature.LoadPbrTex(pbrBase+"_Normal");
                if(cTex) m.SetTexture("_MainTex",cTex);
                if(nTex && m.HasProperty("_BumpMap"))
                {
                    m.SetTexture("_BumpMap",nTex);
                    if(m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale",bumpScale);
                    m.EnableKeyword("_NORMALMAP");
                }
                if(m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",gloss);
                if(m.HasProperty("_Metallic")) m.SetFloat("_Metallic",metal);
                if(m.HasProperty("_MacroBreakup")) m.SetFloat("_MacroBreakup",0.16f);
                if(Application.isPlaying)villageMats.Add(m);
                return m;
            }

            Material MakeAccent(string matName,Color c,float gloss=0.05f,float emit=0f)
            {
                var m=new Material(Shader.Find("Standard")){name="AbandonedShrine_"+matName,color=c,enableInstancing=true};
                m.SetFloat("_Glossiness",gloss);
                if(emit>0f){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*emit);}
                if(Application.isPlaying)villageMats.Add(m);
                return m;
            }

            // Deeply textured, cracked, mossy, ZERO-smooth-skin abandoned Khmer materials!
            var woodAgedPlank = MakeAbandonedPbr("WeatheredPlanks","AbandonedKhmerWood",new Color(.92f,.88f,.80f),2.35f,.05f);
            var woodDarkPost  = MakeAbandonedPbr("DarkHewnTimber", "AbandonedKhmerWood",new Color(.62f,.57f,.50f),2.55f,.05f);
            var roofFishTile  = MakeAbandonedPbr("KhmerFishTiles", "AbandonedKhmerRoof",new Color(.96f,.92f,.86f),2.60f,.07f);
            var fadedSashMat  = new Material(Shader.Find("ThatNight/WeatheredSurface") ?? Shader.Find("Standard")){name="AbandonedShrine_FadedSpiritSash",color=new Color(.42f,.15f,.12f),enableInstancing=true};
            var fabC=Resources.Load<Texture2D>("RemasterPBR/Fabric035_Color");
            var fabN=Resources.Load<Texture2D>("RemasterPBR/Fabric035_Normal");
            if(fabC){ fadedSashMat.SetTexture("_MainTex",fabC); fadedSashMat.SetTextureScale("_MainTex",new Vector2(2f,2f)); }
            if(fabN && fadedSashMat.HasProperty("_BumpMap")){ fadedSashMat.SetTexture("_BumpMap",fabN); fadedSashMat.SetFloat("_BumpScale",1.45f); fadedSashMat.EnableKeyword("_NORMALMAP"); }
            if(fadedSashMat.HasProperty("_Glossiness")) fadedSashMat.SetFloat("_Glossiness",0.04f);
            if(Application.isPlaying)villageMats.Add(fadedSashMat);
            var witheredGold  = MakeAbandonedPbr("WitheredGarland","OrganicFoliage",new Color(.56f,.42f,.14f),1.35f,.05f);
            var roughClayPot  = MakeAbandonedPbr("CrackedClayPot", "EarthenwareClay",new Color(.46f,.34f,.24f),1.90f,.12f);

            var pitchDarkMat  = MakeAccent("HollowInterior",new Color(.03f,.025f,.02f),.02f);
            var ashMat        = MakeAccent("IncenseAsh",new Color(.42f,.40f,.36f),.04f);
            var incRedMat     = MakeAccent("IncenseStem",new Color(.52f,.14f,.10f),.05f);
            var incAshMat     = MakeAccent("IncenseTip",new Color(.46f,.42f,.36f),.04f);
            var waxStubMat    = MakeAccent("BeeswaxCandle",new Color(.78f,.64f,.36f),.18f);
            var emberGlowMat  = MakeAccent("CandleFlame",new Color(1f,.58f,.18f),.10f,2.6f);

            // Local -Z faces the red dirt road! Slight authentic 1.8° weathered age-lean so it feels old & abandoned.
            var shrine=Node(root,"Rong Preah Phum",V.zero);
            shrine.localRotation=Quaternion.Euler(0f,90f,0f);

            // 1. THE ONE-LEG STAND: Single Rugged Hand-Hewn Chamfered Hardwood Pillar planted deep into the earth!
            var oneLeg=new GameObject("KhmerOneLegPillar");
            oneLeg.transform.SetParent(shrine,false);
            oneLeg.transform.localPosition=new V(0f,-.46f,.04f);
            oneLeg.transform.localEulerAngles=new V(1.4f,0f,-1.8f);
            oneLeg.AddComponent<MeshFilter>().sharedMesh=ChapterTwoRealisticNature.BuildRoughHewnPostMesh(1.62f,.095f,41);
            var legMr=oneLeg.AddComponent<MeshRenderer>();
            legMr.sharedMaterial=woodDarkPost;
            legMr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;

            var sDark  = new ChapterTwoRealisticNature.WorldUvBoxBuilder();
            var sPlank = new ChapterTwoRealisticNature.WorldUvBoxBuilder();
            var sRoof  = new ChapterTwoRealisticNature.WorldUvBoxBuilder();
            var sCloth = new ChapterTwoRealisticNature.WorldUvBoxBuilder();

            // Stepped weathered timber ground-collar around base of the single leg + 4 exact flush Khmer corbel struts!
            sDark.AddBox(new V(0f,.04f,.04f),new V(.28f,.16f,.28f),new V(0f,4f,-1.5f),1.45f,1.45f);
            sDark.AddBox(new V(0f,.14f,.04f),new V(.23f,.08f,.23f),new V(0f,-3f,-1.5f),1.45f,1.45f);
            void AddFlushCorbel(V fromPost,V toDeck)
            {
                V d=toDeck-fromPost;
                V eul=Quaternion.LookRotation(d.normalized,V.up).eulerAngles;
                sDark.AddBox((fromPost+toDeck)*.5f,new V(.072f,.084f,d.magnitude),eul,1.4f,1.4f);
            }
            // All 4 diagonal Khmer wooden corbel brackets connect 100% flush from the ONE leg up into the deck bearers!
            AddFlushCorbel(new V(0f,.72f,.04f),new V(-.42f,1.11f,.04f));
            AddFlushCorbel(new V(0f,.72f,.04f),new V( .42f,1.11f,.04f));
            AddFlushCorbel(new V(0f,.72f,.04f),new V(0f,1.11f,-.38f));
            AddFlushCorbel(new V(0f,.72f,.04f),new V(0f,1.11f, .44f));
            // Cross-bearer girders notched right across the top of the single pillar
            sDark.AddBox(new V(0f,1.10f,.04f),new V(.98f,.095f,.115f),new V(0f,0f,-1.4f),1.35f,1.35f);
            sDark.AddBox(new V(0f,1.10f,.04f),new V(.115f,.095f,.94f),new V(1.2f,0f,0f),1.35f,1.35f);

            // Soft weathered tied crimson Khmer spirit cloth sash wrapped cleanly around the single pillar neck (y=0.56..0.67)
            for(int seg=0;seg<12;seg++)
            {
                float a0=seg*(Mathf.PI*2f/12f);
                float a1=(seg+1)*(Mathf.PI*2f/12f);
                float am=(a0+a1)*.5f;
                float r=.108f+Mathf.Sin(am*3f)*.005f;
                float yOff=.60f+Mathf.Sin(am*2f)*.012f;
                V cp=new V(Mathf.Cos(am)*r,yOff,.04f+Mathf.Sin(am)*r);
                sCloth.AddBox(cp,new V(.022f,.095f,.064f),new V(0f,-am*Mathf.Rad2Deg,0f),2.4f,2.4f);
            }
            // Tapered draped weathered cloth tail hanging naturally down the side of the single leg
            for(int t=0;t<4;t++)
            {
                float u=t/3f;
                sCloth.AddBox(new V(.110f+u*.012f,.52f-t*.068f,.01f-u*.018f),new V(.012f,.078f,Mathf.Lerp(.068f,.038f,u)),new V(5f+t*3f,14f,-6f-t*4f),2.4f,2.4f);
            }

            // 2. INDIVIDUALLY WARPED, GAPPED WEATHERED OFFERING DECK PLANKS (y = 1.17m — ZERO smooth flat slab!)
            float[] plankTilt={-1.6f,0.9f,-0.8f,1.4f,-1.1f,0.6f,-1.8f};
            for(int dp=0;dp<7;dp++)
            {
                float pz=-.46f+dp*.152f;
                float py=1.175f+(dp%2==0?.004f:-.004f);
                float pw=1.08f+((dp%3)-1)*.024f;
                sPlank.AddBox(new V(0f,py,pz),new V(pw,.042f,.136f),new V(plankTilt[dp],0f,-1.5f+plankTilt[dp]*.5f),1.35f,1.35f);
            }
            // Rough nailed skirt edge boards framing the veranda platform
            sDark.AddBox(new V(0f,1.15f,-.545f),new V(1.12f,.075f,.038f),new V(0f,0f,-1.4f),1.4f,1.4f);
            sDark.AddBox(new V(0f,1.15f, .525f),new V(1.12f,.075f,.038f),new V(0f,0f,-1.4f),1.4f,1.4f);

            // Weathered porch corner posts & aged/partially broken side veranda balustrade rails (authentic abandoned look!)
            foreach(int side in new[]{-1,1})
            {
                float px=side*.47f;
                sDark.AddBox(new V(px,1.56f,-.46f),new V(.068f,.78f,.068f),new V(1.2f,0f,side*1.4f-1.5f),1.5f,1.2f);
                // Side low wooden railing + slightly crooked pickets (skip 1 picket on right side as decayed/missing!)
                sDark.AddBox(new V(px,1.40f,-.24f),new V(.048f,.045f,.46f),new V(side<0?1.8f:-2.8f,0f,0f),1.5f,1.5f);
                for(int pk=0;pk<3;pk++)
                {
                    if(side>0 && pk==1)continue; // Missing broken baluster for authentic abandoned horror feel!
                    sPlank.AddBox(new V(px,1.29f,-.38f+pk*.13f),new V(.032f,.22f,.038f),new V((pk-1)*3.5f,0f,side*2.2f),1.6f,1.6f);
                }
            }
            sDark.AddBox(new V(0f,1.94f,-.46f),new V(1.06f,.078f,.078f),new V(0f,0f,-1.6f),1.4f,1.4f);

            // 3. WEATHERED CLAPBOARD KHMER SANCTUARY HOUSE (overlapping stepped planks -> ZERO smooth flat walls!)
            // Back wall: 6 individually lapped weathered horizontal clapboard planks
            for(int row=0;row<6;row++)
            {
                float ry=1.25f+row*.124f;
                float rz=.42f+(row%2)*.008f;
                sPlank.AddBox(new V(0f,ry,rz),new V(.94f,.132f,.042f),new V(-6.5f,0f,-1.4f+((row%3)-1)*.6f),1.45f,1.45f);
            }
            // Left & right walls: individual stepped clapboard planks + crooked wooden side window shutter (ajar on left!)
            foreach(int side in new[]{-1,1})
            {
                float wx=side*.45f;
                for(int row=0;row<6;row++)
                {
                    float ry=1.25f+row*.124f;
                    bool winRow=(row==2 || row==3);
                    if(!winRow)
                        sPlank.AddBox(new V(wx,ry,.17f),new V(.042f,.132f,.56f),new V(0f,0f,side*6.5f-1.2f),1.45f,1.45f);
                    else
                    {
                        sPlank.AddBox(new V(wx,ry,-.01f),new V(.042f,.132f,.18f),new V(0f,0f,side*6.5f-1.2f),1.45f,1.45f);
                        sPlank.AddBox(new V(wx,ry, .35f),new V(.042f,.132f,.18f),new V(0f,0f,side*6.5f-1.2f),1.45f,1.45f);
                    }
                }
                // Corner rough vertical timber posts & weathered side window frame + crooked ajar wooden shutter!
                sDark.AddBox(new V(wx,1.59f,-.08f),new V(.068f,.78f,.068f),new V(0f,0f,-1.5f),1.5f,1.2f);
                sDark.AddBox(new V(wx,1.59f, .42f),new V(.068f,.78f,.068f),new V(0f,0f,-1.5f),1.5f,1.2f);
                sDark.AddBox(new V(wx+side*.025f,1.43f,.17f),new V(.048f,.040f,.26f),default,1.5f,1.5f);
                sDark.AddBox(new V(wx+side*.025f,1.72f,.17f),new V(.048f,.040f,.26f),default,1.5f,1.5f);
                // Side shutter hanging crookedly outward!
                sPlank.AddBox(new V(wx+side*.075f,1.57f,.06f),new V(.028f,.25f,.18f),new V(side<0?7f:-3f,side*38f,0f),1.6f,1.6f);
            }
            // Wide-open front sanctuary chamber (removed inner front wall partition & smooth dark cover panel so
            // the authentic weathered clapboard interior walls are completely open and visible!)
            sDark.AddBox(new V(0f,1.93f,-.08f),new V(.94f,.065f,.065f),new V(0f,0f,-1.4f),1.4f,1.4f);

            // 4. TRADITIONAL TIERED KHMER FISH-SCALE CLAY-TILE ROOF (AbandonedKhmerRoof 1K texture + upturned Naga eaves!)
            // Main steeply pitched Cambodian gable roof (42° pitch, authentic narrow steep silhouette!)
            sRoof.AddBox(new V(-.39f,2.30f,.02f),new V(1.06f,.058f,1.32f),new V(0f,0f, 42f-1.4f),1.30f,1.30f);
            sRoof.AddBox(new V( .39f,2.30f,.02f),new V(1.06f,.058f,1.32f),new V(0f,0f,-42f-1.4f),1.30f,1.30f);
            sRoof.AddBox(new V(0f,2.68f,.02f),new V(.12f,.11f,1.38f),new V(0f,0f,-1.4f),1.40f,1.40f);

            // Secondary tiered Khmer front porch sub-gable canopy (iconic double-gable Cambodian Rong Preah Phum profile!)
            sRoof.AddBox(new V(-.26f,2.04f,-.46f),new V(.68f,.048f,.44f),new V(0f,0f, 38f-1.5f),1.35f,1.35f);
            sRoof.AddBox(new V( .26f,2.04f,-.46f),new V(.68f,.048f,.44f),new V(0f,0f,-38f-1.5f),1.35f,1.35f);
            sRoof.AddBox(new V(0f,2.27f,-.46f),new V(.095f,.085f,.48f),new V(0f,0f,-1.5f),1.40f,1.40f);

            // Planked triangular gables (main front/rear + porch front sub-gable) + stepped dark bargeboards + upturned Naga eave tips!
            foreach(float gz in new[]{-.42f,.42f})
            {
                sPlank.AddTriangularGable(new V(0f,1.94f,gz),0.96f,.68f,.052f,1.45f);
                float bz=gz+(gz<0?-.21f:.24f);
                // Main angled Khmer bargeboards (Chorm)
                sDark.AddBox(new V(-.39f,2.28f,bz),new V(1.08f,.082f,.042f),new V(0f,0f, 42f-1.4f),1.4f,1.4f);
                sDark.AddBox(new V( .39f,2.28f,bz),new V(1.08f,.082f,.042f),new V(0f,0f,-42f-1.4f),1.4f,1.4f);
                // Upturned carved Khmer Naga-tail eave tips at bottom corners of the roof!
                sDark.AddBox(new V(-.79f,1.96f,bz),new V(.052f,.19f,.042f),new V(0f,0f, 24f),1.6f,1.6f);
                sDark.AddBox(new V( .79f,1.96f,bz),new V(.052f,.19f,.042f),new V(0f,0f,-24f),1.6f,1.6f);
                // Traditional Khmer Chong Kong spire finial (slightly tilted from age!)
                sDark.AddBox(new V(0f,2.86f,bz),new V(.048f,.38f,.044f),new V(0f,0f,gz<0?-3.5f:2.5f),1.5f,1.5f);
                sDark.AddBox(new V(-.055f,2.76f,bz),new V(.038f,.24f,.040f),new V(0f,0f,-26f),1.5f,1.5f);
                sDark.AddBox(new V( .055f,2.76f,bz),new V(.038f,.24f,.040f),new V(0f,0f, 26f),1.5f,1.5f);
            }
            // Porch sub-gable triangle + miniature front spire finial
            sPlank.AddTriangularGable(new V(0f,1.92f,-.52f),.62f,.33f,.042f,1.55f);
            sDark.AddBox(new V(-.26f,2.03f,-.67f),new V(.68f,.065f,.036f),new V(0f,0f, 38f-1.5f),1.4f,1.4f);
            sDark.AddBox(new V( .26f,2.03f,-.67f),new V(.68f,.065f,.036f),new V(0f,0f,-38f-1.5f),1.4f,1.4f);
            sDark.AddBox(new V(0f,2.39f,-.67f),new V(.038f,.24f,.036f),new V(0f,0f,-2.5f),1.5f,1.5f);

            // Exposed uneven wooden underside rafters
            for(int rf=0;rf<5;rf++)
            {
                float rz=-.52f+rf*.265f;
                sDark.AddBox(new V(-.37f,2.24f,rz),new V(.98f,.046f,.038f),new V(0f,0f, 42f-1.4f),1.4f,1.4f);
                sDark.AddBox(new V( .37f,2.24f,rz),new V(.98f,.046f,.038f),new V(0f,0f,-42f-1.4f),1.4f,1.4f);
            }

            void EmitShrineMesh(string name,ChapterTwoRealisticNature.WorldUvBoxBuilder b,Material mat)
            {
                var go=new GameObject(name);
                go.transform.SetParent(shrine,false);
                go.AddComponent<MeshFilter>().sharedMesh=b.ToMesh(name);
                var mr=go.AddComponent<MeshRenderer>();
                mr.sharedMaterial=mat;
                mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            EmitShrineMesh("KhmerShrine_DarkTimber",sDark,woodDarkPost);
            EmitShrineMesh("KhmerShrine_WeatheredPlanks",sPlank,woodAgedPlank);
            EmitShrineMesh("KhmerShrine_FishScaleRoof",sRoof,roofFishTile);
            EmitShrineMesh("KhmerShrine_SpiritClothSash",sCloth,fadedSashMat);

            // 5. Eerie Abandoned Khmer Offerings arranged cleanly INSIDE the open wooden shrine chamber!
            //    (z = +0.04 .. +0.26 = safely sheltered inside under the roof & between the weathered side walls!)
            var potGo=new GameObject("IncenseBowl");
            potGo.transform.SetParent(shrine,false);
            potGo.transform.localPosition=new V(0f,1.195f,.06f);
            potGo.transform.localScale=new V(.19f,.13f,.19f);
            potGo.AddComponent<MeshFilter>().sharedMesh=ChapterTwoRealisticNature.BuildKhmerWaterJarMesh();
            var potMr=potGo.AddComponent<MeshRenderer>();
            potMr.sharedMaterial=roughClayPot;
            potMr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;

            RoundPart(shrine,"IncenseAsh",new V(0f,1.295f,.06f),.105f,.012f,ashMat);
            for(int s=0;s<9;s++)
            {
                float ang=s*41f*Mathf.Deg2Rad;
                var st=Box(shrine,new V(Mathf.Cos(ang)*.022f,1.365f,.06f+Mathf.Sin(ang)*.022f),new V(.006f,.15f,.006f),s%2==0?incRedMat:incAshMat);
                st.localEulerAngles=new V(Mathf.Sin(ang)*20f,0f,Mathf.Cos(ang)*22f);
            }
            // Two fallen old burnt incense sticks lying diagonally across the weathered interior planks
            var fallenA=Box(shrine,new V(-.17f,1.202f,-.04f),new V(.006f,.13f,.006f),incRedMat);
            fallenA.localEulerAngles=new V(88f,34f,0f);
            var fallenB=Box(shrine,new V(.15f,1.202f,-.07f),new V(.006f,.11f,.006f),incAshMat);
            fallenB.localEulerAngles=new V(88f,-52f,0f);

            // Tarnished brass offering dish & small ceremonial water cup tucked neatly inside the open shrine doorway
            RoundPart(shrine,"BrassOfferingTray",new V(-.19f,1.212f,.14f),.135f,.020f,wed.ceremonialBrass);
            RoundPart(shrine,"BrassOfferingCup", new V( .18f,1.232f,.14f),.072f,.062f,wed.ceremonialBrass);

            // Melted beeswax candle stub & warm haunting sanctuary flame tucked toward the back of the wooden shrine
            RoundPart(shrine,"CandleHolder",new V(-.12f,1.215f,.24f),.058f,.022f,wed.ceremonialBrass);
            RoundPart(shrine,"BeeswaxCandle",new V(-.12f,1.265f,.24f),.022f,.084f,waxStubMat);
            var ember=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ember.name="CandleFlame";
            SafeDestroy(ember.GetComponent<Collider>());
            ember.transform.SetParent(shrine,false);
            ember.transform.localPosition=new V(-.12f,1.320f,.24f);
            ember.transform.localScale=new V(.015f,.028f,.015f);
            ember.GetComponent<Renderer>().sharedMaterial=emberGlowMat;

            var lamp=Node(shrine,"Sanctuary light",new V(0f,1.52f,.06f)).gameObject.AddComponent<Light>();
            lamp.type=LightType.Point;
            lamp.color=new Color(1f,.56f,.20f);
            lamp.intensity=1.35f;
            lamp.range=6.5f;
            lamp.renderMode=LightRenderMode.ForcePixel;
            lamp.shadows=LightShadows.None;

            // Preserve exact Save Place anchor & planted incense root centered cleanly on the incense pot inside!
            shrinePlantedIncenseRoot=Node(shrine,"PlantedIncenseSticks",new V(0f,1.298f,.06f));
            var altarAnchor=Node(shrine,"SpiritHouseSaveAnchor",new V(0f,1.30f,.02f));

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
            EnsureWeddingAndForestGroundDetails();
        }

        /// <summary>
        /// Upgrades Wedding Compound, Hill Road, and Horror Forest ground/soil to Image 1 survival-horror
        /// realism: dense GPU-instanced 3D wild grass tufts, weathered mossy boulders, cut tree stumps,
        /// and Wedding-style deep rough tree bark on all roadside/verge trees.
        /// </summary>
        void EnsureWeddingAndForestGroundDetails()
        {
            if(!yard)return;

            // Ensure every Forest verge / Hill tree uses the deep rough Wedding tree bark (never smooth!)
            var weddingBark=ChapterTwoRealisticNature.GetWeddingHardwoodBarkMaterial();
            foreach(var mr in yard.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(!mr)continue;
                var ms=mr.sharedMaterials;
                if(ms==null || ms.Length==0)continue;
                bool changed=false;
                for(int i=0;i<ms.Length;i++)
                {
                    var m=ms[i];
                    if(!m)continue;
                    string mn=m.name.ToLowerInvariant();
                    if(mn.Contains("rough bark"))
                    {
                        ms[i]=weddingBark;
                        changed=true;
                    }
                    else if(mn.Contains("packed brown soil") || mn.Contains("garden earth"))
                    {
                        ChapterTwoRealisticNature.ConfigureGroundMaterial(m,isMountainRidge:false);
                    }
                    else if(mn.Contains("tropical understory shrub") || mn.Contains("moonlit fern"))
                    {
                        ChapterTwoRealisticNature.ConfigureCutoutFoliageMaterial(
                            m,"RealisticTropicalBush_Color","RealisticTropicalBush_Normal",
                            mn.Contains("fern")?new Color(0.92f,0.98f,0.88f,1f):new Color(0.88f,0.96f,0.86f,1f),
                            mn.Contains("fern")?0.055f:0.042f,0.36f);
                    }
                }
                if(changed)mr.sharedMaterials=ms;
                // Remove old cartoon spiky green undergrowth regions & baked Banana green batches across Forest & Hill Road
                // (completely eliminates the Image 2 cartoon spiky plant style everywhere on the map!)
                string rn=mr.name;
                if(rn.StartsWith("Jungle Ground Undergrowth Region") || (rn.StartsWith("Batch ") && rn.Contains("Banana green")))
                    mr.gameObject.SetActive(false);
            }

            var existing=yard.Find("RealisticGroundDetails_V10");
            if(existing)return;

            foreach(string oldName in new[]{"RealisticGroundDetails_V9","RealisticGroundDetails_V8","RealisticGroundDetails_V7","RealisticGroundDetails_V6","RealisticGroundDetails_V5","RealisticGroundDetails_V4","RealisticGroundDetails_V3","RealisticGroundDetails_V2","RealisticGroundDetails_V1","RealisticGroundDetails"})
            {
                var oldObj=yard.Find(oldName);
                if(oldObj){ oldObj.gameObject.SetActive(false); oldObj.name=oldName+"_Old"; SafeDestroy(oldObj.gameObject); }
            }

            var root=Node(yard,"RealisticGroundDetails_V10",V.zero);
            var grassMesh=ChapterTwoRealisticNature.GetSharedGrassPatchMesh();
            var grassMat=ChapterTwoRealisticNature.GetSharedGrassPatchMaterial();
            var bushMesh=ChapterTwoRealisticNature.BuildTropicalBushMesh(lushFernStyle:true);
            var bushMat=ChapterTwoRealisticNature.CreateTropicalBushMaterial();
            var boulderMesh=ChapterTwoRealisticNature.BuildWeatheredBoulderMesh(311);
            var boulderMat=ChapterTwoRealisticNature.CreateCliffRockMaterial();
            var stumpMesh=ChapterTwoRealisticNature.BuildTreeStumpMesh();
            if(Application.isPlaying)
            {
                villageMats.Add(bushMat);
                villageMats.Add(boulderMat);
            }

            var rng=new System.Random(20261225);
            float NextR(float lo,float hi)=>lo+(hi-lo)*(float)rng.NextDouble();

            V gladePos=jewel?jewel.position:new V(-899f,20.88f,966.6f);

            // 1. Streamed Full-Map GPU-Instanced 20cm Square Grass Carpet covering the ENTIRE Horror Forest,
            //    Sacred World Tree Glade, Hill Road shoulders, and Wedding outskirts using ONE shared grass asset!
            var grassGridGo=new GameObject("FullMapProceduralGrassField");
            grassGridGo.transform.SetParent(root,false);
            var grassGrid=grassGridGo.AddComponent<ChapterTwoProceduralGrassGrid>();
            grassGrid.grassMesh=grassMesh;
            grassGrid.grassMaterial=grassMat;
            grassGrid.tileSize=32f;
            grassGrid.drawDistance=76f;
            grassGrid.farDrawDistance=175f;
            grassGrid.patchSpacing=1.34f;
            grassGrid.sacredGladeCenter=gladePos;

            var forestBushPos=new System.Collections.Generic.List<V>(140);
            var forestBushRS=new System.Collections.Generic.List<V>(140);
            var rockPos=new System.Collections.Generic.List<V>(65);
            var rockRS=new System.Collections.Generic.List<V>(65);
            var stumpPos=new System.Collections.Generic.List<V>(26);
            var stumpRS=new System.Collections.Generic.List<V>(26);

            // 2. Photorealistic fern clusters framing the Sacred World Tree Glade
            for(int i=0;i<120;i++)
            {
                float ang=NextR(0f,Mathf.PI*2f);
                float dist=NextR(6.5f,38f);
                float x=gladePos.x+Mathf.Cos(ang)*dist;
                float z=gladePos.z+Mathf.Sin(ang)*dist;
                float clump=Mathf.PerlinNoise(x*0.15f+19.1f,z*0.15f+3.4f);
                if(clump<0.36f)continue;
                float y=SampleTerrainOnly(x,z);
                forestBushPos.Add(new V(x,y,z));
                forestBushRS.Add(new V(NextR(0f,360f),NextR(0.90f,1.55f),NextR(0.80f,1.35f)));
            }

            // 3. Weathered Mossy Boulders & Cut Tree Stumps around Wedding perimeter, Hill Road banks & Forest glade
            for(int i=0;i<36;i++)
            {
                float t=NextR(0.04f,0.90f);
                Vector2 rc=SiteLayout.RoadCenter(t);
                Vector2 tan=(SiteLayout.RoadCenter(t+0.01f)-SiteLayout.RoadCenter(t-0.01f)).normalized;
                Vector2 right=new Vector2(tan.y,-tan.x);
                int side=(i%2==0)?1:-1;
                Vector2 p=rc+right*(side*NextR(4.8f,11.5f));
                if(SiteLayout.DistanceToHillRoad(p)<4.5f)continue;
                if(t>0.28f && t<0.37f && side>0)continue;
                float y=SampleTerrainOnly(p.x,p.y);
                float sXZ=NextR(0.65f,1.75f);
                float sY=sXZ*NextR(0.55f,0.88f);
                // Sink roadside hillside boulders firmly into steep slopes so none ever float!
                rockPos.Add(new V(p.x,y-sY*0.18f,p.y));
                rockRS.Add(new V(NextR(0f,360f),sXZ,sY));
            }
            for(int i=0;i<30;i++)
            {
                float ang=NextR(0f,Mathf.PI*2f);
                float dist=NextR(7.5f,30f);
                float x=(i<14?0f:gladePos.x)+Mathf.Cos(ang)*(i<14?NextR(26f,42f):dist);
                float z=(i<14?15f:gladePos.z)+Mathf.Sin(ang)*(i<14?NextR(26f,42f):dist);
                if(SiteLayout.IsInsideWeddingOrHouseZone(x,z,6f))continue;
                if(SiteLayout.DistanceToHillRoad(new Vector2(x,z))<4.8f)continue;
                float y=SampleTerrainOnly(x,z);
                if(i%3==0)
                {
                    stumpPos.Add(new V(x,y,z));
                    stumpRS.Add(new V(NextR(0f,360f),NextR(0.85f,1.45f),NextR(0.80f,1.30f)));
                }
                else
                {
                    float sXZ=NextR(0.80f,2.05f);
                    float sY=sXZ*NextR(0.55f,0.92f);
                    rockPos.Add(new V(x,y+sY*0.14f,z));
                    rockRS.Add(new V(NextR(0f,360f),sXZ,sY));
                }
            }

            void AddField(string name,Mesh m,Material mat,System.Collections.Generic.List<V> pos,System.Collections.Generic.List<V> rs,float dist)
            {
                if(pos.Count==0)return;
                var go=new GameObject(name);
                go.transform.SetParent(root,false);
                var f=go.AddComponent<ChapterTwoInstancedMeshField>();
                f.mesh=m;
                f.materials=new[]{mat};
                f.positions=pos.ToArray();
                f.rotScale=rs.ToArray();
                f.drawDistance=dist;
                f.RebuildBatches();
            }

            AddField("ForestRealisticFernBushes",bushMesh,bushMat,forestBushPos,forestBushRS,95f);
            AddField("WeddingAndForestBoulders",boulderMesh,boulderMat,rockPos,rockRS,140f);
            AddField("WeddingAndForestStumps",stumpMesh,weddingBark,stumpPos,stumpRS,130f);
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

            // 2. Keep the Spirit House collider strictly around its slim central pedestal post (0.32m wide) so the
            //    chest-high altar anchor (Focus.Save) and front incense-planting stance are 100% unobstructed!
            var shrineObj=yard.Find("Cambodian Spirit House Save Shrine");
            if(shrineObj)
            {
                var sbc=shrineObj.GetComponent<BoxCollider>();
                if(!sbc)sbc=shrineObj.gameObject.AddComponent<BoxCollider>();
                sbc.center=new V(0f,.48f,0f);
                sbc.size=new V(.32f,1.00f,.32f);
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
