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

            // Keep both singles on the same side of the couple's eyeline. Hold
            // the camera at seat height so breathing does not move the horizon.
            void Portrait(bool bride, float progress)
            {
                Vector3 head = bride ? BrideHead() : GroomHead();
                Vector3 partner = bride ? GroomHead() : BrideHead();
                Vector3 eye = bride ? new Vector3(-6.18f, 25.04f, 24.85f) : new Vector3(-6.24f, 25.20f, 25.16f);
                Vector3 look = CinematicCameraRig.OffsetLookForThirds(head + Vector3.down * 0.045f, partner, 0.14f);
                cam.SetLensTrack(Mathf.Lerp(47f, 53f, Mathf.Clamp01(progress)), eye, head, 1.75f, 0.36f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.0025f, rollAmp: 0.04f);
            }


            // =====================================================================
            // STAGE BRIDAL SUITE IN PURE BLACK
            // =====================================================================
            yield return ctx.BlackBeat(0.35f, () =>
            {
                ctx.HideBanner();
                ctx.ClearSubtitle();
                ctx.Light.ApplyEveningReception();
                // Softly muffled evening greeting music drifting gently up through the wooden floorboards!
                ctx.Audio.PlayEveningGreetingSoft(0.16f, lowPassHz: 580f, snapImmediate: false, fadeSpeed: 0.9f);
                ctx.Audio.DuckAmbience(0.08f);

                // Couple wears their royal burgundy-and-gold brocade attire (zero neck jewelry!)
                cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.AfternoonRoyal_BurgundyGold);
                cast.SetHeroNecklaceVisible(false);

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
            // SHOT 26 — INTIMATE STEADICAM BEDROOM 2-SHOT REVEAL [15.8s]
            // Clips: S26_Groom_01 (7.53s), S26_Bride_02 (7.25s)
            // =====================================================================
            var s26Cues = new[]
            {
                new CinematicCue(0.03f, DialogueSpeaker.Groom, "Vanna", "We finally have a quiet minute to ourselves... Are your feet sore, Bopha? We've been smiling and bowing since morning.", "S26_Groom_01"),
                new CinematicCue(0.52f, DialogueSpeaker.Bride, "Bopha", "My shoulders ache from all this silk... yet whenever I looked across and saw you smiling back, I forgot all about it.", "S26_Bride_02"),
            };
            bool brideReply = false;
            Vector3 s26P0 = new(-5.78f, 25.06f, 26.16f);
            Vector3 s26P1 = new(-6.04f, 25.03f, 25.98f);
            Vector3 s26P2 = new(-6.26f, 25.00f, 25.82f);
            Vector3 s26LookA = new(-6.18f, 24.76f, 23.92f);
            Vector3 s26LookB = new(-6.32f, 24.74f, 23.84f);

            yield return ctx.RunDialogueShot("S26_Room_CoupleWide", 15.8f, s26Cues, (u, dt) =>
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
                if (u >= 0.50f)
                {
                    if (!brideReply) { cam.ForceSnapNextFrame(); brideReply = true; }
                    Portrait(true, (u - 0.50f) * 2f);
                    return;
                }
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s26P0, s26P1, s26P2, e);
                Vector3 look = Vector3.Lerp(s26LookA, s26LookB, e);
                cam.SetLensTrack(Mathf.Lerp(19f, 20f, e), eye, look, focusRange: 4.4f, bokehStrength: 0.20f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.0035f, rollAmp: 0.07f);
            }, captureAtU: 0.72f, fadeInDur: 0.55f, fadeOutDur: 0f);

            // =====================================================================
            // SHOT 27 — BRIDE AT VANITY MIRROR: UNCANNY COLD CHILL FORESHADOWING -> REASSURANCE [20.4s]
            // Clips: S27_Bride_01 (5.19s), S27_Bride_02 (7.49s), S27_Groom_03 (5.89s)
            // =====================================================================
            var s27Cues = new[]
            {
                new CinematicCue(0.03f, DialogueSpeaker.Bride, "Bopha", "Vanna... wait. Do you feel that cold draft? It feels like someone just opened a window behind me.", "S27_Bride_01"),
                new CinematicCue(0.32f, DialogueSpeaker.Bride, "Bopha", "I keep remembering that crying woman from my dream at dawn... I don't know why, my chest feels so heavy tonight.", "S27_Bride_02"),
                new CinematicCue(0.68f, DialogueSpeaker.Groom, "Vanna", "Hey, look at me... It was only a bad dream, Bopha. Look around—our whole family is downstairs, and I'm right here holding your hand.", "S27_Groom_03"),
            };
            // Move to the open side of the chair. Both actors aim at the same point,
            // independent of which skeleton Unity evaluates first.
            Vector3 besideChair = BrideVanityPos + new Vector3(-.61f, 0f, .27f);
            Vector3 handMeeting = BrideVanityPos + new Vector3(-.275f, .985f, .265f);
            Quaternion faceChair = Quaternion.LookRotation(BrideVanityPos - besideChair);
            Quaternion walkToChair = Quaternion.LookRotation(Vector3.ProjectOnPlane(besideChair - GroomBedSeatPos, Vector3.up));
            Vector3 nearEye = new(-5.15f, 25.10f, 26.00f);
            Vector3 nearLook = BrideVanityPos + new Vector3(-.33f, 1.31f, .16f);

            void Comfort(float amount)
            {
                if (!cast.Bride || !cast.Groom) return;
                cast.Groom.comfortGrip = cast.Bride.comfortGrip = amount;
                cast.Bride.holdRightHandWorldPos = amount > 0f ? handMeeting + Vector3.down * .016f : (Vector3?)null;
                cast.Groom.holdLeftHandWorldPos = amount > 0f ? handMeeting + Vector3.up * .016f : (Vector3?)null;
            }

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
                    cast.Bride.emotion = u < 0.83f ? KhmerEmotion.Uneasy : KhmerEmotion.Neutral;
                    cast.Bride.lookWorldPos = glanceMirror ? MirrorLookPoint : gHead;
                }
                if (cast.Groom)
                {
                    float rise = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.43f, .46f, u));
                    float cross = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.455f, .684f, u));
                    Vector3 at = Vector3.Lerp(GroomBedSeatPos, besideChair, cross);
                    at.y = Mathf.Lerp(GroomBedSeatPos.y, besideChair.y, rise);
                    Quaternion facing = Quaternion.Slerp(walkToChair, faceChair, Mathf.InverseLerp(.62f, .69f, u));
                    cast.Groom.transform.SetPositionAndRotation(at, facing);
                    cast.Groom.mode = u < .43f ? KhmerAnimMode.SeatedConverse :
                        u < .674f ? KhmerAnimMode.WalkNatural : KhmerAnimMode.StandingConverse;
                    Comfort(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.695f, .75f, u)));
                    cast.Groom.emotion = u < 0.76f ? KhmerEmotion.Worried : KhmerEmotion.Neutral;
                    cast.Groom.lookWorldPos = bHead;
                }

                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 otsStart = CinematicCameraRig.ComputeOTSPose(bHead, groomHeadFallback, sideSign: -1f, backFromListener: -1.45f, sideOffset: 0.90f, heightOffset: 0.02f);
                Vector3 otsEnd   = CinematicCameraRig.ComputeOTSPose(bHead, groomHeadFallback, sideSign: -1f, backFromListener: -1.68f, sideOffset: 0.70f, heightOffset: 0.00f);
                Vector3 eye = Vector3.Lerp(otsStart, otsEnd, e);
                Vector3 look = CinematicCameraRig.OffsetLookForThirds(bHead + Vector3.down * 0.05f, gHead, leadMeters: 0.15f);
                float share = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.40f, .64f, u));
                eye = Vector3.Lerp(eye, nearEye, share);
                look = Vector3.Lerp(look, nearLook, share);
                cam.SetLensTrack(Mathf.Lerp(47f, 33f, share), eye, look, focusRange: 1.55f, bokehStrength: 0.38f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f, dutchDeg: chillEnvelope * -0.9f);
            }, captureAtU: 0.48f);

            if (vanityWarmLight) vanityWarmLight.intensity = 1.48f;
            cam.SetGrade(horrorBlend: 0f, warmthShift: 0.14f, exposure: 1.03f);

            // =====================================================================
            // SHOT 29 — VOW & AUTHENTIC 3-TAP WOODEN DOOR KNOCK + RACK FOCUS! [13.5s]
            // Clips: S28_Groom_01 (7.39s), 3-tap knock, S29_Bride_03 (4.19s)
            // =====================================================================
            var s29Cues = new[]
            {
                new CinematicCue(0.03f, DialogueSpeaker.Groom, "Vanna", "I swore before your mother and our ancestors today—as long as I breathe, nothing in this world will ever hurt you.", "S28_Groom_01"),
                new CinematicCue(0.65f, DialogueSpeaker.Bride, "Bopha", "Shh—listen, someone's knocking. I bet that's Mom coming to check on us!", "S29_Bride_03"),
            };
            Vector3 s29P0 = new(-6.26f, 25.05f, 26.08f);
            Vector3 s29P1 = new(-6.08f, 25.04f, 25.98f);
            Vector3 s29P2 = new(-5.90f, 25.03f, 25.88f);
            Vector3 s29Look = new(-6.26f, 24.78f, 23.85f);
            bool knockTriggered = false;

            yield return ctx.RunDialogueShot("S29_Room_CoupleHeartToHeart", 13.5f, s29Cues, (u, dt) =>
            {
                if (!knockTriggered && u >= 0.58f)
                {
                    knockTriggered = true;
                    cam.ForceSnapNextFrame();
                    ctx.Audio.PlayWoodenDoorKnock(0.68f);
                    cam.TriggerImpulse(0.014f, 0.48f, 1.8f);
                }
                // Keep the bedroom door CLOSED through the knock so Mother physically appears AS the door swings open in S30!
                Comfort(1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.575f, .64f, u)));
                if (cast.Groom)
                {
                    float back = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.685f, .94f, u));
                    Vector3 at = Vector3.Lerp(besideChair, GroomBedSeatPos, back);
                    at.y = Mathf.Lerp(besideChair.y, GroomBedSeatPos.y, Mathf.InverseLerp(.94f, .98f, u));
                    Quaternion away = Quaternion.LookRotation(Vector3.ProjectOnPlane(GroomBedSeatPos - besideChair, Vector3.up));
                    Quaternion facing = Quaternion.Slerp(faceChair, away, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.605f, .692f, u)));
                    facing = Quaternion.Slerp(facing, groomFaceBride, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.867f, .944f, u)));
                    cast.Groom.transform.SetPositionAndRotation(at, facing);
                    cast.Groom.mode = u < .685f ? KhmerAnimMode.StandingConverse :
                        u < .946f ? KhmerAnimMode.WalkNatural : KhmerAnimMode.SeatedConverse;
                }
                if (u > 0.60f)
                {
                    Vector3 doorLook = DoorThresholdPos + Vector3.up * 1.45f;
                    if (cast.Bride) { cast.Bride.mode = KhmerAnimMode.SeatedConverse; cast.Bride.lookWorldPos = doorLook; }
                    if (cast.Groom) cast.Groom.lookWorldPos = doorLook;
                }
                else
                {
                    if (cast.Bride) { cast.Bride.mode = KhmerAnimMode.SeatedConverse; cast.Bride.lookWorldPos = GroomHead(); }
                    if (cast.Groom) cast.Groom.lookWorldPos = BrideHead();
                }
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                if (!knockTriggered)
                {
                    Vector3 sharedEye = Vector3.Lerp(nearEye, new Vector3(-4.76f, 25.12f, 25.85f), u / .58f);
                    cam.SetLensTrack(33f, sharedEye, nearLook, 1.8f, .32f);
                    cam.SetCinemaPose(sharedEye, nearLook, Time.time, swayAmp: .0025f, rollAmp: .04f);
                    return;
                }
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s29P0, s29P1, s29P2, e);
                float rackToDoor = Mathf.Clamp01((u - 0.69f) / 0.24f);
                Vector3 look = Vector3.Lerp(s29Look, DoorThresholdPos + Vector3.up * 1.34f, rackToDoor * 0.36f);
                cam.SetRackFocus(Mathf.Lerp(19f, 20f, e), eye, s29Look, DoorThresholdPos + Vector3.up * 1.34f, rackToDoor, focusRange: 3.4f, bokehStrength: 0.24f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            });

            // =====================================================================
            // SHOT 30 — DOOR SWINGS OPEN AS MOTHER STEPS INSIDE; COUPLE GREETS IN SEATED SAMPEAH! [6.8s]
            // Mother is already standing right outside behind the closed door, appearing naturally AS it opens!
            // Clip: S30_Mother_01
            // =====================================================================
            if (bridalDoor && bridalDoor.isOpen) bridalDoor.Close();
            Comfort(0f);
            if (cast.Groom) cast.Groom.transform.SetPositionAndRotation(GroomBedSeatPos, groomFaceBride);
            float enterLen = CinematicCameraRig.MeasureSplineLength(MotherEnterPath);
            if (cast.Mother)
            {
                cast.Mother.gameObject.SetActive(true);
                cast.Mother.mode = KhmerAnimMode.WalkNatural;
                cast.Mother.emotion = KhmerEmotion.Joyful;
                cast.Mother.transform.SetPositionAndRotation(MotherEnterPath[0], Quaternion.LookRotation((MotherEnterPath[1] - MotherEnterPath[0]).normalized));
                cast.Mother.ResetMotionTracking();
                cast.Mother.SnapPoseImmediate();
            }
            bool s30DoorOpened = false;
            bool s30StepsPlayed = false;

            var s30Cues = new[]
            {
                new CinematicCue(0.14f, DialogueSpeaker.Mother, "Mother", "Still resting in here, you two? Everyone downstairs is having a wonderful time and asking for you!", "S30_Mother_01"),
            };
            Vector3 s30P0 = new(-5.90f, 25.10f, 25.55f);
            Vector3 s30P1 = new(-6.06f, 25.08f, 25.35f);
            Vector3 s30P2 = new(-6.20f, 25.06f, 25.15f);

            yield return ctx.RunDialogueShot("S30_Room_MotherEnters", 6.8f, s30Cues, (u, dt) =>
            {
                if (!s30DoorOpened && u >= 0.03f)
                {
                    s30DoorOpened = true;
                    if (bridalDoor && !bridalDoor.isOpen) bridalDoor.Open();
                    ctx.Audio.PlayDoorCreakOpen(0.26f);
                }
                if (!s30StepsPlayed && u >= 0.12f)
                {
                    s30StepsPlayed = true;
                    ctx.Audio.PlayWoodFootsteps(0.36f);
                }

                // Mother steps smoothly from right behind the closed door through the opening doorway as the door swings open!
                float walkU = Mathf.Clamp01((u - 0.05f) / 0.78f);
                Vector3 mp = CinematicCameraRig.SampleSplineAtDistance(MotherEnterPath, enterLen * Mathf.SmoothStep(0f, 1f, walkU), out Vector3 mFwd);
                mp.y = 23.70f;
                if (cast.Mother)
                {
                    if (walkU < 0.96f)
                    {
                        cast.Mother.mode = walkU > 0.01f ? KhmerAnimMode.WalkNatural : KhmerAnimMode.IdleWarm;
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

            // Lock Mother cleanly at her bedroom center conversation spot for S31B
            if (cast.Mother)
            {
                Vector3 mp = MotherEnterPath[MotherEnterPath.Length - 1];
                Vector3 toC = 0.5f * (GroomBedSeatPos + BrideVanityPos) - mp; toC.y = 0f;
                cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(toC.normalized));
            }

            // =====================================================================
            // SHOT 31B — MOTHER INVITES THEM TO CHANGE CLOTHES & DANCE; BOTH PROMISE! [15.8s]
            // Clips: S31_Mother_03 (6.89s), S31_Bride_04 (4.54s), S31_Groom_05 (3.23s)
            // =====================================================================
            var s31BCues = new[]
            {
                new CinematicCue(0.03f, DialogueSpeaker.Mother, "Mother", "Hurry and change into comfortable clothes, then come downstairs and dance happily with everyone!", "S31_Mother_03"),
                new CinematicCue(0.48f, DialogueSpeaker.Bride,  "Bopha",  "Okay, Mom! Give us just a few minutes and we'll come right down!", "S31_Bride_04"),
                new CinematicCue(0.78f, DialogueSpeaker.Groom,  "Vanna",  "Don't worry, Mom—we'll be right down on the dance floor with you!", "S31_Groom_05"),
            };
            int replyAngle = 0;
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
                int angle = u < 0.46f ? 0 : u < 0.76f ? 1 : 2;
                if (angle != replyAngle) { cam.ForceSnapNextFrame(); replyAngle = angle; }
                if (angle != 0)
                {
                    Portrait(angle == 1, angle == 1 ? (u - 0.46f) / 0.30f : (u - 0.76f) / 0.24f);
                    return;
                }
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s31BP0, s31BP1, s31BP2, e);
                Vector3 look = new(-6.22f, 24.82f, 23.55f);
                cam.SetLensTrack(Mathf.Lerp(19f, 20f, e), eye, MotherHead(), focusRange: 4.2f, bokehStrength: 0.20f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            }, captureAtU: 0.55f);

            // =====================================================================
            // SHOT 31C — MOTHER SMILES WARMLY & WALKS BACK OUT THE BEDROOM DOOR [5.4s]
            // Clip: S31_Mother_06 (4.32s)
            // =====================================================================
            float exitLen = CinematicCameraRig.MeasureSplineLength(MotherExitPath);
            ctx.Audio.PlayWoodFootsteps(0.36f);
            var s31CCues = new[]
            {
                new CinematicCue(0.05f, DialogueSpeaker.Mother, "Mother", "Alright, don't take too long! I'll be downstairs with Auntie Sreymom!", "S31_Mother_06"),
            };
            Vector3 s31CP0 = new(-6.10f, 25.06f, 25.45f);
            Vector3 s31CP1 = new(-6.18f, 25.04f, 25.18f);
            Vector3 s31CP2 = new(-6.24f, 25.02f, 24.92f);
            bool s31DoorClosed = false;
            Quaternion facingCouple = cast.Mother ? cast.Mother.transform.rotation : Quaternion.identity;

            yield return ctx.RunDialogueShot("S31C_Room_MotherExits", 5.8f, s31CCues, (u, dt) =>
            {
                if (cast.Mother)
                {
                    if (u < 0.24f)
                    {
                        cast.Mother.mode = KhmerAnimMode.StandingConverse;
                        cast.Mother.lookWorldPos = u < 0.17f ? 0.5f * (GroomHead() + BrideHead()) : DoorThresholdPos + Vector3.up * 1.5f;
                        cast.Mother.transform.rotation = Quaternion.Slerp(facingCouple,
                            Quaternion.LookRotation(MotherExitPath[1] - MotherExitPath[0]),
                            Mathf.SmoothStep(0f, 0.6f, (u - 0.18f) / 0.06f));
                    }
                    else
                    {
                        float outU = Mathf.Clamp01((u - 0.24f) / 0.60f);
                        Vector3 mp = CinematicCameraRig.SampleSplineAtDistance(MotherExitPath, exitLen * Mathf.SmoothStep(0f, 1f, outU), out Vector3 mFwd);
                        mp.y = 23.70f;
                        cast.Mother.mode = outU < 0.98f ? KhmerAnimMode.WalkNatural : KhmerAnimMode.IdleWarm;
                        cast.Mother.lookWorldPos = null;
                        Quaternion exitTurn = Quaternion.Slerp(facingCouple, Quaternion.LookRotation(mFwd),
                            Mathf.SmoothStep(0.6f, 1f, outU / 0.12f));
                        cast.Mother.transform.SetPositionAndRotation(mp, exitTurn);
                    }
                }
                // Close the bridal bedroom door smoothly behind Mother right as she steps outside!
                if (!s31DoorClosed && u >= 0.82f)
                {
                    s31DoorClosed = true;
                    if (bridalDoor && bridalDoor.isOpen) bridalDoor.Close();
                    ctx.Audio.PlayDoorCreakOpen(0.22f);
                }
                if (cast.Bride) { cast.Bride.mode = KhmerAnimMode.SeatedConverse; cast.Bride.lookWorldPos = MotherHead(); }
                if (cast.Groom) { cast.Groom.mode = KhmerAnimMode.SeatedConverse; cast.Groom.lookWorldPos = MotherHead(); }

                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s31CP0, s31CP1, s31CP2, e);
                Vector3 look = Vector3.Lerp(new Vector3(-6.18f, 24.85f, 23.10f), new Vector3(-6.45f, 24.80f, 21.85f), Mathf.SmoothStep(0f, 1f, u));
                cam.SetLensTrack(Mathf.Lerp(28f, 32f, e), eye, look, focusRange: 3.8f, bokehStrength: 0.22f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            });
            if (bridalDoor && bridalDoor.isOpen) bridalDoor.Close();
            if (cast.Mother) cast.Mother.gameObject.SetActive(false);

            // =====================================================================
            // SHOT 32 — BRIDE & GROOM SHARE WARM LAUGH -> SUBTLE LAMP FLICKER TO BLACK! [9.0s]
            // Clips: S32_Couple_01, S32_Couple_02
            // =====================================================================
            var s32Cues = new[]
            {
                new CinematicCue(0.05f, DialogueSpeaker.Groom, "Vanna", "Haha! Even after our wedding ceremony, Mom still bosses us around like kids!", "S32_Couple_01"),
                new CinematicCue(0.48f, DialogueSpeaker.Bride, "Bopha", "Hehe, hurry up and change then—if we're late, she'll send Auntie Sreymom back up here!", "S32_Couple_02"),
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
            if (bridalDoor && bridalDoor.isOpen) bridalDoor.Close();
            foreach (var lt in roomLights)
                if (lt) lt.gameObject.SetActive(false);

            // Scene boundary (Bridal Room Conversation -> Night Party)
            ctx.ConsumeSceneSkip();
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
