using System;
using System.Collections.Generic;
using System.Linq;
using ThatNight.ChapterOne;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using V=UnityEngine.Vector3;

namespace ThatNight.ChapterTwo.Editor
{
    public static partial class InvestigationSet
    {
        public static void OpenArch(Transform map)
        {
            var broad=map.GetComponentsInChildren<BoxCollider>(true).SingleOrDefault(c=>c.name=="Ceremonial wedding entrance archway");
            if(!broad||!broad.enabled)return;
            broad.enabled=false;
            group=map;
            foreach(int side in new[]{-1,1})
                Barrier(new V(side*3.04f,23.21f,-14.31f),new V(1.37f,4.61f,1.7f));
            Barrier(new V(0,26.05f,-14.31f),new V(7.44f,1.66f,1.72f));
        }

        static void BuildPoliceCrimePerimeter(Transform parent)
        {
            float y0=SiteLayout.HillElevation-0.12f; // 20.88m exact Chapter 1 wedding yard
            var police=Group("Police investigation barricade",new V(0,y0,0),parent);
            var tapeMat=Mat("Police_InvestigationTape","ffffff",.34f,.04f,"Police_InvestigationTape",1);
            var signMat=Mat("Police_BarricadeSign","ffffff",.28f,.04f,"Police_BarricadeSign",1);
            var yellow=Mat("PoliceYellow","f2c71a",.48f,.12f);
            var orange=Mat("PoliceOrange","eb520d",.36f,0);
            var prevGroup=group;
            group=police;

            V[] leftFront={new(-18.5f,0,-15.5f),new(-13.8f,0,-15.5f),new(-9.0f,0,-15.5f),new(-4.35f,0,-15.5f)};
            V[] rightFront={new(4.35f,0,-15.5f),new(9.0f,0,-15.5f),new(13.8f,0,-15.5f),new(18.5f,0,-15.5f)};
            V[] leftSide={new(-18.5f,0,-15.5f),new(-18.5f,0,-9.2f),new(-18.5f,0,-3.0f)};
            V[] rightSide={new(18.5f,0,-15.5f),new(18.5f,0,-9.2f),new(18.5f,0,-3.0f)};

            void Post(V p,bool tall)
            {
                float h=tall?2.22f:1.44f;
                Box("Post base",p+V.up*.03f,new V(.32f,.06f,.32f),ink,false,police);
                Drum("Post pole",p+V.up*(h*.5f),.065f,h,ink,police);
                for(float by=.42f;by<h-.18f;by+=.38f)
                    Drum("Post band",p+V.up*by,.074f,.14f,yellow,police);
                Ball("Post cap",p+V.up*(h+.02f),new V(.09f,.07f,.09f),yellow,police);
            }

            void TapeSpan(V a,V b,float sag)
            {
                const int segs=5;
                for(int s=0;s<segs;s++)
                {
                    float u0=s/(float)segs,u1=(s+1)/(float)segs;
                    V p0=V.Lerp(a,b,u0)+V.down*(4f*sag*u0*(1f-u0));
                    V p1=V.Lerp(a,b,u1)+V.down*(4f*sag*u1*(1f-u1));
                    V mid=(p0+p1)*.5f;
                    V dir=p1-p0;
                    float len=dir.magnitude;
                    if(len<.01f)continue;
                    var seg=Group("Police tape",mid,police);
                    V right=dir.normalized;
                    V fwd=V.Cross(right,V.up).normalized;
                    if(fwd.sqrMagnitude<.001f)fwd=V.forward;
                    seg.localRotation=Quaternion.LookRotation(fwd,V.up);
                    Part("Front",new V(0,0,-.004f),new V(len+.02f,.12f,1),tapeMat,PrimitiveType.Quad,false,seg);
                    var bk=Part("Back",new V(0,0,.004f),new V(len+.02f,.12f,1),tapeMat,PrimitiveType.Quad,false,seg);
                    bk.localRotation=Quaternion.Euler(0,180,0);
                }
            }

            void Chain(V[] pts,float y,float sag)
            {
                for(int i=0;i<pts.Length-1;i++) TapeSpan(pts[i]+V.up*y,pts[i+1]+V.up*y,sag);
            }

            for(int i=0;i<leftFront.Length;i++) Post(leftFront[i],i==leftFront.Length-1);
            for(int i=0;i<rightFront.Length;i++) Post(rightFront[i],i==0);
            for(int i=1;i<leftSide.Length;i++) Post(leftSide[i],false);
            for(int i=1;i<rightSide.Length;i++) Post(rightSide[i],false);

            Chain(leftFront,1.22f,.08f); Chain(leftFront,.74f,.07f);
            Chain(rightFront,1.22f,.08f); Chain(rightFront,.74f,.07f);
            Chain(leftSide,1.18f,.08f); Chain(leftSide,.70f,.06f);
            Chain(rightSide,1.18f,.08f); Chain(rightSide,.70f,.06f);

            // Walk-under police line across entrance arch + snapped hanging tape tails
            TapeSpan(new V(-4.35f,2.10f,-15.5f),new V(4.35f,2.10f,-15.5f),.14f);
            TapeSpan(new V(-4.35f,1.18f,-15.5f),new V(-2.25f,.42f,-15.1f),.06f);
            TapeSpan(new V(4.35f,1.18f,-15.5f),new V(2.25f,.38f,-15.0f),.06f);

            // Two official Cambodian Police Barricade Sawhorses flanking entrance
            void Barricade(V p,float yaw)
            {
                var b=Group("Police barricade",p,police);
                b.localEulerAngles=V.up*yaw;
                foreach(int s in new[]{-1,1})
                {
                    float lx=s*.92f;
                    Box("LegF",new V(lx,.54f,.22f),new V(.07f,1.12f,.07f),steel,false,b).localEulerAngles=V.right*-16;
                    Box("LegB",new V(lx,.54f,-.22f),new V(.07f,1.12f,.07f),steel,false,b).localEulerAngles=V.right*16;
                    Box("Foot",new V(lx,.03f,0),new V(.08f,.06f,.78f),steel,false,b);
                }
                Box("Board",new V(0,.80f,0),new V(2.04f,.94f,.06f),oak,false,b);
                Part("SignF",new V(0,.80f,-.034f),new V(1.96f,.88f,1),signMat,PrimitiveType.Quad,false,b);
                var sb=Part("SignB",new V(0,.80f,.034f),new V(1.96f,.88f,1),signMat,PrimitiveType.Quad,false,b);
                sb.localEulerAngles=V.up*180;
            }
            Barricade(new V(-4.15f,0,-16.85f),16f);
            Barricade(new V(4.35f,0,-16.70f),-22f);

            // Reflective police traffic cones
            V[] cones={new(-6.4f,0,-16.9f),new(-2.15f,0,-16.6f),new(2.2f,0,-16.5f),new(6.5f,0,-16.8f),new(10.8f,0,-16.6f)};
            foreach(var cp in cones)
            {
                Box("Cone base",cp+V.up*.025f,new V(.36f,.05f,.36f),ink,false,police);
                Drum("Cone1",cp+V.up*.13f,.24f,.22f,orange,police);
                Drum("Cone band",cp+V.up*.29f,.19f,.13f,linen,police);
                Drum("Cone2",cp+V.up*.43f,.14f,.17f,orange,police);
                Drum("Cone tip",cp+V.up*.56f,.08f,.11f,orange,police);
            }
            group=prevGroup;
        }

