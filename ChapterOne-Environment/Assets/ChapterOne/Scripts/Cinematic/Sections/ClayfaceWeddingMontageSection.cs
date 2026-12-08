using System;
using System.Collections;
using System.Collections.Generic;
using ThatNight.ChapterOne.Remake;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// Brand-new Clayface (2026) Trailer-inspired Opening Core running directly inside the high-detail
    /// authored ChapterOneEnvironment.unity world (ZERO top-left text banners, ZERO slow slideshow!):
    ///   1. Hae Kon Komlos Arrival (HaeKonKomlosMarch.wav) up HillRoad -> Groom halts in front of entrance!
    ///   2. Dynamic Music Drop -> Bride steps out at top of real stilt-house wooden stairs (HouseStairPath)!
    ///   3. Accelerating Clayface-Style Alternating Loop:
    ///        Bride CU -> Groom CU -> [Gap 1: Pic01 Count Fruits] ->
    ///        Bride Walking Down Stairs -> Groom Reaction -> [Gap 2: Ring Exchange] -> [Gap 3: Monk Blessing] ->
    ///        Bride Eyes ECU -> Groom Eyes ECU -> [Gap 4: Pic04 Hair-Cutting + Isolated Snip!] ->
    ///        Bride Stepping Off Bottom Stair -> [Gap 5: Bok Lak & Phka Sla + Mortar Pound] ->
    ///        Groom Stepping Forward -> [Gap 6: Chong Dai & Bach Pka Blossoms] ->
    ///        4 Rapid 0.85s Bride <-> Groom Micro-Cuts!
    ///   4. Dramatic Edge-Profile Sampeah Climax:
    ///        Groom-Side Edge -> Bride-Side Edge -> Wider Symmetrical Side-Profile Pull-Out
    ///        riding ClayfaceHighTensionRiser.wav -> Colossal Musical Impact Slam ->
    ///        EXACT 1.80 SECONDS OF PURE BLACK SCREEN + COMPLETE DEAD SILENCE!
    /// Hands directly into EntranceDisplaySection's explosive Beat-1 Khmer Disco front-entrance reveal!
    /// </summary>
    public sealed class ClayfaceWeddingMontageSection
    {
        sealed class RoadWalker
        {
            public KhmerHumanAnimator Anim;
            public float RelArcOffset;
            public float LatOffset;
        }

        public IEnumerator Play(WeddingCinematicContext ctx)
        {
            var cast  = ctx.Cast;
            var props = ctx.Props;
            var cam   = ctx.Cam;

            ctx.HideBanner();
            ctx.ClearSubtitle();

            // Create / attach Picture Overlay cleanly to Director for full-frame Wedding Event Picture transitions!
            RemakePictureOverlay picOverlay = ctx.Director ? ctx.Director.ActivePictureOverlay : null;
            GameObject overlayHost = null;
            if (picOverlay == null && ctx.Director != null)
            {
                overlayHost = new GameObject("ClayfaceWeddingPictureOverlay");
                overlayHost.transform.SetParent(ctx.Director.transform, false);
                picOverlay = overlayHost.AddComponent<RemakePictureOverlay>();
                ctx.Director.ActivePictureOverlay = picOverlay;
                props.AllCreated.Add(overlayHost);
            }

            // Build HillRoad procession spline & exact stair raycast sampler
            Vector3[] roadSpline = SiteLayout.BuildHillRoadSpline(
                startProgress: 0.34f,
                endProgress: 1.00f,
                samples: 36,
                new Vector3(0.0f, SiteLayout.HillElevation - 0.12f, -14.2f));
            float roadLen = CinematicCameraRig.MeasureSplineLength(roadSpline);

            var stairHits = new RaycastHit[16];
            float SampleStairY(float x, float z, float splineY)
            {
                int n = Physics.RaycastNonAlloc(new Vector3(x, splineY + 0.90f, z), Vector3.down, stairHits, 1.80f);
                float best = splineY;
                float bestDiff = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    var col = stairHits[i].collider;
                    if (!col || col.isTrigger || col.GetComponentInParent<KhmerHumanAnimator>() != null) continue;
                    if (stairHits[i].normal.y < 0.65f) continue;
                    float hy = stairHits[i].point.y;
                    if (hy < 20.75f || hy > 24.15f) continue;
                    float diff = Mathf.Abs(hy - splineY);
                    if (diff < bestDiff) { bestDiff = diff; best = hy; }
                }
                return best;
            }

            Vector3 SampleBrideStairPos(float u, out Vector3 forwardDir)
            {
                Vector3 raw = CinematicCameraRig.SampleSmoothSpline(MorningWeddingSection.HouseStairPath, Mathf.Clamp01(u), out forwardDir);
                return new Vector3(raw.x, SampleStairY(raw.x, raw.z, raw.y), raw.z);
            }

            // Groom stands waiting in front of the wedding entrance facing +Z straight toward the wooden house stairs!
            Vector3 groomEntPos = new Vector3(0.0f, CinematicCameraRig.GroundHeightAt(0.0f, -13.4f, SiteLayout.HillElevation) + 0.02f, -13.4f);
            Vector3 stairTopPt  = MorningWeddingSection.HouseStairPath[0];
            Vector3 stairBotPt  = MorningWeddingSection.HouseStairPath[MorningWeddingSection.HouseStairPath.Length - 1];
            // Courtyard convergence point cleanly between marquee poles for razor-clean symmetrical Sampeah!
            Vector3 sampeahMid  = new Vector3(0.0f, CinematicCameraRig.GroundHeightAt(0.0f, -6.65f, SiteLayout.HillElevation) + 0.02f, -6.65f);
            Vector3 groomMeet   = new Vector3(0.0f, CinematicCameraRig.GroundHeightAt(0.0f, -7.75f, SiteLayout.HillElevation) + 0.02f, -7.75f);
            Vector3 brideMeet   = new Vector3(0.0f, CinematicCameraRig.GroundHeightAt(0.0f, -5.55f, SiteLayout.HillElevation) + 0.02f, -5.55f);

            var walkers = new List<RoadWalker>(28);
            var houseWarmGo = new GameObject("ClayfaceCeremonyVignetteLight");
            props.AllCreated.Add(houseWarmGo);
            var houseWarmLt = houseWarmGo.AddComponent<Light>();
            houseWarmLt.type = LightType.Point;
            houseWarmLt.color = new Color(1.0f, 0.89f, 0.68f);
            houseWarmLt.intensity = 1.45f;
            houseWarmLt.range = 12f;
            houseWarmGo.SetActive(false);

            // =========================================================================
            // C01 - C02: HAE KON KOMLOS PROCESSION (Vibrant HaeKonKomlosMarch.wav!)
            // =========================================================================
            yield return ctx.BlackBeat(0.24f, () =>
            {
                ctx.HideBanner();
                ctx.Light.ApplySunrise();
                ctx.Audio.PlayHaeKonKomlosMarch(0.80f);
                ctx.Audio.PlayMorningBirds(0.22f);
                ctx.Audio.PlayCrowdAmbience(0.32f);

                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                cast.HideAllCoreGuests();
                cast.CleanupProcessionOnlyCast();
                cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.MorningProcession_GoldMaroon);
                cast.SetCoupleNightEscapeAttire(false);
                cast.SetHeroNecklaceVisible(true);

                if (cast.Bride) cast.Bride.gameObject.SetActive(false);
                if (cast.Mother) cast.Mother.gameObject.SetActive(false);
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.enableFootIK = true;
                    cast.Groom.mode = KhmerAnimMode.WalkNatural;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                }

                // Spawn 24 joyful Khmer procession relatives carrying fruit trays behind Groom Vanna!
                KhmerCharacterStyle[] maleStyles = {
                    KhmerCharacterStyle.GuestMale1_ElderAcharWhite, KhmerCharacterStyle.GuestMale2_YoungFriendNavy,
                    KhmerCharacterStyle.GuestMale3_UncleBurgundyKrama, KhmerCharacterStyle.GuestMale4_YoungCousinOlive,
                    KhmerCharacterStyle.GuestMale5_SeniorUncleGlasses
                };
                KhmerCharacterStyle[] femStyles = {
                    KhmerCharacterStyle.GuestFemale1_EmeraldBridesmaid, KhmerCharacterStyle.GuestFemale2_LotusPinkCousin,
                    KhmerCharacterStyle.GuestFemale3_PeacockBobFriend, KhmerCharacterStyle.GuestFemale4_MarigoldAuntKrama,
                    KhmerCharacterStyle.GuestFemale5_PurpleElderAunt
                };
                for (int i = 0; i < 24; i++)
                {
                    bool male = (i % 2 == 0);
                    var st = male ? maleStyles[(i / 2) % maleStyles.Length] : femStyles[(i / 2) % femStyles.Length];
                    var a = cast.SpawnProcessionOnlyActor(male, st,
                        $"HaeKonWalker_{i}", phase: i * 0.41f, castShadows: i < 10, uniqueVariantId: i + 1);
                    if (!a) continue;
                    a.enableFootIK = i < 8;
                    a.mode = (i % 3 == 0) ? KhmerAnimMode.CarryTrayWalk : KhmerAnimMode.WalkNatural;
                    a.emotion = KhmerEmotion.Joyful;
                    if (i % 3 == 0) props.CreateKhmerOfferingTray(a.transform, i, i < 10);
                    int row = (i / 2) + 1;
                    float lat = (i % 2 == 0 ? -1.15f : 1.15f) + Mathf.Sin(i * 1.7f) * 0.22f;
                    walkers.Add(new RoadWalker { Anim = a, RelArcOffset = -row * 1.55f - 1.1f, LatOffset = lat });
                }
            });

            void PositionProcession(float leadArc)
            {
                Vector3 gPos = CinematicCameraRig.SampleSplineAtDistance(roadSpline, leadArc, out Vector3 gFwd);
                if (cast.Groom)
                {
                    float gy = SiteLayout.HillHeight(gPos.x, gPos.z) + 0.02f;
                    cast.Groom.transform.SetPositionAndRotation(new Vector3(gPos.x, gy, gPos.z), Quaternion.LookRotation(gFwd, Vector3.up));
                }
                foreach (var w in walkers)
                {
                    float s = Mathf.Clamp(leadArc + w.RelArcOffset, 0.5f, roadLen - 0.5f);
                    Vector3 c = CinematicCameraRig.SampleSplineAtDistance(roadSpline, s, out Vector3 fwd);
                    Vector3 r = Vector3.Cross(Vector3.up, fwd).normalized;
                    Vector3 p = c + r * w.LatOffset;
                    p.y = SiteLayout.HillHeight(p.x, p.z) + 0.02f;
                    w.Anim.transform.SetPositionAndRotation(p, Quaternion.LookRotation(fwd, Vector3.up));
                }
            }

            // C01 (4.0s): Sweeping High Crane over Hae Kon Komlos Climbing HillRoad!
            yield return ctx.RunShot("C01_HaeKonKomlos_Crane", 4.0f, (u, dt) =>
            {
                float leadS = Mathf.Lerp(roadLen * 0.58f, roadLen * 0.78f, u);
                PositionProcession(leadS);
                Vector3 gPos = cast.Groom ? cast.Groom.transform.position : groomEntPos;
                float e = CinematicCameraRig.CinemaEase(u, 0.12f);
                Vector3 eye = gPos + new Vector3(Mathf.Lerp(4.2f, -2.2f, e), Mathf.Lerp(6.2f, 3.8f, e), Mathf.Lerp(9.5f, 6.2f, e));
                cam.SetLensTrack(Mathf.Lerp(42f, 48f, e), eye, gPos + Vector3.up * 1.1f, 4.5f, 0.20f);
                cam.SetCinemaPose(eye, gPos + Vector3.up * 1.1f, Time.time, 0.005f, 0.08f);
            }, fadeInDur: 0.40f, captureAtU: 0.52f);

            // C02 (4.2s): Low Heroic Groom Lead Arriving at Entrance + Achar's Joyful Khmer Welcome!
            ctx.Audio.PlayFootsteps(0.32f);
            yield return ctx.RunDialogueShot("C02_HaeKonKomlos_GroomLead", 4.2f, new[]
            {
                new CinematicCue(0.08f, DialogueSpeaker.Guest, "Achar", "The groom's procession has arrived! Welcome to the bride's home with blessings!", "C01_Achar_01")
            }, (u, dt) =>
            {
                float leadS = Mathf.Lerp(roadLen * 0.78f, roadLen * 0.99f, u);
                PositionProcession(leadS);
                Vector3 gPos = cast.Groom ? cast.Groom.transform.position : groomEntPos;
                Vector3 gFwd = cast.Groom ? cast.Groom.transform.forward : Vector3.forward;
                Vector3 gRight = cast.Groom ? cast.Groom.transform.right : Vector3.right;
                float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                Vector3 eye = gPos + gFwd * Mathf.Lerp(3.2f, 2.3f, e) + gRight * Mathf.Lerp(0.45f, -0.25f, e) + Vector3.up * 1.38f;
                Vector3 look = gPos + Vector3.up * 1.44f;
                cam.SetLensTrack(Mathf.Lerp(46f, 52f, e), eye, look, 2.4f, 0.34f);
                cam.SetCinemaPose(eye, look, Time.time, 0.008f, 0.12f);
            }, captureAtU: 0.55f);

            // =========================================================================
            // C03: GROOM HALTS AT ENTRANCE & LOOKS UP AT STILT HOUSE STAIRS (DYNAMIC MUSIC DROP!)
            // =========================================================================
            // Clayface dynamic drop: strip out HaeKonKomlos percussion -> soft floating Khim/Tro!
            ctx.Audio.PlayPhlengKar(0.34f, lowPassHz: 6200f);
            ctx.Audio.DuckAmbience(0.14f);

            if (cast.Groom)
            {
                cast.Groom.transform.SetPositionAndRotation(groomEntPos, Quaternion.LookRotation((stairTopPt - groomEntPos).normalized, Vector3.up));
                cast.Groom.transform.eulerAngles = new Vector3(0f, cast.Groom.transform.eulerAngles.y, 0f);
                cast.Groom.mode = KhmerAnimMode.IdleWarm;
                cast.Groom.emotion = KhmerEmotion.Joyful;
                cast.Groom.lookWorldPos = stairTopPt + Vector3.up * 1.45f;
            }
            if (cast.Bride)
            {
                cast.Bride.gameObject.SetActive(true);
                cast.Bride.enableFootIK = false;
                Vector3 bPos = SampleBrideStairPos(0.0f, out Vector3 bDir);
                cast.Bride.transform.SetPositionAndRotation(bPos, Quaternion.LookRotation(bDir, Vector3.up));
                cast.Bride.mode = KhmerAnimMode.WalkStairsDown;
                cast.Bride.emotion = KhmerEmotion.Joyful;
                cast.Bride.lookWorldPos = groomEntPos + Vector3.up * 1.50f;
            }
            cast.SnapAllPosesImmediate();

            Vector3 gHead0 = (cast.Groom && cast.Groom.HeadBone) ? cast.Groom.HeadBone.position : groomEntPos + Vector3.up * 1.56f;
            Vector3 gToHouse = (stairTopPt - groomEntPos); gToHouse.y = 0f; gToHouse.Normalize();
            Vector3 gRight0 = Vector3.Cross(Vector3.up, gToHouse).normalized;

            // C03 (3.6s): Over-the-Shoulder from Groom at Entrance gazing up toward Wooden House Stairs!
            yield return ctx.RunShot("C03_GroomAtEntrance_LooksUpStairs", 3.6f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                Vector3 eye = groomEntPos - gToHouse * Mathf.Lerp(1.55f, 1.25f, e) + gRight0 * 0.56f + Vector3.up * 1.62f;
                Vector3 look = Vector3.Lerp(stairTopPt + Vector3.up * 0.6f, stairTopPt + Vector3.up * 1.35f, e);
                cam.SetLensTrack(Mathf.Lerp(42f, 48f, e), eye, look, 18f, 0.22f);
                cam.SetCinemaPose(eye, look, Time.time, 0.003f, 0.05f);
            }, captureAtU: 0.52f);

            // =========================================================================
            // C04: BRIDE STEPS OUT AT TOP OF WOODEN STAIRS (Isolated Wood Stair Creak!)
            // =========================================================================
            ctx.Audio.PlayWoodStairCreak(0.82f);
            ctx.Audio.PlayPhlengKar(0.54f, lowPassHz: 22000f);
            yield return ctx.RunShot("C04_BrideStepsOut_TopStairs", 3.8f, (u, dt) =>
            {
                Vector3 bp = SampleBrideStairPos(Mathf.Lerp(0.0f, 0.12f, u), out Vector3 bDir);
                if (cast.Bride)
                {
                    cast.Bride.transform.SetPositionAndRotation(bp, Quaternion.LookRotation(bDir, Vector3.up));
                    cast.Bride.lookWorldPos = groomEntPos + Vector3.up * 1.50f;
                }
                Vector3 bHead = (cast.Bride && cast.Bride.HeadBone) ? cast.Bride.HeadBone.position : bp + Vector3.up * 1.48f;
                float e = CinematicCameraRig.CinemaEase(u, 0.12f);
                Vector3 eye = bp + bDir * Mathf.Lerp(2.85f, 2.15f, e) + Vector3.Cross(Vector3.up, bDir).normalized * 0.55f + Vector3.up * Mathf.Lerp(0.65f, 1.05f, e);
                cam.SetLensTrack(Mathf.Lerp(46f, 54f, e), eye, bHead, 2.2f, 0.36f);
                cam.SetCinemaPose(eye, bHead - Vector3.up * 0.06f, Time.time, 0.003f, 0.06f);
            }, captureAtU: 0.55f);

            // =========================================================================
            // C05 - C19: THE SIGNATURE CLAYFACE-STYLE ALTERNATING BRIDE <-> GROOM LOOP
            //            WITH 6 MORNING-TO-AFTERNOON WEDDING EVENT GAPS IN BETWEEN!
            // =========================================================================

            // Helper: Bride Stair Close-Up / Tracking Shot
            IEnumerator RunBrideStairBeat(string id, float dur, float u0, float u1, float dist, float side, float yOff, float fov0, float fov1, float capU = 0.5f)
            {
                yield return ctx.RunShot(id, dur, (u, dt) =>
                {
                    Vector3 bp = SampleBrideStairPos(Mathf.Lerp(u0, u1, u), out Vector3 bDir);
                    if (cast.Bride)
                    {
                        cast.Bride.gameObject.SetActive(true);
                        cast.Bride.mode = u1 >= 0.99f && u > 0.88f ? KhmerAnimMode.WalkNatural : KhmerAnimMode.WalkStairsDown;
                        cast.Bride.transform.SetPositionAndRotation(bp, Quaternion.LookRotation(bDir, Vector3.up));
                        cast.Bride.lookWorldPos = groomEntPos + Vector3.up * 1.52f;
                    }
                    Vector3 bHead = (cast.Bride && cast.Bride.HeadBone) ? cast.Bride.HeadBone.position : bp + Vector3.up * 1.48f;
                    Vector3 bEyes = bHead + Vector3.up * 0.13f;
                    Vector3 bRight = Vector3.Cross(Vector3.up, bDir).normalized;
                    float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                    // Anchor eye-level directly from bEyes on tight close-ups (dist < 1.3m) so ECUs look straight into Bopha's eyes!
                    float eyeY = dist < 1.30f ? bEyes.y : (bp.y + yOff);
                    Vector3 eye = new Vector3(bp.x, eyeY, bp.z) + bDir * Mathf.Lerp(dist, dist * 0.90f, e) + bRight * side;
                    Vector3 lookTgt = dist < 1.30f ? bEyes : (bHead + Vector3.up * 0.06f);
                    cam.SetLensTrack(Mathf.Lerp(fov0, fov1, e), eye, lookTgt, dist, 0.44f);
                    cam.SetCinemaPose(eye, lookTgt, Time.time, 0.003f, 0.05f);
                }, captureAtU: capU);
            }

            // Helper: Groom Entrance Reaction / Close-Up Shot
            IEnumerator RunGroomBeat(string id, float dur, float dist, float side, float yOff, float fov0, float fov1, float capU = 0.5f)
            {
                yield return ctx.RunShot(id, dur, (u, dt) =>
                {
                    if (cast.Groom)
                    {
                        cast.Groom.gameObject.SetActive(true);
                        cast.Groom.transform.position = groomEntPos;
                        cast.Groom.mode = KhmerAnimMode.IdleWarm;
                        cast.Groom.emotion = KhmerEmotion.Joyful;
                        cast.Groom.lookWorldPos = stairTopPt + Vector3.up * 0.8f;
                    }
                    Vector3 gHead = (cast.Groom && cast.Groom.HeadBone) ? cast.Groom.HeadBone.position : groomEntPos + Vector3.up * 1.56f;
                    float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                    Vector3 eye = groomEntPos + gToHouse * Mathf.Lerp(dist, dist * 0.88f, e) + gRight0 * side + Vector3.up * yOff;
                    cam.SetLensTrack(Mathf.Lerp(fov0, fov1, e), eye, gHead, dist, 0.46f);
                    cam.SetCinemaPose(eye, gHead - Vector3.up * 0.02f, Time.time, 0.002f, 0.04f);
                }, captureAtU: capU);
            }

            // Helper: Full-frame Wedding Event Picture Transition (if PNG exists in Resources/Remake/WeddingEventPictures/)!
            IEnumerator RunPictureEventGap(string shotId, string picResName, float dur, PictureTransitionStyle style, Vector2 pan, Action onStartAudio)
            {
                onStartAudio?.Invoke();
                float scaledDur = Mathf.Max(0.32f, dur * ctx.DurationScale) + 0.50f;
                picOverlay?.ShowPicture(picResName, scaledDur, style, pan);
                yield return ctx.RunShot(shotId, dur, (u, dt) =>
                {
                    picOverlay?.Advance(Time.deltaTime);
                }, captureAtU: 0.48f);
                picOverlay?.Hide();
            }

            // Helper: Clean Zero-Banner Live Golden 3D Ceremony Vignette (fallback if user hasn't dropped a custom PNG for that slot!)
            IEnumerator RunLiveCeremonyVignetteOrPicture(string shotId, string picResName, float dur, PictureTransitionStyle style, Vector2 pan, Action onStartAudio, Action setup3D, Action<float> update3D, Action restore3D)
            {
                if (Resources.Load<Texture2D>($"Remake/WeddingEventPictures/{picResName}") != null)
                {
                    yield return RunPictureEventGap(shotId, picResName, dur, style, pan, onStartAudio);
                    yield break;
                }
                onStartAudio?.Invoke();
                setup3D?.Invoke();
                cast.SnapAllPosesImmediate();
                yield return ctx.RunShot(shotId, dur, (u, dt) => update3D?.Invoke(u), fadeInDur: 0.12f, fadeOutDur: 0.12f, captureAtU: 0.50f);
                restore3D?.Invoke();
            }

            // ---- LOOP CYCLE 1: BRIDE CU -> GROOM CU -> [GAP 1: PIC01 COUNT FRUITS] ----
            ctx.Audio.PlayHaeKonKomlosMarch(0.64f);
            yield return RunBrideStairBeat("C05_Loop1_BrideCU", 2.5f, 0.14f, 0.28f, dist: 1.15f, side: -0.22f, yOff: 1.44f, fov0: 54f, fov1: 58f);
            yield return RunGroomBeat("C06_Loop1_GroomCU", 2.3f, dist: 1.12f, side: 0.24f, yOff: 1.54f, fov0: 54f, fov1: 58f);

            // GAP #1 — Pic01_CountFruits (Photorealistic Cambodian Ceremony Picture + Gold Light-Leak Transition!)
            yield return RunPictureEventGap("C07_Gap1_PicCountFruits", "Pic01_CountFruits", 2.2f,
                PictureTransitionStyle.GoldLightLeak, new Vector2(0.8f, 0f), () =>
                {
                    ctx.Audio.PlaySilkWhipWhoosh(0.62f);
                    ctx.Audio.PlayCrowdCheer(0.28f);
                });

            // ---- LOOP CYCLE 2: BRIDE WALKING DOWN MID-STAIRS -> GROOM REACTION -> [GAP 2: RING EXCHANGE] -> [GAP 3: MONK BLESSING] ----
            ctx.Audio.PlayWoodStairCreak(0.68f);
            yield return RunBrideStairBeat("C08_Loop2_BrideMidStairs", 2.3f, 0.32f, 0.54f, dist: 1.95f, side: 1.05f, yOff: 1.18f, fov0: 44f, fov1: 48f);
            yield return RunGroomBeat("C09_Loop2_GroomReaction", 1.9f, dist: 1.48f, side: -0.45f, yOff: 1.48f, fov0: 48f, fov1: 54f);

            // GAP #2 — Ring Exchange (Custom Pic02 OR Zero-Banner Live Golden 3D Ring Exchange Vignette!)
            Vector3 savedBridePos = cast.Bride ? cast.Bride.transform.position : stairTopPt;
            Quaternion savedBrideRot = cast.Bride ? cast.Bride.transform.rotation : Quaternion.identity;
            Vector3 savedGroomPos = cast.Groom ? cast.Groom.transform.position : groomEntPos;
            Quaternion savedGroomRot = cast.Groom ? cast.Groom.transform.rotation : Quaternion.identity;

            yield return RunLiveCeremonyVignetteOrPicture("C10_Gap2_RingExchange", "Pic02_RingExchange", 2.0f,
                PictureTransitionStyle.WhipPanRight, new Vector2(0.4f, 0f),
                () => { ctx.Audio.PlayPhlengKar(0.50f); ctx.Audio.PlayRingShimmer(0.78f); },
                setup3D: () =>
                {
                    houseWarmGo.SetActive(true);
                    houseWarmGo.transform.position = new Vector3(-2.65f, 25.45f, 16.5f);
                    if (cast.Bride) { cast.Bride.transform.SetPositionAndRotation(new Vector3(-3.30f, 23.72f, 17.55f), Quaternion.Euler(0f, 148f, 0f)); cast.Bride.mode = KhmerAnimMode.SeatedSampeahGreet; }
                    if (cast.Groom) { cast.Groom.transform.SetPositionAndRotation(new Vector3(-2.15f, 23.72f, 17.55f), Quaternion.Euler(0f, -148f, 0f)); cast.Groom.mode = KhmerAnimMode.BlessingReachSeated; }
                },
                update3D: u =>
                {
                    Vector3 mid = new Vector3(-2.72f, 24.75f, 17.42f);
                    Vector3 eye = Vector3.Lerp(new Vector3(-2.85f, 24.92f, 15.65f), new Vector3(-2.62f, 24.88f, 16.10f), u);
                    cam.SetLensTrack(56f, eye, mid, 1.8f, 0.44f);
                    cam.SetCinemaPose(eye, mid, Time.time, 0.002f, 0.04f);
                },
                restore3D: () =>
                {
                    houseWarmGo.SetActive(false);
                    if (cast.Bride) cast.Bride.transform.SetPositionAndRotation(savedBridePos, savedBrideRot);
                    if (cast.Groom) cast.Groom.transform.SetPositionAndRotation(savedGroomPos, savedGroomRot);
                });

            // GAP #3 — Monk Blessing & Holy Water (Custom Pic03 OR Zero-Banner Live Golden 3D Sacred Monks Vignette!)
            var monks = new List<KhmerHumanAnimator>(3);
            yield return RunLiveCeremonyVignetteOrPicture("C11_Gap3_MonkBlessing", "Pic03_MonkBlessing", 2.0f,
                PictureTransitionStyle.IncenseSmokeWipe, new Vector2(0f, -0.6f),
                () => { ctx.Audio.PlayTempleBellChime(0.76f); ctx.Audio.PlayHolyWaterSprinkle(0.55f); },
                setup3D: () =>
                {
                    houseWarmGo.SetActive(true);
                    houseWarmGo.transform.position = new Vector3(-2.45f, 25.55f, 16.4f);
                    for (int m = 0; m < 3; m++)
                    {
                        var mk = cast.SpawnProcessionOnlyActor(true, KhmerCharacterStyle.BuddhistMonk, $"ClayfaceMonk_{m}", m * 0.3f, false, -1);
                        if (!mk) continue;
                        mk.transform.SetPositionAndRotation(new Vector3(-3.85f + m * 1.15f, 23.72f, 18.25f), Quaternion.Euler(0f, 180f, 0f));
                        mk.mode = m == 1 ? KhmerAnimMode.BlessingReachSeated : KhmerAnimMode.KneelSampeah;
                        monks.Add(mk);
                    }
                    if (cast.Bride) { cast.Bride.transform.SetPositionAndRotation(new Vector3(-3.15f, 23.72f, 16.20f), Quaternion.Euler(0f, 15f, 0f)); cast.Bride.mode = KhmerAnimMode.KneelSampeah; }
                    if (cast.Groom) { cast.Groom.transform.SetPositionAndRotation(new Vector3(-2.10f, 23.72f, 16.20f), Quaternion.Euler(0f, -15f, 0f)); cast.Groom.mode = KhmerAnimMode.KneelSampeah; }
                },
                update3D: u =>
                {
                    Vector3 eye = Vector3.Lerp(new Vector3(-1.35f, 24.85f, 15.10f), new Vector3(-1.85f, 24.92f, 15.45f), u);
                    Vector3 look = new Vector3(-2.70f, 24.55f, 17.80f);
                    cam.SetLensTrack(46f, eye, look, 2.8f, 0.34f);
                    cam.SetCinemaPose(eye, look, Time.time, 0.002f, 0.04f);
                },
                restore3D: () =>
                {
                    houseWarmGo.SetActive(false);
                    foreach (var mk in monks) if (mk) mk.gameObject.SetActive(false);
                    if (cast.Bride) cast.Bride.transform.SetPositionAndRotation(savedBridePos, savedBrideRot);
                    if (cast.Groom) cast.Groom.transform.SetPositionAndRotation(savedGroomPos, savedGroomRot);
                });

            // ---- LOOP CYCLE 3: ACCELERATING EYE EXTREME CLOSE-UPS (Bride ECU -> Groom ECU -> [GAP 4: PIC04 HAIR CUTTING + SNIP!]) ----
            ctx.Audio.PlayHaeKonKomlosMarch(0.76f);
            yield return RunBrideStairBeat("C12_Loop3_BrideEyesECU", 1.45f, 0.58f, 0.68f, dist: 0.68f, side: 0.02f, yOff: 1.50f, fov0: 66f, fov1: 72f);
            yield return RunGroomBeat("C13_Loop3_GroomEyesECU", 1.35f, dist: 0.66f, side: -0.02f, yOff: 1.57f, fov0: 66f, fov1: 72f);

            // GAP #4 — Pic04_HairCutting (Photorealistic Gaat Sah Still + Isolated Golden Scissors "Snip-Snip!" Pop!)
            yield return RunPictureEventGap("C14_Gap4_PicHairCutting", "Pic04_HairCutting", 1.9f,
                PictureTransitionStyle.ShutterBlink, new Vector2(-0.5f, 0.1f), () =>
                {
                    ctx.Audio.DuckMusic(0.32f);
                    ctx.Audio.PlayScissorsSnip(0.92f);
                });
            ctx.Audio.PlayHaeKonKomlosMarch(0.82f);

            // ---- LOOP CYCLE 4: BRIDE REACHES COURTYARD -> [GAP 5: BOK LAK] -> GROOM STEPS FORWARD -> [GAP 6: CHONG DAI & BLOSSOMS] ----
            yield return RunBrideStairBeat("C15_Loop4_BrideBottomStair", 1.65f, 0.78f, 1.00f, dist: 1.65f, side: -0.68f, yOff: 0.85f, fov0: 44f, fov1: 50f);

            // GAP #5 — Bok Lak & Phka Sla (Custom Pic05 OR Zero-Banner Live Golden 3D Mortar & Blossoms!)
            yield return RunLiveCeremonyVignetteOrPicture("C16_Gap5_BokLakPhkaSla", "Pic05_BokLakPhkaSla", 1.75f,
                PictureTransitionStyle.PetalFlash, new Vector2(0.5f, 0f),
                () => { ctx.Audio.PlayMortarPound(0.88f); ctx.Audio.PlaySilkWhipWhoosh(0.50f); },
                setup3D: () =>
                {
                    houseWarmGo.SetActive(true);
                    houseWarmGo.transform.position = new Vector3(-2.65f, 25.40f, 16.5f);
                    if (cast.Bride) { cast.Bride.transform.SetPositionAndRotation(new Vector3(-3.35f, 23.72f, 17.20f), Quaternion.Euler(0f, 170f, 0f)); cast.Bride.mode = KhmerAnimMode.KneelSampeah; }
                    if (cast.Groom) { cast.Groom.transform.SetPositionAndRotation(new Vector3(-1.95f, 23.72f, 17.20f), Quaternion.Euler(0f, -170f, 0f)); cast.Groom.mode = KhmerAnimMode.KneelSampeah; }
                },
                update3D: u =>
                {
                    Vector3 eye = Vector3.Lerp(new Vector3(-2.65f, 24.95f, 14.95f), new Vector3(-2.65f, 24.88f, 15.55f), u);
                    Vector3 look = new Vector3(-2.65f, 24.62f, 17.15f);
                    cam.SetLensTrack(50f, eye, look, 2.2f, 0.36f);
                    cam.SetCinemaPose(eye, look, Time.time, 0.002f, 0.04f);
                },
                restore3D: () => houseWarmGo.SetActive(false));

            // Groom steps forward from entrance into center courtyard to meet Bride!
            yield return ctx.RunShot("C17_Loop4_GroomStepsForward", 1.45f, (u, dt) =>
            {
                Vector3 gp = Vector3.Lerp(groomEntPos, groomMeet, u);
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.WalkNatural;
                    cast.Groom.transform.SetPositionAndRotation(gp, Quaternion.LookRotation((brideMeet - gp).normalized, Vector3.up));
                    cast.Groom.lookWorldPos = brideMeet + Vector3.up * 1.45f;
                }
                Vector3 eye = gp + gRight0 * 1.45f + gToHouse * 1.35f + Vector3.up * 1.38f;
                Vector3 look = gp + Vector3.up * 1.46f;
                cam.SetLensTrack(48f, eye, look, 2.0f, 0.38f);
                cam.SetCinemaPose(eye, look, Time.time, 0.005f, 0.08f);
            }, captureAtU: 0.50f);

            // GAP #6 — Chong Dai & Bach Pka Falling Golden Blossoms (Custom Pic06 OR Live Golden Petal Shower!)
            var petalGo = new GameObject("ClayfaceBachPkaPetals");
            props.AllCreated.Add(petalGo);
            var petalDrift = petalGo.AddComponent<PkaSlaPetalDrift>();
            petalDrift.Init(sampeahMid + Vector3.up * 1.55f);

            yield return RunLiveCeremonyVignetteOrPicture("C18_Gap6_ChongDaiBlossoms", "Pic06_ChongDaiBlossoms", 2.1f,
                PictureTransitionStyle.CrimsonSilkSwipe, new Vector2(0f, 0.35f),
                () => { ctx.Audio.PlayCrowdCheer(0.46f); ctx.Audio.PlaySilkWhipWhoosh(0.55f); },
                setup3D: () =>
                {
                    cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.AfternoonRoyal_BurgundyGold);
                    if (cast.Bride) { cast.Bride.transform.SetPositionAndRotation(brideMeet, Quaternion.LookRotation((groomMeet - brideMeet).normalized, Vector3.up)); cast.Bride.mode = KhmerAnimMode.SampeahBow; }
                    if (cast.Groom) { cast.Groom.transform.SetPositionAndRotation(groomMeet, Quaternion.LookRotation((brideMeet - groomMeet).normalized, Vector3.up)); cast.Groom.mode = KhmerAnimMode.SampeahBow; }
                },
                update3D: u =>
                {
                    Vector3 eye = Vector3.Lerp(sampeahMid + new Vector3(2.4f, 1.55f, -0.6f), sampeahMid + new Vector3(2.1f, 1.62f, 0.4f), u);
                    cam.SetLensTrack(46f, eye, sampeahMid + Vector3.up * 1.36f, 2.5f, 0.35f);
                    cam.SetCinemaPose(eye, sampeahMid + Vector3.up * 1.36f, Time.time, 0.003f, 0.05f);
                },
                restore3D: null);

            // ---- C19A-D: RAPID CLAYFACE MICRO-CUT CRESCENDO (0.85s x 4 = 3.4s!) ----
            cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.AfternoonRoyal_BurgundyGold);
            if (cast.Bride)
            {
                cast.Bride.gameObject.SetActive(true);
                cast.Bride.transform.SetPositionAndRotation(brideMeet, Quaternion.LookRotation((groomMeet - brideMeet).normalized, Vector3.up));
                cast.Bride.mode = KhmerAnimMode.SampeahBow;
                cast.Bride.emotion = KhmerEmotion.Joyful;
                cast.Bride.lookWorldPos = groomMeet + Vector3.up * 1.54f;
            }
            if (cast.Groom)
            {
                cast.Groom.gameObject.SetActive(true);
                cast.Groom.transform.SetPositionAndRotation(groomMeet, Quaternion.LookRotation((brideMeet - groomMeet).normalized, Vector3.up));
                cast.Groom.mode = KhmerAnimMode.SampeahBow;
                cast.Groom.emotion = KhmerEmotion.Joyful;
                cast.Groom.lookWorldPos = brideMeet + Vector3.up * 1.46f;
            }
            cast.SnapAllPosesImmediate();

            Vector3 pairDir = (brideMeet - groomMeet).normalized;
            Vector3 pairSide = Vector3.Cross(Vector3.up, pairDir).normalized;

            ctx.Audio.PlaySilkWhipWhoosh(0.55f);
            yield return ctx.RunShot("C19A_Rapid_Bride", 0.88f, (u, dt) =>
            {
                Vector3 h = (cast.Bride && cast.Bride.HeadBone) ? cast.Bride.HeadBone.position : brideMeet + Vector3.up * 1.48f;
                Vector3 eye = brideMeet - pairDir * Mathf.Lerp(1.05f, 0.90f, u) + pairSide * 0.22f + Vector3.up * 1.48f;
                cam.SetLensTrack(60f, eye, h, 1.0f, 0.45f);
                cam.SetCinemaPose(eye, h, Time.time, 0.002f, 0.03f);
            }, captureAtU: 0.50f);

            ctx.Audio.PlaySilkWhipWhoosh(0.58f);
            yield return ctx.RunShot("C19B_Rapid_Groom", 0.84f, (u, dt) =>
            {
                Vector3 h = (cast.Groom && cast.Groom.HeadBone) ? cast.Groom.HeadBone.position : groomMeet + Vector3.up * 1.56f;
                Vector3 eye = groomMeet + pairDir * Mathf.Lerp(1.05f, 0.90f, u) - pairSide * 0.22f + Vector3.up * 1.56f;
                cam.SetLensTrack(60f, eye, h, 1.0f, 0.45f);
                cam.SetCinemaPose(eye, h, Time.time, 0.002f, 0.03f);
            }, captureAtU: 0.50f);

            // =========================================================================
            // C20 - C23: THE DRAMATIC EDGE-PROFILE SAMPEAH CLIMAX
            //            + PIERCING CLAYFACE HIGH-PITCHED RISER -> COLOSSAL IMPACT -> 1.80s TOTAL BLACK SILENCE!
            // =========================================================================
            // Cut traditional wedding music completely -> ignite 10.65s ClayfaceHighTensionRiser!
            ctx.Audio.HardSilenceAll();
            ctx.Audio.PlayClayfaceHighTensionRiser(0.96f);

            // C20 (2.9s): SHOT FROM EDGE OF GROOM'S SIDE framing Bride performing graceful Sampeah!
            yield return ctx.RunShot("C20_Sampeah_GroomSideEdge", 2.9f, (u, dt) =>
            {
                Vector3 bHead = (cast.Bride && cast.Bride.HeadBone) ? cast.Bride.HeadBone.position : brideMeet + Vector3.up * 1.46f;
                float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                Vector3 eye = groomMeet - pairDir * 0.58f + pairSide * Mathf.Lerp(0.46f, 0.64f, e) + Vector3.up * 1.50f;
                cam.SetLensTrack(Mathf.Lerp(54f, 58f, e), eye, bHead - Vector3.up * 0.08f, 2.4f, 0.46f);
                cam.SetCinemaPose(eye, bHead - Vector3.up * 0.08f, Time.time, 0.002f, 0.03f);
            }, captureAtU: 0.55f);

            // C21 (2.7s): REVERSE SHOT FROM EDGE OF BRIDE'S SIDE framing Groom returning Sampeah!
            yield return ctx.RunShot("C21_Sampeah_BrideSideEdge", 2.7f, (u, dt) =>
            {
                Vector3 gHead = (cast.Groom && cast.Groom.HeadBone) ? cast.Groom.HeadBone.position : groomMeet + Vector3.up * 1.54f;
                float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                Vector3 eye = brideMeet + pairDir * 0.58f - pairSide * Mathf.Lerp(0.46f, 0.64f, e) + Vector3.up * 1.48f;
                cam.SetLensTrack(Mathf.Lerp(54f, 58f, e), eye, gHead - Vector3.up * 0.08f, 2.4f, 0.46f);
                cam.SetCinemaPose(eye, gHead - Vector3.up * 0.08f, Time.time, 0.002f, 0.03f);
            }, captureAtU: 0.55f);

            // C22 (4.7s): SLOW WIDER SYMMETRICAL SIDE-PROFILE OF BOTH PERFORMING SAMPEAH (strictly inside pole span!) -> MASSIVE IMPACT AT 10.3s!
            yield return ctx.RunShot("C22_Sampeah_WideSymmetrical", 4.7f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.12f);
                Vector3 eye = sampeahMid + pairSide * Mathf.Lerp(2.38f, 3.28f, e) + Vector3.up * Mathf.Lerp(1.38f, 1.46f, e);
                Vector3 look = sampeahMid + Vector3.up * 1.32f;
                cam.SetLensTrack(Mathf.Lerp(40f, 34f, e), eye, look, 3.2f, 0.28f);
                cam.SetCinemaPose(eye, look, Time.time, 0.002f, 0.03f);
            }, captureAtU: 0.60f);

            // C23: IMMEDIATE HARD CUT TO PURE BLACK SCREEN FOR EXACT 1.80 SECONDS WITH 100% COMPLETE SILENCE!
            ctx.Audio.HardSilenceAll();
            ctx.Director.SetFadeImmediate(1f);
            if (petalGo) petalGo.SetActive(false);
            yield return new WaitForSeconds(1.80f * ctx.DurationScale);
        }
    }
}
