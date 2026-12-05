using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// ACT V — BRIDAL BEDROOM CONVERSATION &amp; MOTHER'S VISIT:
    /// 1. Inside Bedroom 1 (Bridal Suite):
    ///      - Groom sits on the edge of the handcrafted Cambodian bridal canopy bed.
    ///      - Bride sits at her glowing makeup / dressing table turning warmly toward him.
    ///      - ~1 minute of heartfelt, intimate wedding-night conversation across 4 cinematic angles.
    /// 2. Mother walks through the open bedroom door, talks warmly with both of them,
    ///    and tells them to change into comfortable clothes and come dance with the guests.
    /// 3. Both Bride and Groom reply "I will", and Mother walks back out of the bedroom.
    /// 4. Bride and Groom share a warm smile and genuine soft laugh together before Act VI.
    /// </summary>
    public sealed class BridalRoomConversationSection
    {
        // Verified exact Bedroom 1 - bridal suite coordinates (floor y = 23.70, ceiling y = 27.00)
        static readonly Vector3 GroomBedSeatPos  = new(-8.02f, 23.86f, 24.30f); // Exact east edge of bridal canopy bed mattress (y=24.38)
        static readonly Vector3 BrideVanityPos   = new(-4.53f, 23.70f, 23.80f); // Exact Bridal Dressing Chair position
        static readonly Vector3 MirrorLookPoint  = new(-3.90f, 24.82f, 24.00f); // Vanity mirror center
        static readonly Vector3 DoorThresholdPos = new(-6.62f, 23.70f, 21.30f); // Open bridal bedroom doorway

        static readonly Vector3[] MotherEnterPath =
        {
            new(-5.85f, 23.70f, 19.65f), // Living room approach
            new(-6.62f, 23.70f, 21.25f), // Through open bridal bedroom door
            new(-6.35f, 23.70f, 22.45f), // Stepping warmly into bedroom
            new(-6.14f, 23.70f, 23.12f), // Standing right between Groom (left) & Bride (right)
        };

        static readonly Vector3[] MotherExitPath =
        {
            new(-6.14f, 23.70f, 23.12f),
            new(-6.38f, 23.70f, 22.35f),
            new(-6.62f, 23.70f, 21.25f),
            new(-5.85f, 23.70f, 19.50f),
        };

        public IEnumerator Play(WeddingCinematicContext ctx)
        {
            var cast = ctx.Cast;
            var props = ctx.Props;
            var cam = ctx.Cam;

            var roomLights = new List<GameObject>(3);
            void AddWarmRoomLight(string name, Vector3 pos, float intensity, float range, Color color)
            {
                var go = new GameObject(name);
                go.transform.position = pos;
                var lt = go.AddComponent<Light>();
                lt.type = LightType.Point;
                lt.color = color;
                lt.intensity = intensity;
                lt.range = range;
                lt.shadows = LightShadows.None;
                props.AllCreated.Add(go);
                roomLights.Add(go);
            }

            HingedOpening bridalDoor = FindBridalBedroomDoor();
            GameObject dressingChairGo = GameObject.Find("Bridal Dressing Chair");
            Quaternion prevChairRot = dressingChairGo ? dressingChairGo.transform.rotation : Quaternion.identity;

            Quaternion groomFaceBride = Quaternion.LookRotation((BrideVanityPos - GroomBedSeatPos).normalized);
            Quaternion brideSeatRot   = Quaternion.Euler(0f, -46f, 0f); // Turned warmly toward Groom while seated right at glowing makeup table!
            Vector3 groomHeadFallback = GroomBedSeatPos + Vector3.up * 1.18f;
            Vector3 brideHeadFallback = BrideVanityPos  + Vector3.up * 1.15f;

            Vector3 GroomHead() => (cast.Groom && cast.Groom.HeadBone) ? cast.Groom.HeadBone.position : groomHeadFallback;
            Vector3 BrideHead() => (cast.Bride && cast.Bride.HeadBone) ? cast.Bride.HeadBone.position : brideHeadFallback;
            Vector3 MotherHead() => (cast.Mother && cast.Mother.HeadBone) ? cast.Mother.HeadBone.position : new Vector3(-6.14f, 25.18f, 23.12f);

            // =====================================================================
            // STAGE BRIDAL SUITE IN PURE BLACK
            // =====================================================================
            yield return ctx.BlackBeat(0.35f, () =>
            {
                ctx.HideBanner();
                ctx.ClearSubtitle();
                ctx.Light.ApplyEveningReception();

                AddWarmRoomLight("BridalRoomBedWarmKey",    new Vector3(-6.90f, 25.75f, 24.30f), 1.35f, 7.5f, new Color(1.0f, 0.80f, 0.52f));
                AddWarmRoomLight("BridalRoomVanityWarmKey", new Vector3(-4.55f, 25.35f, 23.85f), 1.45f, 6.5f, new Color(1.0f, 0.84f, 0.58f));
                AddWarmRoomLight("BridalRoomDoorFill",      new Vector3(-6.20f, 25.70f, 21.80f), 1.05f, 7.5f, new Color(1.0f, 0.78f, 0.48f));

                // Rotate Bridal Dressing Chair smoothly to match Bride's seating angle so chair slats stay cleanly BEHIND her back!
                if (dressingChairGo)
                    dressingChairGo.transform.rotation = brideSeatRot;

                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                cast.CleanupProcessionOnlyCast();
                foreach (var g in cast.CoreGuests)
                    if (g) g.gameObject.SetActive(false);

                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.enableFootIK = false;
                    cast.Groom.mode = KhmerAnimMode.SeatedConverse;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.transform.SetPositionAndRotation(GroomBedSeatPos, groomFaceBride);
                    cast.Groom.lookWorldPos = brideHeadFallback;
                }
                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.enableFootIK = false;
                    cast.Bride.mode = KhmerAnimMode.SeatedConverse;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.transform.SetPositionAndRotation(BrideVanityPos, brideSeatRot);
                    cast.Bride.lookWorldPos = groomHeadFallback;
                }
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(false);
                    cast.Mother.enableFootIK = true;
                    cast.Mother.dignifiedGait = true;
                    cast.Mother.transform.SetPositionAndRotation(MotherEnterPath[0], Quaternion.LookRotation((MotherEnterPath[1] - MotherEnterPath[0]).normalized));
                }
                if (bridalDoor && bridalDoor.isOpen)
                    bridalDoor.Close();
            });

            // =====================================================================
            // SHOT 26 — BEDROOM 2-SHOT WIDE (BOTH GROOM ON BED & BRIDE AT MAKEUP TABLE FULLY FRAMED!) [14.5s]
            // =====================================================================
            var s26Cues = new[]
            {
                new CinematicCue(0.06f, DialogueSpeaker.Groom, "Vanna",  "Finally, a quiet minute to breathe... My feet feel like we walked ten kilometers today.", "S26_Groom_01"),
                new CinematicCue(0.36f, DialogueSpeaker.Bride, "Bopha",  "Haha, you're the one who stood smiling at the archway for two hours without sitting down.", "S26_Bride_02"),
                new CinematicCue(0.68f, DialogueSpeaker.Groom, "Vanna",  "How could I sit down when I was waiting to see you come down those stairs?", "S26_Groom_03"),
            };
            // Verified unobstructed North-side 2-shot framing Bride (left, at vanity) & Groom (right, on canopy bed)!
            Vector3 s26P0 = new(-5.90f, 25.08f, 26.20f);
            Vector3 s26P1 = new(-6.05f, 25.06f, 26.05f);
            Vector3 s26P2 = new(-6.20f, 25.04f, 25.90f);
            Vector3 s26Look = new(-6.26f, 24.75f, 23.85f);

            yield return ctx.RunDialogueShot("S26_Room_CoupleWide", 14.5f, s26Cues, (u, dt) =>
            {
                if (cast.Groom)
                {
                    cast.Groom.mode = KhmerAnimMode.SeatedConverse;
                    cast.Groom.lookWorldPos = BrideHead();
                }
                if (cast.Bride)
                {
                    bool mirrorTouch = (u > 0.16f && u < 0.34f);
                    cast.Bride.mode = mirrorTouch ? KhmerAnimMode.BrideMirrorTouchUp : KhmerAnimMode.SeatedConverse;
                    cast.Bride.lookWorldPos = mirrorTouch ? MirrorLookPoint : GroomHead();
                }
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s26P0, s26P1, s26P2, e);
                cam.SetLensTrack(Mathf.Lerp(20.5f, 22.5f, e), eye, s26Look, focusRange: 4.5f, bokehStrength: 0.18f);
                cam.SetCinemaPose(eye, s26Look, Time.time, swayAmp: 0.004f, rollAmp: 0.07f);
            }, captureAtU: 0.48f, fadeInDur: 0.55f, fadeOutDur: 0f);

            // =====================================================================
            // SHOT 27 — BRIDE AT MAKEUP TABLE: DYNAMIC OTS / RULE-OF-THIRDS PORTRAIT! [14.5s]
            // =====================================================================
            var s27Cues = new[]
            {
                new CinematicCue(0.05f, DialogueSpeaker.Bride, "Bopha",  "My heart was pounding so hard during Sien Doan Taa and Chong Dai...", "S27_Bride_01"),
                new CinematicCue(0.36f, DialogueSpeaker.Bride, "Bopha",  "Did you see Mom's eyes when she tied the red thread around my wrist? She was trying so hard not to cry.", "S27_Bride_02"),
                new CinematicCue(0.72f, DialogueSpeaker.Groom, "Vanna",  "I saw. She loves you more than anything in this world, Bopha.", "S27_Groom_03"),
            };

            yield return ctx.RunDialogueShot("S27_Room_BrideAtVanity", 14.5f, s27Cues, (u, dt) =>
            {
                Vector3 bHead = BrideHead();
                Vector3 gHead = GroomHead();
                if (cast.Bride)
                {
                    bool mirrorTouch = (u > 0.10f && u < 0.28f);
                    cast.Bride.mode = mirrorTouch ? KhmerAnimMode.BrideMirrorTouchUp : KhmerAnimMode.SeatedConverse;
                    cast.Bride.emotion = (u > 0.35f && u < 0.65f) ? KhmerEmotion.Reverent : KhmerEmotion.Joyful;
                    cast.Bride.lookWorldPos = mirrorTouch ? MirrorLookPoint : gHead;
                }
                if (cast.Groom) { cast.Groom.mode = KhmerAnimMode.SeatedConverse; cast.Groom.lookWorldPos = bHead; }
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                // Dynamic Over-the-Shoulder (OTS) glide from Groom's side onto Bride's face + vanity mirror!
                Vector3 otsStart = CinematicCameraRig.ComputeOTSPose(bHead, gHead, sideSign: -1f, backFromListener: -1.45f, sideOffset: 0.92f, heightOffset: 0.02f);
                Vector3 otsEnd   = CinematicCameraRig.ComputeOTSPose(bHead, gHead, sideSign: -1f, backFromListener: -1.68f, sideOffset: 0.72f, heightOffset: 0.00f);
                Vector3 eye = Vector3.Lerp(otsStart, otsEnd, e);
                Vector3 look = CinematicCameraRig.OffsetLookForThirds(bHead + Vector3.down * 0.06f, gHead, leadMeters: 0.16f);
                cam.SetLensTrack(Mathf.Lerp(46f, 54f, e), eye, bHead, focusRange: 1.3f, bokehStrength: 0.46f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            }, captureAtU: 0.48f);

            // =====================================================================
            // SHOT 28 — GROOM ON BRIDAL BED: REVERSE OTS / RULE-OF-THIRDS PORTRAIT! [14.5s]
            // =====================================================================
            var s28Cues = new[]
            {
                new CinematicCue(0.05f, DialogueSpeaker.Groom, "Vanna",  "I promised your mother I would take care of you every single day, no matter what happens.", "S28_Groom_01"),
                new CinematicCue(0.40f, DialogueSpeaker.Bride, "Bopha",  "You're being way too serious right now, Vanna. Look at all this gold — I can barely move my shoulders!", "S28_Bride_02"),
                new CinematicCue(0.74f, DialogueSpeaker.Groom, "Vanna",  "Hey, I didn't complain once about wearing this heavy silk collar in the afternoon sun!", "S28_Groom_03"),
            };

            yield return ctx.RunDialogueShot("S28_Room_GroomOnBed", 14.5f, s28Cues, (u, dt) =>
            {
                Vector3 bHead = BrideHead();
                Vector3 gHead = GroomHead();
                if (cast.Groom) { cast.Groom.mode = KhmerAnimMode.SeatedConverse; cast.Groom.emotion = KhmerEmotion.Joyful; cast.Groom.lookWorldPos = bHead; }
                if (cast.Bride) { cast.Bride.mode = KhmerAnimMode.SeatedConverse; cast.Bride.emotion = KhmerEmotion.Joyful; cast.Bride.lookWorldPos = gHead; }
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                // Clean mirror-matched reverse OTS glide onto Groom's smiling face & gesturing hands!
                Vector3 otsStart = CinematicCameraRig.ComputeOTSPose(gHead, bHead, sideSign: 1f, backFromListener: -1.42f, sideOffset: 0.88f, heightOffset: 0.03f);
                Vector3 otsEnd   = CinematicCameraRig.ComputeOTSPose(gHead, bHead, sideSign: 1f, backFromListener: -1.66f, sideOffset: 0.68f, heightOffset: 0.01f);
                Vector3 eye = Vector3.Lerp(otsStart, otsEnd, e);
                Vector3 look = CinematicCameraRig.OffsetLookForThirds(gHead + Vector3.down * 0.06f, bHead, leadMeters: 0.16f);
                cam.SetLensTrack(Mathf.Lerp(46f, 54f, e), eye, gHead, focusRange: 1.3f, bokehStrength: 0.46f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            }, captureAtU: 0.24f);

            // =====================================================================
            // SHOT 29 — INTIMATE COUPLE 2-SHOT + REAL 3-TAP WOODEN DOOR KNOCK & RACK FOCUS! [14.5s]
            // (Total Bride & Groom private conversation = 58.0 seconds!)
            // =====================================================================
            var s29Cues = new[]
            {
                new CinematicCue(0.05f, DialogueSpeaker.Bride, "Bopha",  "Still... everything felt like a dream today. The whole village came just to bless us.", "S29_Bride_01"),
                new CinematicCue(0.38f, DialogueSpeaker.Groom, "Vanna",  "It isn't a dream anymore, Bopha. You're really my wife now.", "S29_Groom_02"),
                new CinematicCue(0.70f, DialogueSpeaker.Bride, "Bopha",  "Wait — someone's knocking outside the door. That must be Mom!", "S29_Bride_03"),
            };
            Vector3 s29P0 = new(-6.24f, 25.06f, 26.10f);
            Vector3 s29P1 = new(-6.08f, 25.05f, 26.00f);
            Vector3 s29P2 = new(-5.92f, 25.05f, 25.92f);
            Vector3 s29Look = new(-6.26f, 24.78f, 23.85f);
            bool knockTriggered = false;
            bool doorTriggered = false;

            yield return ctx.RunDialogueShot("S29_Room_CoupleHeartToHeart", 14.5f, s29Cues, (u, dt) =>
            {
                if (!knockTriggered && u >= 0.66f)
                {
                    knockTriggered = true;
                    ctx.Audio.PlayFootsteps(0.32f);
                    cam.TriggerImpulse(0.015f, 0.55f, 1.5f);
                }
                if (!doorTriggered && u >= 0.78f)
                {
                    doorTriggered = true;
                    if (bridalDoor && !bridalDoor.isOpen) bridalDoor.Open();
                }
                if (u > 0.67f)
                {
                    if (cast.Bride) { cast.Bride.mode = KhmerAnimMode.SeatedConverse; cast.Bride.lookWorldPos = DoorThresholdPos + Vector3.up * 1.45f; }
                    if (cast.Groom) { cast.Groom.mode = KhmerAnimMode.SeatedConverse; cast.Groom.lookWorldPos = DoorThresholdPos + Vector3.up * 1.45f; }
                }
                else
                {
                    if (cast.Bride) { cast.Bride.mode = KhmerAnimMode.SeatedConverse; cast.Bride.lookWorldPos = GroomHead(); }
                    if (cast.Groom) { cast.Groom.mode = KhmerAnimMode.SeatedConverse; cast.Groom.lookWorldPos = BrideHead(); }
                }
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s29P0, s29P1, s29P2, e);
                float rackToDoor = Mathf.Clamp01((u - 0.68f) / 0.25f);
                Vector3 look = Vector3.Lerp(s29Look, DoorThresholdPos + Vector3.up * 1.32f, rackToDoor * 0.35f);
                cam.SetRackFocus(Mathf.Lerp(20.5f, 22.5f, e), eye, s29Look, DoorThresholdPos + Vector3.up * 1.32f, rackToDoor, focusRange: 3.4f, bokehStrength: 0.22f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            });

            // =====================================================================
            // SHOT 30 — MOTHER WALKS THROUGH OPEN BEDROOM DOOR TO BOTH OF THEM [5.2s]
            // =====================================================================
            if (bridalDoor && !bridalDoor.isOpen) bridalDoor.Open();
            float enterLen = CinematicCameraRig.MeasureSplineLength(MotherEnterPath);
            if (cast.Mother)
            {
                cast.Mother.gameObject.SetActive(true);
                cast.Mother.mode = KhmerAnimMode.WalkNatural;
                cast.Mother.emotion = KhmerEmotion.Joyful;
                // Start right at the doorway threshold so she is immediately visible stepping into the warm room!
                cast.Mother.transform.SetPositionAndRotation(MotherEnterPath[1], Quaternion.LookRotation((MotherEnterPath[2] - MotherEnterPath[1]).normalized));
                cast.Mother.ResetMotionTracking();
            }

            var s30Cues = new[]
            {
                new CinematicCue(0.25f, DialogueSpeaker.Mother, "Mother", "Are you two still hiding in here?", "S30_Mother_01"),
            };
            Vector3 s30P0 = new(-5.95f, 25.12f, 25.55f);
            Vector3 s30P1 = new(-6.08f, 25.10f, 25.35f);
            Vector3 s30P2 = new(-6.18f, 25.08f, 25.15f);

            yield return ctx.RunDialogueShot("S30_Room_MotherEnters", 5.2f, s30Cues, (u, dt) =>
            {
                float walkU = Mathf.Clamp01(u / 0.88f);
                float startDist = Vector3.Distance(MotherEnterPath[0], MotherEnterPath[1]);
                Vector3 mp = CinematicCameraRig.SampleSplineAtDistance(MotherEnterPath, Mathf.Lerp(startDist, enterLen, Mathf.SmoothStep(0f, 1f, walkU)), out Vector3 mFwd);
                mp.y = 23.70f;
                if (cast.Mother)
                {
                    if (walkU < 0.96f)
                    {
                        cast.Mother.mode = KhmerAnimMode.WalkNatural;
                        cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(mFwd));
                    }
                    else
                    {
                        cast.Mother.mode = KhmerAnimMode.IdleWarm;
                        Vector3 midCouple = 0.5f * (GroomBedSeatPos + BrideVanityPos);
                        Vector3 toC = midCouple - mp; toC.y = 0f;
                        cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(toC.normalized));
                    }
                    cast.Mother.lookWorldPos = 0.5f * (GroomHead() + BrideHead());
                }
                if (cast.Bride) cast.Bride.lookWorldPos = MotherHead();
                if (cast.Groom) cast.Groom.lookWorldPos = MotherHead();

                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s30P0, s30P1, s30P2, e);
                Vector3 look = MotherHead() + Vector3.down * 0.10f;
                cam.SetLensTrack(28f, eye, look, focusRange: 3.6f, bokehStrength: 0.22f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            });

            // =====================================================================
            // SHOT 31 — MOTHER FACES BOTH (FRONT-FACING 3-SHOT!), TELLS THEM TO CHANGE
            //           CLOTHES & DANCE -> BOTH REPLY "I WILL" -> MOTHER WALKS OUT [16.5s]
            // =====================================================================
            float exitLen = CinematicCameraRig.MeasureSplineLength(MotherExitPath);
            var s31Cues = new[]
            {
                new CinematicCue(0.03f, DialogueSpeaker.Mother, "Mother", "You both look exhausted in those heavy wedding silks... How are you holding up?", "S31_Mother_01"),
                new CinematicCue(0.22f, DialogueSpeaker.Groom,  "Vanna",  "We're happy, Auntie — just catching our breath for a moment."),
                new CinematicCue(0.38f, DialogueSpeaker.Mother, "Mother", "Good! Go ahead and change into comfortable clothes, then come outside and dance with our guests. Everyone is asking for you!", "S31_Mother_02"),
                new CinematicCue(0.60f, DialogueSpeaker.Bride,  "Bopha",  "I will, Mom! Give us just a few minutes.", "S31_Couple_03"),
                new CinematicCue(0.71f, DialogueSpeaker.Groom,  "Vanna",  "I will too, Auntie — we'll be right out to dance!"),
                new CinematicCue(0.83f, DialogueSpeaker.Mother, "Mother", "Don't take too long — I'll be waiting downstairs with the guests!", "S31_Mother_04"),
            };
            // Positioned on the North side of the room looking South-Southwest so we clearly see MOTHER'S SMILING FACE,
            // Groom on her right, Bride on her left, AND Mother turning to walk cleanly out the open bedroom door!
            Vector3 s31P0 = new(-5.95f, 25.08f, 26.10f);
            Vector3 s31P1 = new(-6.12f, 25.08f, 25.95f);
            Vector3 s31P2 = new(-6.28f, 25.06f, 25.80f);

            yield return ctx.RunDialogueShot("S31_Room_MotherTalksAndExits", 16.5f, s31Cues, (u, dt) =>
            {
                if (cast.Mother)
                {
                    if (u < 0.78f)
                    {
                        // Expressive StandingConverse: Mother warmly gestures with open palms while talking!
                        cast.Mother.mode = KhmerAnimMode.StandingConverse;
                        cast.Mother.emotion = KhmerEmotion.Joyful;
                        cast.Mother.lookWorldPos = (u > 0.20f && u < 0.36f) || (u > 0.68f && u < 0.78f) ? GroomHead() : BrideHead();
                    }
                    else
                    {
                        float outU = Mathf.Clamp01((u - 0.78f) / 0.21f);
                        Vector3 mp = CinematicCameraRig.SampleSplineAtDistance(MotherExitPath, exitLen * Mathf.SmoothStep(0f, 1f, outU), out Vector3 mFwd);
                        mp.y = 23.70f;
                        cast.Mother.mode = KhmerAnimMode.WalkNatural;
                        cast.Mother.lookWorldPos = null;
                        cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(mFwd));
                    }
                }
                if (cast.Bride) { cast.Bride.mode = KhmerAnimMode.SeatedConverse; cast.Bride.lookWorldPos = MotherHead(); }
                if (cast.Groom) { cast.Groom.mode = KhmerAnimMode.SeatedConverse; cast.Groom.lookWorldPos = MotherHead(); }

                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s31P0, s31P1, s31P2, e);
                Vector3 look = Vector3.Lerp(new Vector3(-6.25f, 24.82f, 23.50f), new Vector3(-6.45f, 24.80f, 22.10f), Mathf.Clamp01((u - 0.75f) / 0.25f));
                cam.SetLensTrack(21f, eye, look, focusRange: 4.4f, bokehStrength: 0.18f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            });
            if (cast.Mother) cast.Mother.gameObject.SetActive(false);

            // =====================================================================
            // SHOT 32 — BRIDE & GROOM GENUINELY SMILE AND LAUGH WARMLY AT EACH OTHER! [6.8s]
            // =====================================================================
            var s32Cues = new[]
            {
                new CinematicCue(0.10f, DialogueSpeaker.Groom, "Vanna", "Hahaha... Looks like Mom isn't letting us skip the Romvong dance tonight!", "S32_Couple_01"),
                new CinematicCue(0.52f, DialogueSpeaker.Bride, "Bopha", "Hahaha! Come on then — let's change quickly before she sends Auntie Sreymom after us!", "S32_Couple_02"),
            };
            // Verified North-side 2-shot clearly showing Bride (left) & Groom (right) locking eyes, smiling & laughing!
            Vector3 s32P0 = new(-6.02f, 25.06f, 26.15f);
            Vector3 s32P1 = new(-6.12f, 25.04f, 25.98f);
            Vector3 s32P2 = new(-6.20f, 25.02f, 25.82f);
            Vector3 s32Look = new(-6.26f, 24.78f, 23.85f);

            yield return ctx.RunDialogueShot("S32_Room_CoupleSmileLaugh", 6.8f, s32Cues, (u, dt) =>
            {
                // True human SeatedLaugh: rhythmic shoulder chuckle bounce + shy joyful bridal hand-to-chest laugh!
                if (cast.Groom)
                {
                    cast.Groom.mode = KhmerAnimMode.SeatedLaugh;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.lookWorldPos = BrideHead();
                }
                if (cast.Bride)
                {
                    cast.Bride.mode = KhmerAnimMode.SeatedLaugh;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.lookWorldPos = GroomHead();
                }
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s32P0, s32P1, s32P2, e);
                cam.SetLensTrack(Mathf.Lerp(20.5f, 22.5f, e), eye, s32Look, focusRange: 4.2f, bokehStrength: 0.22f);
                cam.SetCinemaPose(eye, s32Look, Time.time, swayAmp: 0.004f, rollAmp: 0.07f);
            }, fadeInDur: 0f, fadeOutDur: 0.48f);

            if (dressingChairGo)
                dressingChairGo.transform.rotation = prevChairRot;
            foreach (var lt in roomLights)
                if (lt) lt.SetActive(false);
        }

        static HingedOpening FindBridalBedroomDoor()
        {
            var doors = Object.FindObjectsByType<HingedOpening>(FindObjectsSortMode.None);
            for (int i = 0; i < doors.Length; i++)
            {
                if (doors[i].triggerDirectorOnOpen ||
                    (doors[i].displayName != null && doors[i].displayName.ToLower().Contains("bridal")) ||
                    doors[i].name.ToLower().Contains("bridal"))
                    return doors[i];
            }
            return null;
        }
    }
}