        static void StripActiveWeddingAndLights(Transform yardRoot)
        {
            // 1. Remove render batches overlapping the wedding/house compound so stripped tables/chairs/carpet
            //    cannot remain baked inside 09 RENDER BATCHES, while keeping distant Village & Forest batches intact!
            var batchRoot=yardRoot.Find("09 RENDER BATCHES - generated performance geometry");
            var removedBounds=new List<Bounds>();
            if(batchRoot)
            {
                var toRemove=new List<GameObject>();
                foreach(Transform b in batchRoot)
                {
                    var mr=b.GetComponent<MeshRenderer>();
                    if(!mr)continue;
                    var c=mr.bounds.center;
                    if(c.x>=-30f&&c.x<=30f&&c.z>=-24f&&c.z<=52f)
                    {
                        removedBounds.Add(mr.bounds);
                        toRemove.Add(b.gameObject);
                    }
                }
                foreach(var go in toRemove) UnityEngine.Object.DestroyImmediate(go);
            }

            // Re-enable authored MeshRenderers inside the compound (or intersecting any removed batch)
            foreach(var marker in yardRoot.GetComponentsInChildren<RenderBatchSource>(true))
            {
                if(!marker)continue;
                var mr=marker.GetComponent<MeshRenderer>();
                if(!mr)continue;
                string path=GetHierarchyPath(marker.transform,yardRoot);
                bool inCompound=path.Contains("01 HOUSE")||path.Contains("02 WEDDING")||path.Contains("03 KITCHEN")||path.Contains("08 CATTLE");
                bool hitsRemoved=false;
                if(!inCompound)
                {
                    var pos=marker.transform.position;
                    for(int i=0;i<removedBounds.Count;i++)
                        if(removedBounds[i].Contains(pos)){hitsRemoved=true;break;}
                }
                if(inCompound||hitsRemoved)
                {
                    mr.enabled=true;
                    UnityEngine.Object.DestroyImmediate(marker);
                }
            }

            // 2. Strip active wedding clutter (music, hair cutting, banquet tables/chairs, carpet, cookware, festive swags)
            //    leaving ONLY the eerily empty wedding tent (marquee roof & poles) + dark house!
            var wedding=yardRoot.Find("02 WEDDING - full marquee with seating dance and catering");
            if(wedding)
            {
                string[] stripWedding={
                    "left and right guest banquet",
                    "right hair cutting ceremony",
                    "ceremonial wedding carpet",
                    "banquet",
                    "hair cutting",
                    "gaat sah",
                    "pinpeat",
                    "music",
                    "speaker",
                    "bass",
                    "fruit procession",
                    "gift reception",
                    "welcome easel",
                    "picture frame",
                    "bridesmaid",
                    "groomsman",
                    "sen chang dai",
                    "wrist-tying",
                    "cooking pot",
                    "banquet stove",
                    "dish washing",
                    "food preparation",
                    "serving table",
                    "cooks preparation",
                    "worn table",
                    "table leg",
                    "pot lid",
                    "pot side",
                    "paper lantern"
                };
                DestroyMatchingChildren(wedding,stripWedding);
            }

            var house=yardRoot.Find("01 HOUSE - raised timber home");
            if(house)
            {
                string[] stripHouseWedding={
                    "living room festive wedding",
                    "wedding fruit procession offering display",
                    "traditional cambodian wedding paper lantern",
                    "ceremonial floor standing floral urn",
                    "sacred wrist-tying ceremony altar",
                    "central cambodian wedding guest reception",
                    "staircase landing lantern",
                    "veranda porch eaves lantern"
                };
                DestroyMatchingChildren(house,stripHouseWedding);

                // Clean Bopha's Bedroom: REMOVE ALL items on top of the dressing table & bedside nightstand!
                var bedroom=house.Find("Bedroom 1 - bridal suite");
                if(bedroom)
                {
                    string[] clearTableItems={
                        "2006 classic button mobile phone",
                        "bridal jewelry casket",
                        "vanitywarmlight",
                        "bedside water pitcher",
                        "kerosene tin lantern"
                    };
                    DestroyMatchingChildren(bedroom,clearTableItems);
                }

            }

            // 3. Turn OFF EVERY light & glowing incandescent bulb in the wedding compound (pitch-dark abandoned night!)
            var darkGlass=Mat("ExtinguishedGlass","1c2026",.35f,.1f);
            string[] darkRoots={
                "01 HOUSE - raised timber home",
                "02 WEDDING - full marquee with seating dance and catering",
                "03 KITCHEN AND YARD PROPS",
                "08 CATTLE SHELTER - rectangular pen beside east road"
            };
            foreach(string rName in darkRoots)
            {
                var r=yardRoot.Find(rName);
                if(!r)continue;
                foreach(var lt in r.GetComponentsInChildren<Light>(true))
                    if(lt) UnityEngine.Object.DestroyImmediate(lt);
                foreach(var mr in r.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if(!mr)continue;
                    string n=mr.name.ToLowerInvariant();
                    bool isBulb=n.Contains("bulb")||n.Contains("lantern")||n.Contains("backlight")||n.Contains("light");
                    var mats=mr.sharedMaterials;
                    bool hasEmissive=false;
                    for(int i=0;i<mats.Length;i++)
                        if(mats[i]&&mats[i].IsKeywordEnabled("_EMISSION")) { hasEmissive=true; break; }
                    if(isBulb||hasEmissive)
                    {
                        var replaced=new Material[mats.Length];
                        for(int i=0;i<mats.Length;i++)
                        {
                            var m=mats[i];
                            replaced[i]=(m&&(isBulb||m.IsKeywordEnabled("_EMISSION")))?darkGlass:m;
                        }
                        mr.sharedMaterials=replaced;
                    }
                }
            }
        }

