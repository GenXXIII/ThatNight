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
        float catchWrist,awaken,advance,beckon;
        Quaternion bowedHead,spineRest;
        V apparitionMark;
        readonly List<(Transform bone,Quaternion rest)> gripBones=new();

        ShadowGhostWoman RootBride(V pos,V facing)
        {
            var woman=Instantiate(Resources.Load<GameObject>("ChapterTwo/Prefabs/RootBride"),
                pos,Quaternion.LookRotation(facing));
            woman.transform.localScale=V.one*1.04f;
            var ghost=woman.AddComponent<ShadowGhostWoman>();
            ghost.modelRoot=woman.transform;
            ghost.concealFaceInChapterOne=false;
            ghost.useCachedRestArms=true;
            ghost.CacheBones();
            ghost.enabled=false;
            foreach(var skin in woman.GetComponentsInChildren<SkinnedMeshRenderer>())skin.updateWhenOffscreen=true;
            return ghost;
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
            V right=V.Cross(V.up,forward);
            V low=mark-forward*.328f+V.up*.416f;
            V down=(mark-low).normalized;
            clasp=chain.TransformPoint(V.up*.105f);
            player.SetFlashlight(true);
            sound.SetDreadDrone(.17f);
            yield return Shot("45_TheClasp",2.65f,t=>{
                float kneel=Ramp(t,.1f,.88f);
                V eye=V.Lerp(start,low,kneel)-right*(.07f*Mathf.Sin(kneel*Mathf.PI));
                V dir=V.Slerp(facing,(mark-eye).normalized,Ramp(t,0,.52f));
                Look(eye,eye+dir,Mathf.Lerp(20,28,kneel));
                torchRaise=Ramp(t,.18f,.46f);
                reachAmount=.82f*Ramp(t,.60f,1);
            },"CH2_New_08",.9f);

            // Her voice interrupts the reach. The clasp stays on the soil until he commits.
            V listen=low+V.up*.22f-forward*.18f;
            V aside=(forward-right*1.35f+V.up*.16f).normalized;
            yield return Shot("46_Warning",1.48f,t=>{
                float flinch=Ramp(t,.11f,.38f);
                reachAmount=.82f*(1-flinch);
                V eye=V.Lerp(low,listen,flinch);
                Look(eye,eye+V.Slerp(down,aside,Ramp(t,.22f,.86f)),28-8*flinch,-3*flinch);
            },"CH2_New_09A",.42f);
            yield return Shot("46B_EmptyRoots",3.9f,t=>{
                float back=Ramp(t,.62f,1);
                V search=V.Slerp(aside,forward+right*.72f,Ramp(t,.06f,.58f));
                V eye=V.Lerp(listen,low,back);
                Look(eye,eye+V.Slerp(search.normalized,down,back),20+8*back,-3*(1-Ramp(t,0,.38f)));
            },"CH2_New_09B",.47f);
            yield return Shot("46C_SecondReach",1.03f,t=>{
                reachAmount=Ramp(t,0,.84f);
                Look(low,mark,28);
            },null,.94f);
            necklaceHeld=true;
            liftEye=mark-forward*.64f+V.up*1.48f;
        }

        // Solve from her own shoulders and the final wrist positions after Opharn's IK.
        void PoseApparition()
        {
            var g=grabber;
            V right=V.Cross(V.up,forward);
            var eye=view.transform;
            var facing=Quaternion.LookRotation(-forward);
            g.transform.rotation=facing*Quaternion.Euler(0,34*(1-awaken),0);
            g.spine2.localRotation=spineRest;
            g.spine2.rotation=Quaternion.AngleAxis(-9+5*awaken-17*clutch,right)*g.spine2.rotation;
            g.head.localRotation=bowedHead;
            g.head.rotation=Quaternion.AngleAxis(16*awaken-29*clutch,forward)*
                Quaternion.AngleAxis(-29+31*awaken,right)*g.head.rotation;
            V near=eye.position+forward*(.64f-.31f*clutch)-right*(.03f+.04f*clutch)
                +V.up*(.045f-.046f*clutch);
            V far=apparitionMark+V.up*(1.57f+.105f*awaken+.016f*Mathf.Sin(Time.time*2));
            g.transform.position+=V.Lerp(far,near,advance)-g.GetHeadWorldPosition();
            var head=g.GetHeadWorldPosition();
            grabLight.transform.position=head-forward*Mathf.Lerp(.86f,.30f,advance)-right*.16f+V.up*.095f;
            grabLight.intensity=(.12f+.14f*awaken+.54f*advance)*(1-fade);

            V l=g.lUpperArm.position,r=g.rUpperArm.position;
            V offer=l-V.up*.48f-forward*.07f;
            offer=V.Lerp(offer,l-forward*.43f-V.up*.13f-right*.045f,beckon);
            V lockPoint=rHand.position+right*.075f+V.up*.036f+forward*.036f;
            V palm=V.Lerp(offer,lockPoint,catchWrist);
            var open=BipHandRotation(-forward-V.up*.28f,-V.up);
            var grasp=BipHandRotation(-right-forward*.39f,V.up);
            SolveRealArmIK(g.lUpperArm,g.lForearm,g.lHand,l,palm,Quaternion.Slerp(open,grasp,catchWrist),
                l+right*.24f-V.up*.42f-forward*.12f);
            V other=V.Lerp(r-V.up*.49f-forward*.055f,eye.TransformPoint(-.178f,-.046f,.19f),clutch);
            SolveRealArmIK(g.rUpperArm,g.rForearm,g.rHand,r,other,
                BipHandRotation(V.Lerp(-V.up,eye.right+eye.up*.41f,clutch),-forward),r-right*.3f-V.up*.32f);
            foreach(var (bone,rest) in gripBones)
            {
                float curl=bone.IsChildOf(g.lHand)?9+32*catchWrist:12+11*clutch;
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
            if(!skip)
            {
                V right=V.Cross(V.up,forward);
                apparitionMark=liftEye+forward*4.15f-right*1.09f;
                apparitionMark.y=SiteLayout.HillHeight(apparitionMark.x,apparitionMark.z);
                grabber=RootBride(apparitionMark,-forward);
                bowedHead=grabber.head.localRotation;
                spineRest=grabber.spine2.localRotation;
                foreach(var hand in new[]{grabber.lHand,grabber.rHand})
                    foreach(var bone in hand.GetComponentsInChildren<Transform>())
                        if(bone.name.Contains("Finger")&&!bone.name.Contains("Finger0"))gripBones.Add((bone,bone.localRotation));
                grabLight=Practical(apparitionMark,new Color(.56f,.84f,1),0,2.6f);
                // Keep the spot on the ground until the torch leaves his hand.
                grabLight.renderMode=LightRenderMode.Auto;
                var breath=FadingBreath();
                V mark=jewel.position;
                V low=mark-forward*.328f+V.up*.416f;
                V down=(mark-low).normalized;
                Fx("BedsheetRustle",.24f);
                yield return Shot("47_TheWeight",2.18f,t=>{
                    liftChain=Ramp(t,0,.62f);
                    V eye=V.Lerp(low,liftEye,Ramp(t,.12f,1));
                    Look(eye,eye+V.Slerp(down,(forward-V.up*.41f).normalized,Ramp(t,.07f,.88f)),28-5*Ease(t));
                },null,.8f);
                sound.SetDreadDrone(.4f);
                V lowered=(forward-V.up*.41f).normalized;
                V stare=(forward-right*.22f).normalized;
                yield return Shot("48_TheOtherHand",3.26f,t=>{
                    float look=Ramp(t,.06f,.44f);
                    awaken=Ramp(t,.4f,.75f);
                    beckon=Ramp(t,.61f,1);
                    Look(liftEye,liftEye+V.Slerp(lowered,stare,look),23+5*look);
                    cam.SetGrade(.26f+.23f*awaken,-.08f-.16f*awaken,1.16f);
                },null,.84f);

                // His wrist drops the beam below the roots as he raises his empty hand.
                V recoil=liftEye-forward*.27f-V.up*.14f;
                sound.SetDreadDrone(.69f);
                yield return Shot("49_Crossing",1.12f,t=>{
                    advance=Ramp(t,.08f,.84f);
                    torchRaise=1-Ramp(t,.13f,.48f);
                    if(torchRaise<=0)grabLight.renderMode=LightRenderMode.ForcePixel;
                    ward=Ramp(t,.53f,.91f);
                    catchWrist=Ramp(t,.73f,1);
                    V eye=V.Lerp(liftEye,recoil,Ramp(t,.53f,1));
                    Look(eye,eye+V.Slerp(stare,forward-V.up*.14f,advance),28-10*advance,-5*advance);
                },null,.72f);
                effects.PlayOneShot(breath,.63f);
                cam.TriggerImpulse(.019f,.7f);
                yield return Shot("50_LetGo",2.44f,t=>{
                    struggle=Mathf.Sin(t*18)*Ramp(t,0,.13f)*(1-Ramp(t,.64f,1));
                    V eye=recoil+right*(.059f*struggle)-forward*(.09f*Ease(t));
                    Look(eye,eye+forward+V.up*(-.14f+.08f*struggle),18,-5+4*struggle);
                },"CH2_New_10A",.42f);
                V still=recoil-forward*.09f;
                yield return Shot("51_Mine",3.5f,t=>{
                    clutch=Ramp(t,.08f,.86f);
                    V dir=V.Slerp(forward-V.up*.14f,forward-right*.16f,clutch);
                    Look(still,still+dir,18+4*clutch,-5+8*clutch);
                    fade=Ramp(t,.78f,.98f);
                },"CH2_New_10B",.67f);
                grabber.gameObject.SetActive(false);
                Destroy(grabber.gameObject);
                grabber=null;
                gripBones.Clear();
                Destroy(grabLight.gameObject);
                effects.Stop();
                Destroy(breath);
            }
            picking=necklaceHeld=false;
            reachAmount=0;
            player.SetFlashlight(false);
            sound.SilenceAll();fade=1;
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
