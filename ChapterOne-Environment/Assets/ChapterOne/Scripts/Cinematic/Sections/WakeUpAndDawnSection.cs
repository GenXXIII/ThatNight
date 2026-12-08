using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// ACT 0 — WAKE-UP SHOCK TO BRIDAL MIRROR WARMTH (ZERO GAMEPLAY — PURE CINEMA HOOK):
    /// Seamlessly bridges the Forest Nightmare smash-cut to black straight into the Khmer House Wedding:
    ///   1. S00A_WakeUp_ShockInBed    : 4:00 AM pitch black -> Nokia ringtone/vibration + Mom shouting outside ->
    ///                                  violent shock gasp bolt upright on mosquito-netted teak bridal bed!
    ///   2. S00B_Dawn_BrotherPhoneCall: 5:00 AM misty dawn rooster -> Bopha holding 2006 Nokia handset by the
    ///                                  sunlit wooden window listening to Brother's heartfelt apology.
    ///   3. S00C_Morning_MotherMirrorPrep: 6:00 AM golden sunrise -> Mother lovingly adjusting Bopha's royal
    ///                                  gold Sbai at the floral vanity mirror + first subtle glint of the
    ///                                  antique heirloom necklace -> smooth J-cut of Phleng Kar into Act I!
    /// </summary>
    public sealed class WakeUpAndDawnSection
    {
        static readonly Vector3 BedWakeSeatPos    = new(-8.36f, 23.86f, 24.45f);
        static readonly Vector3 VanityStandPos    = new(-5.25f, 23.70f, 24.22f);
        static readonly Vector3 BrideMirrorSeat   = new(-4.53f, 23.70f, 23.80f);
        static readonly Vector3 MotherMirrorSpot  = new(-5.14f, 23.70f, 24.42f);
        static readonly Vector3 MirrorFocusPt     = new(-3.90f, 24.82f, 24.00f);

        public IEnumerator Play(WeddingCinematicContext ctx)
        {
            var cast  = ctx.Cast;
            var props = ctx.Props;
            var cam   = ctx.Cam;

            var lights = new List<Light>(3);
            var tempProps = new List<GameObject>(2);

            Light SpawnLight(string name, Vector3 pos, float intensity, float range, Color color)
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
                lights.Add(lt);
                return lt;
            }

            Light bedsideLamp = null;
            Light windowDawnKey = null;
            GameObject heldNokia = null;

            GameObject dressingChairGo = GameObject.Find("Bridal Dressing Chair");
            Quaternion prevChairRot = dressingChairGo ? dressingChairGo.transform.rotation : Quaternion.identity;

            // =====================================================================
            // SHOT W01 — 4:00 AM SHOCK WAKE-UP IN BRIDAL BED (AFTER NIGHTMARE!)
            // 1) Pure pitch black: Nokia 2006 ringtone + vibration + Mom shouting outside (S02_MomDark_01)
            // 2) Instant visceral snap out of black: loud gasp + bedsheet rustle + adrenaline FOV surge!
            // =====================================================================
            yield return ctx.BlackBeat(0.18f, () =>
            {
                ctx.HideBanner();
                ctx.ClearSubtitle();
                ctx.Audio.DuckMusic(0f);
                ctx.Audio.DuckAmbience(0f);
                ctx.Audio.PlayNightInsects(0.18f);
                ctx.Audio.SetHorrorDrone(0.26f);

                if (ctx.Director && ctx.Director.lighting)
                    ctx.Director.lighting.ApplyStage(AtmosphereStage.Dawn4AM);

                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                cast.HideAllCoreGuests();
                cast.CleanupProcessionOnlyCast();

                if (cast.Groom)  cast.Groom.gameObject.SetActive(false);
                if (cast.Mother) cast.Mother.gameObject.SetActive(false);

                // Casual 4:00 AM bedroom sleepwear (hide golden wedding Sbai/crown/belt until Mother dresses her at 6:00 AM!)
                cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.AfternoonRoyal_BurgundyGold);
                cast.SetCoupleNightEscapeAttire(true);
                cast.SetHeroNecklaceVisible(false);
                SetBridalOrnamentsVisible(cast.Bride ? cast.Bride.transform : null, false);

                bedsideLamp   = SpawnLight("WakeBedsideLampKey", new Vector3(-9.35f, 24.85f, 23.15f), 1.45f, 6.2f, new Color(1.00f, 0.72f, 0.36f));
                windowDawnKey = SpawnLight("WakeWindowBlueFill", new Vector3(-5.10f, 25.35f, 24.45f), 0.78f, 7.5f, new Color(0.56f, 0.70f, 0.92f));

                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.enableFootIK = false;
                    cast.Bride.mode = KhmerAnimMode.BedShockWake;
                    cast.Bride.emotion = KhmerEmotion.Terrified;
                    cast.Bride.transform.SetPositionAndRotation(BedWakeSeatPos, Quaternion.Euler(0f, 118f, 0f));
                    cast.Bride.lookWorldPos = new Vector3(-6.20f, 24.90f, 23.20f);
                }
            });

            // Beat 1A (In Pure Black): Nokia phone ringing & vibrating + Mom urgently calling outside!
            ctx.Audio.PlayNokiaRing(0.32f);
            yield return ctx.RunDialogueShot("S00A0_WakeUp_DarkRingAndMom", 4.6f, new[]
            {
                new CinematicCue(0.10f, DialogueSpeaker.Mother, "Mother", "Bopha!! Are you awake yet?! Your phone has been ringing nonstop!", "S02_MomDark_01"),
            }, (u, dt) =>
            {
                ctx.SetHardBlack();
            }, captureAtU: 0.99f);

            // Beat 1B: INSTANT VISCERAL SHOCK SNAP OUT OF BLACK -> BOPHA BOLTS UPRIGHT PANTING!
            ctx.Audio.PlayShockGasp(0.76f);
            ctx.Audio.PlayBedsheetRustle(0.68f);
            ctx.Audio.SetHorrorDrone(0.10f);
            cam.TriggerImpulse(0.048f, -2.8f, 6.5f);

            var w01Cues = new[]
            {
                new CinematicCue(0.10f, DialogueSpeaker.Bride, "Bopha", "Huh...?! Just a nightmare... I'm awake, Mom! I'm coming!", "S02_Wake_01"),
                new CinematicCue(0.60f, DialogueSpeaker.Bride, "Bopha", "Wait—who's calling me at four in the morning? Is that Brother...?", "S02_OutBed_02"),
            };

            // Open East side of the teak bed — 100% unobstructed view of Bopha with ZERO bedpost in frame!
            Vector3 w1P0 = new(-7.12f, 24.88f, 24.48f);
            Vector3 w1P1 = new(-6.88f, 24.92f, 24.36f);
            Vector3 w1P2 = new(-6.64f, 24.96f, 24.22f);

            yield return ctx.RunDialogueShot("S00A_WakeUp_ShockInBed", 10.6f, w01Cues, (u, dt) =>
            {
                Vector3 bHead = (cast.Bride && cast.Bride.HeadBone) ? cast.Bride.HeadBone.position : BedWakeSeatPos + Vector3.up * 1.15f;
                if (cast.Bride)
                {
                    cast.Bride.mode = u < 0.68f ? KhmerAnimMode.BedShockWake : KhmerAnimMode.SeatedConverse;
                    cast.Bride.emotion = u < 0.35f ? KhmerEmotion.Terrified : KhmerEmotion.Uneasy;
                    // Glances frantically toward closed bedroom door, then locks onto the glowing ringing Nokia on the vanity!
                    cast.Bride.lookWorldPos = u < 0.45f
                        ? new Vector3(-6.62f, 24.90f, 21.30f)
                        : MirrorFocusPt;
                }

                // Cold lingering nightmare dread smoothly melts into warm 4:00 AM bedroom safety!
                float dread = Mathf.Pow(1f - Mathf.Clamp01(u * 1.45f), 1.8f);
                cam.SetGrade(
                    horrorBlend: dread * 0.56f,
                    warmthShift: Mathf.Lerp(0.12f, -0.22f, dread),
                    exposure: Mathf.Lerp(1.04f, 0.94f, dread));

                float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(w1P0, w1P1, w1P2, e);
                // Adrenaline wide FOV snap settling smoothly into intimate 46mm portrait lens
                float adrenalineFov = Mathf.Lerp(32f, 46f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.25f)));
                cam.SetLensTrack(adrenalineFov, eye, bHead, focusRange: 1.45f, bokehStrength: 0.44f);
                cam.SetCinemaPose(eye, bHead + Vector3.down * 0.04f, Time.time, swayAmp: Mathf.Lerp(0.014f, 0.004f, u), rollAmp: Mathf.Lerp(0.32f, 0.08f, u), dutchDeg: dread * -2.6f);
            }, captureAtU: 0.28f, fadeInDur: 0.10f, fadeOutDur: 0.32f, horrorFlashback: true);

            // =====================================================================
            // SHOT W02 — 5:00 AM DAWN WINDOW & BROTHER'S EMOTIONAL PHONE CALL
            // Distant village rooster + cool-gold dawn light + Bopha holding 2006 Nokia
            // =====================================================================
            yield return ctx.BlackBeat(0.24f, () =>
            {
                ctx.Audio.SetHorrorDrone(0f);
                ctx.Audio.PlayMorningBirds(0.24f);
                ctx.Audio.PlayDistantRooster(0.34f);

                ctx.Light.ApplySunrise();
                if (bedsideLamp)   { bedsideLamp.intensity = 0.85f; }
                if (windowDawnKey) { windowDawnKey.color = new Color(1.00f, 0.86f, 0.64f); windowDawnKey.intensity = 1.48f; }

                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.HoldNokiaPhone;
                    cast.Bride.emotion = KhmerEmotion.Worried;
                    cast.Bride.transform.SetPositionAndRotation(VanityStandPos, Quaternion.Euler(0f, 76f, 0f));
                    cast.Bride.lookWorldPos = MirrorFocusPt + new Vector3(1.2f, 0.15f, -0.4f);
                    heldNokia = AttachHandheldNokiaProp(cast.Bride.transform, props);
                    if (heldNokia) tempProps.Add(heldNokia);
                }
            });

            var w02Cues = new[]
            {
                new CinematicCue(0.04f, DialogueSpeaker.Brother, "Brother", "Hey... Happy wedding day, little sister. Are you ready for your big day?", "S04_Phone_02"),
                new CinematicCue(0.27f, DialogueSpeaker.Bride,   "Bopha",   "I really thought you would be here today... I've been waiting for you.", "S04_Phone_05"),
                new CinematicCue(0.56f, DialogueSpeaker.Brother, "Brother", "I'm so sorry... This investigation reached a critical lead and I can't leave yet. I promise I'll come straight to you once it's done.", "S04_Phone_08"),
                new CinematicCue(0.84f, DialogueSpeaker.Brother, "Brother", "Enjoy your wedding day, okay? Take care of yourself... and congratulations.", "S04_Phone_12"),
            };

            Vector3 w2P0 = new(-4.08f, 25.12f, 23.22f);
            Vector3 w2P1 = new(-4.22f, 25.14f, 23.62f);
            Vector3 w2P2 = new(-4.46f, 25.14f, 24.08f);
            bool hangupPlayed = false;

            yield return ctx.RunDialogueShot("S00B_Dawn_BrotherPhoneCall", 17.5f, w02Cues, (u, dt) =>
            {
                Vector3 bHead = (cast.Bride && cast.Bride.HeadBone) ? cast.Bride.HeadBone.position : VanityStandPos + Vector3.up * 1.48f;
                if (cast.Bride)
                {
                    cast.Bride.mode = KhmerAnimMode.HoldNokiaPhone;
                    cast.Bride.emotion = u < 0.78f ? KhmerEmotion.Worried : KhmerEmotion.Joyful;
                }
                if (!hangupPlayed && u > 0.94f)
                {
                    hangupPlayed = true;
                    ctx.Audio.PlayNokiaCallEnded(0.36f);
                }

                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(w2P0, w2P1, w2P2, e);
                cam.SetLensTrack(Mathf.Lerp(48f, 56f, e), eye, bHead, focusRange: 1.35f, bokehStrength: 0.44f);
                cam.SetCinemaPose(eye, bHead + Vector3.down * 0.03f, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            }, captureAtU: 0.45f, fadeInDur: 0.30f, fadeOutDur: 0.35f);

            if (heldNokia) heldNokia.SetActive(false);

            // =====================================================================
            // SHOT W03 — 6:00 AM BRIDAL MIRROR WARMTH WITH MOTHER + HEIRLOOM NECKLACE GLINT
            // Emotional Mother-Daughter bond before stepping out into the grand Khmer House Wedding!
            // =====================================================================
            yield return ctx.BlackBeat(0.32f, () =>
            {
                ctx.Light.ApplySunrise();
                ctx.Audio.PlayPhlengKar(0.24f); // Warm J-cut of Phleng Kar bridging into the wedding!
                ctx.Audio.PlayMorningBirds(0.20f);

                // Transform Bopha into her breathtaking Royal Khmer Morning Bridal attire + Antique Heirloom Necklace!
                SetBridalOrnamentsVisible(cast.Bride ? cast.Bride.transform : null, true);
                cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.MorningProcession_GoldMaroon);
                cast.SetCoupleNightEscapeAttire(false);
                cast.SetHeroNecklaceVisible(true);

                if (bedsideLamp)   { bedsideLamp.intensity = 1.15f; bedsideLamp.color = new Color(1.0f, 0.84f, 0.56f); }
                if (windowDawnKey) { windowDawnKey.transform.position = new Vector3(-4.25f, 25.45f, 23.60f); windowDawnKey.intensity = 1.68f; windowDawnKey.color = new Color(1.0f, 0.90f, 0.68f); }

                if (dressingChairGo)
                    dressingChairGo.transform.rotation = Quaternion.Euler(0f, 72f, 0f);

                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.enableFootIK = false;
                    cast.Bride.mode = KhmerAnimMode.BrideMirrorTouchUp;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.transform.SetPositionAndRotation(BrideMirrorSeat, Quaternion.Euler(0f, 72f, 0f));
                    cast.Bride.lookWorldPos = MirrorFocusPt;
                }
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.enableFootIK = false;
                    cast.Mother.mode = KhmerAnimMode.MirrorAdjustSbai;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    Vector3 toBride = BrideMirrorSeat - MotherMirrorSpot; toBride.y = 0f;
                    cast.Mother.transform.SetPositionAndRotation(MotherMirrorSpot, Quaternion.LookRotation(toBride.normalized));
                    cast.Mother.lookWorldPos = BrideMirrorSeat + Vector3.up * 1.15f;
                }
            });

            var w03Cues = new[]
            {
                new CinematicCue(0.04f, DialogueSpeaker.Mother, "Mother", "Look at you, sweetheart... My little girl is growing up so beautifully today.", "S05_Prep_10"),
                new CinematicCue(0.42f, DialogueSpeaker.Bride,  "Bopha",  "Mom, don't cry... I'll still come home to visit you all the time.", "S05_Prep_06"),
                new CinematicCue(0.76f, DialogueSpeaker.Bride,  "Bopha",  "I love you, Mom.", "S05_Prep_11"),
                new CinematicCue(0.87f, DialogueSpeaker.Mother, "Mother", "I love you too, my sweet daughter.", "S05_Prep_12"),
            };

            // Warm unobstructed 3/4 side-front angle capturing BOTH Mother's full loving face AND Bopha's bridal smile + necklace!
            Vector3 w3P0 = new(-3.68f, 25.18f, 22.34f);
            Vector3 w3P1 = new(-3.98f, 25.15f, 22.54f);
            Vector3 w3P2 = new(-4.26f, 25.12f, 22.72f);

            yield return ctx.RunDialogueShot("S00C_Morning_MotherMirrorPrep", 12.2f, w03Cues, (u, dt) =>
            {
                Vector3 bHead = (cast.Bride && cast.Bride.HeadBone) ? cast.Bride.HeadBone.position : BrideMirrorSeat + Vector3.up * 1.16f;
                Vector3 mHead = (cast.Mother && cast.Mother.HeadBone) ? cast.Mother.HeadBone.position : MotherMirrorSpot + Vector3.up * 1.48f;
                if (cast.Bride)
                {
                    cast.Bride.mode = u < 0.36f ? KhmerAnimMode.BrideMirrorTouchUp : KhmerAnimMode.SeatedConverse;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.lookWorldPos = u < 0.34f ? MirrorFocusPt : mHead;
                }
                if (cast.Mother)
                {
                    cast.Mother.mode = u < 0.48f ? KhmerAnimMode.MirrorAdjustSbai : KhmerAnimMode.StandingConverse;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    cast.Mother.lookWorldPos = bHead;
                }

                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(w3P0, w3P1, w3P2, e);
                Vector3 pairLook = Vector3.Lerp(0.50f * bHead + 0.50f * mHead, bHead + Vector3.down * 0.10f, Mathf.SmoothStep(0.62f, 1.0f, e));
                cam.SetLensTrack(Mathf.Lerp(34f, 44f, e), eye, pairLook, focusRange: 1.95f, bokehStrength: 0.36f);
                cam.SetCinemaPose(eye, pairLook, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            }, captureAtU: 0.50f, fadeInDur: 0.36f, fadeOutDur: 0.45f);

            SetBridalOrnamentsVisible(cast.Bride ? cast.Bride.transform : null, true);

            if (dressingChairGo)
                dressingChairGo.transform.rotation = prevChairRot;
            foreach (var p in tempProps) if (p) p.SetActive(false);
            foreach (var lt in lights)   if (lt) lt.gameObject.SetActive(false);
        }

        static void SetBridalOrnamentsVisible(Transform brideRoot, bool visible)
        {
            if (!brideRoot) return;
            foreach (var r in brideRoot.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name;
                if (n.IndexOf("Sbai", System.StringComparison.OrdinalIgnoreCase) >= 0
                 || n.IndexOf("Crown", System.StringComparison.OrdinalIgnoreCase) >= 0
                 || n.IndexOf("Mokot", System.StringComparison.OrdinalIgnoreCase) >= 0
                 || n.IndexOf("Belt", System.StringComparison.OrdinalIgnoreCase) >= 0
                 || n.IndexOf("Bangle", System.StringComparison.OrdinalIgnoreCase) >= 0
                 || n.IndexOf("HairPin", System.StringComparison.OrdinalIgnoreCase) >= 0
                 || n.IndexOf("Earring", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    r.enabled = visible;
                }
            }
        }

        static GameObject AttachHandheldNokiaProp(Transform brideRoot, CinematicPropFactory props)
        {
            Transform rHand = FindDeep(brideRoot, "Bip01 R Hand");
            if (!rHand) return null;

            var phone = new GameObject("Cinematic Handheld 2006 Nokia");
            phone.transform.SetParent(rHand, false);
            phone.transform.localPosition = new Vector3(-0.062f, 0.018f, 0.014f);
            phone.transform.localRotation = Quaternion.Euler(8f, 18f, -72f);

            Material bodyMat = props.MakeMat(new Color(0.11f, 0.13f, 0.19f), 0.45f, 0.25f);
            Material lcdMat  = props.MakeMat(new Color(0.45f, 0.86f, 0.48f), 0.72f, 0.05f);
            lcdMat.EnableKeyword("_EMISSION");
            lcdMat.SetColor("_EmissionColor", new Color(0.32f, 0.88f, 0.38f) * 1.35f);

            props.AddPart(phone.transform, "NokiaBody",  Vector3.zero, new Vector3(0.045f, 0.108f, 0.018f), bodyMat, PrimitiveType.Cube);
            props.AddPart(phone.transform, "NokiaLcd",   new Vector3(0f, 0.022f, 0.0098f), new Vector3(0.034f, 0.032f, 0.003f), lcdMat, PrimitiveType.Cube);
            props.AddPart(phone.transform, "NokiaFrame", new Vector3(0f, 0.022f, 0.0085f), new Vector3(0.039f, 0.038f, 0.003f), props.Silver, PrimitiveType.Cube);
            props.AllCreated.Add(phone);
            return phone;
        }

        static Transform FindDeep(Transform parent, string targetName)
        {
            if (!parent) return null;
            if (parent.name == targetName) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindDeep(parent.GetChild(i), targetName);
                if (found) return found;
            }
            return null;
        }
    }
}
