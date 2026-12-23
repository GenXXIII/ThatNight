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
            if (pendingLoad == null) yield return HighwayDrive();
            if (pendingLoad == null) yield return VillageVisit();
            if (openingFilm)
            {
                Debug.Log($"OPENING_END {filmFrame}");
                openingFilm=false;
                Application.Quit();
                yield break;
            }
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
            V a = new(5.34f,-.615f,-27.31f), b = new(6.28f,-.615f,-27.77f);
            V walk = new(4.76f,0,6.73f);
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
            // One uninterrupted push across the forecourt.
            allowGlance=false;
            yield return Shot("00_InvestigationBuilding",8.5f,t=>{
                Arrivals(t);
                V eye=V.Lerp(new V(-3.4f,3.4f,-46f),new V(.9f,2.45f,-41.5f),t);
                Look(eye,V.Lerp(new V(-.3f,5.8f,-15),new V(2,5.2f,-15),Ease(t)),20);
                fade=1-Ramp(t,0,.12f)+Ramp(t,.94f,1);
                if(t>.68f)taskHint=null;
            });
            taskHint=null;
            cast.SecurityGuard.lookTarget=null;
            foreach (var staff in cast.OfficeStaff) Show(staff.transform, false);
            Afternoon(exterior: false);

            V seated=DeskPoint(.004f,1.22f,.015f);
            V keys=DeskPoint(.024f,.913f,.53f);
            // Keep the seated eyeline through the cut, the report and the last keystroke.
            yield return Shot("01_DeskPOV",2.2f,t=>{
                fade=1-Ramp(t,0,.25f);
                V eye=V.Lerp(DeskPoint(.012f,1.265f,-.024f),seated,Ease(t));
                Look(eye,V.Lerp(DeskPoint(0,1.29f,3.1f),keys,Ramp(t,.18f,1)),22);
            });
            allowGlance=true;
            fade=0;
            typing=!skip;
            Cursor.lockState=CursorLockMode.Locked;
            typingBeat=0;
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

            yield return BlackTransition(2f);
        }

        IEnumerator BlackTransition(float seconds)
        {
            allowGlance=false;
            taskHint=null;
            for(float t=0;!skip && t<.42f;t+=Time.deltaTime)
            {
                fade=Ease(t/.42f);
                yield return null;
            }
            fade=1;
            for(float t=0;!skip && t<seconds;t+=Time.deltaTime)yield return null;
            skip=false;
        }

        bool TypeHeld => review || openingFilm || Input.GetKey(KeyCode.E) || Input.GetMouseButton(0);
        float spoonWeight;

        IEnumerator CoffeeLounge()
        {
            var dara = cast.Coworker1;
            var mom = cast.Coworker2;
            dara.emotion = Mood.Neutral;
            mom.emotion = Mood.Neutral;

            V eye = CupSpot + V.up * ChapterTwoFirstPersonController.EyeHeight;
            V cup = coffeeMug.position + V.up * .12f;
            V pair = V.Lerp(Head(dara), Head(mom), .48f) - V.up * .12f;
            var spoon = coffeeMug.Find("Spoon");
            var face = Target("Opharn at indoor coffee bar", eye);

            V closeEye = eye + V.forward * .085f + V.down * .095f;
            allowGlance=false;
            yield return BrewCoffee(closeEye,spoon);
            allowGlance=true;
            stirring = true;
            float stirPhase = 0f;
            void UpdateStir(float speed, float weight)
            {
                stirPhase += Time.deltaTime * speed;
                spoonWeight = weight;
                var radial = new V(Mathf.Cos(stirPhase), 0f, Mathf.Sin(stirPhase));
                spoon.position = coffeeMug.position + V.up * .159f + radial * .019f;
                spoon.rotation = Quaternion.FromToRotation(V.up, V.up + radial * .24f);
            }

            dara.emotion=Mood.Worried;
            V freezeLook=cup+V.up*.038f;
            V previous=cup;
            for(int n=4;n<=9 && !skip;n++)
            {
                string id=$"MC_Off{n:00}";
                if(n==4)mom.emotion=Mood.Uneasy;
                if(n==6)mom.emotion=Mood.Worried;
                if(n==7)dara.emotion=Mood.Uneasy;
                V focus=n==6||n==8 ? new V(5.87f,1.39f,3.71f) : n==9?freezeLook:cup+V.up*.035f;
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

            }
            stirring = false;
            spoonWeight = 0f;
            story.ClearCinematicSubtitle();
            Destroy(face.gameObject);
            yield return BlackTransition(1f);
        }
    }
}
