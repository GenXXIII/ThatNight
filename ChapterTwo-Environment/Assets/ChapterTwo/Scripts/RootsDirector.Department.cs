using System.Collections;
using UnityEngine;
using V = UnityEngine.Vector3;
using Mode = ThatNight.ChapterTwo.Ch2AnimMode;
using Mood = ThatNight.ChapterTwo.Ch2Emotion;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        string taskHint;
        bool typing;
        float typingBeat;
        static readonly V CupSpot = new(5.45f, 0f, 2.24f);
        V DeskPoint(float x, float y, float z) => screen.parent.TransformPoint(x, y, z);

        void Afternoon(bool exterior = false)
        {
            SetDay(exterior ? .76f : .64f);
            if (sun) sun.transform.rotation = Quaternion.Euler(24f, -48f, 0f);
            RenderSettings.fogDensity = exterior ? .0095f : .0030f;
            cam.SetGrade(exterior ? .13f : .19f, exterior ? .12f : -.09f, exterior ? .95f : .89f);
        }

        IEnumerator MissingCousin()
        {
            Show(road, false); Show(office, false);
            CaptureFamilyPrint();
            Show(yard, false); Show(office, true);
            office.position = V.zero;
            FitHeadquarters();
            ApplyZonePerformance(PerfZone.Office);
            Afternoon(exterior: true);
            cast.SetHeldProps(false, false, false);
            Place(cast.SecurityGuard, new V(-3.8f, -.63f, -27.4f), 156f, Mode.IdleOffice);
            Show(cast.TeamLeader.transform, false);
            Place(man, DeskPoint(0f, 0f, 0f), -90f, Mode.DeskTyping, Mood.Focused);
            man.lookWorldPos = screen.position;
            foreach (var staff in cast.OfficeStaff) Show(staff.transform, false);

            // Keep a clear sight line to both speakers from the end of the counter.
            var dara = cast.Coworker1;
            var mom = cast.Coworker2;
            Place(dara, new V(7.48f, 0f, .94f), 33f, Mode.StandingConverse, Mood.Worried);
            Place(mom, new V(8.22f, 0f, 2.23f), -150f, Mode.StandingConverse, Mood.Uneasy);
            dara.lookTarget = mom.HeadBone; mom.lookTarget = dara.HeadBone;
            Show(man.transform, false);
            Cursor.lockState = CursorLockMode.Locked;
            taskHint = "PHNOM PENH     /     2006";
            sound.PlayOfficeAmbience(.24f);
            surface = Surface.Wood;

            yield return CaseLog();
            if (pendingLoad == null) yield return CoffeeLounge();
            if (pendingLoad == null) yield return CallHome();
            if (pendingLoad == null) yield return AskManager();
            if (pendingLoad == null) yield return HighwayDrive();
            if (openingFilm)
            {
                Debug.Log($"OPENING_END {filmFrame}");
                openingFilm=false;
                Application.Quit();
                yield break;
            }
            if (pendingLoad == null) yield return VillageVisit();
            yield return HillRoad();
        }

        IEnumerator CaseLog()
        {
            allowGlance = true;
            const string header = "CO-MANAGER     /     06-118\n________________________\n\nWitness notes      filed\nSite plan          filed\n\n";
            const string note = "Case summary       filed\nStatus             complete";
            report.text = header + "_";
            Show(man.transform, false);

            // Two employees crossing the forecourt give the building scale before the cut inside.
            V a = new(6.64f,-.615f,-25.36f), b = new(7.58f,-.615f,-25.82f);
            V walk = new(3.46f,0,4.78f);
            if (cast.OfficeStaff.Count >= 2)
            {
                for(int i=0;i<2;i++)
                {
                    var actor=cast.OfficeStaff[i];
                    Show(actor.transform,true);
                    Place(actor,i==0?a:b,36f,Mode.WalkNatural,Mood.Focused);
                    actor.PrimeWalk(i==0?.17f:.62f);
                }
                cast.SecurityGuard.lookTarget=cast.OfficeStaff[0].HeadBone;
            }
            void Arrivals(float t)
            {
                if(cast.OfficeStaff.Count<2)return;
                cast.OfficeStaff[0].transform.position=a+walk*t;
                cast.OfficeStaff[1].transform.position=b+walk*(t*.965f);
            }
            // Walk in behind the afternoon shift, looking up from the entrance to the facade.
            allowGlance=true;
            void Arrival(float t)
            {
                Arrivals(t);
                V eye=new V(4.56f,.99f,-28.42f)+new V(3.92f,0,5.12f)*t;
                eye+=new V(.018f*Mathf.Sin(t*29),.014f*Mathf.Sin(t*58),0);
                V target=V.Lerp(new V(5.5f,5.3f,-15.8f),a+walk*t+new V(.49f,1.39f,.14f),Ramp(t,.12f,.73f));
                Look(eye,target,20);
                fade=1-Ramp(t,0,.13f)+Ramp(t,.91f,1);
            }
            yield return Shot("00_InvestigationBuilding",3.45f,t=>Arrival(.61f*t));
            taskHint=null;
            yield return Shot("00B_Arrivals",2.25f,t=>Arrival(.61f+.39f*t));
            cast.SecurityGuard.lookTarget=null;
            foreach (var staff in cast.OfficeStaff) Show(staff.transform, false);
            Afternoon(exterior: false);

            V seated=DeskPoint(.004f,1.22f,.015f);
            V keys=DeskPoint(.024f,.913f,.53f);
            V photo=frame.position;
            fade=0;
            yield return Shot("01_FamilyPrint",4.2f,t=>{
                float settle=Ramp(t,.41f,1);
                fade=1-Ramp(t,0,.15f);
                V eye=V.Lerp(DeskPoint(.085f,1.18f,.095f),seated,settle);
                Look(eye,V.Lerp(photo,keys,settle),Mathf.Lerp(28,22,settle));
                grade.focusRange=.42f;
                grade.bokehStrength=.68f;
            },null,.22f);

            allowGlance=true;
            fade=0;
            typing=!skip;
            Cursor.lockState=CursorLockMode.Locked;
            float progress = 0f;
            int chars = 0, lastReportChars = -1;
            bool caret = false;
            while (!skip && chars < note.Length)
            {
                taskHint = TypeHeld ? null : "Hold E or left mouse to finish the report";
                if (TypeHeld && typeRaise > .8f)
                {
                    progress += Time.deltaTime * (review ? 25f : 10f + 2.4f*Mathf.Sin(Time.time*4.7f));
                    typingBeat = progress;
                }
                int nextChars = Mathf.Min(note.Length, (int)progress);
                if (nextChars > chars)
                {
                    if (!review) PlayKeyTap(nextChars >= note.Length);
                    chars = nextChars;
                }
                bool blink = Time.time % 1f < .52f;
                if (chars != lastReportChars || blink != caret)
                {
                    lastReportChars = chars; caret = blink;
                    report.text = header + note.Substring(0, chars) + (blink ? "_" : "");
                }
                Look(seated, keys, 22f);
                yield return null;
            }
            if (review) { yield return new WaitForEndOfFrame(); cam.CaptureFrameNow("01B_Keyboard", true); }
            typing = false; taskHint = null;
            report.text = header + note;

            V finish=DeskPoint(.024f,.969f,.62f);
            yield return Shot("02_CaseLog",2.5f,t=>
                Look(seated,V.Lerp(keys,finish,Ramp(t,.14f,.72f)),22f), "MC_Desk");

            allowGlance=true;
            V standing=new(-7.72f,ChapterTwoFirstPersonController.EyeHeight,-1.79f);
            V lookOffice=new(-6.3f,1.48f,-4.27f);
            var chair=screen.parent.Find("Executive chair");
            var chairOrigin=chair?chair.position:V.zero;
            yield return Shot("03_Stand",2.14f,t=>{
                float push=Ramp(t,0,.41f), rise=Ramp(t,.23f,.76f), pivot=Ramp(t,.32f,1);
                if(chair)chair.position=chairOrigin+V.right*(push*.37f);
                V p=seated+V.right*(.37f*push)+V.down*(.058f*Mathf.Sin(Mathf.PI*push));
                p.y=Mathf.Lerp(p.y,standing.y,rise);
                p=V.Lerp(p,standing,pivot);
                V dir=V.Slerp((finish-seated).normalized,(lookOffice-standing).normalized,Ramp(t,.14f,.94f));
                Look(p,p+dir*2f,22f-pivot);
            });
            if(!skip)yield return CrossOffice(standing,lookOffice);
            skip=false;
        }

        bool TypeHeld => review || openingFilm || Input.GetKey(KeyCode.E) || Input.GetMouseButton(0);
        float spoonWeight;

        IEnumerator CoffeeLounge()
        {
            allowGlance = true;
            var dara = cast.Coworker1;
            var mom = cast.Coworker2;
            dara.emotion = Mood.Neutral;
            mom.emotion = Mood.Neutral;

            V eye = CupSpot + V.up * ChapterTwoFirstPersonController.EyeHeight;
            V cup = coffeeMug.position + V.up * .12f;
            V pair = V.Lerp(Head(dara), Head(mom), .48f) - V.up * .12f;
            var spoon = coffeeMug.Find("Spoon");
            var face = Target("Opharn at indoor coffee bar", eye);

            // The hand stays anchored to the cup as the player listens.
            stirring = true;
            float stirPhase = 0f;
            V closeEye = eye + V.forward * .085f + V.down * .095f;
            void UpdateStir(float speed, float weight)
            {
                stirPhase += Time.deltaTime * speed;
                spoonWeight = weight;
                var radial = new V(Mathf.Cos(stirPhase), 0f, Mathf.Sin(stirPhase));
                spoon.position = coffeeMug.position + V.up * .146f + radial * .019f;
                spoon.rotation = Quaternion.FromToRotation(V.up, V.up + radial * .24f);
            }

            yield return Shot("05_Spoon", 2.2f, t => {
                fade = 0;
                UpdateStir(4.4f, Ramp(t, .06f, .32f));
                V ePos = V.Lerp(eye, closeEye, Ramp(t, 0f, .28f));
                Look(ePos, cup, 24f);
            }, null, .55f);
            fade = 0f;

            yield return Shot("MC_Off01",2.4f,t=>{
                UpdateStir(4.3f,1);
                Look(closeEye,cup+V.up*(.028f*Ease(t)),24);
            },"MC_Off01");
            V freezeLook=cup+V.up*.038f;
            V previous=cup+V.up*.028f;
            for(int n=2;n<=9 && !skip;n++)
            {
                string id=$"MC_Off{n:00}";
                if(n==3)dara.emotion=Mood.Worried;
                if(n==4)mom.emotion=Mood.Uneasy;
                if(n==6)mom.emotion=Mood.Worried;
                if(n==7)dara.emotion=Mood.Uneasy;
                V focus=n==3||n==6||n==8 ? new V(5.87f,1.39f,3.71f) : n==9?freezeLook:cup+V.up*.035f;
                yield return Shot(id,2.4f,t=>{
                    float pause=n==6 ? Ramp(t,.26f,.46f)*(1-Ramp(t,.65f,.91f)):0;
                    UpdateStir((4.5f-.31f*n)*(1-.89f*pause),1);
                    V aim=V.Lerp(previous,focus,Ramp(t,.07f,.55f));
                    // Listen across the counter, then let the cup draw the gaze back.
                    float listen=n==6?Ramp(t,.24f,.38f)*(1-Ramp(t,.75f,.91f)):0;
                    V sight=V.Slerp((aim-closeEye).normalized,(pair-closeEye).normalized,listen*.92f);
                    Look(closeEye,closeEye+sight*Mathf.Lerp(V.Distance(closeEye,aim),V.Distance(closeEye,pair),listen),24);

                },id);
                previous=focus;
            }
            // MC_Off10 ("In Svay Chrum.") — Opharn's stirring slows to a complete freeze!

            yield return Shot("MC_Off10", 2.0f, t => {
                float slow = Mathf.Lerp(1.2f, 0f, Ramp(t, .15f, .65f));
                UpdateStir(slow, 1f);
                Look(closeEye, V.Lerp(freezeLook, cup, Ease(t)), Mathf.Lerp(24f, 25f, Ease(t)));
            }, "MC_Off10");

            if (!skip)
            {
                // Part 2: Right after hearing "Svay Chrum", Opharn releases his spoon and glances sharply over to the 2 workers!
                sound.PlayMysteryScore(.14f);
                V glanceFromDir = (cup - closeEye).normalized;
                yield return Shot("06_Overheard", 1.15f, t => {
                    float u = Ramp(t,.22f,.96f);
                    spoonWeight = 1f - Ramp(t, 0f, .27f);
                    V ePos = V.Lerp(closeEye, eye, u);
                    Look(ePos, ePos + V.Slerp(glanceFromDir, (pair - ePos).normalized, u), Mathf.Lerp(25f, 26f, u));
                }, null, .80f);
                stirring = false;
                spoonWeight = 0f;

                V last = pair;
                float lastLens = 26f;
                V curEye = eye;

                IEnumerator Talk(string id, ChapterTwoHumanAnimator who, float seconds, float lensOverride = 0f, bool turnToOpharn = false)
                {
                    float lens = Mathf.Min(30f, lensOverride > 0f ? lensOverride : 28f);
                    V next = V.Lerp(Head(who) - V.up * .14f, pair, .16f);
                    yield return Shot(id, seconds, t => {
                        if (turnToOpharn)
                        {
                            if(t>.07f)mom.lookTarget=face;
                            if(t>.16f)dara.lookTarget=face;
                            mom.transform.rotation=Quaternion.Euler(0,Mathf.LerpAngle(-150,-100,Ramp(t,.13f,.54f)),0);
                            dara.transform.rotation=Quaternion.Euler(0,Mathf.LerpAngle(33,-48,Ramp(t,.21f,.68f)),0);
                        }
                        if(id=="MC_Off14")dara.lookTarget=t<.71f?mom.HeadBone:face;
                        if(id=="MC_Off16")mom.lookTarget=t>.64f?dara.HeadBone:face;
                        if(id=="MC_Off18")mom.lookTarget=face;
                        float turn = Ramp(t, 0f, .34f);
                        next = V.Lerp(Head(who) - V.up * .14f, pair, .16f);
                        Look(curEye, V.Lerp(last, next, turn), Mathf.Lerp(lastLens, lens, turn));
                    }, id);
                    last = next; lastLens = lens;
                }

                // Steps over to both coworkers inside the coffee lounge and asks them for details!
                V approachEye = new V(6.21f, eye.y, 1.68f);
                V rightDir = V.Cross(V.up, (pair - eye).normalized).normalized;
                float nextStep = 0.22f;
                yield return Shot("07B_ApproachCoworkers", 1.15f, t => {
                    float u = Ease(t);
                    float bob = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f)) * 0.022f;
                    float sway = Mathf.Sin(u * Mathf.PI * 2f) * 0.010f;
                    curEye = V.Lerp(eye, approachEye, u) + V.up * bob + rightDir * sway;
                    face.position = curEye;
                    if (!review && t * 1.15f >= nextStep)
                    {
                        nextStep += 0.52f;
                        if (steps && shoes[(int)Surface.Wood, 0]) steps.PlayOneShot(shoes[(int)Surface.Wood, Random.Range(0, 4)], .32f);
                    }
                    Look(curEye, V.Lerp(last, pair, u), Mathf.Lerp(lastLens, 28f, u));
                });
                curEye = approachEye; face.position = curEye; last = pair; lastLens = 28f;

                yield return Talk("MC_Off11", mom, 3.2f, 33f, turnToOpharn: true);
                mom.emotion = Mood.Curious;
                yield return Talk("MC_Off12", mom, 2.3f, 34f);
                yield return Talk("MC_Off13", mom, 2.4f, 35f);
                mom.emotion = Mood.Uneasy;
                yield return Talk("MC_Off14", mom, 2.6f, 36f);
                // Keep both the question and the answer in the player's eyeline.
                yield return Talk("MC_Off15",mom,2.3f,32f);
                mom.emotion = Mood.Worried;
                dara.emotion = Mood.Worried;
                yield return Talk("MC_Off16", mom, 3.2f, 38f);

                // Part 3: Shocked, Opharn lowers his head, excuses himself and hurries away to call his aunt
                V shockFwd = V.ProjectOnPlane(last - curEye, V.up).normalized;
                V loweredEye = curEye + V.down * .055f;
                V loweredLook = loweredEye + shockFwd * 1.25f + V.down * .56f;
                dara.emotion = Mood.Shocked;
                mom.emotion = Mood.Worried;
                yield return Shot("08_ShockLowerHead", 1.35f, t => {
                    float u = Ease(t);
                    V ePos = V.Lerp(curEye, loweredEye, u);
                    Look(ePos, V.Lerp(last, loweredLook, u), Mathf.Lerp(lastLens, 34f, u));
                });
                last = loweredLook; lastLens = 34f; curEye = loweredEye;

                dara.emotion = Mood.Worried;
                yield return Shot("MC_Off17", 2.8f, t => {
                    float u = Ramp(t, 0f, .45f);
                    V ePos = V.Lerp(loweredEye, approachEye, u);
                    V target = V.Lerp(Head(dara) - V.up * .14f, pair, .14f);
                    Look(ePos, V.Lerp(last, target, u), Mathf.Lerp(lastLens, 31f, u));
                }, "MC_Off17");
                curEye = approachEye;
                last = V.Lerp(Head(dara) - V.up * .14f, pair, .14f); lastLens = 31f;

                yield return Talk("MC_Off18", dara, 3.0f, 29f);

                // Hurry away across the indoor coffee lounge toward the corridor to call Auntie
                V exitEye = new V(4.25f, eye.y, .25f);
                V exitDir = (exitEye - curEye).normalized;
                V exitRight = V.Cross(V.up, exitDir).normalized;
                V startDir = (last - curEye).normalized;
                float walkStep = 0.56f;
                yield return Shot("09_WalkAwayPhone", 1.85f, t => {
                    float u = Ramp(t,.21f,1);
                    float bob = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 4f)) * 0.026f;
                    float sway = Mathf.Sin(u * Mathf.PI * 4f) * 0.014f;
                    V moveEye = V.Lerp(curEye, exitEye, u) + V.up * bob + exitRight * sway;
                    V aimDir = V.Slerp(startDir, (exitDir + V.down * .16f).normalized, Ramp(t,0,.56f));
                    face.position = moveEye;
                    if (!review && t * 1.85f >= walkStep)
                    {
                        walkStep += 0.38f;
                        if (steps && shoes[(int)Surface.Wood, 0]) steps.PlayOneShot(shoes[(int)Surface.Wood, Random.Range(0, 4)], .34f);
                    }

                    Look(moveEye, moveEye + aimDir * 2.5f, Mathf.Lerp(29f, 24f, u));
                });
            }
            stirring = false;
            spoonWeight = 0f;
            story.ClearCinematicSubtitle();
            skip = false;
            Destroy(face.gameObject);
        }

        IEnumerator AskManager()
        {
            allowGlance=true;
            var leader=cast.TeamLeader;
            Show(leader.transform,true);
            Place(leader,new V(8.55f,0,-9.05f),-90,Mode.SeatedExecutive,Mood.Focused);
            V file=new(7.89f,.80f,-9.06f);
            leader.lookWorldPos=file;
            leader.SnapPoseImmediate();
            V start=new(.02f,1.62f,-9.2f), stop=new(6.44f,1.62f,-9.08f);
            var fill=Practical(new V(7.36f,2.22f,-9.89f),new Color(1,.83f,.65f),.91f,3.2f);
            fill.transform.SetParent(office,true);
            sound.PlayDoorKnock(.28f);
            float step=.31f;
            yield return Shot("26B_DirectorOffice",4.92f,t=>{
                fade=1-Ramp(t,0,.15f);
                float u=t<.8f?t/.9f:1-(1-t)*(1-t)/.36f;
                float d=V.Distance(start,stop)*u;
                float phase=d*Mathf.PI/.71f;
                V eye=V.Lerp(start,stop,u)+new V(0,.015f*Mathf.Sin(phase*2),.016f*Mathf.Cos(phase))*(1-Ramp(t,.81f,1));
                if(t>.23f) leader.lookWorldPos=eye;
                if(d>=step)
                {
                    step+=.71f;
                    var clip=shoes[(int)(eye.x<1.5f?Surface.Tile:Surface.Wood),shoeIndex++%4];
                    if(clip&&!review)steps.PlayOneShot(clip,.42f);
                }
                Look(eye,Head(leader)-V.up*.16f,21+5*Ease(t));
            });
            fade=0;
            foreach(var id in new[]{"MC_Mgr1","MC_Mgr2","MC_Mgr3","MC_Mgr4"})
            {
                leader.emotion=id=="MC_Mgr2"?Mood.Curious:id=="MC_Mgr1"?Mood.Focused:Mood.Worried;
                yield return Shot(id,3.2f,t=>{
                    float down=id=="MC_Mgr3"?Ramp(t,.12f,.31f)*(1-Ramp(t,.44f,.68f)):0;
                    float lean=id=="MC_Mgr4"?Ramp(t,.15f,.65f):0;
                    V eye=stop+new V(.052f*lean,-.034f*down,.018f*Mathf.Sin(Time.time*1.3f));
                    leader.lookWorldPos=id=="MC_Mgr2"&&t>.25f&&t<.53f ? file : eye;
                    Look(eye,V.Lerp(Head(leader)-V.up*.16f,file,.66f*down),26+2*lean);
                    if(id=="MC_Mgr4")fade=Ramp(t,.88f,1);
                },id);
            }
            story.ClearCinematicSubtitle();
            skip=false;
            Destroy(fill.gameObject);
            Show(leader.transform,false);
            Show(office,false);
        }
    }
}