        static void DestroyMatchingChildren(Transform root,string[] substrings)
        {
            var victims=new List<GameObject>();
            foreach(var tr in root.GetComponentsInChildren<Transform>(true))
            {
                if(!tr||tr==root)continue;
                string low=tr.name.ToLowerInvariant();
                for(int i=0;i<substrings.Length;i++)
                {
                    if(low.Contains(substrings[i]))
                    {
                        victims.Add(tr.gameObject);
                        break;
                    }
                }
            }
            foreach(var v in victims) if(v) UnityEngine.Object.DestroyImmediate(v);
        }

        static string GetHierarchyPath(Transform t,Transform stop)
        {
            var sb=new System.Text.StringBuilder(t.name);
            var cur=t.parent;
            while(cur&&cur!=stop){ sb.Insert(0,cur.name+"/"); cur=cur.parent; }
            return sb.ToString();
        }

        static void PlaceBophaDiaryOnBed(Transform yardRoot)
        {
            var house=yardRoot.Find("01 HOUSE - raised timber home");
            var bedroom=house?house.Find("Bedroom 1 - bridal suite"):null;
            var bed=bedroom?bedroom.Find("Handcrafted Cambodian bridal canopy bed"):null;

            // Default fallback world coordinate at head of bridal bed inside Bedroom 1
            V diaryWorld=SiteLayout.HousePoint(new V(-4.65f,3.16f,5.25f));
            float diaryYaw=-24f+14f;

            if(bed)
            {
                // Compute exact mattress/headboard surface from the real Chapter 1 Bridal Bed bounds!
                var renderers=bed.GetComponentsInChildren<MeshRenderer>(true);
                if(renderers.Length>0)
                {
                    Bounds b=renderers[0].bounds;
                    for(int i=1;i<renderers.Length;i++) b.Encapsulate(renderers[i].bounds);
                    // Rest the diary cleanly ON TOP of the yellow bedspread right at the head of the bed (in front of the pillows)!
                    float floorY=bedroom.position.y;
                    V localHead=new V(0.06f,0.82f,0.34f);
                    diaryWorld=bed.TransformPoint(localHead);
                    diaryWorld.y=floorY+0.81f;
                    diaryYaw=bed.eulerAngles.y+18f;
                }
            }

            var prev=group;
            group=d.yard;
            var diaryRoot=Group("Bopha's Diary",diaryWorld,d.yard);
            diaryRoot.rotation=Quaternion.Euler(0,diaryYaw,0);
            var coverMat=Mat("DiaryCover","521c1c",.32f,.04f);
            var pageMat=Mat("DiaryPages","ece0c2",.15f,0);
            // Hardcover diary notebook resting cleanly at head of bed
            Box("Back cover",new V(0,.005f,0),new V(.185f,.007f,.245f),coverMat,false,diaryRoot);
            Box("Pages block",new V(.003f,.015f,0),new V(.175f,.016f,.235f),pageMat,false,diaryRoot);
            Box("Front cover",new V(0,.025f,0),new V(.185f,.007f,.245f),coverMat,false,diaryRoot);
            Box("Gold spine",new V(-.091f,.015f,0),new V(.010f,.027f,.246f),brass,false,diaryRoot);
            Box("Gold corner1",new V(.072f,.029f,.10f),new V(.032f,.002f,.032f),brass,false,diaryRoot);
            Box("Gold corner2",new V(.072f,.029f,-.10f),new V(.032f,.002f,.032f),brass,false,diaryRoot);
            Box("Silk ribbon",new V(.015f,.015f,-.145f),new V(.018f,.003f,.065f),scarlet,false,diaryRoot).localEulerAngles=V.up*14;
            // Subtle cool moonlight glint above the diary so it catches the player's eye in the dark bedroom
            Lamp(new V(0,.28f,-.06f),"b8d0ff",.55f,1.75f,diaryRoot);
            d.diary=diaryRoot;
            group=prev;
        }

