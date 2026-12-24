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
            Show(road, false); Show(office, false); Show(sedan, false);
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
            taskHint = null;
            sound.PlayOfficeAmbience(.24f);
            surface = Surface.Wood;

            yield return CaseLog();
            if (pendingLoad == null) yield return CoffeeLounge();
            if (pendingLoad == null) yield return CallHome();
            if (pendingLoad == null) yield return AskManager();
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
            SetComputerScreen(true);
            const string header = "PHNOM PENH, 2014\n____________________________\n\n";
            const string note = "THAT NIGHT\nHorror, Mystery, Investigating\nCreated in 2026";
            if (report)
            {
                report.characterSize = .00275f;
                report.text = header + "_";
            }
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
            });
            taskHint=null;
            cast.SecurityGuard.lookTarget=null;
            foreach (var staff in cast.OfficeStaff) Show(staff.transform, false);
            Afternoon(exterior: false);

            V seated=DeskPoint(.004f,1.22f,.015f);
            V keys=DeskPoint(.024f,.913f,.53f);
            V screenCenter=DeskPoint(0f,.99f,.62f);
            V roomView=DeskPoint(-.18f,1.28f,3.15f);
            // Give the office POV calm settling time to read the room and screen intro before typing begins.
            yield return Shot("01_DeskPOV",5.2f,t=>{
                fade=1-Ramp(t,0,.18f);
                V eye=V.Lerp(DeskPoint(.022f,1.275f,-.042f),seated,Ramp(t,0,.62f));
                V toScreen=V.Lerp(roomView,screenCenter,Ramp(t,.18f,.58f));
                V gaze=V.Lerp(toScreen,keys,Ramp(t,.68f,.96f));
                Look(eye,gaze,Mathf.Lerp(21f,22.5f,Ramp(t,.18f,.72f)));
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

            // Play the two coworkers' overheard conversation at a calm, natural pace while Opharn
            // brews his coffee, avoiding both long silent pouring gaps and rushed rapid-fire chatter.
            bool overhearDone = false;
            int overhearLine = 0;
            IEnumerator OverhearCoworkers()
            {
                float initialWait = review ? 0.10f : 1.65f;
                for (float w = 0f; w < initialWait && !skip; w += Time.deltaTime) yield return null;
                for (int n = 1; n <= 9 && !skip; n++)
                {
                    overhearLine = n;
                    string id = $"MC_Off{n:00}";
                    if (n == 4) { dara.emotion = Mood.Worried; mom.emotion = Mood.Uneasy; }
                    if (n == 6) mom.emotion = Mood.Worried;
                    if (n == 7) dara.emotion = Mood.Uneasy;
                    if (lines.TryGetValue(id, out var l))
                    {
                        var role = (ChapterTwoSpeaker)System.Enum.Parse(typeof(ChapterTwoSpeaker), l.speaker);
                        string who = role == ChapterTwoSpeaker.Coworker1 ? "Dara" : "Srey Mom";
                        story.SetCinematicSubtitle(role, who, l.english, l.id);
                        float dur = story.GetVoiceDuration(l.id);
                        if (dur < 0.1f) dur = story.GetReadableDuration(l.english, l.id);
                        float hold = Mathf.Max(dur + 0.25f, 1.95f) * (review ? 0.23f : 1f);
                        for (float elapsedLine = 0f; elapsedLine < hold && !skip; elapsedLine += Time.deltaTime)
                            yield return null;
                        story.ClearCinematicSubtitle();
                        float pause = review ? 0.08f : 0.75f;
                        for (float gap = 0f; gap < pause && !skip; gap += Time.deltaTime)
                            yield return null;
                    }
                }
                overhearDone = true;
            }

            var talkRoutine = StartCoroutine(OverhearCoworkers());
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

            V freezeLook=cup+V.up*.038f;
            float stirElapsed = 0f;
            while (!skip && !overhearDone)
            {
                stirElapsed += Time.deltaTime;
                float slowDown = overhearLine >= 7 ? 2.1f : 3.2f;
                UpdateStir(slowDown, 1f);
                Look(closeEye, V.Lerp(cup, freezeLook, Ramp(stirElapsed, 0f, 3.2f)), 24f);
                yield return null;
            }
            if (talkRoutine != null) StopCoroutine(talkRoutine);
            story.ClearCinematicSubtitle();

            // MC_Off10 ("In Svay Chrum.") — Opharn's stirring slows to a complete freeze!
            yield return Shot("MC_Off10", 2.20f, t => {
                float slow = Mathf.Lerp(1.2f, 0f, Ramp(t, .15f, .65f));
                UpdateStir(slow, 1f);
                Look(closeEye, V.Lerp(freezeLook, cup, Ease(t)), Mathf.Lerp(24f, 25f, Ease(t)));
            }, "MC_Off10", continuous: true, postBreath: .75f);

            if (!skip)
            {
                // Turn first, then straighten up after releasing the spoon.
                sound.PlayMysteryScore(.14f);
                V glanceFromDir = (cup - closeEye).normalized;
                yield return Shot("06_Overheard", 2.15f, t => {
                    float u = Ramp(t,.06f,.94f);
                    spoonWeight = 1f - Ramp(t, 0f, .32f);
                    V ePos = V.Lerp(closeEye, eye, Ramp(t,.19f,1));
                    Look(ePos, ePos + V.Slerp(glanceFromDir, (pair - ePos).normalized, u), Mathf.Lerp(25f, 26f, u));
                }, null, .80f, continuous: true);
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
                    }, id, continuous: true, postBreath: .75f);
                    last = next; lastLens = lens;
                }

                // Steps over calmly to both coworkers inside the coffee lounge and asks them for details.
                V approachEye = new V(6.21f, eye.y, 1.68f);
                V rightDir = V.Cross(V.up, (pair - eye).normalized).normalized;
                float nextStep = 0.22f;
                yield return Shot("07B_ApproachCoworkers", 1.20f, t => {
                    float u = Ease(t);
                    float bob = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f)) * 0.022f;
                    float sway = Mathf.Sin(u * Mathf.PI * 2f) * 0.010f;
                    curEye = V.Lerp(eye, approachEye, u) + V.up * bob + rightDir * sway;
                    face.position = curEye;
                    if (!review && t * 1.20f >= nextStep)
                    {
                        nextStep += 0.52f;
                        if (steps && shoes[(int)Surface.Wood, 0]) steps.PlayOneShot(shoes[(int)Surface.Wood, Random.Range(0, 4)], .32f);
                    }
                    Look(curEye, V.Lerp(last, pair, u), Mathf.Lerp(lastLens, 28f, u));
                }, continuous: true);
                curEye = approachEye; face.position = curEye; last = pair; lastLens = 28f;

                yield return Talk("MC_Off11", mom, 3.0f, 33f, turnToOpharn: true);
                mom.emotion = Mood.Curious;
                yield return Talk("MC_Off12", mom, 2.3f, 34f);
                yield return Talk("MC_Off13", mom, 2.4f, 35f);
                mom.emotion = Mood.Uneasy;
                yield return Talk("MC_Off14", mom, 2.6f, 36f);
                // Keep both the question and the answer in the player's eyeline.
                yield return Talk("MC_Off15", mom, 2.3f, 32f);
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
                }, continuous: true);
                last = loweredLook; lastLens = 34f; curEye = loweredEye;

                dara.emotion = Mood.Worried;
                yield return Shot("MC_Off17", 2.8f, t => {
                    float u = Ramp(t, 0f, .45f);
                    V ePos = V.Lerp(loweredEye, approachEye, u);
                    V target = V.Lerp(Head(dara) - V.up * .14f, pair, .14f);
                    Look(ePos, V.Lerp(last, target, u), Mathf.Lerp(lastLens, 31f, u));
                }, "MC_Off17", continuous: true, postBreath: .75f);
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

        IEnumerator AskManager()
        {
            allowGlance = true;
            var leader = cast.TeamLeader;
            Show(leader.transform, true);
            Place(leader, new V(8.55f, 0f, -9.05f), -90f, Mode.SeatedExecutive, Mood.Focused);
            V file = new(7.89f, .80f, -9.06f);
            leader.lookWorldPos = file;
            leader.SnapPoseImmediate();

            V start = new(.02f, 1.62f, -9.2f), stop = new(6.44f, 1.62f, -9.08f);
            var fill = Practical(new V(7.36f, 2.22f, -9.89f), new Color(1f, .83f, .65f), .91f, 3.2f);
            fill.transform.SetParent(office, true);
            sound.PlayDoorKnock(.28f);
            float step = .31f;
            yield return Shot("26B_DirectorOffice", 4.92f, t => {
                fade = 1f - Ramp(t, 0f, .15f);
                float u = t < .8f ? t / .9f : 1f - (1f - t) * (1f - t) / .36f;
                float d = V.Distance(start, stop) * u;
                float phase = d * Mathf.PI / .71f;
                V eye = V.Lerp(start, stop, u) + new V(0f, .015f * Mathf.Sin(phase * 2f), .016f * Mathf.Cos(phase)) * (1f - Ramp(t, .81f, 1f));
                if (t > .23f) leader.lookWorldPos = eye;
                if (d >= step)
                {
                    step += .71f;
                    var clip = shoes[(int)(eye.x < 1.5f ? Surface.Tile : Surface.Wood), shoeIndex++ % 4];
                    if (clip && !review) steps.PlayOneShot(clip, .42f);
                }
                Look(eye, Head(leader) - V.up * .16f, 21f + 5f * Ease(t));
            });
            fade = 0f;
            foreach (var id in new[] { "MC_Mgr1", "MC_Mgr2", "MC_Mgr3", "MC_Mgr4" })
            {
                leader.emotion = id == "MC_Mgr2" ? Mood.Curious : id == "MC_Mgr1" ? Mood.Focused : Mood.Worried;
                yield return Shot(id, 3.2f, t => {
                    float down = id == "MC_Mgr3" ? Ramp(t, .12f, .31f) * (1f - Ramp(t, .44f, .68f)) : 0f;
                    float lean = id == "MC_Mgr4" ? Ramp(t, .15f, .65f) : 0f;
                    V eye = stop + new V(.052f * lean, -.034f * down, .018f * Mathf.Sin(Time.time * 1.3f));
                    leader.lookWorldPos = id == "MC_Mgr2" && t > .25f && t < .53f ? file : eye;
                    Look(eye, V.Lerp(Head(leader) - V.up * .16f, file, .66f * down), 26f + 2f * lean);
                    if (id == "MC_Mgr4") fade = Ramp(t, .88f, 1f);
                }, id, continuous: true);
            }
            story.ClearCinematicSubtitle();
            skip = false;
            Destroy(fill.gameObject);
            Show(leader.transform, false);
            Show(office, false);
        }
    }
}
