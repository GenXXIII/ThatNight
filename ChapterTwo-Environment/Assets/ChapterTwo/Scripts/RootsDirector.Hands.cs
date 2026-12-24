using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using static ThatNight.ChapterTwo.VillageMotorbike;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        enum EquipPose { Empty, TorchOnly, GunOnly, GunAndTorch }
        enum FingerPose { Relaxed, TypingHover, TypingTap, ScreenTap, TorchFist, PistolGrip, SupportWrap, CoffeePinch, OpenPalm, Pinch, Hook, Wheel, Kettle, Cup, Phone, Sachet, Sampeah, IncenseGrip, PhotoGrip }

        // First-person skin uses the articulated MaleBase skeleton, independent of the uniform.
        GameObject fpsRig;
        SkinnedMeshRenderer fpsSmr;
        Mesh fpsArmsMesh;
        Material fpsSkinMat;
        Transform lClav,lUpper,lFore,lHand;
        Transform rClav,rUpper,rFore,rHand;
        Quaternion lUpperRest,lForeRest,lHandRest;
        Quaternion rUpperRest,rForeRest,rHandRest;
        // [finger 0=Index..3=Pinky][joint 0..2] + thumb[0..2]
        readonly Transform[,] lFingers=new Transform[4,3];
        readonly Quaternion[,] lFingerRests=new Quaternion[4,3];
        readonly Transform[] lThumb=new Transform[3];
        readonly Quaternion[] lThumbRests=new Quaternion[3];
        readonly Transform[,] rFingers=new Transform[4,3];
        readonly Quaternion[,] rFingerRests=new Quaternion[4,3];
        readonly Transform[] rThumb=new Transform[3];
        readonly Quaternion[] rThumbRests=new Quaternion[3];

        Transform torchLens,reach;
        Transform gunModel,torchModel;
        Transform incensePackModel,threeIncenseModel;
        Transform[] incenseSmokePuffs;
        readonly List<Mesh> gearMeshes=new();
        Material steel,gunDark,barrelMetal,rubber,lensGlow,sightDot;
        Material incenseWrapMat,incenseGoldMat,incenseStemMat,incenseBodyMat,incenseEmberMat,incenseSmokeMat;
        float reachAmount,typeRaise,sprintCarry;
        Vector2 handLag,handLagVel;

        // Multi-phase hand-switching state machine
        EquipPose fromEquip,toEquip;
        float switchT=1f,switchDur=0.68f;
        float stepWeight,obstruction;

        // Current smooth IK targets set by LateUpdate / DeskHands / Gesture
        bool leftArmActive,rightArmActive;
        V leftHandTargetW,rightHandTargetW;
        Quaternion leftHandRotW,rightHandRotW;
        V leftElbowHintW,rightElbowHintW;
        V leftShoulderCam,rightShoulderCam;
        FingerPose leftFingerPose=FingerPose.Relaxed,rightFingerPose=FingerPose.Relaxed;
        Vector4 leftTaps,rightTaps;

        static Transform FindChildRecursive(Transform root,string exactName)
        {
            if(!root)return null;
            if(root.name==exactName)return root;
            for(int i=0;i<root.childCount;i++)
            {
                var found=FindChildRecursive(root.GetChild(i),exactName);
                if(found)return found;
            }
            return null;
        }

        // Exact Bip01 hand orientation helper:
        // In MaleBase Bip01 L/R Hand: local -X = wrist->knuckles, local -Y = dorsal back of hand, +Z = Cross(+X,+Y)
        static Quaternion BipHandRotation(V fingersDir,V backOfHandDir)
        {
            V x=-fingersDir.normalized;
            V y=-backOfHandDir.normalized;
            y=(y-x*V.Dot(y,x)).normalized;
            if(y.sqrMagnitude<1e-4f)y=V.up;
            V z=V.Cross(x,y).normalized;
            return Quaternion.LookRotation(z,y);
        }

        // Mask MaleBase SkinnedMeshRenderer so ONLY the real continuous left & right arms (UpperArm->Forearm->Hand->Fingers)
        // are rendered — removing torso/head/legs while preserving 100% of the real sculpted 3D skin, knuckles & shirt sleeves!
        static Mesh ExtractArmsOnlyMesh(SkinnedMeshRenderer smr,Transform lUp,Transform rUp)
        {
            var src=smr.sharedMesh;
            var bones=smr.bones;
            var keepBone=new bool[bones.Length];
            for(int i=0;i<bones.Length;i++)
            {
                var b=bones[i];
                if(!b)continue;
                if((lUp && (b==lUp||b.IsChildOf(lUp))) || (rUp && (b==rUp||b.IsChildOf(rUp))))
                    keepBone[i]=true;
            }

            var weights=src.boneWeights;
            var keepVert=new bool[src.vertexCount];
            for(int i=0;i<weights.Length;i++)
            {
                var w=weights[i];
                float armWeight=0f;
                if(w.boneIndex0>=0 && w.boneIndex0<keepBone.Length && keepBone[w.boneIndex0]) armWeight+=w.weight0;
                if(w.boneIndex1>=0 && w.boneIndex1<keepBone.Length && keepBone[w.boneIndex1]) armWeight+=w.weight1;
                if(w.boneIndex2>=0 && w.boneIndex2<keepBone.Length && keepBone[w.boneIndex2]) armWeight+=w.weight2;
                if(w.boneIndex3>=0 && w.boneIndex3<keepBone.Length && keepBone[w.boneIndex3]) armWeight+=w.weight3;
                keepVert[i]=armWeight>=0.45f;
            }

            var dst=Object.Instantiate(src);
            dst.name="Opharn_FPS_Arms_Real";
            for(int sub=0;sub<src.subMeshCount;sub++)
            {
                var srcTris=src.GetTriangles(sub);
                var dstTris=new List<int>(srcTris.Length/3);
                for(int i=0;i<srcTris.Length;i+=3)
                {
                    int a=srcTris[i],b=srcTris[i+1],c=srcTris[i+2];
                    if(keepVert[a] && keepVert[b] && keepVert[c])
                    {
                        dstTris.Add(a);dstTris.Add(b);dstTris.Add(c);
                    }
                }
                dst.SetTriangles(dstTris,sub);
            }
            // Retain the shirt, sleeve seam and the original hand islands in the body atlas.
            dst.bounds=new Bounds(V.zero,V.one*3.2f);
            return dst;
        }

        void CacheFingerBones(Transform root,string prefix,Transform[,] fingers,Quaternion[,] fRests,Transform[] thumb,Quaternion[] tRests)
        {
            string[] tNames={prefix+"0",prefix+"01",prefix+"02"};
            for(int j=0;j<3;j++)
            {
                thumb[j]=FindChildRecursive(root,tNames[j]);
                if(thumb[j])tRests[j]=thumb[j].localRotation;
            }
            for(int f=0;f<4;f++)
            {
                int idx=f+1; // Finger1=Index, Finger2=Middle, Finger3=Ring, Finger4=Pinky
                string[] fNames={prefix+idx,prefix+idx+"1",prefix+idx+"2"};
                for(int j=0;j<3;j++)
                {
                    fingers[f,j]=FindChildRecursive(root,fNames[j]);
                    if(fingers[f,j])fRests[f,j]=fingers[f,j].localRotation;
                }
            }
        }

        void BuildHands()
        {
            // Weapon & tactical gear materials
            steel=new Material(Shader.Find("Standard")){color=new Color(.12f,.13f,.145f)};
            steel.SetFloat("_Metallic",.40f);
            steel.SetFloat("_Glossiness",.38f);
            gunDark=new Material(Shader.Find("Standard")){color=new Color(.055f,.058f,.064f)};
            gunDark.SetFloat("_Metallic",.36f);
            gunDark.SetFloat("_Glossiness",.42f);
            barrelMetal=new Material(Shader.Find("Standard")){color=new Color(.42f,.43f,.45f)};
            barrelMetal.SetFloat("_Metallic",.68f);
            barrelMetal.SetFloat("_Glossiness",.52f);
            rubber=new Material(Shader.Find("Standard")){color=new Color(.042f,.045f,.050f)};
            rubber.SetFloat("_Metallic",.08f);
            rubber.SetFloat("_Glossiness",.22f);
            sightDot=new Material(Shader.Find("Standard")){color=new Color(.92f,.99f,.94f)};
            sightDot.EnableKeyword("_EMISSION");
            sightDot.SetColor("_EmissionColor",new Color(.75f,.98f,.82f)*1.1f);

            // Spawn Opharn's REAL rigged 80-bone high-poly MaleBase model as our First-Person Arms Rig!
            var malePrefab=Resources.Load<GameObject>("ChapterTwo/Prefabs/MaleBase");
            fpsRig=Instantiate(malePrefab,view.transform,false);
            fpsRig.name="FPS_RealRiggedArms";
            fpsRig.transform.localPosition=new V(0f,-1.56f,0f);
            fpsRig.transform.localRotation=Quaternion.identity;
            fpsRig.transform.localScale=V.one*1.04f;

            // Remove any unneeded animator/colliders on the FPS arm clone
            foreach(var anim in fpsRig.GetComponentsInChildren<Animator>(true)) Destroy(anim);
            foreach(var col in fpsRig.GetComponentsInChildren<Collider>(true)) Destroy(col);

            lClav=FindChildRecursive(fpsRig.transform,"Bip01 L Clavicle");
            lUpper=FindChildRecursive(fpsRig.transform,"Bip01 L UpperArm");
            lFore=FindChildRecursive(fpsRig.transform,"Bip01 L Forearm");
            lHand=FindChildRecursive(fpsRig.transform,"Bip01 L Hand");
            rClav=FindChildRecursive(fpsRig.transform,"Bip01 R Clavicle");
            rUpper=FindChildRecursive(fpsRig.transform,"Bip01 R UpperArm");
            rFore=FindChildRecursive(fpsRig.transform,"Bip01 R Forearm");
            rHand=FindChildRecursive(fpsRig.transform,"Bip01 R Hand");

            if(lUpper)lUpperRest=lUpper.localRotation;
            if(lFore)lForeRest=lFore.localRotation;
            if(lHand)lHandRest=lHand.localRotation;
            if(rUpper)rUpperRest=rUpper.localRotation;
            if(rFore)rForeRest=rFore.localRotation;
            if(rHand)rHandRest=rHand.localRotation;

            CacheFingerBones(fpsRig.transform,"Bip01 L Finger",lFingers,lFingerRests,lThumb,lThumbRests);
            CacheFingerBones(fpsRig.transform,"Bip01 R Finger",rFingers,rFingerRests,rThumb,rThumbRests);

            // Mask the SkinnedMeshRenderer to arms + hands ONLY & copy Opharn's exact real styled texture/material!
            fpsSmr=System.Array.Find(fpsRig.GetComponentsInChildren<SkinnedMeshRenderer>(true),s=>s.bones.Length>=40);
            var manSmr=man?System.Array.Find(man.GetComponentsInChildren<SkinnedMeshRenderer>(true),s=>s.bones.Length>=40):null;
            foreach(var r in fpsRig.GetComponentsInChildren<Renderer>(true))
            {
                if(r!=fpsSmr){r.enabled=false;continue;}
                fpsArmsMesh=ExtractArmsOnlyMesh(fpsSmr,lUpper,rUpper);
                fpsSmr.sharedMesh=fpsArmsMesh;
                fpsSmr.updateWhenOffscreen=true;
                fpsSmr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                var baseMat=manSmr?manSmr.sharedMaterial:fpsSmr.sharedMaterial;
                fpsSkinMat=new Material(Shader.Find("Standard")){
                    name="Opharn bare hands", mainTexture=baseMat.mainTexture
                };
                fpsSkinMat.SetFloat("_Glossiness",.14f);
                fpsSkinMat.SetTexture("_EmissionMap",fpsSkinMat.mainTexture);
                fpsSkinMat.SetColor("_EmissionColor",Color.black);
                fpsSkinMat.EnableKeyword("_EMISSION");
                fpsSmr.sharedMaterial=fpsSkinMat;
            }

            RolledCuff(lFore,lHand);
            RolledCuff(rFore,rHand);
            reach=Node(rHand?rHand:view.transform,"Reach anchor",V.zero);

            // =====================================================================
            // SLEEK REALISTIC 9MM TACTICAL PISTOL (matches reference bodycam silhouette:
            // rounded brushed-steel crown slide, dark matte-black frame, crisp U-notch sights,
            // seated directly inside Opharn's REAL rigged right hand bone!)
            // =====================================================================
            gunModel=Node(rHand,"ServicePistol",new V(-.072f,.025f,-.025f));
            // Align pistol forward along local -X (wrist->knuckles) and UP along local +Z (thumb side of R Hand)!
            gunModel.localRotation=Quaternion.LookRotation(new V(-1f,0f,0f),new V(0f,0f,1f));

            // Ergonomic textured polymer grip seated snugly into the palm + beavertail tang
            Box(gunModel,new V(0,.004f,-.006f),new V(.026f,.094f,.044f),rubber,18);
            Box(gunModel,new V(0,.044f,-.019f),new V(.024f,.020f,.030f),rubber,-12);
            Box(gunModel,new V(0,-.040f,-.020f),new V(.029f,.008f,.048f),gunDark,18);
            // Dark lower frame + under-rail
            Box(gunModel,new V(0,.054f,.064f),new V(.026f,.016f,.184f),rubber);
            Box(gunModel,new V(0,.045f,.124f),new V(.021f,.005f,.056f),rubber);
            // Sleek rounded-crown brushed-steel & matte-black slide (looks realistic straight down the sights!)
            Box(gunModel,new V(0,.071f,.068f),new V(.025f,.017f,.188f),gunDark);
            Box(gunModel,new V(0,.082f,.068f),new V(.020f,.0075f,.186f),barrelMetal);   // Brushed metallic upper crown
            var slideCrown=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            slideCrown.name="SlideCrown";
            slideCrown.GetComponent<Collider>().enabled=false;
            slideCrown.transform.SetParent(gunModel,false);
            slideCrown.transform.localPosition=new V(0f,.079f,.068f);
            slideCrown.transform.localRotation=Quaternion.Euler(90f,0f,0f);
            slideCrown.transform.localScale=new V(.0235f,.093f,.014f);
            slideCrown.GetComponent<Renderer>().sharedMaterial=barrelMetal;
            // Rear slide backplate with horizontal serrations (visible straight behind sights like reference!)
            Box(gunModel,new V(0,.073f,-.025f),new V(.022f,.020f,.004f),gunDark);
            for(int r=0;r<3;r++)
                Box(gunModel,new V(0,.067f+r*.0055f,-.027f),new V(.017f,.0022f,.002f),barrelMetal);
            foreach(int sign in new[]{-1,1})
            {
                for(int i=0;i<6;i++)
                    Box(gunModel,new V(.0127f*sign,.072f,-.012f+.0046f*i),new V(.001f,.014f,.0020f),rubber,10);
                for(int i=0;i<4;i++)
                    Box(gunModel,new V(.0127f*sign,.072f,.124f+.0046f*i),new V(.001f,.013f,.0020f),rubber,10);
            }
            // Round crowned barrel muzzle + recessed bore
            var muzzle=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            muzzle.name="BarrelMuzzle";
            muzzle.GetComponent<Collider>().enabled=false;
            muzzle.transform.SetParent(gunModel,false);
            muzzle.transform.localPosition=new V(0f,.074f,.164f);
            muzzle.transform.localRotation=Quaternion.Euler(90f,0f,0f);
            muzzle.transform.localScale=new V(.0135f,.007f,.0135f);
            muzzle.GetComponent<Renderer>().sharedMaterial=barrelMetal;
            var bore=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bore.name="BarrelBore";
            bore.GetComponent<Collider>().enabled=false;
            bore.transform.SetParent(gunModel,false);
            bore.transform.localPosition=new V(0f,.074f,.169f);
            bore.transform.localRotation=Quaternion.Euler(90f,0f,0f);
            bore.transform.localScale=new V(.0088f,.0025f,.0088f);
            bore.GetComponent<Renderer>().sharedMaterial=rubber;
            // Slide stop + mag release + low-profile 3-dot tritium sights
            Box(gunModel,new V(-.0135f,.060f,.034f),new V(.0028f,.0045f,.022f),gunDark);
            Box(gunModel,new V(-.0135f,.032f,.014f),new V(.0028f,.0065f,.0075f),gunDark);
            Box(gunModel,new V(0,.089f,.150f),new V(.0034f,.0048f,.0075f),gunDark);
            Box(gunModel,new V(0,.090f,.146f),new V(.0024f,.0024f,.002f),sightDot);
            foreach(int sign in new[]{-1,1})
            {
                Box(gunModel,new V(.0062f*sign,.089f,-.018f),new V(.0060f,.0048f,.0075f),gunDark);
                Box(gunModel,new V(.0062f*sign,.090f,-.022f),new V(.0023f,.0023f,.002f),sightDot);
            }
            // Trigger guard & trigger
            Box(gunModel,new V(0,.032f,.072f),new V(.009f,.028f,.0048f),rubber,8);
            Box(gunModel,new V(0,.019f,.050f),new V(.009f,.0045f,.044f),rubber);
            Box(gunModel,new V(0,.036f,.050f),new V(.0042f,.020f,.005f),gunDark,-22);
            foreach(var r in gunModel.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;

            // =====================================================================
            // ANODIZED ALUMINUM TACTICAL FLASHLIGHT (sized cleanly for real human fist)
            // =====================================================================
            torchModel=Node(rHand,"TacticalFlashlight",V.zero);
            void Ring(float y,float diameter,float length,Material mat)
            {
                var ring=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.GetComponent<Collider>().enabled=false;
                ring.transform.SetParent(torchModel,false);
                ring.transform.localPosition=V.up*y;
                ring.transform.localRotation=Quaternion.identity;
                ring.transform.localScale=new V(diameter,length*.5f,diameter);
                var r=ring.GetComponent<Renderer>();
                r.sharedMaterial=mat;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Ring(-.078f,.029f,.020f,steel);   // Tailcap
            Ring(-.089f,.016f,.006f,rubber);  // Tail switch
            Ring(-.008f,.028f,.128f,rubber);  // Knurled barrel grip
            Ring(.046f,.034f,.014f,steel);    // Anti-roll collar
            Ring(.070f,.040f,.034f,steel);    // Tactical bezel head
            for(int j=0;j<3;j++)Ring(.060f+.0095f*j,.042f,.0032f,rubber);
            lensGlow=new Material(Shader.Find("Standard")){color=new Color(1f,.96f,.86f)};
            lensGlow.EnableKeyword("_EMISSION");
            lensGlow.SetColor("_EmissionColor",new Color(1f,.93f,.78f)*2.4f);
            var lensRing=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lensRing.GetComponent<Collider>().enabled=false;
            lensRing.transform.SetParent(torchModel,false);
            lensRing.transform.localPosition=V.up*.088f;
            lensRing.transform.localRotation=Quaternion.identity;
            lensRing.transform.localScale=new V(.033f,.0025f,.033f);
            var lr=lensRing.GetComponent<Renderer>();
            lr.sharedMaterial=lensGlow;
            lr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            torchLens=lensRing.transform;

            BatchRigidParts(gunModel);
            BatchRigidParts(torchModel);
            BuildGunEffects();
            BuildIncenseProps();
            Show(gunModel,false);
            Show(torchModel,false);
            fpsRig.SetActive(false);
            view.nearClipPlane=.035f;
        }

        // Authentic Cambodian Khmer incense pack (ធូប ១ ដុំ) + bundle of 3 lit prayer incense sticks (ធូប ៣ សរសៃ)
        void BuildIncenseProps()
        {
            incenseWrapMat=new Material(Shader.Find("Standard")){color=new Color(.68f,.11f,.12f)};
            incenseWrapMat.SetFloat("_Glossiness",.16f);
            incenseGoldMat=new Material(Shader.Find("Standard")){color=new Color(.86f,.68f,.24f)};
            incenseGoldMat.SetFloat("_Glossiness",.42f);
            incenseGoldMat.SetFloat("_Metallic",.52f);
            incenseStemMat=new Material(Shader.Find("Standard")){color=new Color(.78f,.14f,.18f)};
            incenseStemMat.SetFloat("_Glossiness",.18f);
            incenseBodyMat=new Material(Shader.Find("Standard")){color=new Color(.56f,.44f,.30f)};
            incenseBodyMat.SetFloat("_Glossiness",.08f);
            incenseEmberMat=new Material(Shader.Find("Standard")){color=new Color(1f,.32f,.08f)};
            incenseSmokeMat=new Material(Shader.Find("Standard")){color=new Color(.82f,.84f,.88f,.055f)};
            incenseSmokeMat.SetFloat("_Mode",3f);
            incenseSmokeMat.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            incenseSmokeMat.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            incenseSmokeMat.SetInt("_ZWrite",0);
            incenseSmokeMat.DisableKeyword("_ALPHATEST_ON");
            incenseSmokeMat.EnableKeyword("_ALPHABLEND_ON");
            incenseSmokeMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            incenseSmokeMat.renderQueue=3000;

            // Folded red paper with narrow foil borders and a gold lotus on the front.
            var wrap=incensePackModel=Node(transform,"KhmerIncensePack",V.zero);
            Box(wrap,V.zero,new V(.047f,.168f,.024f),incenseWrapMat);
            for(int side=-1;side<=1;side+=2)
            {
                Box(wrap,new V(0,side*.079f,0),new V(.0478f,.0034f,.0248f),incenseGoldMat);
                Box(wrap,new V(0,side*.074f,0),new V(.0477f,.0009f,.0247f),incenseGoldMat);
                Box(wrap,new V(side*.021f,0,-.0122f),new V(.0008f,.146f,.0005f),incenseGoldMat);
            }
            Box(wrap,new V(.011f,0,.0124f),new V(.006f,.167f,.001f),incenseWrapMat);
            void Foil(float x,float y,float length,float angle)
            {
                var strip=Box(wrap,new V(x,y,-.0126f),new V(.0016f,length,.0007f),incenseGoldMat);
                strip.localRotation=Quaternion.Euler(0,0,angle);
            }
            for(int side=-1;side<=1;side+=2)
            {
                Foil(side*.003f,.011f,.015f,side*24);
                Foil(side*.003f,-.002f,.015f,-side*24);
                Foil(side*.011f,.0008f,.014f,side*48);
                Foil(side*.014f,-.004f,.015f,side*16);
                Foil(side*.006f,-.01f,.013f,-side*79);
                Foil(side*.008f,-.016f,.014f,side*86);
            }
            // Stagger the unlit sandalwood tips and the dyed bamboo ends.
            for(int x=-3;x<=3;x++)
            for(int z=-1;z<=1;z++)
            {
                float offset=((x*7+z*3)%5)*.0011f;
                var stick=Node(wrap,"Unlit incense",new V(x*.0062f,0,z*.0062f));
                Shaft(stick,.082f,.122f+offset,.0041f,incenseBodyMat);
                Shaft(stick,-.117f+offset,-.082f,.0032f,incenseStemMat);
            }
            foreach(var r in incensePackModel.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            BatchRigidParts(incensePackModel);
            Show(incensePackModel,false);

            // 2. Three Lit Khmer Incense Sticks (ធូប ៣ សរសៃ) held during prayer & planted into the Spirit House ash bowl
            threeIncenseModel=Node(transform,"ThreeLitIncenseSticks",V.zero);
            // Cylinders are two units high.
            void Shaft(Transform parent,float bottom,float top,float diameter,Material mat)
            {
                var shaft=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                shaft.GetComponent<Collider>().enabled=false;
                shaft.transform.SetParent(parent,false);
                shaft.transform.localPosition=V.up*((top+bottom)*.5f);
                shaft.transform.localScale=new V(diameter,(top-bottom)*.5f,diameter);
                shaft.GetComponent<Renderer>().sharedMaterial=mat;
            }
            incenseSmokePuffs=new Transform[12];
            for(int s=-1;s<=1;s++)
            {
                var st=Node(threeIncenseModel,"Stick_"+(s+1),new V(s*.0042f,0f,Mathf.Abs(s)*.002f));
                st.localEulerAngles=new V(0f,0f,-s*3.7f);
                float tip=.229f+s*.002f;
                Shaft(st,0,.095f,.0032f,incenseStemMat);
                Shaft(st,.095f,tip,.0041f,incenseBodyMat);
                Shaft(st,tip,tip+.0045f,.0044f,incenseEmberMat);
            }
            foreach(var r in threeIncenseModel.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            BatchRigidParts(threeIncenseModel);
            // Keep the smoke visible in the flashlight without adding a point light.
            for(int p=0;p<incenseSmokePuffs.Length;p++)
            {
                var puff=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                puff.name="IncenseSmoke_"+p;
                puff.GetComponent<Collider>().enabled=false;
                puff.transform.SetParent(threeIncenseModel,false);
                puff.transform.localScale=V.one*.014f;
                var mr=puff.GetComponent<Renderer>();
                mr.sharedMaterial=incenseSmokeMat;
                mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                incenseSmokePuffs[p]=puff.transform;
            }
            Show(threeIncenseModel,false);
        }

        // The slide details, sights and torch rings never move relative to their
        // parent. Combine by material once, retaining the lens as a beam socket.
        void BatchRigidParts(Transform root)
        {
            var groups=new Dictionary<Material,List<CombineInstance>>();
            foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if(!filter.sharedMesh||!filter.sharedMesh.isReadable)continue;
                var renderer=filter.GetComponent<MeshRenderer>();
                Material mat=renderer.sharedMaterial;
                if(!groups.TryGetValue(mat,out var parts))
                    groups.Add(mat,parts=new List<CombineInstance>());
                var tr=filter.transform;
                parts.Add(new CombineInstance
                {
                    mesh=filter.sharedMesh,
                    transform=root.worldToLocalMatrix*tr.localToWorldMatrix
                });
                renderer.enabled=false;
                if(tr!=torchLens)SafeDestroy(tr.gameObject);
            }
            foreach(var group in groups)
            {
                var mesh=new Mesh{name=root.name+" parts"};
                mesh.CombineMeshes(group.Value.ToArray());
                if(Application.isPlaying)gearMeshes.Add(mesh);
                var batch=Node(root,"Details",V.zero).gameObject;
                batch.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=batch.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=group.Key;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        void PlayGearSwitchClick(float pitch=1.0f,float vol=0.26f)
        {
            if(review||!effects||!doorStop)return;
            effects.pitch=pitch;
            effects.PlayOneShot(doorStop,vol);
            effects.pitch=1f;
        }

        // Each finger settles separately. The proximal joint starts the grasp,
        // with the fingertips following and the thumb closing against the prop.
        void PoseRealFingers(bool isLeft,FingerPose pose,Vector4 taps)
        {
            var fingers=isLeft?lFingers:rFingers;
            var rests=isLeft?lFingerRests:rFingerRests;
            var thumb=isLeft?lThumb:rThumb;
            var thumbRest=isLeft?lThumbRests:rThumbRests;
            var palm=isLeft?lHand:rHand;
            bool typingPose=pose==FingerPose.TypingTap||pose==FingerPose.TypingHover;
            bool pressing=pose==FingerPose.ScreenTap||pose==FingerPose.Sampeah;
            float rate=typingPose?58:pressing?40:pose==FingerPose.Relaxed?17:27;
            float breath=Mathf.Sin(Time.time*2.2f+(isLeft?1.7f:0))*1.7f;
            for(int f=0;f<4;f++)
            for(int j=0;j<3;j++)
            {
                Transform bone=fingers[f,j];
                if(!bone)continue;
                float blend=1-Mathf.Exp(-rate*Time.deltaTime/(1+.07f*f+.14f*j));
                Quaternion target;
                if(pose==FingerPose.PistolGrip)
                {
                    float curl=f==0?(j==0?-10f:j==1?-6f:2f):
                        (f==3?44:51)*(j==0?1f:j==1?1.22f:.72f)+(f==3?9:5);
                    float roll=j==0&&f>0?(f==3?-21:-15):0;
                    target=rests[f,j]*Quaternion.AngleAxis(roll,V.right)*Quaternion.Euler(0,0,-curl);
                }
                else if(typingPose)
                {
                    // Work from the palm plane. The little finger starts 14 mm lower and
                    // considerably more curled than the index on the imported hands.
                    var hand=isLeft?lHand:rHand;
                    float strike=f==0?31f:f==1?25f:f==2?24f:19f;
                    float bend=strike-16f*(1-taps[f])+(j==0?-10f:j==1?5f:16f);
                    float angle=bend*Mathf.Deg2Rad;
                    float fan=(isLeft?1:-1)*(f-1.5f)*.125f;
                    V axis=hand.TransformDirection(new V(-Mathf.Cos(angle),Mathf.Sin(angle),fan));
                    V local=bone.parent.InverseTransformDirection(axis);
                    target=Quaternion.FromToRotation(rests[f,j]*V.left,local)*rests[f,j];
                }
                else if(pose==FingerPose.Sampeah)
                {
                    // The bind pose curls progressively toward the little finger. Align each
                    // phalanx in palm space so opposing fingertips meet without crossing.
                    var hand=isLeft?lHand:rHand;
                    float inward=f==0?.106f:f==1?.09f:f==2?.046f:-.102f;
                    V axis=hand.TransformDirection(new V(-1,inward,0));
                    V local=bone.parent.InverseTransformDirection(axis);
                    target=Quaternion.FromToRotation(rests[f,j]*V.left,local)*rests[f,j];
                }
                else if(pose==FingerPose.PhotoGrip)
                {
                    // Wrap the 4 fingers cleanly onto the flat walnut back behind the frame (no wood clipping).
                    var rim=frame.parent;
                    V pad=rim.InverseTransformPoint(bone.position);
                    float targetZ=.051f+j*.002f;
                    float spreadY=(1.5f-f)*.008f;
                    V axis=rim.TransformDirection(.042f,spreadY,Mathf.Clamp(targetZ-pad.z,-.015f,.038f));
                    target=Quaternion.FromToRotation(rests[f,j]*V.left,bone.parent.InverseTransformDirection(axis))*rests[f,j];
                }
                else if(pose==FingerPose.IncenseGrip)
                {
                    // Fingers lie across the back of the packet and hook around its far edge.
                    // The little finger starts nearer the sleeve than the index finger.
                    V direction=j==0?new V(-1,0,Mathf.Lerp(-.25f,.42f,f/3f)):
                        j==1?new V(-1,.04f,-.15f):new V(-.57f,.08f,-1);
                    V local=bone.parent.InverseTransformDirection(incensePackModel.TransformDirection(direction));
                    target=Quaternion.FromToRotation(rests[f,j]*V.left,local)*rests[f,j];
                }
                else
                {
                    V axis=palm.TransformDirection(GripJoint(pose,f,j,isLeft,breath));
                    V local=bone.parent.InverseTransformDirection(axis);
                    target=Quaternion.FromToRotation(rests[f,j]*V.left,local)*rests[f,j];
                }
                bone.localRotation=Quaternion.Slerp(bone.localRotation,target,blend);
            }
            for(int j=0;j<3;j++)
            {
                if(!thumb[j])continue;
                float blend=1-Mathf.Exp(-rate*Time.deltaTime/(1.14f+.10f*j));
                Quaternion target;
                if(pose==FingerPose.Sampeah)
                {
                    var hand=isLeft?lHand:rHand;
                    V axis=hand.TransformDirection(new V(-1,.05f,(isLeft?-1:1)*(j==0?.39f:.045f)));
                    V local=thumb[j].parent.InverseTransformDirection(axis);
                    target=Quaternion.FromToRotation(thumbRest[j]*V.left,local)*thumbRest[j];
                }
                else if(pose==FingerPose.PhotoGrip)
                {
                    // Thumb pad rests naturally along the front left walnut bezel without covering the photograph.
                    var rim=frame.parent;
                    V corner=j==0?new V(-.186f,-.020f,.008f):
                        j==1?new V(-.170f,-.006f,.000f):new V(-.152f,.004f,.002f);
                    V axis=rim.TransformPoint(corner)-thumb[j].position;
                    target=Quaternion.FromToRotation(thumbRest[j]*V.left,thumb[j].parent.InverseTransformDirection(axis))*thumbRest[j];
                }
                else if(pose==FingerPose.IncenseGrip)
                {
                    V axis=incensePackModel.TransformDirection(-1,-.22f,j==0?.1f:0);
                    V local=thumb[j].parent.InverseTransformDirection(axis);
                    target=Quaternion.FromToRotation(thumbRest[j]*V.left,local)*thumbRest[j];
                }
                else
                {
                    V axis=pose==FingerPose.PistolGrip
                        ?gunModel.TransformDirection(j==0?new V(-26,-6,6):j==1?new V(-18,-9,24):new V(0,-6,21))
                        :palm.TransformDirection(GripThumb(pose,j,isLeft));
                    V local=thumb[j].parent.InverseTransformDirection(axis);
                    target=Quaternion.FromToRotation(thumbRest[j]*V.left,local)*thumbRest[j];
                }
                thumb[j].localRotation=Quaternion.Slerp(thumb[j].localRotation,target,blend);
            }
        }


        // Exact 2-bone analytic IK on MaleBase's real UpperArm -> Forearm -> Hand chain!
        static void SolveRealArmIK(Transform upper,Transform fore,Transform hand,
            V shoulderWorld,V targetHandWorld,Quaternion targetHandRotWorld,V elbowHintWorld,bool followArmRoll=false)
        {
            if(!upper||!fore||!hand)return;
            // Pin shoulder smoothly in camera space so the arm enters frame cleanly like AAA FPS / bodycam rigs
            upper.position=shoulderWorld;

            float l1=V.Distance(upper.position,fore.position);
            float l2=V.Distance(fore.position,hand.position);
            if(l1<0.02f||l2<0.02f)return;

            V toTarget=targetHandWorld-shoulderWorld;
            float minReach=Mathf.Max(Mathf.Abs(l1-l2)+0.06f,(l1+l2)*0.30f);
            float maxReach=(l1+l2)*0.97f;
            float dist=Mathf.Clamp(toTarget.magnitude,minReach,maxReach);
            V dir=toTarget.sqrMagnitude>1e-5f?toTarget.normalized:V.forward;

            float cosA=Mathf.Clamp((l1*l1+dist*dist-l2*l2)/(2f*l1*dist),-1f,1f);
            float sinA=Mathf.Sqrt(Mathf.Max(0f,1f-cosA*cosA));
            V hintVec=elbowHintWorld-shoulderWorld;
            V bendDir=hintVec-V.Dot(hintVec,dir)*dir;
            bendDir=bendDir.sqrMagnitude<1e-4f?V.down:bendDir.normalized;
            V desiredElbow=shoulderWorld+dir*(l1*cosA)+bendDir*(l1*sinA);

            Quaternion foreRest=fore.localRotation;
            V elbowAxis=upper.InverseTransformDirection((fore.position-upper.position).normalized);

            // Rotate upper arm so forearm joint reaches desiredElbow
            V curUpperDir=(fore.position-upper.position).normalized;
            V tgtUpperDir=(desiredElbow-upper.position).normalized;
            upper.rotation=Quaternion.FromToRotation(curUpperDir,tgtUpperDir)*upper.rotation;

            // Rotate forearm so wrist joint reaches exact targetHandWorld
            V curForeDir=(hand.position-fore.position).normalized;
            V tgtForeDir=(shoulderWorld+dir*dist-fore.position).normalized;
            fore.rotation=Quaternion.FromToRotation(curForeDir,tgtForeDir)*fore.rotation;

            // Share pronation with the forearm, preserving the solved wrist position.
            V neutral=V.ProjectOnPlane(hand.up,tgtForeDir);
            V wanted=V.ProjectOnPlane(targetHandRotWorld*V.up,tgtForeDir);
            if(neutral.sqrMagnitude>.01f && wanted.sqrMagnitude>.01f)
            {
                float twist=V.SignedAngle(neutral,wanted,tgtForeDir);
                fore.rotation=Quaternion.AngleAxis(Mathf.Clamp(twist*.78f,-85,85),tgtForeDir)*fore.rotation;
            }
            if(followArmRoll)
            {
                // Carry forearm roll back through the shoulder. The shortest rotation from
                // bind pose alone can twist the elbow skin by 180 degrees during a reach.
                // Preserve the solved bend, wrist position and prop contact.
                Quaternion solved=fore.rotation;
                Quaternion untwisted=solved*Quaternion.Inverse(foreRest);
                upper.rotation=Quaternion.FromToRotation(untwisted*elbowAxis,tgtUpperDir)*untwisted;
                fore.rotation=solved;
            }
            hand.rotation=targetHandRotWorld;
        }

        void UpdateRealRiggedArms()
        {
            if(!fpsRig)return;
            bool anyArm=leftArmActive||rightArmActive;
            if(fpsRig.activeSelf!=anyArm) fpsRig.SetActive(anyArm);
            if(!anyArm)return;

            // Reset upper/forearm to clean rest before analytic IK so twist never accumulates across frames
            if(lUpper)lUpper.localRotation=lUpperRest;
            if(lFore)lFore.localRotation=lForeRest;
            if(lHand)lHand.localRotation=lHandRest;
            if(rUpper)rUpper.localRotation=rUpperRest;
            if(rFore)rFore.localRotation=rForeRest;
            if(rHand)rHand.localRotation=rHandRest;

            if(leftArmActive)
            {
                V lShW=view.transform.TransformPoint(leftShoulderCam);
                SolveRealArmIK(lUpper,lFore,lHand,lShW,leftHandTargetW,leftHandRotW,leftElbowHintW,true);
                PoseRealFingers(true,leftFingerPose,leftTaps);
                // The index pad sits off the wrist axis. Correct for the actual posed bones.
                if(callPhone && leftFingerPose==FingerPose.ScreenTap && lFingers[0,2])
                {
                    V pad=lFingers[0,2].TransformPoint(-.017f,0,0);
                    V contact=callPhone.TransformPoint(0,-.031f,.009f);
                    V correction=(contact-pad)*Ramp(dialTap,.68f,1);
                    V wrist=lHand.position+correction;
                    V reachToKey=wrist-lShW;
                    lShW+=reachToKey.normalized*Mathf.Clamp(reachToKey.magnitude-.45f,0,.055f);
                    SolveRealArmIK(lUpper,lFore,lHand,lShW,wrist,leftHandRotW,leftElbowHintW);
                }
            }
            else if(lUpper)
            {
                // Tuck unused left arm cleanly below/behind camera out of view
                lUpper.position=view.transform.TransformPoint(-.35f,-1.45f,-.45f);
            }

            if(rightArmActive)
            {
                V rShW=view.transform.TransformPoint(rightShoulderCam);
                SolveRealArmIK(rUpper,rFore,rHand,rShW,rightHandTargetW,rightHandRotW,rightElbowHintW,true);
                PoseRealFingers(false,rightFingerPose,rightTaps);
            }
            else if(rUpper)
            {
                rUpper.position=view.transform.TransformPoint(.35f,-1.45f,-.45f);
            }
        }

        static bool HasGun(EquipPose state)=>state==EquipPose.GunOnly||state==EquipPose.GunAndTorch;
        static bool HasLight(EquipPose state)=>state==EquipPose.TorchOnly||state==EquipPose.GunAndTorch;

        // Reverse the current motion in place on a second press. A different request
        // waits for an endpoint so a visible prop never changes hands mid-arc.
        void AdvanceGear(EquipPose desired,float dt)
        {
            if(review){fromEquip=toEquip=desired;switchT=1;return;}
            if(switchT<1&&desired==fromEquip)
            {
                (fromEquip,toEquip)=(toEquip,fromEquip);
                switchT=1-switchT;
            }
            if(switchT>=1&&desired!=toEquip)
            {
                fromEquip=toEquip;
                toEquip=desired;
                switchT=0;
                switchDur=HasLight(fromEquip)&&HasLight(toEquip)?.82f:
                          HasGun(fromEquip)&&HasGun(toEquip)?.58f:
                          fromEquip!=EquipPose.Empty&&toEquip!=EquipPose.Empty?.66f:.4f;
                PlayGearSwitchClick(HasGun(toEquip)?1.12f:.94f,.20f);
            }
            switchT=Mathf.Min(1,switchT+dt/switchDur);
            if(switchT>=1)fromEquip=toEquip;
        }

        static float Ramp(float t,float start,float end)=>Ease((t-start)/(end-start));

        void LateUpdate()
        {
            if(!fpsRig)return;
            if(threeIncenseModel && threeIncenseModel.gameObject.activeSelf)TickIncenseSmoke();
            if(panel==Panel.Save)return;
            leftArmActive=rightArmActive=false;
            leftShoulderCam=new V(-.20f,-.23f,-.045f);
            rightShoulderCam=new V(.20f,-.23f,-.045f);
            leftTaps=rightTaps=Vector4.zero;
            DeskHands();
            WheelHands();
            float dt=Mathf.Min(Time.deltaTime,.1f);
            bool available=playing&&!visiting&&!diaryUI.IsOpen&&panel==Panel.None&&!interviewing
                           &&!showingLead&&!prayingAtShrine&&!receivingIncense&&!leftArmActive&&!rightArmActive;
            var desired=(player.Sidearm,player.FlashlightOn) switch
            {
                (true,true)=>EquipPose.GunAndTorch,
                (true,false)=>EquipPose.GunOnly,
                (false,true)=>EquipPose.TorchOnly,
                _=>EquipPose.Empty
            };
            AdvanceGear(available?desired:EquipPose.Empty,dt);
            UpdateReach(dt,available);
            bool hasGear=available&&(fromEquip!=EquipPose.Empty||toEquip!=EquipPose.Empty);
            float near=0;
            if(hasGear&&Physics.SphereCast(view.transform.position,.105f,view.transform.forward,
                out var hit,.77f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {
                string hn=hit.transform.name;
                bool isFenceCol=hn.StartsWith("RoadFence")||hn.StartsWith("RoadFlank")||hn.StartsWith("RightShrine")
                    ||hn.StartsWith("RightTopCorner")||hn.StartsWith("PoliceFence")||hn.StartsWith("AuntFence")
                    ||hn.StartsWith("AuntGateWing")||hn.StartsWith("Batch 0091")||hn.StartsWith("ShrineBehind")||hn=="Fence barrier";
                if(!isFenceCol) near=Mathf.InverseLerp(.68f,.24f,hit.distance);
            }
            obstruction=Mathf.MoveTowards(obstruction,near,dt*(near>obstruction?12:5));
            bool sight=available&&player.Sidearm&&(switchT>=.8f||HasGun(fromEquip))&&HasGun(toEquip)
                       &&!usingHand&&(reviewAim||player.Aiming);
            aim=Mathf.MoveTowards(aim,sight?1:0,dt*(sight?6.5f:5.8f));
            float u=Ease(aim)*(1-obstruction);
            bool running=playing&&player.Sprinting&&!sight&&!usingHand;
            sprintCarry=Mathf.MoveTowards(sprintCarry,running?1:0,dt*(running?3.9f:5.2f));
            float run=Ease(sprintCarry);
            if(playing&&!showingLead&&panel==Panel.None&&!diaryUI.IsOpen)
                view.fieldOfView=Mathf.Lerp(view.fieldOfView,Mathf.Lerp(63f,46f,u),1-Mathf.Exp(-14*dt));

            // Both hands follow a shared weight shift. Keep the sight picture quiet at full aim.
            Vector2 inertia=Vector2.ClampMagnitude(-player.LookRate*.000072f,.025f);
            if(dt>0)handLag=Vector2.SmoothDamp(handLag,inertia,ref handLagVel,.074f,1.4f,dt);
            stepWeight=Mathf.Lerp(stepWeight,Mathf.Clamp01(player.Pace*.48f),1-Mathf.Exp(-12*dt));
            float bob=player.WalkBobPhase;
            float breath=player.BreathPhase;
            V gait=new V(.010f*Mathf.Sin(bob-.45f),-.009f*Mathf.Cos(2*bob-.72f),.005f*Mathf.Sin(2*bob));
            V motion=gait*stepWeight*(1+run*.55f)+new V(handLag.x-.014f*player.Strafe,
                handLag.y+player.Landing*.42f,.004f*Mathf.Cos(breath));
            motion=motion*(1-u*.95f)+new V(.0016f*Mathf.Cos(breath),.0026f*Mathf.Sin(breath-.46f),0)*(1-u*.8f);
            bool gun=false,light=false;
            float leftShare=0;
            if(hasGear||((picking||prayingAtShrine)&&switchT<1)) CarryEquipment(motion,run,u,out gun,out light,out leftShare);
            Gesture();
            if(callPhone) PhoneHand();
            if(picking&&torchRaise>0){light=true;leftShare=1;}
            UpdateRealRiggedArms();
            if(necklaceHeld&&rightArmActive)FollowClasp();
            if(grabber)PoseApparition();
            if(gunModel.gameObject.activeSelf!=gun)Show(gunModel,gun);
            if(!gun && muzzleFlashTimer>0f){muzzleFlashTimer=0f;SetMuzzleFlashVisible(false);}
            if(torchModel.gameObject.activeSelf!=light)Show(torchModel,light);
            if(light)PlaceTorch(leftShare);
            else if(player.FlashlightOn)player.AlignBeam(V.zero,V.forward,0);

            if(fpsSkinMat&&fpsRig.activeSelf)
            {
                float shade=atVillage&&!visiting?(player.FlashlightOn?.82f:.58f):1f;
                fpsSkinMat.color=new Color(shade,shade,shade,1f);
                // A small amount of spill reaches the nearer arm alongside the beam.
                float bounce=player.FlashlightOn&&!visiting&&(atVillage||inForest)?.036f:0;
                fpsSkinMat.SetColor("_EmissionColor",new Color(1,.85f,.72f)*bounce);
            }
        }

        // Reverse grip. The beam exits on the little-finger side of either fist.
        static readonly Quaternion TorchLeft=Quaternion.Euler(0,0,70)*Quaternion.Euler(0,0,180);
        static readonly Quaternion TorchRight=Quaternion.Euler(0,0,-67)*Quaternion.Euler(0,180,180);
        static Quaternion TorchWrist(bool left)=>left?TorchLeft:TorchRight;

        void CarryEquipment(V motion,float run,float u,out bool gun,out bool light,out float leftShare)
        {
            var eye=view.transform;
            bool transfer=fromEquip!=toEquip&&HasLight(fromEquip)&&HasLight(toEquip);
            bool swapSupport=fromEquip!=toEquip&&HasGun(fromEquip)&&HasGun(toEquip);
            bool drawing=toEquip!=EquipPose.Empty;
            EquipPose held=drawing?toEquip:fromEquip;
            float rise=fromEquip==toEquip?1:Ease(drawing?switchT:1-switchT);
            float support=rise;
            gun=HasGun(held);
            light=HasLight(held);
            leftShare=gun&&light?1:0;
            float pass=0,meet=0;
            if(transfer)
            {
                // Present the torch, close the receiving fingers, free the right hand,
                // then draw the pistol. The same path runs backwards when holstering.
                pass=HasGun(toEquip)?switchT:1-switchT;
                meet=Ramp(pass,0,.31f);
                leftShare=Ramp(pass,.25f,.39f);
                gun=pass>=.62f;
                rise=gun?Ramp(pass,.62f,1):1-Ramp(pass,.38f,.62f);
                support=meet;
            }
            else if(swapSupport)
            {
                // Only the support arm leaves the frame when toggling the paired light.
                float phase=HasLight(toEquip)?switchT:1-switchT;
                rise=1;
                support=Ease(Mathf.Abs(2*phase-1));
                light=phase>=.5f;
                leftShare=light?1:0;
            }

            else if(HasGun(fromEquip)&&toEquip==EquipPose.TorchOnly||
                    HasGun(toEquip)&&fromEquip==EquipPose.TorchOnly)
            {
                // Both keys changed together. Stow the old prop before drawing the other.
                float phase=HasGun(toEquip)?switchT:1-switchT;
                rise=support=Ease(Mathf.Abs(2*phase-1));
                gun=phase>=.5f;
                light=!gun;
            }

            float lower=Mathf.Max(run,obstruction);
            V tuck=new V(-.025f*run,-.034f*run-.065f*obstruction,-.025f*run-.145f*obstruction);
            float yaw=handLag.x*150-4*player.Strafe;
            float pitch=-handLag.y*135;
            Quaternion swing=Quaternion.Euler(pitch,yaw,-player.Strafe*4+handLag.x*115);
            // Keep pistol barrel dead-straight and level during normal walk/idle; only cant when sprinting or obstructed
            float reloadDip=ReloadDipAmount();
            float kick=gunRecoil;
            Quaternion recoilRot=Quaternion.Euler(-12.5f*kick*(1f-.32f*u),0f,1.8f*kick)
                *Quaternion.Euler(28f*reloadDip,-24f*reloadDip,18f*reloadDip);
            Quaternion barrel=Quaternion.Slerp(swing*Quaternion.Euler(12f*lower,-18f*lower,8f*lower),Quaternion.identity,u)*recoilRot;
            Quaternion gunRot=barrel*Quaternion.Inverse(gunModel.localRotation);
            // Line the actual rear sight up with the optical axis, accounting for the scaled skeleton.
            V sightOffset=gunModel.localPosition+gunModel.localRotation*new V(0,.090f,-.022f);
            V aimed=new V(0,0,.443f)-gunRot*V.Scale(sightOffset,rHand.lossyScale);
            V recoilOffset=new V(0f,.006f*kick,-.030f*kick*(1f-.28f*u))+new V(-.045f,-.145f,-.055f)*reloadDip;
            V pistol=V.Lerp(new V(.070f,-.131f,.348f),aimed,u)+motion+tuck+recoilOffset;
            V rightHip=new V(.28f,-.48f,.125f),leftHip=new V(-.26f,-.48f,.13f);
            Quaternion lowR=BipHandRotation(new V(-.2f,-.8f,.6f),V.right);
            Quaternion lowL=BipHandRotation(new V(.2f,-.8f,.6f),V.left);
            Quaternion lampRot=Quaternion.Slerp(swing,Quaternion.identity,u*.92f)*
                Quaternion.Euler(7f*run,-5f*run,0);
            V solo=new V(.218f,-.123f,.336f)+motion+tuck;
            // Harries brace: keep the support wrist under the gun wrist as the barrel moves.
            V paired=pistol+barrel*new V(.012f,-.047f,.014f);
            V passR=new V(.059f,-.204f,.267f)+motion*.35f;
            V passL=new V(-.056f,-.205f,.337f)+motion*.35f;
            V r=gun?pistol:V.Lerp(solo,passR,meet);
            Quaternion rr=gun?gunRot:lampRot*TorchWrist(false);
            V l=pistol+barrel*new V(-.073f,-.018f,.022f);
            Quaternion lr=barrel*BipHandRotation(new V(.46f,.06f,.89f),new V(-1,.32f,0));
            bool leftLight=transfer||(gun&&light);
            if(leftLight)
            {
                l=transfer?V.Lerp(passL,paired,Ramp(pass,.39f,.84f)):paired;
                lr=lampRot*TorchWrist(true);
            }
            if(usingHand)
            {
                // Lower the item in the working hand before the bare fingers come up.
                if(reachLeft)support*=1-stow;
                else rise*=1-stow;
                if(reachLeft)r+=new V(.025f,-.046f,-.052f)*stow;
                else l+=new V(-.226f,.006f,-.044f)*Ease(stow);
            }
            rightArmActive=rise>.001f;
            leftArmActive=(gun||transfer)&&support>.001f;
            rightHandTargetW=eye.TransformPoint(V.Lerp(rightHip,r,rise));
            leftHandTargetW=eye.TransformPoint(V.Lerp(leftHip,l,support));
            rightHandRotW=eye.rotation*Quaternion.Slerp(lowR,rr,rise);
            leftHandRotW=eye.rotation*Quaternion.Slerp(lowL,lr,support);
            if(usingHand&&light)
            {
                // Turn the wrist with the beam so nearby evidence stays illuminated.
                V wrist=leftLight?leftHandTargetW:rightHandTargetW;
                Quaternion grip=leftLight?leftHandRotW:rightHandRotW;
                V socket=wrist+grip*new V(-.079f,.030f,0)*1.04f;
                V toward=contactPoint-socket;
                if(toward.sqrMagnitude>.01f)
                {
                    Quaternion follow=Quaternion.LookRotation(toward,eye.up)*TorchWrist(leftLight);
                    if(leftLight)leftHandRotW=Quaternion.RotateTowards(leftHandRotW,follow,32*Ease(handTravel));
                    else rightHandRotW=Quaternion.RotateTowards(rightHandRotW,follow,32*Ease(handTravel));
                }
            }
            float brace=leftLight?Ease(Mathf.Min(rise,support))*(transfer?Ramp(pass,.63f,1):1):0;
            leftShoulderCam=V.Lerp(leftShoulderCam,new V(-.165f,-.202f,.003f),brace);
            rightElbowHintW=eye.TransformPoint(V.Lerp(new V(.31f,-.43f,.03f),new V(.41f,-.32f,.05f),brace));
            leftElbowHintW=eye.TransformPoint(V.Lerp(new V(-.30f,-.43f,.03f),new V(-.36f,-.265f,.085f),brace));
            rightFingerPose=gun?FingerPose.PistolGrip:transfer&&pass>.37f?FingerPose.Relaxed:FingerPose.TorchFist;
            leftFingerPose=leftLight?(transfer&&pass<.22f?FingerPose.Relaxed:FingerPose.TorchFist):FingerPose.SupportWrap;
            gun&=rightArmActive;
            light&=leftShare>.5f?leftArmActive:rightArmActive;
        }

        void PlaceTorch(float leftShare)
        {
            // The lens follows wrist rotation, including during a handoff. Blend both
            // palm sockets while they overlap so the beam cannot jump at reparenting.
            V right=rHand.TransformPoint(-.079f,.030f,0);
            V left=lHand.TransformPoint(-.079f,.030f,0);
            Quaternion rq=rHand.rotation*Quaternion.Inverse(TorchWrist(false));
            Quaternion lq=lHand.rotation*Quaternion.Inverse(TorchWrist(true));
            Quaternion axis=Quaternion.Slerp(rq,lq,leftShare);
            V center=V.Lerp(right,left,leftShare);
            V forward=axis*V.forward;
            torchModel.SetPositionAndRotation(center+forward*.035f,Quaternion.LookRotation(axis*V.down,forward));
            if(player.FlashlightOn)
            {
                V lens=view.transform.InverseTransformPoint(torchLens.position);
                V beam=view.transform.InverseTransformDirection(torchModel.up);
                // Only fade while drawing. At close range the wrist naturally aims
                // across the body and the light still needs to illuminate the clue.
                bool drawing=switchT<1&&!HasLight(fromEquip);
                float clear=drawing?Ramp(lens.z,.23f,.38f)*Ramp(beam.z,.72f,.95f):1;
                player.AlignBeam(lens,beam,clear);
            }
        }


        void ReleaseHands()
        {
            ReleaseGunEffects();
            foreach(var mesh in gearMeshes)if(mesh)Destroy(mesh);
            if(incensePackModel)Destroy(incensePackModel.gameObject);
            if(threeIncenseModel)Destroy(threeIncenseModel.gameObject);
            if(fpsRig)Destroy(fpsRig);
            foreach(var resource in new Object[]{fpsArmsMesh,fpsSkinMat,steel,gunDark,barrelMetal,rubber,lensGlow,sightDot,
                incenseWrapMat,incenseGoldMat,incenseStemMat,incenseBodyMat,incenseEmberMat,incenseSmokeMat,
                mapPaperTex,mapConeTex,mapGlowTex})if(resource)Destroy(resource);
        }
    }
}
