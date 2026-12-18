using System.Collections;
using UnityEngine;
using V=UnityEngine.Vector3;
using Mode=ThatNight.ChapterTwo.Ch2AnimMode;
using Mood=ThatNight.ChapterTwo.Ch2Emotion;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        string taskHint;
        bool typing,officeWalk,coffeePrompt;
        static readonly V CupSpot=new(-1.46f,0,6.34f);
        static readonly V StandSpot=new(-3.58f,0,-.79f);
        V DeskPoint(float x,float y,float z)=>screen.parent.TransformPoint(x,y,z);
        void Afternoon()
        {
            SetDay(.39f);
            cam.SetGrade(.05f,.06f,1.09f);
        }

        IEnumerator MissingCousin()
        {
            Show(road,false);Show(office,false);
            CaptureFamilyPrint();
            Show(yard,false);Show(office,true);
            office.position=V.zero;
            Afternoon();
            cast.SetHeldProps(false,false,false);
            Place(cast.SecurityGuard,new V(-8,-.63f,-24),148,Mode.IdleOffice);
            Show(cast.TeamLeader.transform,false);
            Place(man,DeskPoint(0,0,0),-90,Mode.DeskTyping,Mood.Focused);
            man.lookWorldPos=screen.position;
            foreach(var staff in cast.OfficeStaff)Show(staff.transform,false);
            var dara=cast.Coworker1;
            var mom=cast.Coworker2;
            Place(dara,new V(.13f,0,5.63f),65,Mode.StandingConverse,Mood.Worried);
            Place(mom,new V(1.32f,0,6.25f),-119,Mode.StandingConverse,Mood.Uneasy);
            dara.lookTarget=mom.HeadBone;mom.lookTarget=dara.HeadBone;
            Show(man.transform,false);
            Cursor.lockState=CursorLockMode.Locked;
            taskHint="PHNOM PENH     /     2006";
            sound.PlayOfficeAmbience(.24f);
            surface=Surface.Wood;
            yield return CaseLog();
            if(!skip)yield return Veranda();
            if(!skip)yield return CallHome();
            if(!skip)yield return AskManager();
            if(!skip)yield return HighwayDrive();
            yield return VillageVisit();
            yield return HillRoad();
        }

        IEnumerator CaseLog()
        {
            const string header="FIELD UNIT     /     06-118\n________________________\n\nWitness notes      filed\nSite plan          filed\n\n";
            const string note="Case summary       filed\nStatus             complete";
            report.text=header+"_";
            Show(man.transform,false);
            V seated=DeskPoint(.004f,1.22f,.015f);
            V photo=frame.position;
            yield return Shot("01_FamilyPrint",4.2f,t=>{
                fade=1-Ease(t*4);
                Look(seated,V.Lerp(photo,DeskPoint(.024f,.965f,.62f),Ease((t-.46f)/.54f)),Mathf.Lerp(35,26,Ease(t)));
            },null,.32f);
            taskHint=null;
            cam.ForceSnapNextFrame();
            typing=true;
            Cursor.lockState=CursorLockMode.Locked;
            float progress=0;
            int chars=0;
            while(!skip&&chars<note.Length)
            {
                taskHint=null;
                if(review||Input.GetMouseButton(0))
                {
                    progress+=Time.deltaTime*(review?25:10);
                }
                int nextChars=Mathf.Min(note.Length,(int)progress);
                if(nextChars>chars)
                {
                    if(!review)PlayKeyTap(nextChars>=note.Length);
                    chars=nextChars;
                }
                report.text=header+note.Substring(0,chars)+(Time.time%1<.52f?"_":"");
                Look(seated,DeskPoint(.024f,.913f,.53f),22);
                yield return null;
            }
            if(review){yield return new WaitForEndOfFrame();cam.CaptureFrameNow("01B_Keyboard",true);}
            typing=false;taskHint=null;
            if(skip)yield break;
            report.text=header+note;
            yield return Shot("02_CaseLog",2.5f,t=>Look(seated,V.Lerp(DeskPoint(.024f,.965f,.62f),DeskPoint(.099f,.964f,.628f),Ease(t)),26),"MC_Desk");
            yield return Shot("03_Rise",2.02f,t=>{
                V end=StandSpot+V.up*1.66f;
                V eye=V.Lerp(seated,end,Ease(t))+new V(0,.21f*Mathf.Sin(t*Mathf.PI),-.21f*Mathf.Sin(t*Mathf.PI));
                var from=(DeskPoint(.099f,.964f,.628f)-seated).normalized;
                var toward=(CupSpot+V.up*1.4f-end).normalized;
                Look(eye,eye+V.Slerp(from,toward,Ease(t)),Mathf.Lerp(26,19.96f,Ease(t)));
            });
            if(skip)yield break;
            officeWalk=true;player.useSceneGround=true;
            player.EnableAt(StandSpot,Quaternion.Euler(3,17,0),false);
            view.fieldOfView=62;
            Physics.SyncTransforms();
            if(review)
            {
                yield return new WaitForEndOfFrame();
                cam.CaptureFrameNow("04_VerandaDoor",true);
                if(!player.ReviewWalk(CupSpot))Debug.LogError("Blocked office path to coffee");
                player.ReviewLook(coffeeMug.position);
            }
            while(!skip)
            {
                V delta=view.transform.position-coffeeMug.position;delta.y=0;
                bool near=delta.sqrMagnitude<1.43f && view.transform.position.z>5.55f;
                coffeePrompt=near;
                taskHint=near?null:"W A S D   Walk to the coffee on the veranda      /      R   Back to desk";
                if(near && (review||Input.GetMouseButtonDown(0)))break;
                if(review){Debug.LogError("Coffee interaction out of reach");break;}
                if(Input.GetKeyDown(KeyCode.R))player.EnableAt(StandSpot,Quaternion.Euler(3,17,0),false);
                yield return null;
            }
            coffeePrompt=false;
            player.DisableControl();player.useSceneGround=false;
            taskHint=null;officeWalk=false;
        }

        IEnumerator Veranda()
        {
            var dara=cast.Coworker1;
            var mom=cast.Coworker2;
            V eye=view.transform.position;
            stirring=true;
            var spoon=coffeeMug.Find("Spoon");
            var face=Target("Opharn at coffee",eye);
            V pair=V.Lerp(Head(dara),Head(mom),.43f)-V.up*.12f;
            V cup=coffeeMug.position+V.up*.12f;
            var start=view.transform.forward;
            yield return Shot("05_Spoon",2.3f,t=>{
                float phase=t*11;
                var radial=new V(Mathf.Cos(phase),0,Mathf.Sin(phase));
                spoon.position=coffeeMug.position+V.up*.146f+radial*.019f;
                spoon.rotation=Quaternion.FromToRotation(V.up,V.up+radial*.24f);
                Look(eye,eye+V.Slerp(start,(cup-eye).normalized,Ease(t*3)),22);
            });
            stirring=false;
            yield return Shot("06_Overheard",2.8f,t=>{
                Look(eye,eye+V.Slerp((cup-eye).normalized,(pair-eye).normalized,Ease((t-.18f)*1.3f)),22);
            },"MC_Bench");
            yield return Shot("07_TwoPeople",2.6f,t=>Look(eye,pair,22),"MC_Chair");
            if(skip)yield break;
            V last=pair;
            IEnumerator Talk(string id,ChapterTwoHumanAnimator who,float seconds)
            {
                V next=Head(who)-V.up*.11f;
                yield return Shot(id,seconds,t=>{
                    if(id=="MC_Where")
                    {
                        dara.transform.rotation=Quaternion.Euler(0,Mathf.LerpAngle(65,-68,Ease(t*1.6f)),0);
                        mom.transform.rotation=Quaternion.Euler(0,-119+24*Ease(t*1.5f),0);
                        if(t>.14f){dara.lookTarget=face;mom.lookTarget=face;}
                    }
                    Look(eye,V.Lerp(last,next,Ease(t*2.3f)),22);
                },id);
                last=next;
            }
            yield return Talk("MC_Where",dara,2.5f);
            mom.emotion=Mood.Worried;
            yield return Talk("MC_Bend",mom,3);
            sound.PlayMysteryScore(.14f);
            yield return Talk("MC_Home",dara,3);
            dara.emotion=Mood.Shocked;
            yield return Talk("MC_Name",dara,2.5f);
            dara.emotion=Mood.Worried;
            yield return Talk("MC_Family",mom,3);
            mom.emotion=Mood.Uneasy;
            yield return Talk("MC_Photo",mom,3);
            Destroy(face.gameObject);
        }

        IEnumerator AskManager()
        {
            var leader=cast.TeamLeader;
            Show(office,true);
            Show(leader.transform,true);
            Afternoon();
            var furniture=VillageMotorbike.Node(office,"Manager's desk",new V(5.42f,0,.85f));
            var timber=screen.parent.Find("Writing surface").GetComponent<Renderer>().sharedMaterial;
            void Panel(float x,float y,float z,float w,float h,float l,Material m)
                =>VillageMotorbike.Box(furniture,new V(x,y,z),new V(w,h,l),m);
            Panel(.03f,.45f,0,.49f,.08f,.5f,velvet);
            Panel(.28f,.79f,0,.076f,.7f,.51f,timber);
            Panel(-.65f,.74f,0,.74f,.065f,1.8f,timber);
            Panel(-.68f,.78f,.21f,.32f,.022f,.255f,paper);
            Panel(-.52f,.79f,-.43f,.28f,.05f,.32f,velvet);
            for(int i=-1;i<=1;i+=2)
            {
                Panel(-.64f,.36f,.79f*i,.68f,.72f,.055f,timber);
                Panel(.02f,.22f,.2f*i,.37f,.44f,.045f,timber);
            }
            Place(leader,new V(5.42f,0,.85f),-90,Mode.SeatedExecutive,Mood.Focused);
            V eye=new(3.48f,1.62f,.85f);
            leader.lookWorldPos=eye;
            sound.PlayOfficeAmbience(.22f);
            foreach(var id in new[]{"MC_Mgr1","MC_Mgr2","MC_Mgr3","MC_Mgr4"})
            {
                leader.emotion=id=="MC_Mgr2"?Mood.Curious:id=="MC_Mgr3"?Mood.Worried:Mood.Focused;
                yield return Shot(id,3,t=>{
                    if(id=="MC_Mgr1")fade=1-Ease(t*4);
                    if(id=="MC_Mgr4")fade=Ease((t-.8f)*5);
                    Look(eye,Head(leader)-V.up*.15f,24);
                },id);
            }
            Show(leader.transform,false);Show(office,false);
        }
    }
}
