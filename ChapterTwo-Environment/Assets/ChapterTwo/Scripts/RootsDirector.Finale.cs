using System.Collections;
using System.Collections.Generic;
using ThatNight.ChapterOne;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        Transform Target(string name,V pos)
        {
            var t=new GameObject(name).transform;
            t.SetParent(transform);t.position=pos;return t;
        }

        V forward,liftEye;
        ShadowGhostWoman grabber;
        Light grabLight;
        float catchWrist,whisper;
        readonly List<(Transform bone,Quaternion rest)> gripBones=new();
        float cinematicBeam=1;

        static float LightDip(float time,float start,float width)
        {
            float t=(time-start)/width;
            return Ramp(t,0,.32f)*(1-Ramp(t,.55f,1));
        }

        ShadowGhostWoman VeiledWoman(V pos,V facing,out List<Material> materials)
        {
            var woman=Instantiate(Resources.Load<GameObject>("ChapterTwo/Prefabs/VeiledWoman"));
            pos.y=SiteLayout.HillHeight(pos.x,pos.z)+.05f;
            woman.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(facing));
            woman.transform.localScale=V.one*1.04f;
            materials=StyleVeil(woman);
            var ghost=woman.AddComponent<ShadowGhostWoman>();
            ghost.modelRoot=woman.transform;
            ghost.concealFaceInChapterOne=false;
            ghost.useCachedRestArms=true;
            ghost.CacheBones();
            ghost.enabled=false;
            foreach(var skin in woman.GetComponentsInChildren<SkinnedMeshRenderer>())skin.updateWhenOffscreen=true;
            BindWetHair(ghost,materials);
            return ghost;
        }

        // Extend the short veil in uneven locks. Blend the roots of the hair
        // with the head and its tips with the torso so the turn doesn't swing
        // a rigid sheet of hair out across either shoulder.
        void BindWetHair(ShadowGhostWoman ghost,List<Material> materials)
        {
            if(!ghost.head||!ghost.spine2||!ghost.pelvis)return;
            var vertices=new List<V>();
            var triangles=new List<int>();
            var weights=new List<BoneWeight>();
            var random=new System.Random(2006);
            const int steps=21,locks=174;
            for(int i=0;i<locks;i++)
            {
                float a=2*Mathf.PI*i/locks;
                float x=Mathf.Cos(a),z=Mathf.Sin(a);
                bool fringe=z>.48f;
                if(fringe && x>-.64f && x<.06f && i%16!=0)continue;
                float length=.54f+.28f*(float)random.NextDouble()-.15f*z;
                float w=.003f+.008f*(float)random.NextDouble();
                if(fringe)w*=.32f;
                int first=vertices.Count;
                for(int j=0;j<=steps;j++)
                {
                    float u=(float)j/steps;
                    float drop=u*length;
                    float flare=Ramp(drop,0,.24f);
                    float drift=.013f*Mathf.Sin(i*2+u*9)+.018f*Mathf.Sin(7*u);
                    float crown=Mathf.Sin(Ramp(drop,0,.104f)*Mathf.PI*.5f);
                    float radius=.028f+.078f*crown+.043f*flare;
                    V p=new V(x*radius+drift,1.745f-drop,
                        -.051f+z*(radius+.031f*crown)+.019f*flare+.008f*Mathf.Sin(u*12+i));
                    V halfWidth=new V(-z,.09f,x)*w*(1-.96f*Mathf.Pow(u,3));
                    // Two influences per vertex, strongest first, including on
                    // graphics profiles that only skin with one or two bones.
                    int bone=drop<.38f?0:1;
                    float blend=bone==0?Ramp(drop,.13f,.38f):Ramp(drop,.38f,.79f);
                    var skin=blend<.5f
                        ?new BoneWeight{boneIndex0=bone,weight0=1-blend,boneIndex1=bone+1,weight1=blend}
                        :new BoneWeight{boneIndex0=bone+1,weight0=blend,boneIndex1=bone,weight1=1-blend};
                    vertices.Add(p-halfWidth);vertices.Add(p+halfWidth);
                    weights.Add(skin);weights.Add(skin);
                    if(j==0)continue;
                    int k=first+2*j;
                    triangles.Add(k-2);triangles.Add(k-1);triangles.Add(k);
                    triangles.Add(k);triangles.Add(k-1);triangles.Add(k+1);
                }
            }
            var mesh=new Mesh{name="Wet strands"};
            // Each lock is visible from either side during the head tilt.
            for(int k=triangles.Count-3;k>=0;k-=3)
            {
                triangles.Add(triangles[k+2]);triangles.Add(triangles[k+1]);triangles.Add(triangles[k]);
            }
            mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);
            mesh.SetNormals(System.Array.ConvertAll(vertices.ToArray(),p=>(p-new V(0,p.y,-.05f)).normalized));
            mesh.boneWeights=weights.ToArray();
            var bones=new[]{ghost.head,ghost.spine2,ghost.pelvis};
            mesh.bindposes=System.Array.ConvertAll(bones,b=>b.worldToLocalMatrix*ghost.transform.localToWorldMatrix);
            gearMeshes.Add(mesh);
            var hair=new GameObject(mesh.name).AddComponent<SkinnedMeshRenderer>();
            hair.transform.SetParent(ghost.transform,false);
            hair.bones=bones;hair.rootBone=ghost.transform;hair.sharedMesh=mesh;
            hair.localBounds=new Bounds(new V(0,1.3f,0),new V(1.5f,1.8f,1.8f));
            var mat=new Material(Shader.Find("Standard")){color=new Color(.023f,.021f,.025f)};
            mat.SetFloat("_Glossiness",.21f);
            mat.SetFloat("_GlossyReflections",0);
            mat.EnableKeyword("_GLOSSYREFLECTIONS_OFF");
            materials.Add(mat);
            hair.sharedMaterial=mat;
        }

        void DismissVeil(ShadowGhostWoman ghost,List<Material> materials)
        {
            ghost.gameObject.SetActive(false);
            Destroy(ghost.gameObject);
            foreach(var m in materials)if(m)Destroy(m);
        }

        static List<Material> StyleVeil(GameObject woman)
        {
            var created=new List<Material>();
            foreach(var r in woman.GetComponentsInChildren<Renderer>(true))
            {
                if(r.name=="Khmer Hair"){r.enabled=false;continue;}
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
                var orig=r.sharedMaterials;
                var next=new Material[orig.Length];
                for(int i=0;i<orig.Length;i++)
                {
                    if(!orig[i])continue;
                    var m=new Material(orig[i]);
                    string mn=orig[i].name.ToLowerInvariant();
                    if(mn.Contains("hair"))
                    {
                        // Thick wet jet-black tangled Cambodian hair concealing face (higher alpha cutoff removes stray card streaks)
                        m.color=new Color(.018f,.020f,.026f,1f);
                        if(m.HasProperty("_Cutoff"))m.SetFloat("_Cutoff",.58f);
                        m.SetFloat("_Glossiness",.24f);
                        m.SetFloat("_Metallic",.02f);
                    }
                    else if(mn.Contains("body")||mn.Contains("head")||mn.Contains("skin"))
                    {
                        // Counter-tint warm skin texture into authentic desaturated bloodless corpse-pale human skin
                        m.color=new Color(.53f,.67f,.71f,1f);
                        m.SetFloat("_Glossiness",.14f);
                        m.SetFloat("_Metallic",0f);
                    }
                    else if(mn.Contains("chest")||mn.Contains("sbai"))
                    {
                        // Aged decayed dark crimson-charcoal Longvek ceremonial chest wrap
                        m.color=new Color(.56f,.19f,.14f,1f);
                        m.SetFloat("_Glossiness",.10f);
                    }
                    else
                    {
                        // Dark damp weathered antique funeral Sampot skirt
                        m.color=new Color(.25f,.22f,.26f,1f);
                        m.SetFloat("_Glossiness",.09f);
                    }
                    m.DisableKeyword("_EMISSION");
                    created.Add(m);
                    next[i]=m;
                }
                r.sharedMaterials=next;
            }
            return created;
        }

        IEnumerator TakeNecklace()
        {
            allowGlance=false;
            picking=true;
            fade=0;
            V start=view.transform.position;
            V facing=view.transform.forward;
            V mark=jewel.position;
            forward=V.ProjectOnPlane(mark-start,V.up).normalized;
            if(forward.sqrMagnitude<.1f)forward=GroveAxis;
            V low=mark-forward*.32f+V.up*.43f;
            clasp=chain.TransformPoint(V.up*.105f);
            player.SetFlashlight(true);
            yield return Shot("45_DroppedAmulet",2.35f,t=>{
                float down=Ramp(t,0,.79f);
                V eye=V.Lerp(start,low,down);
                V dir=V.Slerp(facing,(mark-eye).normalized,Ramp(t,0,.46f));
                Look(eye,eye+dir,Mathf.Lerp(20,36,down));
                cinematicBeam=1-.94f*down;
                reachAmount=Ramp(t,.69f,1);
            },"CH2_New_08",.66f);
            necklaceHeld=true;
            liftEye=low-forward*.14f+V.up*.39f;
            yield return Shot("46_Lift",.88f,t=>{
                liftChain=Ease(t*.83f);
                V eye=V.Lerp(low,liftEye,liftChain);
                V dir=V.Slerp((mark-low).normalized,(forward-V.up*.43f).normalized,liftChain);
                Look(eye,eye+dir,36-14*liftChain);
            },null,.82f);
        }

        // The rear arm comes across his collar while the other hand catches
        // the wrist lifting the chain. Solve after Opharn's own arm animation.
        void PoseRearGrab()
        {
            var eye=view.transform;
            V right=V.Cross(V.up,forward);
            V P(float x,float y,float z)=>eye.position+right*x+V.up*y+forward*z;
            float lean=Ramp(turnBack,.42f,1);
            V head=P(-.33f+.022f*lean+.04f*whisper+.034f*smother,.07f-.077f*turnBack+.018f*whisper,-.24f+.059f*turnBack+.03f*whisper);
            grabber.transform.rotation=Quaternion.LookRotation(forward+right*(.45f+1.12f*turnBack))
                *Quaternion.Euler(-4+smother*9,0,-14*lean+9*whisper+struggle*4);
            grabber.transform.position+=head-grabber.GetHeadWorldPosition();
            grabLight.transform.position=P(-.04f,.106f,.115f);
            grabLight.intensity=(.83f+.94f*turnBack)*catchWrist*(1-smother);
            V over=V.Lerp(P(-.35f,-.32f,-.11f),P(-.094f,-.089f+.025f*struggle,.162f),grip);
            over=V.Lerp(over,eye.TransformPoint(-.074f,-.052f,.092f),smother);
            var across=BipHandRotation(V.Lerp(right+V.up*.19f,eye.right+eye.up*.72f,smother),
                V.Lerp(forward,eye.forward,smother));
            SolveRealArmIK(grabber.lUpperArm,grabber.lForearm,grabber.lHand,
                P(-.235f,-.15f,-.14f),over,across,P(-.39f,-.2f,.13f));
            V wrist=rHand?rHand.position:P(.1f,-.17f,.32f);
            V clamp=V.Lerp(P(.35f,-.19f,-.13f),wrist+right*.065f+V.up*.048f-forward*.023f,catchWrist);
            SolveRealArmIK(grabber.rUpperArm,grabber.rForearm,grabber.rHand,
                P(.18f,-.15f,-.072f),clamp,BipHandRotation(-right+forward*.36f,V.up),P(.46f,-.11f,.17f));
            foreach(var (bone,rest) in gripBones)
            {
                float curl=bone.IsChildOf(grabber.rHand)?catchWrist*39:grip*13;
                bone.localRotation=rest*Quaternion.Euler(0,0,-curl);
            }
        }

        AudioClip FadingBreath()
        {
            const int hz=22050;
            var clip=AudioClip.Create("Panicked breath",hz*6,1,hz,false);
            var samples=new float[clip.samples];
            var random=new System.Random(711);
            float low=0,high=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)hz;
                float noise=(float)random.NextDouble()*2-1;
                low+=.052f*(noise-low);high+=.285f*(noise-high);
                float pulse=Mathf.Pow(Mathf.Abs(Mathf.Sin(5.2f*t-.28f*t*t)),2);
                samples[i]=(.69f*(high-low)*pulse+.25f*Mathf.Sin(t*343)*Mathf.Exp(-t*5))*(1-t/6);
            }
            clip.SetData(samples,0);return clip;
        }

        IEnumerator Attack()
        {
            grabber=VeiledWoman(liftEye-forward*.42f,forward,out var mats);
            foreach(var hand in new[]{grabber.lHand,grabber.rHand})
                if(hand)foreach(var bone in hand.GetComponentsInChildren<Transform>())
                    if(bone.name.Contains("Finger")&&!bone.name.Contains("Finger0"))gripBones.Add((bone,bone.localRotation));
            grabLight=Practical(liftEye,new Color(.53f,.82f,1f),0,1.7f);
            grabLight.renderMode=LightRenderMode.ForcePixel;
            var breath=FadingBreath();
            var right=V.Cross(V.up,forward);
            var lowered=(forward-V.up*.43f).normalized;
            V start=view.transform.position;
            V look=view.transform.forward;
            float liftStart=liftChain;
            Fx("BedsheetRustle",.72f);
            sound.SetDreadDrone(.62f);
            yield return Shot("47_CaughtFromBehind",.76f,t=>{
                liftChain=Mathf.Lerp(liftStart,1,t);
                catchWrist=Ramp(t,0,.57f);
                grip=Ramp(t,.46f,.94f);
                V eye=V.Lerp(start,liftEye,t)-forward*(.095f*grip);
                Look(eye,eye+V.Slerp(look,lowered,t),24-5*t,-8*grip);
            },null,.52f);

            V caught=liftEye-forward*.095f;
            V end=caught-forward*.48f+V.up*.41f;
            effects.PlayOneShot(breath,.77f);
            cam.TriggerImpulse(.024f,.46f);
            void Pull(float t)
            {
                float yank=Ramp(t,0,.086f);
                struggle=Mathf.Sin(t*41)*Ramp(t,0,.09f)*(1-Ramp(t,.73f,1));
                V eye=V.Lerp(caught,end,yank)+right*(.048f*struggle);
                V dir=V.Slerp(lowered,forward-V.up*.14f,yank)+V.up*(.085f*struggle);
                cinematicBeam=.06f+.41f*LightDip(t,.14f,.27f);
                Look(eye,eye+dir,19,-8+14*yank+5*struggle);
            }
            yield return Shot("47B_PulledBack",1.25f,t=>Pull(.4f*t),"CH2_New_09A",.38f);
            yield return Shot("48_Resist",1.7f,t=>Pull(.4f+.6f*t),"CH2_New_10A",.28f);

            yield return Shot("49_AtHisEar",3.1f,t=>{
                turnBack=Ramp(t,0,.36f);
                whisper=Ramp(t,.34f,.72f);
                smother=Ramp(t,.71f,.95f);
                V eye=end-right*(.064f*turnBack)+V.up*(.015f*Mathf.Sin(t*9));
                V dir=V.Slerp(forward-V.up*.14f,-right-forward*.56f,turnBack);
                Look(eye,eye+dir,19+4*turnBack,6-15*turnBack-8*smother);
                fade=Ramp(t,.85f,.98f);
                cinematicBeam=.06f*(1-turnBack);
            },"CH2_New_10B",.55f);

            DismissVeil(grabber,mats);
            grabber=null;
            gripBones.Clear();
            Destroy(grabLight.gameObject);
            picking=necklaceHeld=false;
            reachAmount=0;
            effects.Stop();Destroy(breath);sound.SilenceAll();fade=1;
            yield return Shot("56_Darkness",3.2f,t=>{
                view.clearFlags=CameraClearFlags.SolidColor;
                view.backgroundColor=Color.black;
                view.cullingMask=0;
            },"CH2_New_11");
            story.ClearCinematicSubtitle();
            skip=false;
            yield return new WaitForSeconds(review?.1f:1.65f);
        }
    }
}
