using System.Collections;
using UnityEngine;
using V=UnityEngine.Vector3;
using Mode=ThatNight.ChapterTwo.Ch2AnimMode;
using Mood=ThatNight.ChapterTwo.Ch2Emotion;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        Transform Target(string name,V pos)
        {
            var t=new GameObject(name).transform;
            t.SetParent(transform);t.position=pos;return t;
        }

        V standingEye,forward;
        IEnumerator Discovery()
        {
            playing=false;
            bool hadLight=player.FlashlightOn;
            player.DisableControl();
            V mark=jewel.position;
            V start=view.transform.position;
            V facing=view.transform.forward;
            forward=V.ProjectOnPlane(mark-start,V.up).normalized;
            if(forward.sqrMagnitude<.1f)forward=V.forward;
            standingEye=mark-forward*1.08f+V.up*1.55f;
            V low=mark-forward*.37f+V.up*.54f;
            player.SetFlashlight(true);
            yield return Shot("45_NecklaceGlint",2.2f,t=>{
                V eye=V.Lerp(start,low,Ease(t));
                Look(eye,eye+V.Slerp(facing,(mark-eye).normalized,Ease(t*2)),21);
            },"CH2_New_08");
            Fx("BedsheetRustle",.42f);
            var earth=cover.position;
            yield return Shot("46_BrushLeaves",2.3f,t=>{
                reachAmount=Mathf.Sin(t*Mathf.PI);
                cover.position=earth+new V(.27f,-.052f,-.05f)*Ease((t-.21f)*1.59f);
                Look(low,mark,22);
            });
            yield return Shot("47_NecklaceCloseup",1.45f,t=>Look(low,mark,22+3*Ease(t)));
            yield return Shot("48_FirstReach",1.2f,t=>{reachAmount=Ease(t);Look(low,mark,25);});
            sound.SilenceAll();effects.Stop();
            var rest=new V[leaves.Length];
            for(int i=0;i<leaves.Length;i++)rest[i]=leaves[i].position;
            yield return Shot("49_GhostWarning",2.4f,t=>{
                reachAmount=1-Ease(t*6);
                for(int i=0;i<leaves.Length;i++)
                {
                    float u=Mathf.Clamp01(t*1.4f-(i%9)*.047f);
                    float k=Mathf.Sin(u*Mathf.PI);
                    leaves[i].position=rest[i]+new V(k*Mathf.Sin(i+u*6),k*(.45f+i%6*.20f),u*.85f);
                    leaves[i].localEulerAngles=new V(k*240,i*52+u*360,k*65);
                }
                V eye=V.Lerp(low,standingEye,Ease(t*1.6f));
                Look(eye,V.Lerp(mark,standingEye+Quaternion.Euler(0,-42,0)*forward*3,Ease(t*1.6f)),21);
            },"CH2_New_09A");
            sound.PlayWeddingEerieWind(.25f);
            yield return Shot("50_TurnLookBack",1.15f,t=>Look(standingEye,standingEye+Quaternion.Euler(0,-42-119*Ease(t),0)*forward*4,20));
            yield return Shot("51_EmptyForest",2.6f,t=>Look(standingEye,standingEye+Quaternion.Euler(0,-161-18*Ease(t),0)*forward*4,20),"CH2_New_09B");
            sound.SetDreadDrone(.28f);
            warned=true;inspecting=false;playing=true;
            cam.Restore();cam.SetGrade(.26f,-.12f,1.26f);
            view.nearClipPlane=.035f;view.fieldOfView=63;
            player.EnableAt(start-V.up*ChapterTwoFirstPersonController.EyeHeight,view.transform.rotation,hadLight);
        }

        IEnumerator TakeNecklace()
        {
            V start=view.transform.position;
            V mark=jewel.position;
            V facing=view.transform.forward;
            forward=V.ProjectOnPlane(mark-start,V.up).normalized;
            if(forward.sqrMagnitude<.1f)forward=V.forward;
            standingEye=mark-forward*1.08f+V.up*1.55f;
            V low=mark-forward*.37f+V.up*.54f;
            player.SetFlashlight(true);
            yield return Shot("52_SecondGrab",2.6f,t=>{
                float rise=Ease((t-.62f)/.38f);
                V eye=V.Lerp(V.Lerp(start,low,Ease(t*2.4f)),standingEye,rise);
                reachAmount=Ease((t-.16f)*3.8f);
                jewel.position=V.Lerp(mark,eye+forward*.48f-V.up*.34f,Ease((t-.45f)*4));
                V direction=V.Slerp(facing,(mark-eye).normalized,Ease(t*3));
                Look(eye,eye+V.Slerp(direction,forward,rise),21);
            });
        }

        AudioClip FadingBreath()
        {
            const int hz=22050;
            var clip=AudioClip.Create("Breath under pressure",hz*6,1,hz,false);
            var samples=new float[clip.samples];
            var random=new System.Random(711);
            float low=0,high=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)hz;
                float noise=(float)random.NextDouble()*2-1;
                low+=.052f*(noise-low);high+=.285f*(noise-high);
                float pulse=Mathf.Pow(Mathf.Abs(Mathf.Sin(4.7f*t-.31f*t*t)),2);
                samples[i]=(.69f*(high-low)*pulse+.29f*Mathf.Sin(t*343)*Mathf.Exp(-t*5))*(1-t/6);
            }
            clip.SetData(samples,0);return clip;
        }

        IEnumerator Attack()
        {
            reachAmount=0;
            player.SetFlashlight(false);
            var woman=Instantiate(Resources.Load<GameObject>("ChapterTwo/Prefabs/VeiledWoman"));
            var ghost=woman.AddComponent<ChapterTwoHumanAnimator>();
            ghost.Initialize(false,.9f);
            V right=V.Cross(V.up,forward);
            V feet=standingEye-V.up*1.57f;
            var left=Target("Left grasp",standingEye+right*.13f);
            var rightHand=Target("Right grasp",standingEye-right*.13f);
            ghost.leftHandIkTarget=left;
            ghost.rightHandIkTarget=rightHand;
            Place(ghost,feet-forward*1.36f,Quaternion.LookRotation(forward).eulerAngles.y,Mode.StandingConverse,Mood.Determined);
            ghost.lookWorldPos=standingEye-V.up*.34f;
            var rim=Practical(feet-forward*1.6f+V.up*2.15f+right*.61f,new Color(.36f,.58f,.9f),1.25f,3.9f);
            foreach(var lamp in glade.GetComponentsInChildren<Light>())lamp.intensity*=.18f;
            foreach(var renderer in ghost.GetComponentsInChildren<SkinnedMeshRenderer>())
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            var filter=effects.gameObject.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency=11000;
            var breath=FadingBreath();
            sound.SetDreadDrone(.68f);
            float initialHealth=health;
            var neck=standingEye-V.up*.16f;
            void Grasp(float u,float strain)
            {
                woman.transform.position=feet-forward*Mathf.Lerp(1.36f,.49f,u);
                V palms=neck+forward*(.09f+.014f*strain);
                left.position=palms-right*Mathf.Lerp(.37f,.108f,u);
                rightHand.position=palms+right*Mathf.Lerp(.37f,.108f,u);
                ghost.lookWorldPos=neck+right*strain*.13f;
            }
            jewel.SetParent(reach,true);
            jewel.localPosition=new V(-.04f,-.052f,.096f);
            jewel.localRotation=Quaternion.Euler(-81,0,0);
            jewel.localScale=V.one*.73f;
            // Let the fingers enter the lower edges of Opharn's view before the turn.
            // The full actor stays outside the near plane until the camera clears her hair.
            var hands=new Transform[2];
            var pallor=new Material(handTone){color=new Color(.54f,.66f,.86f)};
            var cold=Practical(standingEye+forward*.26f+V.up*.06f,new Color(.62f,.79f,1f),.81f,1.3f);
            for(int i=0;i<2;i++)
            {
                var palm=Target("Fingers closing around collar",standingEye);
                hands[i]=palm;
                palm.SetParent(view.transform,false);
                palm.localScale=new V(i==0?-1:1,1,1);
                palm.gameObject.AddComponent<MeshFilter>().sharedMesh=tapHand;
                palm.gameObject.AddComponent<MeshRenderer>().sharedMaterial=pallor;
            }
            void Clutch(float amount)
            {
                for(int i=0;i<2;i++)
                {
                    float side=i==0?-1:1;
                    float u=Ease(amount-(i==0?.045f:0));
                    hands[i].localPosition=new V(side*Mathf.Lerp(.46f,.194f,u),-.066f-.12f*(1-u)+.005f*Mathf.Sin(Time.time*24+i),.22f);
                    hands[i].localRotation=Quaternion.Euler(-7,-side*(63+37*u),side*88);
                }
            }
            yield return Shot("53A_Behind",1.48f,t=>{
                float u=Ease(t*2);
                Grasp(u*.54f,Mathf.Sin(t*18));
                Clutch(t*1.9f);
                Look(standingEye,standingEye+forward-V.up*(.35f+.38f*u),17,-4*u);
                if(t>.4f)health=initialHealth*.89f;
            },null,.78f);
            ScarePulse("Scream",.55f,.2f);
            cam.TriggerImpulse(.032f,3);
            effects.PlayOneShot(breath,.9f);
            Fx("BedsheetRustle",.82f);
            yield return Shot("53_NeckGrab",2.65f,t=>{
                float u=Ease(t*1.82f);
                float strain=Mathf.Sin(t*38);
                Grasp(.54f+.46f*u,strain);
                Clutch(1-Ease(u*3));
                cold.intensity=.81f*(1-u);
                var eye=standingEye+right*.014f*strain+forward*.115f*u;
                V dir=Quaternion.Euler(0,-178*u,0)*forward;
                Look(eye,eye+dir-V.up*Mathf.Lerp(.73f,.165f,u),18,-4+strain*2.8f);
                health=initialHealth*(.89f-.47f*u);
            },"CH2_New_10A",.76f);
            foreach(var hand in hands)Destroy(hand.gameObject);
            Destroy(pallor);Destroy(cold.gameObject);
            yield return Shot("54_Claim",2.8f,t=>{
                Grasp(1,Mathf.Sin(t*18));
                rim.intensity=1.38f+.45f*Mathf.Sin(t*26);
                var eye=standingEye+forward*(.115f-.12f*Ease(t));
                Look(eye,eye-forward-V.up*.17f,19,Mathf.Sin(t*19)*2.4f);
                health=initialHealth*.42f*(1-Ease(t));
            },"CH2_New_10B");
            sound.StopAmbience();sound.SetDreadDrone(.10f);
            yield return Shot("55_Collapse",3.1f,t=>{
                V eye=V.Lerp(standingEye,feet+V.up*.28f+forward*.48f,Ease(t));
                Look(eye,eye-forward-V.up*(.17f+.39f*t),20,-61*Ease(t));
                grade.bokehStrength=Ease(t)*.54f;grade.focusDist=.48f;grade.focusRange=.34f;
                filter.cutoffFrequency=Mathf.Lerp(6500,370,Ease(t));
            });
            finalGrip=true;reachAmount=1;
            var glint=Practical(view.transform.TransformPoint(-.17f,.14f,.32f),new Color(.92f,.82f,.64f),.38f,1.6f);
            yield return Shot("55B_LastGrip",3.75f,t=>{
                grade.focusDist=.46f;grade.bokehStrength=.35f;
                fade=Ease((t-.46f)/.54f);
                glint.intensity=.79f*(1-fade);
            },null,.34f);
            Show(reach,false);Destroy(woman);
            finalGrip=false;reachAmount=0;
            effects.Stop();Destroy(breath);sound.SilenceAll();fade=1;
            yield return Shot("56_Darkness",3.2f,t=>{
                view.clearFlags=CameraClearFlags.SolidColor;
                view.backgroundColor=Color.black;
                view.cullingMask=0;
            },"CH2_New_11");
            story.ClearCinematicSubtitle();
            yield return new WaitForSeconds(review?.1f:1.65f);
        }
    }
}