        static void Wedding()
        {
            // Reuse 100% of Chapter 1's authored environment (Wedding House, Marquee, HillRoad, Village, Horror Forest, Sacred World Tree)!
            var destination=SceneManager.GetActiveScene();
            const string path="Assets/ChapterOne/Scenes/ChapterOneEnvironment.unity";
            if(SceneManager.GetSceneByPath(path).isLoaded)throw new InvalidOperationException("Close the source scene before importing it.");
            var source=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(destination);
                var environment=source.GetRootGameObjects().Where(r=>r.name.StartsWith("01 ")||r.name.StartsWith("02 ")||
                    r.name.StartsWith("03 ")||r.name.StartsWith("04 ")||r.name.StartsWith("05 ")||
                    r.name.StartsWith("08 ")||r.name.StartsWith("09 ")).ToArray();
                if(environment.Length!=8)throw new InvalidOperationException("Chapter One environment groups changed");
                foreach(var root in environment)
                {
                    SceneManager.MoveGameObjectToScene(root,destination);
                    root.transform.SetParent(d.yard,true);
                    foreach(var component in root.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        if(!component)continue;
                        switch(component.GetType().Name)
                        {
                            case "NokiaHandPhone":case "BridalJewelryCasket":case "WeddingPreparationStation":
                            case "MakeupMirrorStation":case "FaceWashStation":case "HingedOpening":
                                UnityEngine.Object.DestroyImmediate(component);break;
                        }
                    }
                }
            }
            finally{EditorSceneManager.CloseScene(source,true);}

            OpenArch(d.yard);
            StripActiveWeddingAndLights(d.yard);
            BuildPoliceCrimePerimeter(d.yard);
            PlaceBophaDiaryOnBed(d.yard);


            // Anchor the golden necklace directly beside Chapter 1's real Sacred World Tree!
            var tree=d.yard.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Colossal 20x Sacred World Tree");
            d.worldTree=tree;
            group=d.glade=Group("The necklace",new V(-909,20.871f,964.05f),d.yard);
            TreeClues();

            d.player.useSceneGround=false; // Uses exact SiteLayout.HillHeight + raycast onto HillRoad & house stairs!
        }
    }
}
