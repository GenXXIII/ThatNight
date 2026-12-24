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
                if(existingCols.Find("AuntFence_V2"))return;
                existingCols.gameObject.SetActive(false);
                existingCols.name="AuntFenceColliders_Old";
                SafeDestroy(existingCols.gameObject);
            }
            var cols=Node(root,"AuntFenceColliders",V.zero);
            Node(cols,"AuntFence_V2",V.zero);
            void Wall(string name,V localPos,V size,float yaw=0f)
            {
                var go=new GameObject(name);
                go.transform.SetParent(cols,false);
                go.transform.localPosition=localPos;
                go.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
                go.AddComponent<BoxCollider>().size=size;
            }
            Wall("AuntFenceCol_Left",new V(-7.85f,.62f,-.72f),new V(11.9f,1.30f,.52f));
            Wall("AuntFenceCol_Right",new V(8.05f,.62f,-.72f),new V(11.9f,1.30f,.52f));
            Wall("AuntGateWingCol_Left",new V(-2.25f,.60f,.02f),new V(.32f,1.25f,1.52f),-16f);
            Wall("AuntGateWingCol_Right",new V(2.45f,.60f,.02f),new V(.32f,1.25f,1.52f),16f);
        }

        void PrepareNeighbour()
        {
            var existing=GameObject.Find(AuntHouseRootName);
            if(existing)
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
            village=new GameObject(AuntHouseRootName).transform;
            village.position=VillageCentre;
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

            // Authentic Cambodian rural material palette
            var redRoadMat=MakeMat(new Color(.52f,.28f,.17f),.08f,0f,0f,"Road_RedLateriteDirt",1.6f,14f);
            var redTrackMat=MakeMat(new Color(.38f,.20f,.12f),.06f,0f,0f,"Road_RedLateriteDirt",1.2f,14f);
            var yardSoilMat=MakeMat(new Color(.44f,.26f,.16f),.06f,0f,0f,"Road_RedLateriteDirt",3.5f,3.5f);
            var grassMat=MakeMat(new Color(.16f,.25f,.12f),.05f);
            var ditchWater=MakeMat(new Color(.12f,.18f,.17f),.75f);
            var darkTeak=MakeMat(new Color(.24f,.15f,.09f),.16f);
            var warmTeak=MakeMat(new Color(.36f,.22f,.13f),.18f);
            var weatheredWood=MakeMat(new Color(.30f,.21f,.14f),.12f);
            var bambooMat=MakeMat(new Color(.52f,.43f,.26f),.18f);
            var clayTileMat=MakeMat(new Color(.48f,.21f,.13f),.18f);
            var tinRoofMat=MakeMat(new Color(.34f,.36f,.38f),.32f,.42f);
            var concreteMat=MakeMat(new Color(.56f,.54f,.49f),.10f);
            var limeMat=MakeMat(new Color(.78f,.74f,.66f),.12f);
            var jarMat=MakeMat(new Color(.34f,.24f,.18f),.28f);
            var reedMat=MakeMat(new Color(.42f,.50f,.28f),.12f);
            var kramaRed=MakeMat(new Color(.62f,.14f,.14f),.10f);
            var palmBark=MakeMat(new Color(.25f,.19f,.14f),.08f);
            var palmLeaf=MakeMat(new Color(.14f,.30f,.11f),.16f);
            var bananaLeaf=MakeMat(new Color(.19f,.38f,.13f),.22f);
            var wireMat=MakeMat(new Color(.08f,.08f,.09f),.2f);
            var warmLampGlow=MakeMat(new Color(1f,.74f,.36f),.4f,0f,2.2f);
            var windowGlow=MakeMat(new Color(1f,.66f,.28f),.25f,0f,1.45f);
            var shrineGold=MakeMat(new Color(.82f,.62f,.24f),.48f,.45f);

            // 1. Rural Cambodian Ground Plane + East-West Red Laterite Village Road (ផ្លូវដីក្រហម)
            //    Aunt's stilt house sits ALONGSIDE the road so the car drives in from the side past her gate!
            Part("Countryside meadow",new V(0f,-.12f,4f),new V(310f,.20f,310f),grassMat);
            // Continue the lane and wheel tracks into the evening haze.
            Part("Red laterite roadbed",new V(-4f,.015f,-5.2f),new V(248f,.06f,6.0f),redRoadMat);
            Part("Road verge north",new V(-4f,-.02f,-1.8f),new V(248f,.05f,1.6f),yardSoilMat);
            Part("Road verge south",new V(-4f,-.02f,-8.8f),new V(248f,.05f,1.8f),yardSoilMat);
            // Twin worn vehicle wheel ruts running along the east-west red dirt road
            Part("Wheel rut N",new V(-4f,.048f,-4.35f),new V(248f,.012f,.62f),redTrackMat);
            Part("Wheel rut S",new V(-4f,.048f,-6.05f),new V(248f,.012f,.62f),redTrackMat);
            // Shallow rural roadside rain ditch & packed red earth homestead yard pad
            Part("Roadside ditch",new V(-2f,-.04f,-1.75f),new V(248f,.06f,1.35f),ditchWater);
            Part("Homestead yard red soil",new V(0.8f,.015f,10.2f),new V(24f,.06f,21f),yardSoilMat);
            // Wooden plank driveway / culvert bridge crossing the roadside ditch directly into Aunt's open gate
            for(int p=0;p<6;p++)
                Part("Bridge plank",new V(0.15f,.065f,-2.35f+p*.24f),new V(3.6f,.055f,.20f),weatheredWood);

            // 2. Authentic Cambodian Wooden Stilt House (ផ្ទះឈើខ្មែរ)
            var houseRoot=homeFrame=Node(staticRootNew,"Aunt's Khmer Stilt House",new V(1.1f,0f,12.2f));
            houseRoot.localEulerAngles=new V(0f,-6f,0f);

            // Packed earthen plinth under stilts
            Part("Under-house earth plinth",new V(0f,.05f,.3f),new V(10.6f,.10f,8.6f),redTrackMat,PrimitiveType.Cube,houseRoot);

            // 12 sturdy hardwood stilts (សសរផ្ទះ) with concrete footing pads (ជើងតាង)
            float[] stiltX={-4.4f,-1.45f,1.45f,4.4f};
            float[] stiltZ={-3.5f,-0.2f,3.4f};
            for(int ix=0;ix<stiltX.Length;ix++)
            for(int iz=0;iz<stiltZ.Length;iz++)
            {
                float sx=stiltX[ix],sz=stiltZ[iz];
                Part("Stilt footing",new V(sx,.22f,sz),new V(.38f,.44f,.38f),concreteMat,PrimitiveType.Cube,houseRoot);
                Part("Hardwood stilt",new V(sx,1.25f,sz),new V(.22f,2.30f,.22f),darkTeak,PrimitiveType.Cube,houseRoot);
                if(iz>0)
                    Part("Floor joist Z",new V(sx,2.22f,(stiltZ[iz]+stiltZ[iz-1])*.5f),new V(.16f,.20f,stiltZ[iz]-stiltZ[iz-1]),darkTeak,PrimitiveType.Cube,houseRoot);
            }
            foreach(float sz in stiltZ)
                Part("Cross beam X",new V(0f,2.34f,sz),new V(9.3f,.18f,.18f),darkTeak,PrimitiveType.Cube,houseRoot);

            // Raised timber floor deck (main house + front covered veranda)
            Part("Raised timber deck",new V(0f,2.46f,-.05f),new V(9.4f,.12f,7.5f),warmTeak,PrimitiveType.Cube,houseRoot);

            // Upper wooden house walls (back living quarters: Z = -1.35 to +3.55, veranda: Z = -3.65 to -1.35)
            Part("Back wall",new V(0f,4.05f,3.45f),new V(9.0f,3.10f,.18f),warmTeak,PrimitiveType.Cube,houseRoot);
            Part("Left wall",new V(-4.42f,4.05f,1.05f),new V(.18f,3.10f,4.95f),warmTeak,PrimitiveType.Cube,houseRoot);
            Part("Right wall",new V(4.42f,4.05f,1.05f),new V(.18f,3.10f,4.95f),warmTeak,PrimitiveType.Cube,houseRoot);
            // Front wall flanking central double wooden doors
            Part("Front wall L",new V(-2.65f,4.05f,-1.35f),new V(3.65f,3.10f,.18f),warmTeak,PrimitiveType.Cube,houseRoot);
            Part("Front wall R",new V(2.65f,4.05f,-1.35f),new V(3.65f,3.10f,.18f),warmTeak,PrimitiveType.Cube,houseRoot);
            Part("Front door lintel",new V(0f,5.15f,-1.35f),new V(1.85f,.92f,.18f),warmTeak,PrimitiveType.Cube,houseRoot);
            // Decorative horizontal teak trim battens across upper facade
            foreach(float ty in new[]{2.62f,3.62f,4.68f,5.52f})
                Part("Facade trim",new V(0f,ty,-1.46f),new V(9.1f,.07f,.06f),darkTeak,PrimitiveType.Cube,houseRoot);
            // Wooden double doors (slightly ajar with warm interior amber oil-lamp glow!)
            Part("Interior lamp glow doorway",new V(0f,3.58f,-1.28f),new V(1.38f,2.16f,.06f),windowGlow,PrimitiveType.Cube,houseRoot);
            Part("Front door L",new V(-.46f,3.58f,-1.44f),new V(.68f,2.18f,.07f),darkTeak,PrimitiveType.Cube,houseRoot,new V(0f,22f,0f));
            Part("Front door R",new V(.48f,3.58f,-1.40f),new V(.68f,2.18f,.07f),darkTeak,PrimitiveType.Cube,houseRoot,new V(0f,-8f,0f));

            // Classic Khmer louvered wooden windows on front facade (warm amber glow peeking through shutters)
            foreach(float wx in new[]{-2.75f,2.75f})
            {
                Part("Window sill",new V(wx,3.38f,-1.48f),new V(1.38f,.09f,.18f),darkTeak,PrimitiveType.Cube,houseRoot);
                Part("Window glow",new V(wx,4.02f,-1.42f),new V(1.12f,1.16f,.05f),windowGlow,PrimitiveType.Cube,houseRoot);
                Part("Shutter L",new V(wx-.68f,4.02f,-1.52f),new V(.48f,1.20f,.06f),darkTeak,PrimitiveType.Cube,houseRoot,new V(0f,38f,0f));
                Part("Shutter R",new V(wx+.68f,4.02f,-1.52f),new V(.48f,1.20f,.06f),darkTeak,PrimitiveType.Cube,houseRoot,new V(0f,-32f,0f));
            }

            // Front covered wooden veranda (រានហាល) posts + balustrade railings (leaving center stair opening)
            foreach(float px in new[]{-4.4f,-1.25f,1.25f,4.4f})
                Part("Veranda column",new V(px,4.02f,-3.55f),new V(.18f,3.05f,.18f),darkTeak,PrimitiveType.Cube,houseRoot);
            Part("Veranda eave beam",new V(0f,5.48f,-3.55f),new V(9.3f,.18f,.20f),darkTeak,PrimitiveType.Cube,houseRoot);
            foreach(int side in new[]{-1,1})
            {
                Part("Rail top",new V(side*2.82f,3.44f,-3.55f),new V(3.15f,.09f,.11f),darkTeak,PrimitiveType.Cube,houseRoot);
                Part("Rail mid",new V(side*2.82f,2.98f,-3.55f),new V(3.15f,.07f,.08f),warmTeak,PrimitiveType.Cube,houseRoot);
                for(int b=0;b<5;b++)
                    Part("Baluster",new V(side*(1.58f+b*.62f),2.96f,-3.55f),new V(.07f,.92f,.07f),warmTeak,PrimitiveType.Cube,houseRoot);
                Part("Side rail",new V(side*4.42f,3.44f,-2.45f),new V(.10f,.09f,2.25f),darkTeak,PrimitiveType.Cube,houseRoot);
            }

            // Front wooden staircase (ជណ្ដើរឈើ) descending cleanly from veranda to yard concrete landing
            Part("Stair concrete pad",new V(0,.06f,-7.1f),new V(2.55f,.12f,1.45f),concreteMat,PrimitiveType.Cube,houseRoot);
            for(int i=1;i<StairCount;i++)
                Part("Stair tread",StairPoint(i)-V.up*.04f,new V(1.92f,.08f,.31f),warmTeak,PrimitiveType.Cube,houseRoot);
            foreach(int side in new[]{-1,1})
            {
                Part("Stair stringer",new V(side*.98f,1.19f,-5.48f),new V(.11f,.20f,4.14f),darkTeak,PrimitiveType.Cube,houseRoot,new V(-35.54f,0,0));
                Part("Stair handrail",new V(side*.98f,2.16f,-5.48f),new V(.08f,.08f,4.14f),warmTeak,PrimitiveType.Cube,houseRoot,new V(-35.54f,0,0));
                Part("Stair bottom post",new V(side*.98f,.66f,-7.16f),new V(.13f,1.24f,.13f),darkTeak,PrimitiveType.Cube,houseRoot);
            }

            // Steeply pitched traditional Cambodian Clay-Tile Gabled Roof (ដំបូលក្បឿងខ្មែរ) + Khmer gable peaks
            Part("Roof slope L",new V(-2.72f,7.02f,1.05f),new V(6.45f,.18f,6.4f),clayTileMat,PrimitiveType.Cube,houseRoot,new V(0f,0f,31f));
            Part("Roof slope R",new V(2.72f,7.02f,1.05f),new V(6.45f,.18f,6.4f),clayTileMat,PrimitiveType.Cube,houseRoot,new V(0f,0f,-31f));
            Part("Roof ridge cap",new V(0f,8.66f,1.05f),new V(.30f,.28f,6.6f),clayTileMat,PrimitiveType.Cube,houseRoot);
            // Front & back wooden triangular gable infill (ហោជាង) + traditional crossed Khmer roof finials
            foreach(float gz in new[]{-1.38f,3.48f})
            {
                Part("Gable lower",new V(0f,6.05f,gz),new V(7.5f,1.05f,.18f),darkTeak,PrimitiveType.Cube,houseRoot);
                Part("Gable mid",new V(0f,6.92f,gz),new V(4.8f,.95f,.18f),darkTeak,PrimitiveType.Cube,houseRoot);
                Part("Gable peak",new V(0f,7.72f,gz),new V(2.2f,.85f,.18f),darkTeak,PrimitiveType.Cube,houseRoot);
                // Ornate crossed wooden Khmer roof finials (ក្បាលដំបូល)
                Part("Khmer finial L",new V(-.18f,8.95f,gz+(gz<0?-.65f:.65f)),new V(.10f,1.15f,.10f),shrineGold,PrimitiveType.Cube,houseRoot,new V(0f,0f,-24f));
                Part("Khmer finial R",new V(.18f,8.95f,gz+(gz<0?-.65f:.65f)),new V(.10f,1.15f,.10f),shrineGold,PrimitiveType.Cube,houseRoot,new V(0f,0f,24f));
            }
            // Lower corrugated-tin front veranda awning (សំយាប) sheltering the porch & stairs
            Part("Veranda tin awning",new V(0f,5.68f,-3.05f),new V(10.2f,.10f,3.95f),tinRoofMat,PrimitiveType.Cube,houseRoot,new V(14f,0f,0f));
            // Hanging porch tungsten bulb beneath the veranda eave
            Part("Porch lamp cord",new V(0f,5.12f,-3.35f),new V(.025f,.62f,.025f),wireMat,PrimitiveType.Cube,houseRoot);
            Part("Porch lamp shade",new V(0f,4.82f,-3.35f),new V(.34f,.09f,.34f),tinRoofMat,PrimitiveType.Cylinder,houseRoot);
            Part("Porch lamp bulb",new V(0f,4.72f,-3.35f),new V(.13f,.16f,.13f),warmLampGlow,PrimitiveType.Sphere,houseRoot);

            // Under-stilt Cambodian living props (ក្រោមផ្ទះ): wooden slat daybed (គ្រែឈើ), mat, water jars (ពាងទឹក)
            Part("Under-stilt daybed top",new V(-2.65f,.58f,-.65f),new V(2.15f,.10f,1.45f),warmTeak,PrimitiveType.Cube,houseRoot);
            Part("Woven reed mat",new V(-2.65f,.64f,-.65f),new V(1.98f,.025f,1.32f),reedMat,PrimitiveType.Cube,houseRoot);
            Part("Krama pillow",new V(-3.35f,.72f,-.65f),new V(.36f,.14f,.65f),kramaRed,PrimitiveType.Cube,houseRoot);
            foreach(int lx in new[]{-1,1})foreach(int lz in new[]{-1,1})
                Part("Daybed leg",new V(-2.65f+lx*.92f,.29f,-.65f+lz*.58f),new V(.10f,.58f,.10f),darkTeak,PrimitiveType.Cube,houseRoot);
            // Large Cambodian earthen/cement water jars (ពាងទឹក) beside front-right stairs
            foreach(V jp in new[]{new V(2.55f,.48f,-3.25f),new V(3.48f,.44f,-3.05f)})
            {
                Part("Water jar body",jp,new V(.78f,.46f,.78f),jarMat,PrimitiveType.Sphere,houseRoot);
                Part("Water jar base",jp+V.down*.32f,new V(.56f,.22f,.56f),jarMat,PrimitiveType.Cylinder,houseRoot);
                Part("Water jar rim",jp+V.up*.38f,new V(.52f,.08f,.52f),jarMat,PrimitiveType.Cylinder,houseRoot);
                Part("Water jar lid",jp+V.up*.46f,new V(.58f,.04f,.58f),weatheredWood,PrimitiveType.Cylinder,houseRoot);
            }

            // (Spirit house removed near Aunt's home so the iconic Khmer Spirit House belongs exclusively to the Save Place.)

            // 4. Split-Bamboo & Timber Compound Fence (របងឫស្សី) + Open Wooden Gate (ទ្វាររបង)
            for(int side=-1;side<=1;side+=2)
            {
                float startX=side>0?2.25f:-2.05f;
                for(int i=0;i<9;i++)
                {
                    float fx=startX+side*i*1.45f;
                    Part("Fence post",new V(fx,.62f,-.72f),new V(.11f,1.28f,.11f),weatheredWood);
                    if(i>0)
                    {
                        float midX=fx-side*.725f;
                        Part("Bamboo rail top",new V(midX,1.02f,-.72f),new V(1.48f,.075f,.065f),bambooMat);
                        Part("Bamboo rail mid",new V(midX,.66f,-.72f),new V(1.48f,.075f,.065f),bambooMat);
                        Part("Bamboo rail low",new V(midX,.32f,-.72f),new V(1.48f,.075f,.065f),bambooMat);
                    }
                }
            }
            // Sturdy wooden gateposts flanking Aunt's entrance + warm gatepost lantern
            Part("Gatepost L",new V(-2.05f,1.18f,-.72f),new V(.22f,2.38f,.22f),darkTeak);
            Part("Gatepost R",new V(2.25f,1.08f,-.72f),new V(.22f,2.18f,.22f),darkTeak);
            Part("Gate lantern arm",new V(-1.68f,2.22f,-.72f),new V(.76f,.08f,.08f),darkTeak);
            Part("Gate lantern glow",new V(-1.38f,2.04f,-.72f),new V(.18f,.24f,.18f),warmLampGlow);
            // Open rustic bamboo slatted gate wings swung neatly inward right from the gateposts (Z = -0.72 -> +0.75)
            foreach(int side in new[]{-1,1})
            {
                var wing=Node(staticRootNew,side<0?"Open gate wing L":"Open gate wing R",new V(side<0?-2.05f:2.25f,0f,-.72f));
                wing.localEulerAngles=new V(0f,side<0?-16f:16f,0f);
                Part("Gate stile near",new V(0f,.58f,.08f),new V(.08f,1.08f,.08f),darkTeak,PrimitiveType.Cube,wing);
                Part("Gate stile far",new V(0f,.58f,1.42f),new V(.08f,1.08f,.08f),darkTeak,PrimitiveType.Cube,wing);
                foreach(float ry in new[]{.30f,.64f,.96f})
                    Part("Gate slat",new V(0f,ry,.75f),new V(.06f,.075f,1.42f),bambooMat,PrimitiveType.Cube,wing);
            }
            EnsureAuntFenceColliders(village);

            // 5. Rural Cambodian Wooden Utility Poles + Overhead Lines along the opposite side of the East-West Road
            for(int i=0;i<5;i++)
            {
                float px=-30f+i*15f;
                Part("Road power pole",new V(px,3.2f,-8.65f),new V(.18f,6.4f,.18f),darkTeak);
                Part("Pole crossarm",new V(px,5.95f,-8.65f),new V(.10f,.09f,1.25f),darkTeak);
                if(i<4)
                {
                    Part("Power wire A",new V(px+7.5f,5.88f,-9.05f),new V(15f,.024f,.024f),wireMat);
                    Part("Power wire B",new V(px+7.5f,5.88f,-8.25f),new V(15f,.024f,.024f),wireMat);
                }
                if(i==2)
                {
                    Part("Road lamp arm",new V(px,5.65f,-7.85f),new V(.07f,.07f,1.55f),weatheredWood);
                    Part("Road lamp bulb",new V(px,5.52f,-7.15f),new V(.22f,.12f,.28f),warmLampGlow);
                }
            }

            // 6. Iconic Cambodian Sugar Palms (ដើមត្នោត) & Organic Tropical Foliage Clusters
            var treeTpl=road.Find("Orchard");
            var shrubTpl=road.Find("Hibiscus");

            void SpawnSugarPalm(V pos,float h,float yaw)
            {
                var p=Node(staticRootNew,"Sugar palm",pos);
                p.localEulerAngles=new V(0f,yaw,0f);
                Part("TrunkA",new V(0f,h*.28f,0f),new V(.28f,h*.29f,.28f),palmBark,PrimitiveType.Cylinder,p);
                Part("TrunkB",new V(.14f,h*.74f,.06f),new V(.20f,h*.27f,.20f),palmBark,PrimitiveType.Cylinder,p,new V(1.4f,0f,-2.2f));
                var crown=Node(p,"Crown",new V(.22f,h,.08f));
                for(int f=0;f<11;f++)
                {
                    float a=f*(360f/11f)+(f%2)*12f;
                    float pitch=f%3==0?12f:(f%3==1?32f:50f);
                    var fr=Node(crown,"Frond",V.zero);
                    fr.localEulerAngles=new V(pitch,a,0f);
                    // Graceful 2-segment arched palm frond (slender stem + drooping fan tip)
                    Part("FrondStem",new V(0f,.02f,.88f),new V(.16f,.035f,1.75f),palmLeaf,PrimitiveType.Cube,fr,new V(-6f,0f,0f));
                    Part("FrondTip",new V(0f,-.26f,2.15f),new V(.48f,.03f,1.35f),palmLeaf,PrimitiveType.Cube,fr,new V(28f,0f,0f));
                }
            }

            // Organic Cambodian yard tropical shrubs (using Chapter 1's sculpted Hibiscus mesh instead of blocky cube planks!)
            void SpawnBananaCluster(V pos,float scale,float yaw)
            {
                if(shrubTpl)
                {
                    for(int s=0;s<3;s++)
                    {
                        float a=(yaw+s*120f)*Mathf.Deg2Rad;
                        var b=Instantiate(shrubTpl,staticRootNew);
                        b.name="Yard tropical foliage";
                        b.localPosition=pos+new V(Mathf.Cos(a)*.55f,0f,Mathf.Sin(a)*.55f);
                        b.localRotation=Quaternion.Euler(0f,yaw+s*115f,0f);
                        b.localScale=shrubTpl.localScale*(scale*(0.85f+s*0.18f));
                    }
                }
            }

            // Keep clear of the east-west road corridor (Z between -9.5 and -1.5)
            SpawnSugarPalm(new V(-8.8f,0f,15.5f),11.8f,24f);
            SpawnSugarPalm(new V(9.6f,0f,17.2f),12.6f,112f);
            SpawnSugarPalm(new V(12.2f,0f,6.4f),10.8f,205f);
            SpawnSugarPalm(new V(-15.5f,0f,5.2f),11.2f,68f);
            SpawnSugarPalm(new V(13.5f,0f,-12.2f),12.0f,148f);
            SpawnSugarPalm(new V(-11.4f,0f,-12.5f),12.4f,300f);

            // Lush organic tropical shrubs flanking Aunt's stilt house & bamboo fence
            SpawnBananaCluster(new V(-5.8f,0f,10.2f),1.15f,18f);
            SpawnBananaCluster(new V(7.6f,0f,9.6f),1.25f,142f);
            SpawnBananaCluster(new V(8.8f,0f,1.2f),1.05f,74f);
            SpawnBananaCluster(new V(-6.9f,0f,1.6f),1.10f,210f);
            SpawnBananaCluster(new V(-12.2f,0f,2.0f),1.00f,38f);

            // Lightweight rural village treeline backdrop (keeping east-west road completely clear!)
            var rng=new System.Random(20069);
            float NextR(float lo,float hi)=>lo+(hi-lo)*(float)rng.NextDouble();

            if(treeTpl)
            {
                V[] treeSpots={
                    new(-13.5f,0f,18f),new(-17f,0f,9f),new(-23f,0f,3f),new(-28f,0f,5f),new(-22f,0f,-13.5f),
                    new(14.5f,0f,18f),new(16.5f,0f,8f),new(22f,0f,3f),new(17f,0f,-13f),new(8f,0f,-14.5f),
                    new(-6f,0f,23f),new(2f,0f,24.5f),new(9.5f,0f,23f),new(-18f,0f,24f),new(18f,0f,24f),
                    new(-22f,0f,14f),new(-2f,0f,-15f),new(22f,0f,13f),new(-12f,0f,-14.5f),new(-30f,0f,-14f),
                    new(26f,0f,-14f),new(-10f,0f,30f),new(0f,0f,31f),new(11f,0f,30f),new(-34f,0f,12f),new(30f,0f,10f)
                };
                foreach(var tp in treeSpots)
                {
                    var t=Instantiate(treeTpl,staticRootNew);
                    t.name="Village mango tree";
                    t.localPosition=tp+new V(NextR(-1.0f,1.0f),0f,NextR(-1.0f,1.0f));
                    t.localRotation=Quaternion.Euler(0f,NextR(0f,360f),0f);
                    t.localScale=treeTpl.localScale*NextR(0.95f,1.45f);
                    foreach(var c in t.GetComponentsInChildren<Collider>(true))SafeDestroy(c);
                }
            }

            if(shrubTpl)
            {
                for(int i=0;i<18;i++)
                {
                    float ang=i*(Mathf.PI*2f/18f)+NextR(-0.12f,0.12f);
                    float rad=NextR(11.5f,19.5f);
                    float sx=Mathf.Cos(ang)*rad;
                    float sz=7f+Mathf.Sin(ang)*rad;
                    // Keep road corridor & front yard clear
                    if(sz>-9.8f && sz<-1.2f)continue;
                    if(Mathf.Abs(sx-1.1f)<6.5f && sz>5.5f && sz<18.5f)continue;
                    var bush=Instantiate(shrubTpl,staticRootNew);
                    bush.name="Roadside shrub";
                    bush.localPosition=new V(sx,0f,sz);
                    bush.localRotation=Quaternion.Euler(0f,NextR(0f,360f),0f);
                    bush.localScale=shrubTpl.localScale*NextR(0.9f,1.45f);
                }
            }

            // Borrow the wedding house's silk and timber palette. Keep the centre bay open.
            var silk=office.Find("Opharn Co-Manager Office/Executive silk rug");
            var cloth=silk?silk.GetComponent<Renderer>().sharedMaterial:kramaRed;
            foreach(int side in new[]{-1,1})
            {
                for(int i=0;i<24;i++)
                {
                    float u=(i+.5f)/24;
                    float drop=.38f*Mathf.Sin(Mathf.PI*u);
                    V p=new(side*(1.21f+3.26f*u),5.28f-drop,-3.69f+.026f*(i%2));
                    Part("Silk swag",p,new V(.154f,.36f,.054f),cloth,PrimitiveType.Cube,houseRoot);
                    Part("Gold hem",p-V.up*.177f,new V(.154f,.034f,.063f),shrineGold,PrimitiveType.Cube,houseRoot);
                    if(i%4==1)Part("Garland light",p-V.up*.28f,V.one*.083f,warmLampGlow,PrimitiveType.Sphere,houseRoot);
                }
                foreach(float x in new[]{1.26f,4.4f})
                {
                    Part("Crimson sash",new V(x*side,4.27f,-3.68f),new V(.24f,2.0f,.16f),kramaRed,PrimitiveType.Cube,houseRoot);
                    Part("Brooch",new V(x*side,3.86f,-3.78f),new V(.23f,.23f,.064f),shrineGold,PrimitiveType.Sphere,houseRoot);
                }
                for(int i=0;i<17;i++)
                    Part("Teak siding",new V(side*(1f+i*.199f),4.02f,-1.45f),new V(.017f,2.94f,.025f),darkTeak,PrimitiveType.Cube,houseRoot);
            }
            Part("Incense shelf",new V(.74f,3.37f,-2.08f),new V(.65f,.076f,.44f),darkTeak,PrimitiveType.Cube,houseRoot);
            foreach(float x in new[]{.49f,.98f})
                Part("Stand",new V(x,2.94f,-2.08f),new V(.072f,.84f,.34f),warmTeak,PrimitiveType.Cube,houseRoot);
            Part("Woven runner",new V(.74f,3.418f,-2.08f),new V(.6f,.02f,.42f),cloth,PrimitiveType.Cube,houseRoot);
            for(int i=0;i<6;i++)
                Part("Rolled bamboo blind",new V(-2.78f,1.94f+i*.046f,.21f),new V(2.97f,.042f,.07f),bambooMat,PrimitiveType.Cube,houseRoot);
            // Layer nearby gardens, neighbouring stilt houses and distant crowns behind the fence.
            var neighbour=road.Find("Family house");
            if(neighbour)
            {
                foreach(V pos in new V[]{new(-21,0,12),new(24,0,14),new(-13,0,-25),new(20,0,-24)})
                {
                    var building=Instantiate(neighbour,staticRootNew);
                    building.localPosition=pos;
                    building.localRotation=Quaternion.Euler(0,(pos.z<0?180:0)+NextR(-16,16),0);
                    building.localScale=V.one*NextR(.52f,.7f);
                }
            }
            for(int i=0;i<40;i++)
            {
                float a=i*Mathf.PI/20,dist=NextR(32,47);
                V location=new(Mathf.Cos(a)*dist,0,5+Mathf.Sin(a)*dist);
                if(Mathf.Abs(location.z+5.2f)<5)continue;
                if(treeTpl)
                {
                    var canopy=Instantiate(treeTpl,staticRootNew);
                    canopy.localPosition=location;
                    canopy.localScale=treeTpl.localScale*NextR(1.28f,2.13f);
                    canopy.localRotation=Quaternion.Euler(0,i*137,0);
                }
                if(i%5==0)SpawnSugarPalm(location+V.right*2,NextR(10,16),i*68);
            }
            for(int i=0;i<8;i++)
            {
                float z=1.1f+i*2.45f;
                SpawnBananaCluster(new V(-7.8f+NextR(-1,1),0,z),NextR(.75f,1.5f),i*57);
                SpawnBananaCluster(new V(8.9f+NextR(-1,1),0,z),NextR(.8f,1.6f),i*71);
            }

            // A continuous, uneven far bank is visible through the gaps between tree trunks.
            var bank=MakeMat(new Color(.075f,.125f,.085f));
            for(int ring=0;ring<2;ring++)
            for(int i=0;i<44;i++)
            {
                float a=(i+ring*.5f)*Mathf.PI/22;
                float radius=ring==0?57:78;
                float h=NextR(7,15)+ring*6;
                V p=new V(Mathf.Cos(a)*radius,-h*.22f,Mathf.Sin(a)*radius-5.2f);
                Part("Tree-covered ridge",p,new V(NextR(20,31),h*1.64f,NextR(18,28)),
                    ring==0?bank:grassMat,PrimitiveType.Sphere);
            }
            for(int i=0;i<16;i++)
            {
                float x=NextR(-5.7f,6);
                SpawnBananaCluster(new V(x,0,NextR(17.5f,20.4f)),NextR(1.4f,2.6f),i*51);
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
            V auntStart=homeFrame.TransformPoint(-2.64f,.108f,-1.23f);
            V shelf=homeFrame.TransformPoint(.64f,3.548f,-2.2f);
            incensePackModel.SetPositionAndRotation(shelf,homeFrame.rotation);
            Show(incensePackModel,!skipped);
            V auntMeetSpot=AuntSpot+new V(0.25f,0f,-0.25f);
            Place(aunt,auntStart,174f,Mode.SeatedExecutive,Mood.Worried);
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
                V standing=homeFrame.TransformPoint(-2.64f,.105f,-1.74f);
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
