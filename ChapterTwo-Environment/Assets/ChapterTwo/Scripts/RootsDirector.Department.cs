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
        float typingBeat;
        static readonly V CupSpot=new(-1.46f,0,6.34f);
        static readonly V StandSpot=new(-3.58f,0,-.79f);
        V DeskPoint(float x,float y,float z)=>screen.parent.TransformPoint(x,y,z);
        void Afternoon()
        {
            SetDay(.39f);
            RenderSettings.fogDensity=.006f;
            cam.SetGrade(.05f,.06f,1.09f);
        }

        IEnumerator MissingCousin()
        {
            Show(road,false);Show(office,false);
            CaptureFamilyPrint();
            Show(yard,false);Show(office,true);
            office.position=V.zero;
            ApplyZonePerformance(PerfZone.Office);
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
            if(pendingLoad==null)yield return Veranda();
            if(pendingLoad==null)yield return CallHome();
            if(pendingLoad==null)yield return AskManager();
            if(pendingLoad==null)yield return HighwayDrive();
            if(pendingLoad==null)yield return VillageVisit();
            yield return HillRoad();
        }

        IEnumerator CaseLog()
        {
            allowGlance=false;
            const string header="FIELD UNIT     /     06-118\n________________________\n\nWitness notes      filed\nSite plan          filed\n\n";
            const string note="Case summary       filed\nStatus             complete";
            report.text=header+"_";
            Show(man.transform,false);

            // Opening establishing shot in front of the Phnom Penh Investigation Department building
            V extStart=new(-3.2f,3.3f,-37.5f);
            V extEnd=new(1.4f,3.9f,-29.2f);
            V extTarget=new(1.2f,4.5f,-18.5f);
            yield return Shot("00_InvestigationBuilding",3.8f,t=>{
                float u=Ease(t);
                fade=t<.18f?(1f-Ease(t/.18f)):(t>.84f?Ease((t-.84f)/.16f):0f);
                Look(ChapterTwoCameraRig.EvalBezier(extStart,new V(-.76f,3.28f,-32f),extEnd,u),
                    V.Lerp(extTarget,new V(.5f,3.8f,-18.5f),u),Mathf.Lerp(24f,28f,u));
            },null,.24f);

            allowGlance=true;
            V seated=DeskPoint(.004f,1.22f,.015f);
            V photo=frame.position;
            if(!skip)
            {
                yield return Shot("01_FamilyPrint",3.6f,t=>{
                    fade=1-Ease(t*4.5f);
                    Look(seated,V.Lerp(photo,DeskPoint(.024f,.965f,.62f),Ease((t-.44f)/.56f)),Mathf.Lerp(35,26,Ease(t)));
                },null,.32f);
            }
            // If player held Space during opening shot, land directly at Typing gameplay!
            skip=false;fade=0f;
            taskHint=null;
            cam.ForceSnapNextFrame();
            typing=true;
            Cursor.lockState=CursorLockMode.Locked;
            float progress=0;
            int chars=0,lastReportChars=-1;
            bool caret=false;
            while(chars<note.Length)
            {
                taskHint="HOLD LEFT-CLICK   Finish typing the case report";
                if((review||Input.GetMouseButton(0))&&typeRaise>.8f)
                {
                    progress+=Time.deltaTime*(review?25:10);
                    typingBeat=progress;
                }
                int nextChars=Mathf.Min(note.Length,(int)progress);
                if(nextChars>chars)
                {
                    if(!review)PlayKeyTap(nextChars>=note.Length);
                    chars=nextChars;
                }
                bool blink=Time.time%1<.52f;
                if(chars!=lastReportChars||blink!=caret)
                {
                    lastReportChars=chars;caret=blink;
                    report.text=header+note.Substring(0,chars)+(blink?"_":"");
                }
                Look(seated,DeskPoint(.024f,.913f,.53f),22);
                yield return null;
            }
            if(review){yield return new WaitForEndOfFrame();cam.CaptureFrameNow("01B_Keyboard",true);}
            typing=false;taskHint=null;
            report.text=header+note;
            yield return Shot("02_CaseLog",2.5f,t=>Look(seated,V.Lerp(DeskPoint(.024f,.965f,.62f),DeskPoint(.099f,.964f,.628f),Ease(t)),26),"MC_Desk");
            yield return Shot("03_Rise",2.02f,t=>{
                V end=StandSpot+V.up*1.66f;
                V eye=V.Lerp(seated,end,Ease(t))+new V(0,.21f*Mathf.Sin(t*Mathf.PI),-.21f*Mathf.Sin(t*Mathf.PI));
                var from=(DeskPoint(.099f,.964f,.628f)-seated).normalized;
                var toward=(CupSpot+V.up*1.4f-end).normalized;
                Look(eye,eye+V.Slerp(from,toward,Ease(t)),Mathf.Lerp(26,19.96f,Ease(t)));
            });
            // If player held Space during stand-up cutscene, land directly at Office Walk gameplay!
            skip=false;fade=0f;
            officeWalk=true;player.useSceneGround=true;
            grade.bokehStrength=0;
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
            while(true)
            {
                V delta=view.transform.position-coffeeMug.position;delta.y=0;
                // Allow clicking from comfortable veranda distance (~2.45m); auto-walks smoothly right up to the cup!
                bool near=delta.sqrMagnitude<6.0f && view.transform.position.z>4.65f;
                coffeePrompt=near;
                taskHint=near?"LEFT-CLICK   Stir coffee":"W A S D   Walk to the coffee on the veranda";
                if(near && (review||Input.GetMouseButtonDown(0)))break;
                if(review){Debug.LogError("Coffee interaction out of reach");break;}
                yield return null;
            }
            coffeePrompt=false;
            taskHint=null;

            // Smoothly auto-walk Opharn at calm, normal indoor gameplay walking pace (~1.05 m/s) right up to the veranda
            // counter at exact arm-length from the coffee cup (never rushing and never stretching his arm!).
            V idealEye=CupSpot+V.up*ChapterTwoFirstPersonController.EyeHeight;
            V cupLook=coffeeMug.position+V.up*.10f;
            float walkDist=V.Distance(new V(view.transform.position.x,0f,view.transform.position.z),new V(CupSpot.x,0f,CupSpot.z));
            player.DisableControl();player.useSceneGround=false;
            if(!review && walkDist>0.12f)
            {
                V fromEye=view.transform.position;
                V fromFwd=view.transform.forward;
                V toFwd=(cupLook-idealEye).normalized;
                float moveDur=Mathf.Clamp(walkDist/1.05f,0.75f,2.65f);
                float strideCount=Mathf.Max(2f,Mathf.Round(walkDist/0.58f));
                float nextStep=0.34f;
                for(float t=0f;t<moveDur;t+=Time.deltaTime)
                {
                    float u=Ease(t/moveDur);
                    float bob=Mathf.Abs(Mathf.Sin(u*Mathf.PI*strideCount))*0.026f;
                    float sway=Mathf.Sin(u*Mathf.PI*strideCount)*0.012f;
                    V rightDir=V.Cross(V.up,toFwd).normalized;
                    V curEye=V.Lerp(fromEye,idealEye,u)+V.up*bob+rightDir*sway;
                    V curFwd=V.Slerp(fromFwd,toFwd,Ease(Mathf.Clamp01(u*1.15f)));
                    view.transform.SetPositionAndRotation(curEye,Quaternion.LookRotation(curFwd,V.up));
                    if(t>=nextStep){nextStep+=0.54f;if(steps&&shoes[0,0])steps.PlayOneShot(shoes[0,Random.Range(0,3)],.30f);}
                    yield return null;
                }
                view.transform.SetPositionAndRotation(idealEye,Quaternion.LookRotation(toFwd,V.up));
            }
            officeWalk=false;
        }

        float spoonWeight;
        IEnumerator Veranda()
        {
            allowGlance=true;
            var dara=cast.Coworker1;
            var mom=cast.Coworker2;
            dara.emotion=Mood.Neutral;
            mom.emotion=Mood.Neutral;
            V eye=view.transform.position;
            stirring=true;
            var spoon=coffeeMug.Find("Spoon");
            var face=Target("Opharn at coffee",eye);
            V pair=V.Lerp(Head(dara),Head(mom),.48f)-V.up*.12f;
            V cup=coffeeMug.position+V.up*.12f;
            var start=view.transform.forward;
            yield return Shot("05_Spoon",2.2f,t=>{
                spoonWeight=Ramp(t,0,.19f)*(1-Ramp(t,.82f,1));
                float phase=11*Ramp(t,.14f,.89f);
                var radial=new V(Mathf.Cos(phase),0,Mathf.Sin(phase));
                spoon.position=coffeeMug.position+V.up*.146f+radial*.019f;
                spoon.rotation=Quaternion.FromToRotation(V.up,V.up+radial*.24f);
                V close=eye+(V.forward*.096f+V.down*.105f)*Ramp(t,0,.26f);
                Look(close,close+V.Slerp(start,(cup-close).normalized,Ease(t*3)),24);
            });
            stirring=false;

            // Part 1: Two coworkers talking nearby while Opharn finishes stirring coffee and overhears them
            yield return Shot("06_Overheard",2.6f,t=>{
                V close=eye+(V.forward*.096f+V.down*.105f)*(1-Ramp(t,.05f,.75f));
                Look(close,close+V.Slerp((cup-close).normalized,(pair-close).normalized,Ramp(t,.08f,.80f)),Mathf.Lerp(24,27,Ease(t)));
            },"MC_Off01",.76f);

            if(!skip)
            {
                V last=pair;
                float lastLens=27;
                V curEye=eye;

                IEnumerator Talk(string id,ChapterTwoHumanAnimator who,float seconds,float lensOverride=0f,bool turnToOpharn=false)
                {
                    float lens=lensOverride>0f?lensOverride:(who==mom?34f:30f);
                    V next=V.Lerp(Head(who)-V.up*.14f,pair,.16f);
                    yield return Shot(id,seconds,t=>{
                        if(turnToOpharn)
                        {
                            dara.transform.rotation=Quaternion.Euler(0,Mathf.LerpAngle(65,-68,Ease(t*1.65f)),0);
                            mom.transform.rotation=Quaternion.Euler(0,-119+24*Ease(t*1.55f),0);
                            if(t>.14f){dara.lookTarget=face;mom.lookTarget=face;}
                        }
                        float turn=Ramp(t,0,.34f);
                        next=V.Lerp(Head(who)-V.up*.14f,pair,.16f);
                        Look(curEye,V.Lerp(last,next,turn),Mathf.Lerp(lastLens,lens,turn));
                    },id);
                    last=next;lastLens=lens;
                }

                yield return Talk("MC_Off02",mom,2.0f,29f);
                dara.emotion=Mood.Worried;
                yield return Talk("MC_Off03",dara,2.6f,30f);
                mom.emotion=Mood.Worried;
                yield return Talk("MC_Off04",mom,2.8f,31f);
                yield return Talk("MC_Off05",dara,2.0f,30f);
                mom.emotion=Mood.Uneasy;
                yield return Talk("MC_Off06",mom,4.2f,33f);
                dara.emotion=Mood.Uneasy;
                yield return Talk("MC_Off07",dara,2.6f,31f);
                mom.emotion=Mood.Worried;
                yield return Talk("MC_Off08",mom,2.6f,32f);
                yield return Talk("MC_Off09",dara,2.3f,31f);
                yield return Talk("MC_Off10",mom,2.0f,34f);

                // Part 2: Opharn overhears "Svay Chrum", stops, turns and approaches both coworkers
                sound.PlayMysteryScore(.14f);
                V approachEye=new V(-0.88f,eye.y,6.06f);
                V rightDir=V.Cross(V.up,(pair-eye).normalized).normalized;
                float nextStep=0.22f;
                yield return Shot("07B_ApproachCoworkers",1.15f,t=>{
                    float u=Ease(t);
                    float bob=Mathf.Abs(Mathf.Sin(u*Mathf.PI*2f))*0.022f;
                    float sway=Mathf.Sin(u*Mathf.PI*2f)*0.010f;
                    curEye=V.Lerp(eye,approachEye,u)+V.up*bob+rightDir*sway;
                    face.position=curEye;
                    if(!review && t*1.15f>=nextStep)
                    {
                        nextStep+=0.52f;
                        if(steps&&shoes[0,0])steps.PlayOneShot(shoes[0,Random.Range(0,3)],.32f);
                    }
                    Look(curEye,V.Lerp(last,pair,u),Mathf.Lerp(lastLens,30f,u));
                });
                curEye=approachEye;face.position=curEye;last=pair;lastLens=30f;

                yield return Talk("MC_Off11",mom,2.6f,33f,turnToOpharn:true);
                mom.emotion=Mood.Curious;
                yield return Talk("MC_Off12",mom,1.8f,34f);
                yield return Talk("MC_Off13",mom,2.2f,35f);
                mom.emotion=Mood.Uneasy;
                yield return Talk("MC_Off14",mom,2.2f,36f);
                yield return Talk("MC_Off15",mom,2.3f,38f);
                mom.emotion=Mood.Worried;
                dara.emotion=Mood.Worried;
                yield return Talk("MC_Off16",mom,2.3f,38f);

                // Part 3: Opharn slowly lowers his head in shock
                V shockFwd=V.ProjectOnPlane(last-curEye,V.up).normalized;
                V loweredEye=curEye+V.down*.055f;
                V loweredLook=loweredEye+shockFwd*1.25f+V.down*.56f;
                dara.emotion=Mood.Shocked;
                mom.emotion=Mood.Worried;
                yield return Shot("08_ShockLowerHead",1.35f,t=>{
                    float u=Ease(t);
                    V ePos=V.Lerp(curEye,loweredEye,u);
                    Look(ePos,V.Lerp(last,loweredLook,u),Mathf.Lerp(lastLens,34f,u));
                });
                last=loweredLook;lastLens=34f;curEye=loweredEye;

                // Coworker 1 asks how Opharn knows her; Opharn apologizes and quickly walks away to call his aunt
                dara.emotion=Mood.Worried;
                yield return Shot("MC_Off17",2.3f,t=>{
                    float u=Ramp(t,0,.45f);
                    V ePos=V.Lerp(loweredEye,approachEye,u);
                    V target=V.Lerp(Head(dara)-V.up*.14f,pair,.14f);
                    Look(ePos,V.Lerp(last,target,u),Mathf.Lerp(lastLens,31f,u));
                },"MC_Off17");
                curEye=approachEye;
                last=V.Lerp(Head(dara)-V.up*.14f,pair,.14f);lastLens=31f;

                yield return Talk("MC_Off18",dara,2.2f,29f);

                // Opharn quickly walks away, reaching for his phone to call his aunt
                V exitEye=new V(-2.38f,eye.y,4.45f);
                V exitDir=(exitEye-curEye).normalized;
                V exitRight=V.Cross(V.up,exitDir).normalized;
                V startDir=(last-curEye).normalized;
                float walkStep=0.18f;
                yield return Shot("09_WalkAwayPhone",1.85f,t=>{
                    float u=Ease(t);
                    float bob=Mathf.Abs(Mathf.Sin(u*Mathf.PI*4f))*0.026f;
                    float sway=Mathf.Sin(u*Mathf.PI*4f)*0.014f;
                    V moveEye=V.Lerp(curEye,exitEye,u)+V.up*bob+exitRight*sway;
                    V aimDir=V.Slerp(startDir,(exitDir+V.down*.18f).normalized,Ease(Mathf.Clamp01(t*1.55f)));
                    face.position=moveEye;
                    if(!review && t*1.85f>=walkStep)
                    {
                        walkStep+=0.38f;
                        if(steps&&shoes[0,0])steps.PlayOneShot(shoes[0,Random.Range(0,3)],.34f);
                    }
                    fade=Ease((t-.52f)/.48f);
                    Look(moveEye,moveEye+aimDir*2.5f,Mathf.Lerp(29f,24f,u));
                });
            }
            stirring=false;
            story.ClearCinematicSubtitle();
            skip=false;
            Destroy(face.gameObject);
        }

        IEnumerator AskManager()
        {
            allowGlance=true;
            var leader=cast.TeamLeader;
            Show(office,true);
            Show(leader.transform,true);
            ApplyZonePerformance(PerfZone.Office);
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
                    float emphasis=id=="MC_Mgr1"?Ease(t):id=="MC_Mgr4"?1-Ease(t):1;
                    Look(eye+V.right*(.1f*emphasis),Head(leader)-V.up*.19f,33+4*emphasis);
                },id);
            }
            story.ClearCinematicSubtitle();
            skip=false;
            Show(leader.transform,false);Show(office,false);
        }
    }
}
