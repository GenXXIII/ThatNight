using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// ACT V — BRIDAL BEDROOM CONVERSATION &amp; MOTHER'S VISIT (REMASTERED RESIDENT EVIL CINEMA EDITION):
    /// 1. Inside Bedroom 1 (Bridal Suite):
    ///      - Vanna sits on the edge of the handcrafted Cambodian bridal canopy bed; Bopha sits at her glowing
    ///        dressing table wearing her bridal silks &amp; HeroNecklace, with exact spoken 48 kHz Khmer voice sync.
    ///      - Shot 26: Sweeping bedroom 2-shot reveal.
    ///      - Shot 27: Intimate OTS at the vanity mirror — Bopha senses an uncanny cold chill &amp; lamp micro-flicker
    ///                 recalling her dawn nightmare before Vanna tenderly reassures her.
    ///      - Shot 28: Reverse OTS onto Vanna's solemn ancestor vow &amp; warm playful banter.
    ///      - Shot 29: Intimate heart-to-heart interrupted by an authentic 3-tap teak wooden door knock &amp; rack focus.
    /// 2. Shot 30: Mother walks warmly through the open bedroom door while Bopha &amp; Vanna greet her in SeatedSampeahGreet.
    /// 3. Shots 31A / 31B / 31C: Dynamic 3-angle coverage as Mother checks on both of them, tells them to change into
    ///    comfortable clothes for the Romvong dance, hears both promise to come down, and walks out smiling.
    /// 4. Shot 32: Bopha &amp; Vanna share a genuine SeatedLaugh together as the vanity lamp gives one final subtle chill pulse.
    /// </summary>
    public sealed class BridalRoomConversationSection
    {
        // Verified exact Bedroom 1 - bridal suite coordinates (floor y = 23.70, ceiling y = 27.00)
        static readonly Vector3 GroomBedSeatPos  = new(-8.02f, 23.86f, 24.30f); // East edge of bridal canopy bed mattress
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

            var roomLights = new List<Light>(3);
            Light AddWarmRoomLight(string name, Vector3 pos, float intensity, float range, Color color)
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
                roomLights.Add(lt);
                return lt;
            }

            Light bedWarmLight = null;
            Light vanityWarmLight = null;
            Light doorFillLight = null;

            HingedOpening bridalDoor = FindBridalBedroomDoor();
            GameObject dressingChairGo = GameObject.Find("Bridal Dressing Chair");
            Quaternion prevChairRot = dressingChairGo ? dressingChairGo.transform.rotation : Quaternion.identity;

            Quaternion groomFaceBride = Quaternion.LookRotation((BrideVanityPos - GroomBedSeatPos).normalized);
            Quaternion brideSeatRot   = Quaternion.Euler(0f, -46f, 0f);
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

                // Couple still wears their royal burgundy-and-gold brocade attire here before Mother invites them to change for Romvong!
                cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.AfternoonRoyal_BurgundyGold);
                cast.SetHeroNecklaceVisible(true);

                bedWarmLight    = AddWarmRoomLight("BridalRoomBedWarmKey",    new Vector3(-6.95f, 25.68f, 24.25f), 1.38f, 7.5f, new Color(1.0f, 0.80f, 0.52f));
                vanityWarmLight = AddWarmRoomLight("BridalRoomVanityWarmKey", new Vector3(-4.48f, 25.28f, 23.88f), 1.48f, 6.5f, new Color(1.0f, 0.85f, 0.58f));
                doorFillLight   = AddWarmRoomLight("BridalRoomDoorFill",      new Vector3(-6.20f, 25.65f, 21.85f), 1.08f, 7.5f, new Color(1.0f, 0.78f, 0.48f));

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
            // SHOT 26 — INTIMATE STEADICAM BEDROOM 2-SHOT REVEAL [20.2s]
            // Clips: S26_Groom_01 (7.83s), S26_Bride_02 (6.68s), S26_Groom_03 (3.87s)
            // =====================================================================
            var s26Cues = new[]
            {
                new CinematicCue(0.03f, DialogueSpeaker.Groom, "Vanna", "Finally, a quiet moment alone... Are you exhausted, Bopha? We've been standing since dawn.", "S26_Groom_01"),
                new CinematicCue(0.44f, DialogueSpeaker.Bride, "Bopha", "A little... but seeing you waiting for me at the archway this morning made me forget every bit of it.", "S26_Bride_02"),
                new CinematicCue(0.79f, DialogueSpeaker.Groom, "Vanna", "Watching you come down those wooden stairs... I almost forgot how to breathe.", "S26_Groom_03"),
            };
            Vector3 s26P0 = new(-5.78f, 25.06f, 26.16f);
            Vector3 s26P1 = new(-6.04f, 25.03f, 25.98f);
            Vector3 s26P2 = new(-6.26f, 25.00f, 25.82f);
            Vector3 s26LookA = new(-6.18f, 24.76f, 23.92f);
            Vector3 s26LookB = new(-6.32f, 24.74f, 23.84f);

            yield return ctx.RunDialogueShot("S26_Room_CoupleWide", 20.2f, s26Cues, (u, dt) =>
            {
                if (cast.Groom)
                {
                    cast.Groom.mode = KhmerAnimMode.SeatedConverse;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.lookWorldPos = BrideHead();
                }
                if (cast.Bride)
                {
                    bool mirrorTouch = (u > 0.14f && u < 0.34f);
                    cast.Bride.mode = mirrorTouch ? KhmerAnimMode.BrideMirrorTouchUp : KhmerAnimMode.SeatedConverse;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.lookWorldPos = mirrorTouch ? MirrorLookPoint : GroomHead();
                }
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s26P0, s26P1, s26P2, e);
                Vector3 look = Vector3.Lerp(s26LookA, s26LookB, e);
                cam.SetLensTrack(Mathf.Lerp(21f, 23.5f, e), eye, look, focusRange: 4.4f, bokehStrength: 0.20f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.0035f, rollAmp: 0.07f);
            }, captureAtU: 0.50f, fadeInDur: 0.55f, fadeOutDur: 0f);

            // =====================================================================
            // SHOT 27 — BRIDE AT VANITY MIRROR: UNCANNY COLD CHILL FORESHADOWING -> REASSURANCE [20.4s]
            // Clips: S27_Bride_01 (5.19s), S27_Bride_02 (7.49s), S27_Groom_03 (5.89s)
            // =====================================================================
            var s27Cues = new[]
            {
                new CinematicCue(0.03f, DialogueSpeaker.Bride, "Bopha", "Vanna... does the air in this room feel strangely cold to you?", "S27_Bride_01"),
                new CinematicCue(0.31f, DialogueSpeaker.Bride, "Bopha", "Ever since that dream at dawn... even when Mom tied the red thread on my wrist, my heart wouldn't stop racing.", "S27_Bride_02"),
                new CinematicCue(0.69f, DialogueSpeaker.Groom, "Vanna", "Don't overthink it, my love. You're just worn out from a long day... I'm right here beside you now.", "S27_Groom_03"),
            };
            bool s27ChillWhisper = false;

            yield return ctx.RunDialogueShot("S27_Room_BrideAtVanity", 20.4f, s27Cues, (u, dt) =>
            {
                Vector3 bHead = BrideHead();
                Vector3 gHead = GroomHead();
                float foreshadow = ctx.Config.horrorForeshadowing;
                float chillEnvelope = Mathf.Sin(Mathf.Clamp01((u - 0.04f) / 0.62f) * Mathf.PI) * (u < 0.66f ? 1f : 0f) * foreshadow;

                if (!s27ChillWhisper && u > 0.16f && foreshadow > 0.10f)
                {
                    s27ChillWhisper = true;
                    ctx.Audio.PlayWhisper(0.14f * foreshadow);
                }
                if (vanityWarmLight)
                {
                    float flicker = chillEnvelope > 0.05f ? (Mathf.Sin(Time.time * 19.5f) * 0.11f * chillEnvelope) : 0f;
                    vanityWarmLight.intensity = 1.48f - chillEnvelope * 0.28f + flicker;
                }
                cam.SetGrade(
                    horrorBlend: chillEnvelope * 0.22f,
                    warmthShift: Mathf.Lerp(0.14f, -0.08f, chillEnvelope),
                    exposure: Mathf.Lerp(1.03f, 0.96f, chillEnvelope));

                if (cast.Bride)
                {
                    bool glanceMirror = (u > 0.06f && u < 0.30f);
                    cast.Bride.mode = glanceMirror ? KhmerAnimMode.BrideMirrorTouchUp : KhmerAnimMode.SeatedConverse;
                    cast.Bride.emotion = u < 0.66f ? KhmerEmotion.Uneasy : KhmerEmotion.Joyful;
                    cast.Bride.lookWorldPos = glanceMirror ? MirrorLookPoint : gHead;
                }
                if (cast.Groom)
                {
                    cast.Groom.mode = KhmerAnimMode.SeatedConverse;
                    cast.Groom.emotion = u < 0.64f ? KhmerEmotion.Worried : KhmerEmotion.Joyful;
                    cast.Groom.lookWorldPos = bHead;
                }

                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 otsStart = CinematicCameraRig.ComputeOTSPose(bHead, gHead, sideSign: -1f, backFromListener: -1.45f, sideOffset: 0.90f, heightOffset: 0.02f);
                Vector3 otsEnd   = CinematicCameraRig.ComputeOTSPose(bHead, gHead, sideSign: -1f, backFromListener: -1.68f, sideOffset: 0.70f, heightOffset: 0.00f);
                Vector3 eye = Vector3.Lerp(otsStart, otsEnd, e);
                Vector3 look = CinematicCameraRig.OffsetLookForThirds(bHead + Vector3.down * 0.05f, gHead, leadMeters: 0.15f);
                cam.SetLensTrack(Mathf.Lerp(47f, 55f, e), eye, bHead, focusRange: 1.25f, bokehStrength: 0.48f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f, dutchDeg: chillEnvelope * -0.9f);
            }, captureAtU: 0.48f);

            if (vanityWarmLight) vanityWarmLight.intensity = 1.48f;
            cam.SetGrade(horrorBlend: 0f, warmthShift: 0.14f, exposure: 1.03f);

            // =====================================================================
            // SHOT 28 — GROOM ON BRIDAL CANOPY BED: REVERSE OTS PORTRAIT [18.6s]
            // Clips: S28_Groom_01 (6.89s), S28_Bride_02 (5.88s), S28_Groom_03 (4.16s)
            // =====================================================================
            var s28Cues = new[]
            {
                new CinematicCue(0.03f, DialogueSpeaker.Groom, "Vanna", "I promised your mother before the ancestors today—I'll protect you with my life, no matter what comes.", "S28_Groom_01"),
                new CinematicCue(0.42f, DialogueSpeaker.Bride, "Bopha", "You sound way too serious, Vanna... Look at all this heavy gold—I can barely move my shoulders!", "S28_Bride_02"),
                new CinematicCue(0.76f, DialogueSpeaker.Groom, "Vanna", "Haha, hey—I didn't complain once wearing this heavy silk collar under the afternoon sun!", "S28_Groom_03"),
            };

            yield return ctx.RunDialogueShot("S28_Room_GroomOnBed", 18.6f, s28Cues, (u, dt) =>
            {
                Vector3 bHead = BrideHead();
                Vector3 gHead = GroomHead();
                if (cast.Groom)
                {
                    cast.Groom.mode = u > 0.75f ? KhmerAnimMode.SeatedLaugh : KhmerAnimMode.SeatedConverse;
                    cast.Groom.emotion = u < 0.38f ? KhmerEmotion.Reverent : KhmerEmotion.Joyful;
                    cast.Groom.lookWorldPos = bHead;
                }
                if (cast.Bride)
                {
                    cast.Bride.mode = KhmerAnimMode.SeatedConverse;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.lookWorldPos = gHead;
                }
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 otsStart = CinematicCameraRig.ComputeOTSPose(gHead, bHead, sideSign: 1f, backFromListener: -1.42f, sideOffset: 0.88f, heightOffset: 0.03f);
                Vector3 otsEnd   = CinematicCameraRig.ComputeOTSPose(gHead, bHead, sideSign: 1f, backFromListener: -1.66f, sideOffset: 0.68f, heightOffset: 0.01f);
                Vector3 eye = Vector3.Lerp(otsStart, otsEnd, e);
                Vector3 look = CinematicCameraRig.OffsetLookForThirds(gHead + Vector3.down * 0.05f, bHead, leadMeters: 0.15f);
                cam.SetLensTrack(Mathf.Lerp(47f, 55f, e), eye, gHead, focusRange: 1.25f, bokehStrength: 0.48f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            }, captureAtU: 0.25f);

            // =====================================================================
            // SHOT 29 — HEART-TO-HEART + AUTHENTIC 3-TAP WOODEN DOOR KNOCK & RACK FOCUS! [17.4s]
            // Clips: S29_Bride_01 (5.04s), S29_Groom_02 (5.41s), 3-tap knock, S29_Bride_03 (4.06s)
            // =====================================================================
            var s29Cues = new[]
            {
                new CinematicCue(0.03f, DialogueSpeaker.Bride, "Bopha", "The whole village came out to bless us today... Everything still feels like a dream.", "S29_Bride_01"),
                new CinematicCue(0.34f, DialogueSpeaker.Groom, "Vanna", "It isn't a dream anymore, Bopha. Starting tonight, you're truly my wife.", "S29_Groom_02"),
                new CinematicCue(0.73f, DialogueSpeaker.Bride, "Bopha", "Wait—someone's knocking outside the door. That must be Mom!", "S29_Bride_03"),
            };
            Vector3 s29P0 = new(-6.26f, 25.05f, 26.08f);
            Vector3 s29P1 = new(-6.08f, 25.04f, 25.98f);
            Vector3 s29P2 = new(-5.90f, 25.03f, 25.88f);
            Vector3 s29Look = new(-6.26f, 24.78f, 23.85f);
            bool knockTriggered = false;
            bool doorTriggered = false;

            yield return ctx.RunDialogueShot("S29_Room_CoupleHeartToHeart", 17.4f, s29Cues, (u, dt) =>
            {
                if (!knockTriggered && u >= 0.67f)
                {
                    knockTriggered = true;
                    ctx.Audio.PlayWoodenDoorKnock(0.65f);
                    cam.TriggerImpulse(0.014f, 0.48f, 1.8f);
                }
                if (!doorTriggered && u >= 0.85f)
                {
                    doorTriggered = true;
                    if (bridalDoor && !bridalDoor.isOpen) bridalDoor.Open();
                }
                if (u > 0.68f)
                {
                    Vector3 doorLook = DoorThresholdPos + Vector3.up * 1.45f;
                    if (cast.Bride) { cast.Bride.mode = KhmerAnimMode.SeatedConverse; cast.Bride.lookWorldPos = doorLook; }
                    if (cast.Groom) { cast.Groom.mode = KhmerAnimMode.SeatedConverse; cast.Groom.lookWorldPos = doorLook; }
                }
                else
                {
                    if (cast.Bride) { cast.Bride.mode = KhmerAnimMode.SeatedConverse; cast.Bride.lookWorldPos = GroomHead(); }
                    if (cast.Groom) { cast.Groom.mode = KhmerAnimMode.SeatedConverse; cast.Groom.lookWorldPos = BrideHead(); }
                }
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s29P0, s29P1, s29P2, e);
                float rackToDoor = Mathf.Clamp01((u - 0.69f) / 0.24f);
                Vector3 look = Vector3.Lerp(s29Look, DoorThresholdPos + Vector3.up * 1.34f, rackToDoor * 0.36f);
                cam.SetRackFocus(Mathf.Lerp(21f, 23f, e), eye, s29Look, DoorThresholdPos + Vector3.up * 1.34f, rackToDoor, focusRange: 3.4f, bokehStrength: 0.24f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            });

            // =====================================================================
            // SHOT 30 — MOTHER STEPS INTO ROOM; COUPLE GREETS IN SEATED SAMPEAH! [6.8s]
            // Clip: S30_Mother_01 (5.88s)
            // =====================================================================
            if (bridalDoor && !bridalDoor.isOpen) bridalDoor.Open();
            float enterLen = CinematicCameraRig.MeasureSplineLength(MotherEnterPath);
            if (cast.Mother)
            {
                cast.Mother.gameObject.SetActive(true);
                cast.Mother.mode = KhmerAnimMode.WalkNatural;
                cast.Mother.emotion = KhmerEmotion.Joyful;
                cast.Mother.transform.SetPositionAndRotation(MotherEnterPath[1], Quaternion.LookRotation((MotherEnterPath[2] - MotherEnterPath[1]).normalized));
                cast.Mother.ResetMotionTracking();
            }
            ctx.Audio.PlayFootsteps(0.22f);

            var s30Cues = new[]
            {
                new CinematicCue(0.08f, DialogueSpeaker.Mother, "Mother", "Are you two still hiding away in here? Everyone downstairs is asking for you!", "S30_Mother_01"),
            };
            Vector3 s30P0 = new(-5.90f, 25.10f, 25.55f);
            Vector3 s30P1 = new(-6.06f, 25.08f, 25.35f);
            Vector3 s30P2 = new(-6.20f, 25.06f, 25.15f);

            yield return ctx.RunDialogueShot("S30_Room_MotherEnters", 6.8f, s30Cues, (u, dt) =>
            {
                float walkU = Mathf.Clamp01(u / 0.78f);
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
                        cast.Mother.mode = KhmerAnimMode.StandingConverse;
                        Vector3 midCouple = 0.5f * (GroomBedSeatPos + BrideVanityPos);
                        Vector3 toC = midCouple - mp; toC.y = 0f;
                        cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(toC.normalized));
                    }
                    cast.Mother.lookWorldPos = 0.5f * (GroomHead() + BrideHead());
                }

                // Respectful Khmer filial greeting: both Bopha & Vanna offer a warm seated Sampeah as Mother walks in!
                bool greetBow = (u > 0.24f && u < 0.82f);
                if (cast.Bride)
                {
                    cast.Bride.mode = greetBow ? KhmerAnimMode.SeatedSampeahGreet : KhmerAnimMode.SeatedConverse;
                    cast.Bride.lookWorldPos = MotherHead();
                }
                if (cast.Groom)
                {
                    cast.Groom.mode = greetBow ? KhmerAnimMode.SeatedSampeahGreet : KhmerAnimMode.SeatedConverse;
                    cast.Groom.lookWorldPos = MotherHead();
                }

                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s30P0, s30P1, s30P2, e);
                Vector3 look = MotherHead() + Vector3.down * 0.10f;
                cam.SetLensTrack(Mathf.Lerp(28f, 31f, e), eye, look, focusRange: 3.5f, bokehStrength: 0.24f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            }, captureAtU: 0.62f);

            // Lock Mother cleanly at her bedroom center conversation spot for S31A & S31B
            if (cast.Mother)
            {
                Vector3 mp = MotherEnterPath[MotherEnterPath.Length - 1];
                Vector3 toC = 0.5f * (GroomBedSeatPos + BrideVanityPos) - mp; toC.y = 0f;
                cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(toC.normalized));
            }

            // =====================================================================
            // SHOT 31A — INTIMATE MEDIUM PORTRAIT ON MOTHER & VANNA REPLYING [9.8s]
            // Clips: S31_Mother_01 (4.27s), S31_Groom_02 (4.41s)
            // =====================================================================
            var s31ACues = new[]
            {
                new CinematicCue(0.04f, DialogueSpeaker.Mother, "Mother", "Look at the two of you... worn out in those heavy wedding silks, aren't you?", "S31_Mother_01"),
                new CinematicCue(0.51f, DialogueSpeaker.Groom,  "Vanna",  "We're really happy, Mom—just catching our breath together for a moment.", "S31_Groom_02"),
            };
            Vector3 s31AP0 = new(-5.20f, 25.04f, 25.42f);
            Vector3 s31AP1 = new(-5.34f, 25.03f, 25.30f);
            Vector3 s31AP2 = new(-5.48f, 25.02f, 25.18f);

            yield return ctx.RunDialogueShot("S31A_Room_MotherAndGroomReply", 9.8f, s31ACues, (u, dt) =>
            {
                if (cast.Mother)
                {
                    cast.Mother.mode = KhmerAnimMode.StandingConverse;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    cast.Mother.lookWorldPos = u < 0.44f ? BrideHead() : GroomHead();
                }
                if (cast.Groom)
                {
                    cast.Groom.mode = (u > 0.50f && u < 0.72f) ? KhmerAnimMode.SeatedSampeahGreet : KhmerAnimMode.SeatedConverse;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.lookWorldPos = MotherHead();
                }
                if (cast.Bride)
                {
                    cast.Bride.mode = KhmerAnimMode.SeatedConverse;
                    cast.Bride.lookWorldPos = MotherHead();
                }

                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s31AP0, s31AP1, s31AP2, e);
                Vector3 look = Vector3.Lerp(MotherHead() + Vector3.down * 0.08f, 0.55f * MotherHead() + 0.45f * GroomHead(), Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.42f) / 0.35f)));
                cam.SetLensTrack(Mathf.Lerp(32f, 35f, e), eye, MotherHead(), focusRange: 2.8f, bokehStrength: 0.30f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            }, captureAtU: 0.35f);

            // =====================================================================
            // SHOT 31B — MOTHER INVITES THEM TO CHANGE CLOTHES & DANCE; BOTH PROMISE! [16.4s]
            // Clips: S31_Mother_03 (6.89s), S31_Bride_04 (4.54s), S31_Groom_05 (3.23s)
            // =====================================================================
            var s31BCues = new[]
            {
                new CinematicCue(0.03f, DialogueSpeaker.Mother, "Mother", "Good! Hurry and change into comfortable clothes, then come down and dance Romvong with our guests!", "S31_Mother_03"),
                new CinematicCue(0.48f, DialogueSpeaker.Bride,  "Bopha",  "We will, Mom! Give us just a few minutes and we'll be right down!", "S31_Bride_04"),
                new CinematicCue(0.78f, DialogueSpeaker.Groom,  "Vanna",  "I promise, Mom—we'll be right out on the dance floor!", "S31_Groom_05"),
            };
            Vector3 s31BP0 = new(-6.55f, 25.06f, 25.92f);
            Vector3 s31BP1 = new(-6.28f, 25.05f, 25.84f);
            Vector3 s31BP2 = new(-6.02f, 25.04f, 25.76f);

            yield return ctx.RunDialogueShot("S31B_Room_ChangeClothesPromise", 16.4f, s31BCues, (u, dt) =>
            {
                if (cast.Mother)
                {
                    cast.Mother.mode = KhmerAnimMode.StandingConverse;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    cast.Mother.lookWorldPos = u < 0.74f ? BrideHead() : GroomHead();
                }
                if (cast.Bride)
                {
                    cast.Bride.mode = (u > 0.48f && u < 0.66f) ? KhmerAnimMode.SeatedSampeahGreet : KhmerAnimMode.SeatedConverse;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.lookWorldPos = MotherHead();
                }
                if (cast.Groom)
                {
                    cast.Groom.mode = (u > 0.78f && u < 0.94f) ? KhmerAnimMode.SeatedSampeahGreet : KhmerAnimMode.SeatedConverse;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.lookWorldPos = MotherHead();
                }

                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s31BP0, s31BP1, s31BP2, e);
                Vector3 look = new(-6.22f, 24.82f, 23.55f);
                cam.SetLensTrack(Mathf.Lerp(21.5f, 23.5f, e), eye, MotherHead(), focusRange: 4.2f, bokehStrength: 0.20f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            }, captureAtU: 0.55f);

            // =====================================================================
            // SHOT 31C — MOTHER SMILES WARMLY & WALKS BACK OUT THE BEDROOM DOOR [5.4s]
            // Clip: S31_Mother_06 (4.32s)
            // =====================================================================
            float exitLen = CinematicCameraRig.MeasureSplineLength(MotherExitPath);
            ctx.Audio.PlayFootsteps(0.22f);
            var s31CCues = new[]
            {
                new CinematicCue(0.05f, DialogueSpeaker.Mother, "Mother", "Don't take too long now—I'll be waiting downstairs with Auntie Sreymom!", "S31_Mother_06"),
            };
            Vector3 s31CP0 = new(-6.10f, 25.06f, 25.45f);
            Vector3 s31CP1 = new(-6.18f, 25.04f, 25.18f);
            Vector3 s31CP2 = new(-6.24f, 25.02f, 24.92f);

            yield return ctx.RunDialogueShot("S31C_Room_MotherExits", 5.4f, s31CCues, (u, dt) =>
            {
                if (cast.Mother)
                {
                    if (u < 0.28f)
                    {
                        cast.Mother.mode = KhmerAnimMode.StandingConverse;
                        cast.Mother.lookWorldPos = 0.5f * (GroomHead() + BrideHead());
                    }
                    else
                    {
                        float outU = Mathf.Clamp01((u - 0.28f) / 0.70f);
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
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s31CP0, s31CP1, s31CP2, e);
                Vector3 look = Vector3.Lerp(new Vector3(-6.18f, 24.85f, 23.10f), new Vector3(-6.45f, 24.80f, 21.85f), Mathf.SmoothStep(0f, 1f, u));
                cam.SetLensTrack(Mathf.Lerp(28f, 32f, e), eye, look, focusRange: 3.8f, bokehStrength: 0.22f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            });
            if (cast.Mother) cast.Mother.gameObject.SetActive(false);

            // =====================================================================
            // SHOT 32 — BRIDE & GROOM SHARE WARM LAUGH -> SUBTLE LAMP FLICKER TO BLACK! [9.0s]
            // Clips: S32_Couple_01 (3.45s), S32_Couple_02 (4.15s)
            // =====================================================================
            var s32Cues = new[]
            {
                new CinematicCue(0.05f, DialogueSpeaker.Groom, "Vanna", "Haha... Looks like Mom isn't letting us skip the Romvong circle tonight!", "S32_Couple_01"),
                new CinematicCue(0.48f, DialogueSpeaker.Bride, "Bopha", "Hehe, come on then—let's change quickly before she sends Auntie Sreymom up after us!", "S32_Couple_02"),
            };
            Vector3 s32P0 = new(-6.00f, 25.06f, 26.12f);
            Vector3 s32P1 = new(-6.12f, 25.04f, 25.96f);
            Vector3 s32P2 = new(-6.22f, 25.02f, 25.80f);
            Vector3 s32Look = new(-6.26f, 24.78f, 23.85f);

            yield return ctx.RunDialogueShot("S32_Room_CoupleSmileLaugh", 9.0f, s32Cues, (u, dt) =>
            {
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

                // Subtle ominous lamp pulse right in the final half-second as we cut downstairs to the night party
                if (u > 0.88f && vanityWarmLight && ctx.Config.horrorForeshadowing > 0.1f)
                {
                    float dip = Mathf.Sin(((u - 0.88f) / 0.12f) * Mathf.PI * 2f) * 0.35f * ctx.Config.horrorForeshadowing;
                    vanityWarmLight.intensity = Mathf.Max(0.6f, 1.48f - Mathf.Abs(dip));
                }

                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s32P0, s32P1, s32P2, e);
                cam.SetLensTrack(Mathf.Lerp(21f, 23f, e), eye, s32Look, focusRange: 4.2f, bokehStrength: 0.22f);
                cam.SetCinemaPose(eye, s32Look, Time.time, swayAmp: 0.004f, rollAmp: 0.07f);
            }, fadeInDur: 0f, fadeOutDur: 0.52f);

            if (dressingChairGo)
                dressingChairGo.transform.rotation = prevChairRot;
            foreach (var lt in roomLights)
                if (lt) lt.gameObject.SetActive(false);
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
