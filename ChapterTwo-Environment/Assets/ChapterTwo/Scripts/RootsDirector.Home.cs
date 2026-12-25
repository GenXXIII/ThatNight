using System.Collections;
using System.Collections.Generic;
using static ThatNight.ChapterTwo.VillageMotorbike;
using UnityEngine;
using V=UnityEngine.Vector3;
using Mode=ThatNight.ChapterTwo.Ch2AnimMode;
using Mood=ThatNight.ChapterTwo.Ch2Emotion;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        Light Practical(V position,Color color,float intensity,float radius)
        {
            var light=Target("Practical",position).gameObject.AddComponent<Light>();
            light.range=radius;light.color=color;light.intensity=intensity;
            light.shadows=LightShadows.None;
            return light;
        }

        static readonly V VillageCentre=new(2100,0,0);
        Transform homeFrame;
        static V AuntSpot=>VillageCentre+new V(0.35f,.015f,3.4f);
        Transform village;
        readonly List<Material> villageMats=new();
        bool metAunt,visiting;

        /// <summary>
        /// Builds Aunt's redesigned authentic rural Cambodian wooden stilt house (ផ្ទះឈើខ្មែរ),
        /// compound yard, red laterite dirt road (ផ្លូវដីក្រហម), split-bamboo fence & wooden gate,
        /// traditional Khmer spirit house (រានព្រះភូមិ), clay water jars (ពាងទឹក), under-stilt daybed,
        /// Cambodian sugar palms (ដើមត្នោត), banana clusters (ដើមចេក), and lightweight static-batched trees for 60 FPS.
        /// </summary>
        const string AuntHouseRootName="05  |  Aunt's House (Svay Chrum)";

        void EnsureAuntFenceColliders(Transform root)
        {
            if(!root)return;
            var existingCols=root.Find("AuntFenceColliders");
            if(existingCols)
            {
                if(existingCols.Find("AuntFence_V3"))return;
                existingCols.gameObject.SetActive(false);
                existingCols.name="AuntFenceColliders_Old";
                SafeDestroy(existingCols.gameObject);
            }
            var cols=Node(root,"AuntFenceColliders",V.zero);
            Node(cols,"AuntFence_V3",V.zero);
            void Wall(string name,V localPos,V size,float yaw=0f)
            {
                var go=new GameObject(name);
                go.transform.SetParent(cols,false);
                go.transform.localPosition=localPos;
                go.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
                go.AddComponent<BoxCollider>().size=size;
            }
            // Front compound fence (with open central driveway gate) + full Left, Right & Rear compound walls
            Wall("AuntFenceCol_FrontL",new V(-7.82f,.62f,-.72f),new V(11.6f,1.35f,.48f));
            Wall("AuntFenceCol_FrontR",new V(8.02f,.62f,-.72f),new V(11.6f,1.35f,.48f));
            Wall("AuntGateWingCol_Left",new V(-2.25f,.60f,.02f),new V(.32f,1.25f,1.52f),-16f);
            Wall("AuntGateWingCol_Right",new V(2.45f,.60f,.02f),new V(.32f,1.25f,1.52f),16f);
            Wall("AuntFenceCol_Left",new V(-13.6f,.62f,10.39f),new V(.48f,1.35f,22.3f));
            Wall("AuntFenceCol_Right",new V(13.8f,.62f,10.39f),new V(.48f,1.35f,22.3f));
            Wall("AuntFenceCol_Back",new V(.10f,.62f,21.5f),new V(27.6f,1.35f,.48f));
        }

        void PrepareNeighbour()
        {
            var existing=GameObject.Find(AuntHouseRootName);
            if(existing)
            {
                if(existing.transform.Find("AuntHomestead_V15_Realistic"))
                {
                    village=existing.transform;
                    homeFrame=village.Find("StaticCambodianHomestead/Aunt's Khmer Stilt House");
                    EnsureAuntFenceColliders(village);
                    if(Application.isPlaying)
                    {
                        var staticRoot=village.Find("StaticCambodianHomestead");
                        if(staticRoot){OptimizeHierarchy(staticRoot,keepLargeShadows:false);CombineStaticGroup(staticRoot);}
                        Show(village,false);
                    }
                    return;
                }
                existing.SetActive(false);
                existing.name=AuntHouseRootName+"_Old";
                SafeDestroy(existing);
            }
            village=new GameObject(AuntHouseRootName).transform;
            village.position=VillageCentre;
            Node(village,"AuntHomestead_V15_Realistic",V.zero);
            var staticRootNew=Node(village,"StaticCambodianHomestead",V.zero);

            Material MakeMat(Color c,float gloss=0.14f,float metal=0f,float emit=0f,string tex=null,float rx=1f,float ry=1f)
            {
                var m=new Material(Shader.Find("Standard")){color=c,enableInstancing=true};
                m.SetFloat("_Glossiness",gloss);
                m.SetFloat("_Metallic",metal);
                if(tex!=null)
                {
                    var t=Resources.Load<Texture2D>("ChapterTwo/Textures/"+tex);
                    if(t){m.mainTexture=t;m.mainTextureScale=new Vector2(rx,ry);}
                }
                if(emit>0f){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*emit);}
                if(Application.isPlaying)villageMats.Add(m);
                return m;
            }

            Transform Part(string name,V pos,V scale,Material mat,PrimitiveType prim=PrimitiveType.Cube,Transform parent=null,V euler=default)
            {
                var go=GameObject.CreatePrimitive(prim);
                go.name=name;
                var col=go.GetComponent<Collider>();
                if(col)SafeDestroy(col);
                go.transform.SetParent(parent?parent:staticRootNew,false);
                go.transform.localPosition=pos;
                go.transform.localEulerAngles=euler;
                go.transform.localScale=scale;
                var mr=go.GetComponent<Renderer>();
                mr.sharedMaterial=mat;
                mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
                return go.transform;
            }

            GameObject EmitBuilderMesh(string name,Transform parent,ChapterTwoRealisticNature.WorldUvBoxBuilder b,Material mat)
            {
                var go=new GameObject(name);
                go.transform.SetParent(parent,false);
                go.AddComponent<MeshFilter>().sharedMesh=b.ToMesh(name);
                var mr=go.AddComponent<MeshRenderer>();
                mr.sharedMaterial=mat;
                mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
                return go;
            }

            // Authentic Wedding House (01 HOUSE) ThatNight/WeatheredSurface PBR palette + shared Image-1 soil/grass/rock!
            var wed=ChapterTwoRealisticNature.LoadWeddingHousePalette(yard);
            var auntGroundMat=ChapterTwoRealisticNature.CreateGroundMaterial("AuntVillageGround_Realistic",isMountainRidge:false);
            var auntRidgeMat=ChapterTwoRealisticNature.CreateGroundMaterial("AuntMountainRidge_Realistic",isMountainRidge:true);
            var grassPatchMesh=ChapterTwoRealisticNature.GetSharedGrassPatchMesh();
            var grassPatchMat=ChapterTwoRealisticNature.GetSharedGrassPatchMaterial();
            var bushMat=ChapterTwoRealisticNature.CreateTropicalBushMaterial();
            var boulderMat=ChapterTwoRealisticNature.CreateCliffRockMaterial();
            var weddingBarkMat=ChapterTwoRealisticNature.GetWeddingHardwoodBarkMaterial();
            if(Application.isPlaying)
            {
                villageMats.Add(auntGroundMat); villageMats.Add(auntRidgeMat);
                villageMats.Add(bushMat); villageMats.Add(boulderMat);
            }

            var wireMat=MakeMat(new Color(.08f,.08f,.09f),.2f);
            var warmLampGlow=MakeMat(new Color(1f,.74f,.36f),.4f,0f,2.2f);
            var dimInteriorGlow=MakeMat(new Color(.82f,.48f,.18f),.15f,0f,.65f);

            // 1. Sculpted Photorealistic Cambodian Terrain + Organic Meandering Laterite Dirt Road + Earthen Drainage Swale
            var terrainMesh=ChapterTwoRealisticNature.BuildAuntTerrainAndRoadMesh(
                VillageCentre,
                out var grassPos,out var grassRS,
                out var boulderPos,out var boulderRS,
                out var stumpPos,out var stumpRS);
            var terrainGo=new GameObject("AuntVillageRealisticTerrain");
            terrainGo.transform.SetParent(village,false);
            terrainGo.AddComponent<MeshFilter>().sharedMesh=terrainMesh;
            var terrainMr=terrainGo.AddComponent<MeshRenderer>();
            terrainMr.sharedMaterial=auntGroundMat;
            terrainMr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            terrainMr.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
            terrainGo.AddComponent<MeshCollider>().sharedMesh=terrainMesh;

            // ONE single shared 20cm square wild grass carpet asset (GPU-instanced, zero wind animation!)
            var grassFieldGo=new GameObject("AuntWildGrassField");
            grassFieldGo.transform.SetParent(village,false);
            var grassField=grassFieldGo.AddComponent<ChapterTwoInstancedMeshField>();
            grassField.mesh=grassPatchMesh;
            grassField.materials=new[]{grassPatchMat};
            grassField.positions=grassPos.ToArray();
            grassField.rotScale=grassRS.ToArray();
            grassField.drawDistance=78f;
            grassField.RebuildBatches();

            // Sculpted mossy weathered boulders & cut tree stumps
            var boulderMesh=ChapterTwoRealisticNature.BuildWeatheredBoulderMesh(107);
            var boulderFieldGo=new GameObject("AuntMossyBoulders");
            boulderFieldGo.transform.SetParent(village,false);
            var boulderField=boulderFieldGo.AddComponent<ChapterTwoInstancedMeshField>();
            boulderField.mesh=boulderMesh;
            boulderField.materials=new[]{boulderMat};
            var boulderWorld=new V[boulderPos.Count];
            for(int bi=0;bi<boulderPos.Count;bi++) boulderWorld[bi]=VillageCentre+boulderPos[bi];
            boulderField.positions=boulderWorld;
            boulderField.rotScale=boulderRS.ToArray();
            boulderField.drawDistance=140f;
            boulderField.RebuildBatches();

            var stumpMesh=ChapterTwoRealisticNature.BuildTreeStumpMesh();
            var stumpFieldGo=new GameObject("AuntTreeStumps");
            stumpFieldGo.transform.SetParent(village,false);
            var stumpField=stumpFieldGo.AddComponent<ChapterTwoInstancedMeshField>();
            stumpField.mesh=stumpMesh;
            stumpField.materials=new[]{weddingBarkMat};
            var stumpWorld=new V[stumpPos.Count];
            for(int si=0;si<stumpPos.Count;si++) stumpWorld[si]=VillageCentre+stumpPos[si];
            stumpField.positions=stumpWorld;
            stumpField.rotScale=stumpRS.ToArray();
            stumpField.drawDistance=130f;
            stumpField.RebuildBatches();

            // Wooden plank driveway / culvert bridge crossing the roadside drainage swale into Aunt's open gate
            var bBridgeDark=new ChapterTwoRealisticNature.WorldUvBoxBuilder();
            var bBridgeDeck=new ChapterTwoRealisticNature.WorldUvBoxBuilder();
            bBridgeDark.AddBox(new V(-1.25f,.015f,-1.75f),new V(.16f,.14f,1.72f),default,.75f,.75f);
            bBridgeDark.AddBox(new V(1.55f,.015f,-1.75f),new V(.16f,.14f,1.72f),default,.75f,.75f);
            for(int p=0;p<6;p++)
                bBridgeDeck.AddBox(new V(0.15f,.065f,-2.35f+p*.24f),new V(3.6f,.055f,.20f),default,.65f,.65f);
            EmitBuilderMesh("AuntBridge_Beams",staticRootNew,bBridgeDark,wed.darkHardwood);
            EmitBuilderMesh("AuntBridge_Planks",staticRootNew,bBridgeDeck,wed.wornFloorboards);

            // 2. Authentic Cambodian Wooden Stilt House (ផ្ទះឈើខ្មែរ) matching Wedding House (01 HOUSE) PBR 1:1!
            //    Uses exact Wedding House ThatNight/WeatheredSurface materials + real per-meter world-UV timber,
            //    clapboard gables, clay roof tiles, exposed eaves/bargeboards, ZERO plinth slab, ZERO white cubes!
            var houseRoot=homeFrame=Node(staticRootNew,"Aunt's Khmer Stilt House",new V(1.1f,0f,12.2f));
            houseRoot.localEulerAngles=new V(0f,-6f,0f);

            var hDark=new ChapterTwoRealisticNature.WorldUvBoxBuilder();
            var hTeak=new ChapterTwoRealisticNature.WorldUvBoxBuilder();
            var hFloor=new ChapterTwoRealisticNature.WorldUvBoxBuilder();
            var hRoof=new ChapterTwoRealisticNature.WorldUvBoxBuilder();
            var hTin=new ChapterTwoRealisticNature.WorldUvBoxBuilder();
            var hBamboo=new ChapterTwoRealisticNature.WorldUvBoxBuilder();

            // 12 sturdy weathered dark hardwood stilts (សសរផ្ទះ) sunk directly into the real brown earth (ZERO white cubes!)
            float[] stiltX={-4.4f,-1.45f,1.45f,4.4f};
            float[] stiltZ={-3.5f,-0.2f,3.4f};
            for(int ix=0;ix<stiltX.Length;ix++)
            for(int iz=0;iz<stiltZ.Length;iz++)
            {
                float sx=stiltX[ix],sz=stiltZ[iz];
                hDark.AddBox(new V(sx,1.02f,sz),new V(.24f,2.78f,.24f),default,.75f,.55f);
                if(iz>0)
                    hDark.AddBox(new V(sx,2.22f,(stiltZ[iz]+stiltZ[iz-1])*.5f),new V(.16f,.20f,stiltZ[iz]-stiltZ[iz-1]),default,.55f,.75f);
            }
            foreach(float sz in stiltZ)
                hDark.AddBox(new V(0f,2.34f,sz),new V(9.3f,.18f,.18f),default,.55f,.75f);

            // Raised weathered wooden floorboards deck (main living room + front covered veranda)
            hFloor.AddBox(new V(0f,2.46f,-.05f),new V(9.4f,.12f,7.5f),default,.52f,.52f);

            // Upper weathered teak timber walls (crisp horizontal/vertical wood plank grain matching 01 HOUSE!)
            hTeak.AddBox(new V(0f,4.05f,3.45f),new V(9.0f,3.10f,.18f),default,.58f,.58f);
            hTeak.AddBox(new V(-4.42f,4.05f,1.05f),new V(.18f,3.10f,4.95f),default,.58f,.58f);
            hTeak.AddBox(new V(4.42f,4.05f,1.05f),new V(.18f,3.10f,4.95f),default,.58f,.58f);
            hTeak.AddBox(new V(-2.65f,4.05f,-1.35f),new V(3.65f,3.10f,.18f),default,.58f,.58f);
            hTeak.AddBox(new V(2.65f,4.05f,-1.35f),new V(3.65f,3.10f,.18f),default,.58f,.58f);
            hTeak.AddBox(new V(0f,5.15f,-1.35f),new V(1.85f,.92f,.18f),default,.58f,.58f);

            // Structural horizontal wall rails, corner timber posts & vertical plank battens
            foreach(float ty in new[]{2.62f,3.62f,4.68f,5.52f})
                hDark.AddBox(new V(0f,ty,-1.46f),new V(9.1f,.09f,.08f),default,.60f,.75f);
            foreach(float cx in new[]{-4.46f,4.46f})
            foreach(float cz in new[]{-1.38f,3.48f})
                hDark.AddBox(new V(cx,4.05f,cz),new V(.22f,3.16f,.22f),default,.75f,.55f);
            foreach(int side in new[]{-1,1})
            {
                hDark.AddBox(new V(side*2.82f,5.28f,-3.56f),new V(3.18f,.16f,.06f),default,.65f,.65f);
                for(int i=0;i<17;i++)
                    hDark.AddBox(new V(side*(1f+i*.199f),4.02f,-1.45f),new V(.022f,2.94f,.030f),default,.75f,.55f);
            }

            // Weathered double wooden doors (slightly ajar with warm moody interior oil-lamp glow!)
            Part("Interior lamp glow doorway",new V(0f,3.58f,-1.28f),new V(1.36f,2.14f,.06f),dimInteriorGlow,PrimitiveType.Cube,houseRoot);
            hDark.AddBox(new V(-.42f,3.58f,-1.44f),new V(.68f,2.18f,.08f),new V(0f,14f,0f),.72f,.62f);
            hDark.AddBox(new V(.44f,3.58f,-1.40f),new V(.68f,2.18f,.08f),new V(0f,-6f,0f),.72f,.62f);

            // Authentic Khmer louvered dark wooden windows
            foreach(float wx in new[]{-2.75f,2.75f})
            {
                hDark.AddBox(new V(wx,3.38f,-1.48f),new V(1.42f,.10f,.20f),default,.70f,.70f);
                hDark.AddBox(new V(wx,4.64f,-1.48f),new V(1.42f,.10f,.20f),default,.70f,.70f);
                Part("Window glow",new V(wx,4.01f,-1.39f),new V(1.10f,1.14f,.04f),dimInteriorGlow,PrimitiveType.Cube,houseRoot);
                for(int lv=0;lv<7;lv++)
                    hDark.AddBox(new V(wx,3.52f+lv*.165f,-1.44f),new V(1.12f,.055f,.06f),new V(22f,0f,0f),.75f,.75f);
                hDark.AddBox(new V(wx-.68f,4.02f,-1.52f),new V(.52f,1.22f,.07f),new V(0f,32f,0f),.75f,.68f);
                hDark.AddBox(new V(wx+.68f,4.02f,-1.52f),new V(.52f,1.22f,.07f),new V(0f,-28f,0f),.75f,.68f);
            }

            // Front covered wooden veranda (រានហាល) posts + balustrade railings
            foreach(float px in new[]{-4.4f,-1.25f,1.25f,4.4f})
                hDark.AddBox(new V(px,4.02f,-3.55f),new V(.19f,3.08f,.19f),default,.75f,.55f);
            hDark.AddBox(new V(0f,5.48f,-3.55f),new V(9.3f,.18f,.20f),default,.55f,.75f);
            foreach(int side in new[]{-1,1})
            {
                hDark.AddBox(new V(side*2.82f,3.44f,-3.55f),new V(3.15f,.09f,.11f),default,.65f,.75f);
                hTeak.AddBox(new V(side*2.82f,2.98f,-3.55f),new V(3.15f,.07f,.08f),default,.65f,.75f);
                for(int b=0;b<5;b++)
                    hTeak.AddBox(new V(side*(1.58f+b*.62f),2.96f,-3.55f),new V(.07f,.92f,.07f),default,.75f,.75f);
                hDark.AddBox(new V(side*4.42f,3.44f,-2.45f),new V(.10f,.09f,2.25f),default,.65f,.75f);
            }

            // Front wooden staircase (ជណ្ដើរឈើ) planted straight into the real brown earth (ZERO concrete pad!)
            for(int i=1;i<StairCount;i++)
                hTeak.AddBox(StairPoint(i)-V.up*.04f,new V(1.92f,.08f,.31f),default,.68f,.68f);
            foreach(int side in new[]{-1,1})
            {
                hDark.AddBox(new V(side*.98f,1.19f,-5.48f),new V(.12f,.22f,4.24f),new V(-35.54f,0,0),.60f,.75f);
                hTeak.AddBox(new V(side*.98f,2.16f,-5.48f),new V(.08f,.08f,4.14f),new V(-35.54f,0,0),.60f,.75f);
                hDark.AddBox(new V(side*.98f,.52f,-7.16f),new V(.14f,1.52f,.14f),default,.75f,.60f);
            }

            // Steeply pitched weathered Cambodian Clay-Tile Gabled Roof (exact 01 HOUSE Old clay tiles material + world UVs!)
            // Roof peak at y=8.52m, eave drops cleanly at 31° pitch -> gable triangle & bargeboards align 100% flush (ZERO gap!)
            hRoof.AddBox(new V(-2.72f,6.88f,1.05f),new V(6.48f,.18f,6.48f),new V(0f,0f,31f),.72f,.72f);
            hRoof.AddBox(new V( 2.72f,6.88f,1.05f),new V(6.48f,.18f,6.48f),new V(0f,0f,-31f),.72f,.72f);
            hRoof.AddBox(new V(0f,8.52f,1.05f),new V(.32f,.28f,6.68f),default,.75f,.75f);

            // Crisp world-UV triangular plank gables with horizontal clapboard ribs & flush carved Khmer bargeboards!
            foreach(float gz in new[]{-1.38f,3.48f})
            {
                hTeak.AddTriangularGable(new V(0f,5.54f,gz),9.05f,2.76f,.18f,.68f);
                // Real horizontal timber clapboard battens across the gable face so it reads as authentic nailed planks!
                float gFaceZ=gz+(gz<0?-.10f:.10f);
                for(int row=0;row<6;row++)
                {
                    float frac=(row+0.5f)/6.2f;
                    float rowY=5.56f+frac*2.65f;
                    float rowW=Mathf.Max(0.4f,9.0f*(1f-frac));
                    hDark.AddBox(new V(0f,rowY,gFaceZ),new V(rowW,.045f,.035f),default,.65f,.75f);
                }
                // Flush angled dark hardwood bargeboards sealing the clay-tile roof overhang edges cleanly
                float bargeZ=gz+(gz<0?-.90f:.90f);
                hDark.AddBox(new V(-2.72f,6.84f,bargeZ),new V(6.50f,.28f,.12f),new V(0f,0f,31f),.62f,.75f);
                hDark.AddBox(new V( 2.72f,6.84f,bargeZ),new V(6.50f,.28f,.12f),new V(0f,0f,-31f),.62f,.75f);
                // Crossed traditional Khmer gable finials
                hDark.AddBox(new V(-.16f,8.82f,bargeZ),new V(.09f,1.02f,.09f),new V(0f,0f,-24f),.75f,.75f);
                hDark.AddBox(new V( .16f,8.82f,bargeZ),new V(.09f,1.02f,.09f),new V(0f,0f, 24f),.75f,.75f);
            }

            // Weathered oxidized corrugated-iron veranda awning (dark aged corrugated metal so it never looks bright plastic!)
            var agedTinMat=new Material(Shader.Find("ThatNight/WeatheredSurface") ?? Shader.Find("Standard"))
            {
                name="AuntAgedCorrugatedTin",
                color=new Color(0.32f,0.31f,0.29f,1f),
                enableInstancing=true
            };
            var tinC=ChapterTwoRealisticNature.LoadPbrTex("CorrugatedMetal_Color");
            var tinN=ChapterTwoRealisticNature.LoadPbrTex("CorrugatedMetal_Normal");
            if(tinC) agedTinMat.SetTexture("_MainTex",tinC);
            if(tinN && agedTinMat.HasProperty("_BumpMap")){ agedTinMat.SetTexture("_BumpMap",tinN); if(agedTinMat.HasProperty("_BumpScale")) agedTinMat.SetFloat("_BumpScale",1.25f); agedTinMat.EnableKeyword("_NORMALMAP"); }
            if(agedTinMat.HasProperty("_Glossiness")) agedTinMat.SetFloat("_Glossiness",0.18f);
            if(agedTinMat.HasProperty("_Metallic")) agedTinMat.SetFloat("_Metallic",0.42f);
            if(Application.isPlaying) villageMats.Add(agedTinMat);

            hTin.AddBox(new V(0f,5.68f,-3.05f),new V(10.2f,.08f,3.95f),new V(14f,0f,0f),.75f,.75f);
            for(int rf=-2;rf<=2;rf++)
                hDark.AddBox(new V(rf*2.15f,5.55f,-3.02f),new V(.09f,.11f,3.85f),new V(14f,0f,0f),.65f,.75f);

            // Incense shelf & under-stilt daybed timber frame (seated straight on the real brown dirt!)
            hDark.AddBox(new V(.74f,3.37f,-2.08f),new V(.65f,.076f,.44f),default,.75f,.75f);
            foreach(float x in new[]{.49f,.98f})
                hTeak.AddBox(new V(x,2.94f,-2.08f),new V(.072f,.84f,.34f),default,.75f,.75f);
            hFloor.AddBox(new V(-2.65f,.49f,-.65f),new V(2.15f,.10f,1.45f),default,.65f,.65f);
            foreach(int lx in new[]{-1,1})foreach(int lz in new[]{-1,1})
                hDark.AddBox(new V(-2.65f+lx*.92f,.21f,-.65f+lz*.58f),new V(.10f,.58f,.10f),default,.75f,.75f);
            for(int i=0;i<6;i++)
                hBamboo.AddBox(new V(-2.78f,1.94f+i*.046f,.21f),new V(2.97f,.042f,.07f),default,.75f,.75f);

            // Emit the 6 clean world-UV architectural meshes for Aunt's House (1:1 Wedding House realism, tiny draw calls!)
            EmitBuilderMesh("AuntHouse_DarkHardwood",houseRoot,hDark,wed.darkHardwood);
            EmitBuilderMesh("AuntHouse_WeatheredTeak",houseRoot,hTeak,wed.weatheredTeak);
            EmitBuilderMesh("AuntHouse_Floorboards",houseRoot,hFloor,wed.wornFloorboards);
            EmitBuilderMesh("AuntHouse_ClayTileRoof",houseRoot,hRoof,wed.oldClayTiles);
            EmitBuilderMesh("AuntHouse_VerandaTin",houseRoot,hTin,agedTinMat);
            EmitBuilderMesh("AuntHouse_BambooBlinds",houseRoot,hBamboo,wed.bambooWeave);

            // Hanging porch tungsten bulb + woven daybed mat, krama pillow, and authentic Wedding earthenware jars!
            Part("Porch lamp cord",new V(0f,5.12f,-3.35f),new V(.025f,.62f,.025f),wireMat,PrimitiveType.Cube,houseRoot);
            Part("Porch lamp shade",new V(0f,4.82f,-3.35f),new V(.34f,.09f,.34f),wed.wornAluminum,PrimitiveType.Cylinder,houseRoot);
            Part("Porch lamp bulb",new V(0f,4.72f,-3.35f),new V(.12f,.15f,.12f),warmLampGlow,PrimitiveType.Sphere,houseRoot);
            Part("Woven reed mat",new V(-2.65f,.55f,-.65f),new V(1.98f,.025f,1.32f),wed.reedMat,PrimitiveType.Cube,houseRoot);
            Part("Krama pillow",new V(-3.35f,.63f,-.65f),new V(.36f,.13f,.64f),wed.kramaScarf,PrimitiveType.Cube,houseRoot);
            Part("Woven runner",new V(.74f,3.418f,-2.08f),new V(.6f,.02f,.42f),wed.kramaScarf,PrimitiveType.Cube,houseRoot);

            var waterJarMesh=ChapterTwoRealisticNature.BuildKhmerWaterJarMesh();
            foreach(V jp in new[]{new V(2.55f,-.02f,-3.25f),new V(3.48f,-.02f,-3.02f)})
            {
                var jGo=new GameObject("Water jar body");
                jGo.transform.SetParent(houseRoot,false);
                jGo.transform.localPosition=jp;
                jGo.transform.localScale=V.one*(jp.x>3f?.92f:1.02f);
                jGo.AddComponent<MeshFilter>().sharedMesh=waterJarMesh;
                var jMr=jGo.AddComponent<MeshRenderer>();
                jMr.sharedMaterial=wed.earthenwareGlaze;
                jMr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                Part("Water jar lid",jp+V.up*(jp.x>3f?.84f:.93f),new V(.54f,.035f,.54f),wed.weatheredTeak,PrimitiveType.Cylinder,houseRoot);
            }

            // 4. Individual Grounded Timber-and-Bamboo Perimeter Fences Around EVERY House in Aunt's Village!
            //    (1) Aunt's House complete 4-sided compound + open gate & lantern, PLUS
            //    (2)-(5) Each of the 4 Neighbor Stilt Houses gets its OWN individual fenced yard with road-facing gate!
            var fPosts=new ChapterTwoRealisticNature.WorldUvBoxBuilder();
            var fRails=new ChapterTwoRealisticNature.WorldUvBoxBuilder();

            void AddFenceSegment(Vector2 a,Vector2 b,float spacing=1.65f,bool tallEndPosts=false)
            {
                float len=Vector2.Distance(a,b);
                if(len<0.3f)return;
                int segs=Mathf.Max(1,Mathf.RoundToInt(len/spacing));
                Vector2 dir=(b-a)/len;
                float yaw=Mathf.Atan2(dir.x,dir.y)*Mathf.Rad2Deg;
                for(int i=0;i<=segs;i++)
                {
                    Vector2 p=Vector2.Lerp(a,b,i/(float)segs);
                    float gy=ChapterTwoRealisticNature.SampleAuntTerrainHeight(p.x,p.y);
                    bool isEnd=tallEndPosts && (i==0 || i==segs);
                    float ph=isEnd?1.58f:1.34f;
                    float pw=isEnd?.15f:.11f;
                    fPosts.AddBox(new V(p.x,gy+ph*.5f-.18f,p.y),new V(pw,ph,pw),new V(0f,yaw,0f),.75f,.65f);
                    if(i>0)
                    {
                        Vector2 prev=Vector2.Lerp(a,b,(i-1)/(float)segs);
                        float prevY=ChapterTwoRealisticNature.SampleAuntTerrainHeight(prev.x,prev.y);
                        V pa=new V(prev.x,prevY,prev.y);
                        V pb=new V(p.x,gy,p.y);
                        V mid=(pa+pb)*.5f;
                        V diff=pb-pa;
                        float segLen=diff.magnitude;
                        V eul=Quaternion.LookRotation(diff.normalized,V.up).eulerAngles;
                        foreach(float rh in new[]{.34f,.68f,1.02f})
                            fRails.AddBox(mid+V.up*rh,new V(.065f,.075f,segLen+.04f),eul,.65f,.75f);
                    }
                }
            }

            void AddHousePerimeterFence(float minX,float maxX,float minZ,float maxZ,bool gateOnSouth,float gateCenterX,float gateHalfW)
            {
                if(gateOnSouth)
                {
                    AddFenceSegment(new Vector2(minX,minZ),new Vector2(gateCenterX-gateHalfW,minZ),1.55f,true);
                    AddFenceSegment(new Vector2(gateCenterX+gateHalfW,minZ),new Vector2(maxX,minZ),1.55f,true);
                    AddFenceSegment(new Vector2(minX,maxZ),new Vector2(maxX,maxZ),1.75f);
                }
                else
                {
                    AddFenceSegment(new Vector2(minX,minZ),new Vector2(maxX,minZ),1.75f);
                    AddFenceSegment(new Vector2(minX,maxZ),new Vector2(gateCenterX-gateHalfW,maxZ),1.55f,true);
                    AddFenceSegment(new Vector2(gateCenterX+gateHalfW,maxZ),new Vector2(maxX,maxZ),1.55f,true);
                }
                AddFenceSegment(new Vector2(minX,minZ),new Vector2(minX,maxZ),1.75f);
                AddFenceSegment(new Vector2(maxX,minZ),new Vector2(maxX,maxZ),1.75f);
            }

            // (1) Aunt's House complete 4-sided compound fence (front with open gate at x=[-2.05..2.25] + left + right + back!)
            AddHousePerimeterFence(-13.6f,13.8f,-.72f,21.5f,gateOnSouth:true,gateCenterX:.10f,gateHalfW:2.15f);
            // Sturdy wooden gateposts flanking Aunt's entrance + warm gatepost lantern + open slatted gate wings
            fPosts.AddBox(new V(-2.05f,1.18f,-.72f),new V(.22f,2.38f,.22f),default,.75f,.55f);
            fPosts.AddBox(new V( 2.25f,1.08f,-.72f),new V(.22f,2.18f,.22f),default,.75f,.55f);
            fPosts.AddBox(new V(-1.68f,2.22f,-.72f),new V(.76f,.08f,.08f),default,.75f,.75f);
            Part("Gate lantern glow",new V(-1.38f,2.04f,-.72f),new V(.18f,.24f,.18f),warmLampGlow);
            foreach(int side in new[]{-1,1})
            {
                V gp=new V(side<0?-2.05f:2.25f,0f,-.72f);
                Quaternion gRot=Quaternion.Euler(0f,side<0?-16f:16f,0f);
                V ge=gRot.eulerAngles;
                fPosts.AddBox(gp+gRot*new V(0f,.58f,.08f),new V(.08f,1.08f,.08f),ge,.75f,.75f);
                fPosts.AddBox(gp+gRot*new V(0f,.58f,1.42f),new V(.08f,1.08f,.08f),ge,.75f,.75f);
                foreach(float ry in new[]{.30f,.64f,.96f})
                    fRails.AddBox(gp+gRot*new V(0f,ry,.75f),new V(.06f,.075f,1.42f),ge,.65f,.75f);
            }

            // (2)-(5) Individual 4-sided fenced compounds for EACH of the 4 Neighbor Stilt Houses!
            AddHousePerimeterFence(-28.8f,-14.8f,  2.2f, 19.8f,gateOnSouth:true, gateCenterX:-21.0f,gateHalfW:1.55f); // NW Neighbor (-21, 12)
            AddHousePerimeterFence( 15.4f, 31.8f,  3.6f, 21.8f,gateOnSouth:true, gateCenterX: 24.0f,gateHalfW:1.55f); // NE Neighbor ( 24, 14)
            AddHousePerimeterFence(-21.2f, -4.6f,-32.8f,-15.2f,gateOnSouth:false,gateCenterX:-13.0f,gateHalfW:1.55f); // SW Neighbor (-13,-25)
            AddHousePerimeterFence( 11.2f, 28.8f,-32.4f,-14.2f,gateOnSouth:false,gateCenterX: 20.0f,gateHalfW:1.55f); // SE Neighbor ( 20,-24)

            EmitBuilderMesh("VillageFences_DarkPosts",staticRootNew,fPosts,wed.darkHardwood);
            EmitBuilderMesh("VillageFences_TeakRails",staticRootNew,fRails,wed.weatheredTeak);
            EnsureAuntFenceColliders(village);

            // 5. Rural Cambodian Wooden Utility Poles + Overhead Lines grounded cleanly along the south road bank
            var poleBuilder=new ChapterTwoRealisticNature.WorldUvBoxBuilder();
            V prevPoleTopA=V.zero,prevPoleTopB=V.zero;
            for(int i=0;i<5;i++)
            {
                float px=-30f+i*15f;
                float pz=ChapterTwoRealisticNature.AuntRoadCenterZ(px)-3.65f;
                float py=ChapterTwoRealisticNature.SampleAuntTerrainHeight(px,pz);
                poleBuilder.AddBox(new V(px,py+3.05f,pz),new V(.18f,6.7f,.18f),default,.75f,.45f);
                poleBuilder.AddBox(new V(px,py+5.95f,pz),new V(.10f,.09f,1.25f),default,.75f,.75f);
                V curA=new V(px,py+5.88f,pz-.40f);
                V curB=new V(px,py+5.88f,pz+.40f);
                if(i>0)
                {
                    V dA=curA-prevPoleTopA;
                    var wA=Part("Power wire A",(prevPoleTopA+curA)*.5f,new V(.024f,.024f,dA.magnitude),wireMat);
                    wA.localRotation=Quaternion.LookRotation(dA.normalized,V.up);
                    V dB=curB-prevPoleTopB;
                    var wB=Part("Power wire B",(prevPoleTopB+curB)*.5f,new V(.024f,.024f,dB.magnitude),wireMat);
                    wB.localRotation=Quaternion.LookRotation(dB.normalized,V.up);
                }
                prevPoleTopA=curA; prevPoleTopB=curB;
                if(i==2)
                {
                    poleBuilder.AddBox(new V(px,py+5.65f,pz+.80f),new V(.07f,.07f,1.55f),default,.75f,.75f);
                    Part("Road lamp bulb",new V(px,py+5.52f,pz+1.50f),new V(.22f,.12f,.28f),warmLampGlow);
                }
            }
            EmitBuilderMesh("VillageUtilityPoles",staticRootNew,poleBuilder,wed.darkHardwood);

            // 6. ONE Single Shared Tree Asset (RealisticJungleTree — big & small scales, GPU-instanced!) +
            //    Photorealistic Tropical Bushes & 4 Neighbor Stilt Houses (ZERO duplicate tree GameObjects!)
            var treeTpl=road?road.Find("Orchard"):null;
            var bushMesh=ChapterTwoRealisticNature.BuildTropicalBushMesh(lushFernStyle:false);

            void SpawnRealisticBush(V pos,float scale,float yaw)
            {
                if(ChapterTwoRealisticNature.IsInsideAuntBuildingOrRoad(pos.x,pos.z,0.45f))return;
                float gy=ChapterTwoRealisticNature.SampleAuntTerrainHeight(pos.x,pos.z);
                var go=new GameObject("Yard tropical foliage");
                go.transform.SetParent(village,false);
                go.transform.localPosition=new V(pos.x,gy,pos.z);
                go.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
                go.transform.localScale=new V(scale,scale*0.92f,scale);
                go.AddComponent<MeshFilter>().sharedMesh=bushMesh;
                var mr=go.AddComponent<MeshRenderer>();
                mr.sharedMaterial=bushMat;
                mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
            }

            // Organic tropical understory bushes framing yard corners
            SpawnRealisticBush(new V(-5.8f,0f,10.2f),1.15f,18f);
            SpawnRealisticBush(new V(7.6f,0f,9.6f),1.25f,142f);
            SpawnRealisticBush(new V(8.8f,0f,1.2f),1.05f,74f);
            SpawnRealisticBush(new V(-6.9f,0f,1.6f),1.10f,210f);
            SpawnRealisticBush(new V(-12.2f,0f,2.0f),1.00f,38f);

            var rng=new System.Random(20069);
            float NextR(float lo,float hi)=>lo+(hi-lo)*(float)rng.NextDouble();

            // Neighboring stilt houses (each inside its own fenced compound above!)
            // Strip cloned interior realtime lights & shadow-casting SpotLights from distant neighbor houses for 60 FPS!
            var neighbour=road?road.Find("Family house"):null;
            if(neighbour)
            {
                foreach(V pos in new V[]{new(-21,0,12),new(24,0,14),new(-13,0,-25),new(20,0,-24)})
                {
                    var building=Instantiate(neighbour,staticRootNew);
                    float gy=ChapterTwoRealisticNature.SampleAuntTerrainHeight(pos.x,pos.z);
                    building.localPosition=new V(pos.x,gy,pos.z);
                    building.localRotation=Quaternion.Euler(0,(pos.z<0?180:0)+NextR(-10,10),0);
                    building.localScale=V.one*NextR(.54f,.66f);
                    foreach(var nl in building.GetComponentsInChildren<Light>(true))
                    {
                        if(!nl)continue;
                        nl.shadows=LightShadows.None;
                        nl.enabled=false;
                    }
                    foreach(var nc in building.GetComponentsInChildren<Collider>(true))
                        SafeDestroy(nc);
                }
            }

            // Collect ALL village, scenic, outer-ring, and mountain-ridge trees into ONE single GPU-instanced field
            // using the ONE shared RealisticJungleTree asset varied ONLY by big/small scale & Y-rotation!
            var allTreePos=new List<V>(560);
            var allTreeRS=new List<V>(560);

            void TryAddUnifiedTree(float x,float z,float scXZ,float scY,float yaw)
            {
                if(ChapterTwoRealisticNature.IsInsideAuntBuildingOrRoad(x,z,2.6f))return;
                // Keep tree trunks strictly clear of ALL 5 house perimeter fence lines!
                bool NearFence(float minX,float maxX,float minZ,float maxZ)
                {
                    if(x>minX-1.5f && x<maxX+1.5f && (Mathf.Abs(z-minZ)<1.55f || Mathf.Abs(z-maxZ)<1.55f)) return true;
                    if(z>minZ-1.5f && z<maxZ+1.5f && (Mathf.Abs(x-minX)<1.55f || Mathf.Abs(x-maxX)<1.55f)) return true;
                    return false;
                }
                if(NearFence(-13.6f,13.8f,-.72f,21.5f))return;
                if(NearFence(-28.8f,-14.8f,2.2f,19.8f))return;
                if(NearFence(15.4f,31.8f,3.6f,21.8f))return;
                if(NearFence(-21.2f,-4.6f,-32.8f,-15.2f))return;
                if(NearFence(11.2f,28.8f,-32.4f,-14.2f))return;
                float gy=ChapterTwoRealisticNature.SampleAuntTerrainHeight(x,z);
                allTreePos.Add(VillageCentre+new V(x,gy-.22f,z));
                allTreeRS.Add(new V(yaw,scXZ,scY));
            }

            // Scenic tall framing trees + varied smaller village shade trees (replaces separate palms & 50 GameObjects!)
            V[] villageTreeSpots={
                new(-9.6f,0f,16.2f),new(9.8f,0f,17.0f),new(11.6f,0f,6.6f),new(-11.4f,0f,-12.5f),new(13.5f,0f,-12.2f),
                new(-17f,0f,22.8f),new(-24f,0f,22.5f),new(-31.5f,0f,8f),new(-31.5f,0f,16f),new(-23f,0f,-12.5f),
                new(16.5f,0f,24.5f),new(24f,0f,24.5f),new(34.5f,0f,10f),new(34.5f,0f,18f),new(17f,0f,-11.5f),new(6.5f,0f,-13.5f),
                new(-6f,0f,24.8f),new(2f,0f,25.5f),new(9.5f,0f,24.8f),new(-2f,0f,-14.5f),new(-30f,0f,-14f),
                new(32f,0f,-14f),new(-10f,0f,31f),new(0f,0f,32f),new(11f,0f,31f),new(-36f,0f,12f),new(36f,0f,12f)
            };
            for(int i=0;i<villageTreeSpots.Length;i++)
            {
                var tp=villageTreeSpots[i];
                float baseSc=(i<5)?NextR(0.46f,0.62f):NextR(0.32f,0.52f);
                TryAddUnifiedTree(tp.x+NextR(-.8f,.8f),tp.z+NextR(-.8f,.8f),baseSc*NextR(.88f,1.12f),baseSc*NextR(.92f,1.25f),NextR(0f,360f));
            }
            for(int i=0;i<44;i++)
            {
                float a=i*Mathf.PI/22f,dist=NextR(34f,49f);
                float lx=Mathf.Cos(a)*dist;
                float lz=5f+Mathf.Sin(a)*dist;
                float sc=NextR(0.42f,0.74f);
                TryAddUnifiedTree(lx,lz,sc*NextR(.90f,1.15f),sc*NextR(.92f,1.22f),i*137f);
            }

            // Remodeled Gentle Rolling Forested Mountain Ridge Ring + Ridge Trees (same ONE shared tree asset!)
            var ridgeMesh=ChapterTwoRealisticNature.BuildMountainRidgeRingMesh(
                VillageCentre,innerRadius:60f,outerRadius:240f,radialSteps:28,angularSteps:180,seed:20069,
                out var ridgeTreePos,out var ridgeTreeRS);
            var ridgeGo=new GameObject("RealisticMountainRidgeRing");
            ridgeGo.transform.SetParent(village,false);
            ridgeGo.AddComponent<MeshFilter>().sharedMesh=ridgeMesh;
            var ridgeMr=ridgeGo.AddComponent<MeshRenderer>();
            ridgeMr.sharedMaterial=auntRidgeMat;
            ridgeMr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            ridgeMr.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;

            for(int ri=0;ri<ridgeTreePos.Count;ri++)
            {
                allTreePos.Add(ridgeTreePos[ri]);
                allTreeRS.Add(ridgeTreeRS[ri]);
            }

            if(ChapterTwoRealisticNature.TryGetSharedTreeAsset(treeTpl,out var sharedTreeMesh,out var sharedBarkMat,out var sharedLeafMat))
            {
                var treesGo=new GameObject("AuntUnifiedTreesInstanced");
                treesGo.transform.SetParent(village,false);
                var tField=treesGo.AddComponent<ChapterTwoInstancedMeshField>();
                tField.mesh=sharedTreeMesh;
                tField.materials=new[]{sharedBarkMat,sharedLeafMat};
                tField.positions=allTreePos.ToArray();
                tField.rotScale=allTreeRS.ToArray();
                tField.drawDistance=310f;
                tField.RebuildBatches();
            }

            for(int i=0;i<16;i++)
            {
                float ang=i*(Mathf.PI*2f/16f)+NextR(-0.14f,0.14f);
                float rad=NextR(11.5f,20.5f);
                float sx=Mathf.Cos(ang)*rad;
                float sz=7f+Mathf.Sin(ang)*rad;
                if(ChapterTwoRealisticNature.IsInsideAuntBuildingOrRoad(sx,sz,1.2f))continue;
                if(Mathf.Abs(sx-1.1f)<6.5f && sz>5.5f && sz<18.5f)continue;
                SpawnRealisticBush(new V(sx,0f,sz),NextR(0.85f,1.35f),NextR(0f,360f));
            }
            for(int i=0;i<6;i++)
            {
                float z=1.4f+i*3.1f;
                SpawnRealisticBush(new V(-8.0f+NextR(-1.2f,1.2f),0,z),NextR(.85f,1.35f),i*57);
                SpawnRealisticBush(new V(9.2f+NextR(-1.2f,1.2f),0,z),NextR(.85f,1.40f),i*71);
            }
            for(int i=0;i<8;i++)
            {
                float x=NextR(-6.5f,6.5f);
                SpawnRealisticBush(new V(x,0,NextR(18.2f,20.2f)),NextR(1.0f,1.45f),i*51);
            }
            OptimizeHierarchy(staticRootNew,keepLargeShadows:false);
            if(Application.isPlaying)CombineStaticGroup(staticRootNew);

            // Warm Cambodian evening lighting: gatepost lantern, porch lamp, under-stilt lamp, road pole lamp
            var gateLamp=Practical(VillageCentre+new V(-1.38f,2.05f,-.72f),new Color(1f,.68f,.32f),1.72f,10f);
            gateLamp.transform.SetParent(village,true);
            var porchLantern=Practical(VillageCentre+new V(1.1f,4.55f,8.85f),new Color(1f,.62f,.28f),1.97f,12f);
            porchLantern.transform.SetParent(village,true);
            var underHouseLamp=Practical(VillageCentre+new V(0.8f,2.05f,11.6f),new Color(1f,.58f,.24f),1.7f,9.5f);
            underHouseLamp.transform.SetParent(village,true);
            var skylight=Practical(VillageCentre+new V(2.7f,3.6f,2.8f),new Color(.52f,.68f,1f),1.12f,7f);
            skylight.transform.SetParent(village,true);
            var roadPoleLamp=Practical(VillageCentre+new V(0f,5.15f,-7.15f),new Color(1f,.72f,.36f),1.9f,15f);
            roadPoleLamp.transform.SetParent(village,true);
            roadPoleLamp.renderMode=LightRenderMode.ForceVertex;
            if(Application.isPlaying)Show(village,false);
        }

        IEnumerator VillageVisit()
        {
            bool skipped=skip;
            atVillage=true;visiting=true;playing=false;fade=1;
            story.ClearCinematicSubtitle();sound.SilenceAll();
            player.DisableControl();
            cast.HideAllOfficeCast();Show(man.transform,false);
            Show(office,false);Show(road,false);Show(yard,false);
            Show(village,true);Show(sedan,true);
            ApplyZonePerformance(PerfZone.AuntHouse);
            SetDay(.105f);RenderSettings.fogDensity=.023f;
            cam.Restore();cam.SetGrade(.12f,-.06f,1.22f);view.nearClipPlane=.035f;

            var wheels=System.Array.FindAll(sedan.GetComponentsInChildren<Transform>(),t=>t.name=="Wheel");
            foreach(var light in sedan.GetComponentsInChildren<Light>(true))light.enabled=true;

            var aunt=cast.AuntMother;
            Show(aunt.transform,true);
            receivingIncense=false;
            incenseReceiveT=-1;
            V auntStart=homeFrame.TransformPoint(-2.64f,.018f,-1.29f);
            V shelf=homeFrame.TransformPoint(.64f,3.548f,-2.2f);
            incensePackModel.SetPositionAndRotation(shelf,homeFrame.rotation);
            Show(incensePackModel,!skipped);
            V auntMeetSpot=AuntSpot+new V(0.25f,0f,-0.25f);
            Place(aunt,auntStart,174f,Mode.SeatedDaybed,Mood.Worried);
            aunt.lookWorldPos=VillageCentre+new V(-0.6f,1.3f,-14f);

            sound.PlayWeddingEerieWind(.20f);
            sound.PlayMysteryScore(.11f);
            surface=Surface.Dirt;
            elapsed=0;

            float stepClock=0f;
            void StepAudio(float distance)
            {
                stepClock+=distance/.72f;
                if(stepClock>=1f)
                {
                    stepClock-=1f;
                    shoeIndex=(shoeIndex+1)%4;
                    var clip=shoes[(int)Surface.Dirt,shoeIndex];
                    if(clip && steps)
                    {
                        steps.pitch=0.96f+0.07f*Mathf.Sin(Time.time*13f);
                        steps.panStereo=shoeIndex%2==0?-.08f:.08f;
                        steps.PlayOneShot(clip,story.IsVoiceAudioPlaying?0.36f:0.56f);
                    }
                }
            }

            // Car drives from the SIDE along the east-west red dirt road alongside Aunt's house & stops outside her gate!
            V carStartPos=VillageCentre+new V(-26.5f,.055f,-4.85f);
            V carStopPos=VillageCentre+new V(-1.85f,.055f,-4.55f);

            // Stay behind the wheel as the car slows at the gate.
            if(!skipped && !skip)
            {
                allowGlance=true;
                wheelInView=sedan.Find("Steering"); wheelRelease=0;
                sound.PlayCarDirtStop(.62f);
                yield return Shot("26I_ArrivalDriver",4.8f,t=>{
                    fade=1f-Ease(t*3.2f);
                    // Smooth deceleration curve as the car pulls up alongside Aunt's house from the left side
                    float drive=1f-Mathf.Pow(1f-Mathf.Clamp01(t/0.86f),2.4f);
                    V cPos=V.Lerp(carStartPos,carStopPos,drive);
                    float brakePitch=Mathf.Sin(Mathf.Clamp01((t-0.65f)/0.25f)*Mathf.PI)*0.85f;
                    // Heading East (+X = yaw 90 deg) gently angling slightly toward the roadside verge as it parks
                    float yaw=Mathf.Lerp(90f,84f,Ease(Mathf.Clamp01((t-0.55f)/0.40f)));
                    sedan.SetPositionAndRotation(cPos,Quaternion.Euler(brakePitch,yaw,0f));
                    float dist=(cPos-carStartPos).magnitude;
                    foreach(var w in wheels)w.localEulerAngles=V.right*(dist*Mathf.Rad2Deg/.33f);

                    aunt.lookWorldPos=cPos+V.up*1.1f;
                    V eye=sedan.TransformPoint(-.374f,1.234f,-.258f);
                    V ahead=sedan.forward*8-V.up*1.03f;
                    V target=homeFrame.TransformPoint(0,3.7f,-3.8f)-eye;
                    Look(eye,eye+V.Slerp(ahead,target,.72f*Ramp(t,.42f,.91f)),20,0,.0016f*(1-drive));
                    wheelRelease=Ramp(t,.81f,1);
                    fade=Mathf.Max(fade,Ramp(t,.9f,1));
                },null,.55f);
                wheelInView=null;
                sedan.SetPositionAndRotation(carStopPos,Quaternion.Euler(0f,84f,0f));
                if(!skip)sound.PlayCarDoorExit(.64f);
                allowGlance=false;
                yield return Shot("26I_Homestead",3.55f,t=>{
                    fade=1-Ramp(t,0,.18f);
                    V eye=VillageCentre+new V(-3.9f+2.1f*t,2.68f-.65f*t,-7.56f+.68f*t);
                    Look(eye,homeFrame.TransformPoint(0,3.9f-.7f*Ease(t),-2.9f),23);
                });
                V walkMeet=auntMeetSpot+new V(-.28f,1.62f,-2.05f);
                V underEye=homeFrame.TransformPoint(-2.92f,1.17f,-4.27f);
                yield return Shot("26I_Daybed",2.7f,t=>{
                    fade=0;
                    aunt.lookWorldPos=walkMeet;
                    Look(underEye+homeFrame.forward*(t*.27f),Head(aunt)-V.up*.34f,30);
                });
                V standing=homeFrame.TransformPoint(-2.64f,.015f,-1.74f);
                yield return Shot("26I_Rise",1.4f,t=>{
                    if(t>.32f)aunt.mode=Mode.StandingConverse;
                    aunt.transform.position=V.Lerp(auntStart,standing,Ramp(t,.11f,.85f));
                    Look(underEye+homeFrame.forward*.27f,Head(aunt)-V.up*.34f,30-5*Ease(t));
                });
                float lastWalk=0,walkLength=0;
                V clearPost=homeFrame.TransformPoint(-2.6f,.02f,-4.54f);
                V clearSteps=homeFrame.TransformPoint(-1.8f,.02f,-7.74f);
                yield return AuntWalk("26J_ApproachAunt",walkMeet,standing,clearPost,clearSteps,auntMeetSpot);
                allowGlance=true;

                // 2. Direct conversation with Aunt about what happened in Chapter 1 (no tap/knock sign!)
                V talkEye=walkMeet;
                V sideStepEnd=auntMeetSpot+new V(-1.15f,0f,1.35f);
                V talkEyeEnd=sideStepEnd+new V(-0.20f,1.62f,-1.95f);

                aunt.emotion=Mood.Worried;
                yield return Shot("MC_Porch1",3.6f,t=>{
                    V eye=talkEye+new V(0f,Mathf.Sin(t*2.4f)*0.005f,0f);
                    aunt.lookWorldPos=eye;
                    aunt.transform.rotation=Quaternion.LookRotation(V.ProjectOnPlane(eye-aunt.transform.position,V.up));
                    Look(eye,Head(aunt)-V.up*.145f,33f);
                },"MC_Porch1");

                // Walk a few gentle steps together closer to her front porch steps while discussing Chapter 1's events
                aunt.mode=Mode.WalkNatural;
                aunt.PrimeWalk(0.65f);
                lastWalk=stepClock=0;walkLength=V.Distance(talkEye,talkEyeEnd);
                yield return Shot("MC_Porch2",3.6f,t=>{
                    float u=Ease(t);
                    V aPos=V.Lerp(auntMeetSpot,sideStepEnd,u);
                    aunt.transform.position=aPos;
                    if(u>0.97f && aunt.mode!=Mode.StandingConverse) aunt.mode=Mode.StandingConverse;
                    V eye=V.Lerp(talkEye,talkEyeEnd,u)+new V(0f,-Mathf.Cos(u*walkLength*Mathf.PI*2/.72f)*.014f*Mathf.Sin(u*Mathf.PI),0f);
                    V faceDir=V.ProjectOnPlane(V.Lerp(sideStepEnd,eye,Ramp(u,.48f,.90f))-aPos,V.up);
                    if(faceDir.sqrMagnitude>.001f)
                        aunt.transform.rotation=Quaternion.Slerp(aunt.transform.rotation,Quaternion.LookRotation(faceDir),Time.deltaTime*4f);
                    aunt.lookWorldPos=eye;
                    Look(eye,Head(aunt)-V.up*.145f,Mathf.Lerp(33,35,u));
                    StepAudio((u-lastWalk)*walkLength);lastWalk=u;
                },"MC_Porch2");

                aunt.mode=Mode.StandingConverse;
                aunt.emotion=Mood.Shocked;
                yield return Shot("MC_Porch3",4.8f,t=>{
                    V eye=talkEyeEnd+new V(0f,Mathf.Sin(t*2.2f)*0.004f,0f);
                    V faceDir=V.ProjectOnPlane(eye-aunt.transform.position,V.up);
                    if(faceDir.sqrMagnitude>.001f)
                        aunt.transform.rotation=Quaternion.Slerp(aunt.transform.rotation,Quaternion.LookRotation(faceDir),Time.deltaTime*5f);
                    aunt.lookWorldPos=eye;
                    Look(eye,Head(aunt)-V.up*.14f,35+3*Ease(t));
                },"MC_Porch3",0.75f);

                aunt.emotion=Mood.Uneasy;
                yield return Shot("MC_Porch4",4.2f,t=>{
                    V eye=talkEyeEnd+new V(0f,Mathf.Sin(t*2.2f)*0.004f,0f);
                    aunt.lookWorldPos=t>0.45f?sedan.position:eye;
                    Look(eye,Head(aunt)-V.up*.14f,38-5*Ease(t));
                },"MC_Porch4");

                aunt.emotion=Mood.Worried;
                yield return Shot("MC_Porch5",3.8f,t=>{
                    V eye=talkEyeEnd+new V(0f,Mathf.Sin(t*2.2f)*0.004f,0f);
                    aunt.lookWorldPos=eye;
                    Look(eye,Head(aunt)-V.up*.14f,35+3*Ease(t));
                },"MC_Porch5");

                yield return Shot("MC_PorchWait",3.4f,t=>{
                    V eye=talkEyeEnd+V.up*(.004f*Mathf.Sin(t*2));
                    aunt.lookWorldPos=t<.79f?eye:shelf;
                    Look(eye,Head(aunt)-V.up*.15f,38-5*Ease(t));
                },"MC_PorchWait");
                if(!skip)yield return FetchPacket(talkEyeEnd,sideStepEnd,shelf);
                // Step into reach before the exchange.
                V approach=V.ProjectOnPlane(aunt.transform.position-talkEyeEnd,V.up).normalized;
                if(!skip)
                {
                    bool glanceBefore=allowGlance;
                    allowGlance=false;
                    incenseCarryPosition=incensePackModel.position;
                    incenseCarryRotation=incensePackModel.rotation;
                    incenseReceiveT=0;
                    try
                    {
                        yield return Shot("MC_Porch6_Incense",6.8f,t=>{
                            float previous=incenseReceiveT;
                            incenseReceiveT=t;
                            float step=Ramp(t,.055f,.305f);
                            float retreat=Ramp(t,.63f,.86f);
                            float nod=Ramp(t,.79f,.84f)*(1-Ramp(t,.84f,.91f));
                            float bend=Ramp(t,.23f,.385f)*(1-Ramp(t,.45f,.61f));
                            float travel=.93f*step-.42f*retreat+.104f*bend;
                            float dip=.038f*step-.038f*retreat+.017f*nod+.078f*bend;
                            V eye=talkEyeEnd+approach*travel-V.up*(dip+.017f*Mathf.Sin(step*Mathf.PI*2));
                            V right=V.Cross(V.up,approach);
                            eye+=right*(.018f*Mathf.Sin(step*Mathf.PI)-.012f*Mathf.Sin(retreat*Mathf.PI));
                            if(t>previous)StepAudio(.93f*(step-Ramp(previous,.055f,.305f))
                                +.42f*(retreat-Ramp(previous,.63f,.86f)));
                            if(!skip&&previous<.436f&&t>=.436f)Fx("BedsheetRustle",.19f);

                            V offered=IncenseOfferPoint(aunt.transform,t);
                            float inspect=Ramp(t,.5f,.67f);
                            V attention=V.Lerp(offered,eye+approach*.39f+right*.045f-V.up*.245f,inspect);
                            float lookDown=Ramp(t,.115f,.37f)*(1-Ramp(t,.68f,.855f));
                            V face=Head(aunt)-V.up*(.14f+.04f*nod);
                            V look=V.Slerp((face-eye).normalized,(attention-eye).normalized,lookDown*Mathf.Lerp(.68f,1.02f,inspect));
                            aunt.lookWorldPos=V.Lerp(eye,offered,Ramp(t,.015f,.16f)*(1-Ramp(t,.44f,.62f))*.78f);
                            Look(eye,eye+look,38f-15.5f*step+10.5f*retreat);
                        },"MC_Porch6_Incense",.435f);
                    }
                    finally
                    {
                        allowGlance=glanceBefore;
                    }
                    talkEyeEnd+=approach*.51f;
                }

                receivingIncense=false;
                Show(incensePackModel,false);
                yield return Shot("MC_PorchThanks",3.05f,t=>{
                    float nod=Ramp(t,.09f,.34f)*(1-Ramp(t,.39f,.72f));
                    V eye=talkEyeEnd-V.up*(.021f*nod)+approach*(.024f*nod);
                    aunt.lookWorldPos=eye;
                    Look(eye,Head(aunt)-V.up*(.145f+.136f*nod),33);
                },"MC_PorchThanks");
                yield return Shot("26K_Depart",1.25f,t=>{
                    fade=Ease(t);
                    Look(talkEyeEnd,Head(aunt)-V.up*.145f,33);
                });
            }

            metAunt=true;
            hasIncensePack=true;
            Show(village,false);Show(aunt.transform,false);
            visiting=false;
            // Hold Space skips only this scene (VillageVisit), advancing cleanly to HillRoad (unless loading a save!)
            skip=pendingLoad!=null;
        }

        Transform callPhone;
        float phoneLift,phoneEar,dialTap,photoReach,photoHold;
        Material screenOnMat,screenOffMat;

        void SetComputerScreen(bool on)
        {
            if(report)report.gameObject.SetActive(on);
            if(screen)
            {
                var mr=screen.GetComponent<Renderer>();
                if(mr)
                {
                    if(!screenOnMat)screenOnMat=mr.sharedMaterial;
                    if(!on)
                    {
                        if(!screenOffMat)
                        {
                            screenOffMat=new Material(Shader.Find("Standard")){color=new Color(.014f,.016f,.020f,1f)};
                            screenOffMat.SetFloat("_Glossiness",.74f);
                            screenOffMat.SetFloat("_Metallic",.08f);
                            screenOffMat.DisableKeyword("_EMISSION");
                            screenOffMat.SetColor("_EmissionColor",Color.black);
                            villageMats.Add(screenOffMat);
                        }
                        mr.sharedMaterial=screenOffMat;
                    }
                    else if(screenOnMat)
                    {
                        mr.sharedMaterial=screenOnMat;
                    }
                }
                if(screen.parent)
                {
                    foreach(var lt in screen.parent.GetComponentsInChildren<Light>(true))
                    {
                        // Toggle only the cool cyan laptop-display bounce light, leaving the warm emerald desk lamp on.
                        if(lt.transform.localPosition.x<.35f && lt.color.b>lt.color.r)
                            lt.enabled=on;
                    }
                }
            }
        }

        void HoldPhotograph()
        {
            var rim=frame.parent;
            var desk=screen.parent;
            // Anatomically natural left-hand grip along the left wooden rim:
            // palm wraps the left bezel, 4 fingers rest behind the walnut back, thumb presses the front bezel.
            V fingersDir=(rim.forward*.78f+rim.right*.44f+rim.up*.24f).normalized;
            V backDir=(-rim.right*.86f-rim.forward*.42f+rim.up*.12f).normalized;
            var grip=BipHandRotation(fingersDir,backDir);
            V wrist=rim.TransformPoint(-.224f,-.053f,-.042f);
            V approach=rim.TransformPoint(-.295f,-.065f,-.115f);
            V start=DeskPoint(-.185f,.805f,.115f);
            float reachIn=Ease(photoReach);
            // Smooth two-stage curve: rise clear of the desk/laptop, approach the left rim, then settle onto the grip.
            V mid=V.Lerp(start,approach,Ramp(photoReach,0f,.72f))+V.up*(.068f*Mathf.Sin(Mathf.PI*reachIn));
            leftArmActive=true;
            leftHandTargetW=V.Lerp(mid,wrist,Ramp(photoReach,.52f,1f));
            var travelRot=BipHandRotation((desk.forward*.75f+desk.right*.45f+desk.up*.12f).normalized,(-desk.right*.75f+desk.up*.55f).normalized);
            leftHandRotW=Quaternion.Slerp(travelRot,grip,Ramp(photoReach,.18f,.96f));
            leftFingerPose=photoHold>.15f||photoReach>.90f?FingerPose.PhotoGrip:photoReach>.32f?FingerPose.OpenPalm:FingerPose.Relaxed;
            leftElbowHintW=V.Lerp(DeskPoint(-.30f,.78f,.12f),DeskPoint(-.24f,.85f,.24f),photoHold);
            V shoulder=DeskPoint(-.122f,1.028f,.068f);
            V reach=leftHandTargetW-shoulder;
            shoulder+=reach.normalized*Mathf.Clamp(reach.magnitude-.43f,0,.105f);
            leftShoulderCam=view.transform.InverseTransformPoint(shoulder);
        }

        void PhoneHand()
        {
            var camera=view.transform;
            float ear=Ease(phoneEar);
            V check=V.Lerp(new V(.18f,-.52f,.18f),new V(.044f,-.026f,.372f),Ease(phoneLift));
            V local=V.Lerp(check,new V(.154f,-.03f,-.076f),ear);
            local.x+=.124f*Mathf.Sin(Mathf.PI*ear);
            local.y+=.006f*Mathf.Sin(Time.time*2)-dialTap*.004f;
            var rotation=camera.rotation*Quaternion.Euler(7,-172f+83*ear,-6-8*ear);
            V center=camera.TransformPoint(local);
            callPhone.SetPositionAndRotation(center,rotation);
            V up=callPhone.up, screenNormal=callPhone.forward;
            V outwards=-callPhone.right;
            rightArmActive=true;
            rightHandRotW=BipHandRotation(up*.92f-outwards*.38f-screenNormal*.09f,outwards*.86f-screenNormal*.50f);
            rightHandTargetW=center-up*.106f+outwards*.060f-screenNormal*.042f;
            rightElbowHintW=camera.TransformPoint(.32f,-.39f,.13f);
            rightFingerPose=FingerPose.Phone;
            if(photoReach>0)HoldPhotograph();
            if(dialTap<=0)return;
            leftArmActive=true;
            V reach=(outwards*.74f+up*.45f-screenNormal*.47f).normalized;
            leftHandRotW=BipHandRotation(reach,up*.59f+screenNormal*.81f);
            V key=callPhone.TransformPoint(0,-.031f,.007f);
            leftHandTargetW=V.Lerp(camera.TransformPoint(-.22f,-.43f,.15f),key-reach*.17f,Mathf.Sqrt(dialTap));
            leftElbowHintW=camera.TransformPoint(-.29f,-.39f,.14f);
            leftFingerPose=FingerPose.ScreenTap;
        }

        Transform TouchPhone(out TextMesh label)
        {
            var phone=Node(view.transform,"Touchscreen phone",V.zero);
            // Brushed band, black glass, inset speaker, camera and circular home key.
            Box(phone,V.zero,new V(.068f,.139f,.007f),barrelMetal);
            Box(phone,V.forward*.0036f,new V(.066f,.137f,.001f),rubber);
            var glass=new Material(steel){color=new Color(.032f,.13f,.19f)};
            glass.EnableKeyword("_EMISSION");
            glass.SetColor("_EmissionColor",new Color(.025f,.14f,.22f));
            villageMats.Add(glass);
            Box(phone,V.forward*.0043f,new V(.061f,.108f,.0006f),glass);
            Box(phone,new V(0,.061f,.0046f),new V(.012f,.0016f,.0005f),barrelMetal);
            void Disc(float x,float y,float z,float d,Material m)
            {
                var circle=RoundPart(phone,"Inset",new V(x,y,z),d,.0004f,m);
                circle.localRotation=Quaternion.Euler(90,0,0);
            }
            Disc(.012f,.061f,.0045f,.0028f,steel);
            Disc(0,-.061f,.0045f,.011f,barrelMetal);
            Disc(0,-.061f,.0049f,.0095f,rubber);
            var green=new Material(glass){color=new Color(.06f,.66f,.32f)};
            green.SetColor("_EmissionColor",new Color(.035f,.48f,.18f));
            villageMats.Add(green);
            Disc(0,-.031f,.005f,.019f,green);
            Disc(0,.028f,.005f,.023f,barrelMetal);
            TextMesh Caption(string content,float y,float size)
            {
                var text=Node(phone,"Contact",new V(0,y,.0057f)).gameObject.AddComponent<TextMesh>();
                text.transform.localRotation=Quaternion.Euler(0,180,0);
                text.fontSize=64;text.characterSize=size;
                text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;
                text.color=Color.white;text.text=content;
                return text;
            }
            Caption("A",.028f,.0021f);
            Caption("CALL",-.031f,.00083f);
            Caption("3G                 4:18 PM",.049f,.00072f);
            label=Caption("Aunt",.004f,.00165f);
            return phone;
        }

        IEnumerator CallHome()
        {
            allowGlance=false;
            SetComputerScreen(false);
            callPhone=TouchPhone(out var label);
            callPhone.localScale=V.one*1.14f;
            V desk=DeskPoint(.004f,1.22f,.015f);
            V forward=screen.parent.TransformDirection(.51f,-.38f,1);
            V focus=desk+forward*.51f;
            const float callLens=20.5f;
            bool dialed=false;
            if(recordInserts)BeginInsert("Dial");
            yield return Shot("14_Dial",2.65f,t=>{
                phoneLift=Ramp(t,0,.31f);
                dialTap=Ramp(t,.25f,.43f)*(1-Ramp(t,.51f,.65f));
                if(t>=.46f&&!dialed)
                {
                    dialed=true;
                    label.text="Aunt\nCalling";
                    sound.PlayPhoneDial(.32f);
                }
                phoneEar=Ramp(t,.63f,.98f);
                float down=Ramp(t,.02f,.36f)*(1-Ramp(t,.61f,.99f));
                fade=1-Ramp(t,0,.21f);
                Look(desk,focus-V.up*(.15f*down),Mathf.Lerp(callLens,35,down));
                grade.focusDist=Mathf.Lerp(2.9f,.38f,down);
                grade.focusRange=.46f;
                grade.bokehStrength=.58f;
            });
            insertActive=false;
            dialTap=0;
            phoneEar=1;
            phoneLift=1;
            allowGlance=true;
            yield return Shot("15_Ring",1.65f,t=>Look(desk,focus,callLens),continuous:true);
            label.text="Aunt";
            var keepsake=frame.parent;
            V rest=keepsake.localPosition;
            Quaternion facing=keepsake.localRotation;
            bool touchedPhoto=false,setDownPhoto=false;
            try
            {
                for(int n=1;n<=12 && !skip;n++)
                {
                    string id=$"MC_Call{n:00}";
                    yield return Shot(id,2.35f,t=>{
                        // Realistic multi-stage photograph pickup, living human hold, and gentle set-down:
                        // 1) Reach and close fingers cleanly on the frame while still on the desk
                        // 2) Lift smoothly with slight upward weight arc toward eyeline
                        // 3) Hold with subtle organic breathing & thoughtful wrist tilt
                        // 4) Set back down onto the desk with soft contact before withdrawing hand
                        float beat=n+t;
                        photoReach=Ramp(beat,5.08f,5.44f)*(1-Ramp(beat,10.68f,11.02f));
                        float lift=Ramp(beat,5.54f,6.02f)*(1-Ramp(beat,10.05f,10.56f));
                        photoHold=lift;
                        if(!touchedPhoto && beat>=5.44f)
                        {
                            touchedPhoto=true;
                            if(!review && effects && doorStop)effects.PlayOneShot(doorStop,.14f);
                        }
                        if(!setDownPhoto && beat>=10.56f)
                        {
                            setDownPhoto=true;
                            if(!review && effects && doorStop)effects.PlayOneShot(doorStop,.18f);
                        }
                        float arc=Mathf.Sin(lift*Mathf.PI);
                        float holdSteady=Ramp(beat,6.0f,6.35f)*(1-Ramp(beat,9.85f,10.15f));
                        float swayT=Time.time;
                        V breathOffset=new V(
                            Mathf.Sin(swayT*1.15f)*.0028f,
                            Mathf.Sin(swayT*1.85f)*.0032f,
                            Mathf.Cos(swayT*1.35f)*.0020f)*holdSteady;
                        float studyTiltX=Mathf.Sin(swayT*.82f)*1.8f*holdSteady;
                        float studyTiltY=Mathf.Cos(swayT*.64f)*2.4f*holdSteady;
                        float studyRoll=Mathf.Sin(swayT*.95f)*1.3f*holdSteady;

                        V holdPos=new V(.158f,1.078f,.388f)+breathOffset;
                        Quaternion holdRot=Quaternion.Euler(14f+studyTiltX,19f+studyTiltY,-3.5f+studyRoll);
                        keepsake.localPosition=V.Lerp(rest,holdPos,lift)+new V(-.018f,.052f,-.028f)*arc;
                        keepsake.localRotation=Quaternion.Slerp(facing,holdRot,lift);
                        Look(desk,focus,callLens);
                        grade.focusDist=V.Distance(desk,frame.position);
                        grade.focusRange=.65f;
                        grade.bokehStrength=.48f;
                    },id,continuous:true);
                }
            }
            finally
            {
                photoReach=0;
                photoHold=0;
                keepsake.SetLocalPositionAndRotation(rest,facing);
            }
            if(!skip)sound.PlayPhoneHangup(.34f);
            label.text="Ended";
            yield return Shot("26_HangUp",2.08f,t=>{
                phoneEar=1-Ramp(t,.02f,.44f);
                phoneLift=1-Ramp(t,.60f,.97f);
                Look(desk,focus,callLens);
                fade=Ramp(t,.78f,1);
            },continuous:true);
            Show(callPhone,false);
            Destroy(callPhone.gameObject);
            callPhone=null;
            fade=1;
            cast.HideAllOfficeCast();
            story.ClearCinematicSubtitle();
            skip=false;
        }
    }
}
