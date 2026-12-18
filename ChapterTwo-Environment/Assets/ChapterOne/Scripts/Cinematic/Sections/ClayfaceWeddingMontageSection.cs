using System;
using System.Collections;
using System.Collections.Generic;
using ThatNight.ChapterOne.Remake;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// Remastered Clayface-Style Morning Wedding Opening running inside ChapterOneEnvironment.unity:
    ///   1. Hae Jomnon Procession (Chao Pream traditional Phleng Kar at dignified 0.88 m/s walk!):
    ///      2 Kids with golden Jerng Pean -> Groom Vanna -> 2 Sub-Grooms -> 2 Pka Sla bearers -> 28 gift-tray relatives.
    ///   2. Groom Halts &amp; Sees Bride Stepping Out:
    ///      Hae Jomnon drops LOW as background bed -> Clayface LOW-OFF-LOW-OFF-LOW rhythm begins!
    ///      Bride emerges through open wooden stilt-house doors with Mother physically holding her hand
    ///      and 3 Sub-Brides walking respectfully behind her down the stairs &amp; across the courtyard,
    ///      tracked by butter-smooth decoupled Steadicam Bezier cameras (zero stair-step jitter!).
    ///   3. Signature Clayface LOW – OFF – LOW – OFF – LOW Flow:
    ///      - LOW beats: moody Clayface pulse over low Hae Jomnon background, flowing smoothly
    ///        Groom -> Bride -> Groom -> Bride -> ... -> Sompeah!
    ///      - OFF beats: sharp Clayface shutter/sub-drop cut into crisp STILL PHOTOGRAPH SNAPSHOTS
    ///        captured live directly from our 3D game world &amp; characters (100% consistent in-game look!):
    ///          1) Count Fruits (ពិធីរាប់ផ្លែឈើ)
    ///          2) Ring Exchange (ពិធីបំពាក់ចិញ្ចៀន)
    ///          3) Monk Blessing (ពិធីសូត្រមន្ត)
    ///          4) Hair-Cutting Blessing (ពិធីកាត់សក់)
    ///          5) Bok Lak &amp; Phka Sla (ពិធីបុកល័ក្ដ)
    ///          6) Chong Dai Wrist-Tying &amp; Blossoms (ពិធីចងដៃ)
    ///   4. Symmetrical Pole-Free Sompeah Climax -> ClayfaceHighTensionRiser -> Impact -> 1.80s Pure Black Silence
    ///      -> Smash-cut straight into Beat 1 of Khmer Rom Sva (Monkey Dance) Evening Reception!
    /// </summary>
    public sealed class ClayfaceWeddingMontageSection
    {
        sealed class RoadWalker
        {
            public KhmerHumanAnimator Anim;
            public float RelArcOffset;
            public float LatOffset;
            public float YawJitter;
            public KhmerAnimMode WalkMode;
        }

        // Unified continuous Bride escort path: Stilt House Wooden Stairs (0..13) -> Courtyard Red Carpet (14..16)
        static readonly Vector3[] BrideEscortFullPath =
        {
            new( 1.30f, 23.59f, 13.85f), // 0: Top doorway threshold
            new( 1.50f, 23.22f, 13.45f), // 1: Upper steps
            new( 1.70f, 22.85f, 12.95f), // 2
            new( 1.90f, 22.66f, 12.45f), // 3
            new( 2.05f, 22.30f, 11.85f), // 4: Approaching mid-landing
            new( 2.05f, 22.30f, 11.30f), // 5: Mid-landing turn
            new( 1.65f, 22.30f, 11.02f), // 6
            new( 1.25f, 22.25f, 10.82f), // 7: Lower stairs begin
            new( 0.90f, 21.92f, 10.65f), // 8
            new( 0.55f, 21.73f, 10.45f), // 9
            new( 0.20f, 21.55f, 10.25f), // 10
            new(-0.15f, 21.18f, 10.05f), // 11
            new(-0.48f, 21.07f,  9.78f), // 12: Bottom stair step
            new(-0.35f, 20.90f,  8.85f), // 13: Ground courtyard step-off
            new(-0.20f, 20.90f,  5.20f), // 14: Courtyard approach
            new(-0.08f, 20.90f,  1.60f), // 15: Mid courtyard carpet
            new( 0.00f, 20.90f, -0.95f), // 16: Bride Sompeah meet position (dead-center in pole-free marquee bay!)
        };

        public IEnumerator Play(WeddingCinematicContext ctx)
        {
            var cast  = ctx.Cast;
            var props = ctx.Props;
            var cam   = ctx.Cam;

            ctx.HideBanner();
            ctx.ClearSubtitle();
            cast.SetHouseFruitFloorPropVisible(false);

            // Create / attach Picture Overlay cleanly to Director for live in-game rendered snapshot stills!
            RemakePictureOverlay picOverlay = ctx.Director ? ctx.Director.ActivePictureOverlay : null;
            if (picOverlay == null && ctx.Director != null)
            {
                var overlayHost = new GameObject("ClayfaceWeddingPictureOverlay");
                overlayHost.transform.SetParent(ctx.Director.transform, false);
                picOverlay = overlayHost.AddComponent<RemakePictureOverlay>();
                ctx.Director.ActivePictureOverlay = picOverlay;
                props.AllCreated.Add(overlayHost);
            }

            // Build HillRoad procession spline
            Vector3[] roadSpline = SiteLayout.BuildHillRoadSpline(
                startProgress: 0.34f,
                endProgress: 1.00f,
                samples: 40,
                new Vector3(0.0f, SiteLayout.HillElevation - 0.12f, -14.2f));
            float roadLen = CinematicCameraRig.MeasureSplineLength(roadSpline);

            // Exact stair tread raycaster for actor FEET ONLY (camera NEVER reads raw stepped raycast Y!)
            var stairHits = new RaycastHit[16];
            float SampleActorStairY(float x, float z, float splineY)
            {
                if (z <= 9.05f)
                    return CinematicCameraRig.GroundHeightAt(x, z, SiteLayout.HillElevation) + 0.015f;
                int n = Physics.RaycastNonAlloc(new Vector3(x, splineY + 0.95f, z), Vector3.down, stairHits, 1.85f);
                float bestY = -999f;
                for (int i = 0; i < n; i++)
                {
                    var col = stairHits[i].collider;
                    if (!col || col.isTrigger) continue;
                    if (col.GetComponentInParent<KhmerHumanAnimator>() || col.GetComponentInParent<MotherNPC>() || col.GetComponentInParent<GroomNPC>())
                        continue;
                    if (stairHits[i].normal.y < 0.65f) continue;
                    float hy = stairHits[i].point.y;
                    if (hy >= splineY - 0.22f && hy <= splineY + 0.55f && hy > bestY)
                        bestY = hy;
                }
                return bestY > -900f ? Mathf.Max(bestY + 0.015f, splineY + 0.02f) : (splineY + 0.04f);
            }

            // Courtyard Sompeah positions dead-center inside the wide 6m pole-free marquee bay (z = -4.5 .. +1.5)!
            float yardY = CinematicCameraRig.GroundHeightAt(0.0f, -2.05f, SiteLayout.HillElevation) + 0.02f;
            Vector3 groomEntPos = new(0.0f, CinematicCameraRig.GroundHeightAt(0.0f, -13.4f, SiteLayout.HillElevation) + 0.02f, -13.4f);
            Vector3 stairTopPt  = MorningWeddingSection.HouseStairPath[0];
            Vector3 sampeahMid  = new(0.0f, yardY, -2.05f);
            Vector3 groomMeet   = new(0.0f, yardY, -3.15f);
            Vector3 brideMeet   = new(0.0f, yardY, -0.95f);
            // Calm realistic Groom step-forward origin (only 2.0m before groomMeet -> walks smoothly at ~0.92 m/s!)
            Vector3 groomWalkStart = new(0.0f, yardY, -5.20f);
            // Live shared Groom & Bride focus anchors so both always lock true eye-to-eye as Groom steps closer!
            Vector3 groomCurrentPos = groomEntPos;
            Vector3 brideCurrentPos = stairTopPt;

            var walkers = new List<RoadWalker>(40);
            var processionProps = new List<GameObject>(40);
            var subBrides = new List<KhmerHumanAnimator>(3);
            for (int i = 0; i < MorningWeddingSection.SubBrideIndices.Length; i++)
            {
                int idx = MorningWeddingSection.SubBrideIndices[i];
                if (idx < cast.CoreGuests.Count && cast.CoreGuests[idx])
                    subBrides.Add(cast.CoreGuests[idx]);
            }

            // Warm interior fill light reused cleanly for live 3D in-game ceremony snapshot captures
            var houseWarmGo = new GameObject("ClayfaceCeremonySnapshotLight");
            props.AllCreated.Add(houseWarmGo);
            var houseWarmLt = houseWarmGo.AddComponent<Light>();
            houseWarmLt.type = LightType.Point;
            houseWarmLt.color = new Color(1.0f, 0.90f, 0.72f);
            houseWarmLt.intensity = 1.42f;
            houseWarmLt.range = 12.5f;
            houseWarmLt.shadows = LightShadows.None;
            houseWarmGo.SetActive(false);

            // =========================================================================
            // HELPERS: BRIDE ESCORT PARTY (MOTHER HOLDING HAND + 3 SUB-BRIDES BEHIND)
            // =========================================================================
            // Samples Bride's smooth continuous path (u in [0..1] along BrideEscortFullPath: 0..0.60 = stairs, 0.60..1.0 = courtyard)
            float fullEscortLen = CinematicCameraRig.MeasureSplineLength(BrideEscortFullPath);
            float stairEndDist  = CinematicCameraRig.MeasureSplineLength(MorningWeddingSection.HouseStairPath);

            Vector3 SampleEscortSmoothPos(float distMeters, out Vector3 fwdDir)
            {
                return CinematicCameraRig.SampleSplineAtDistance(BrideEscortFullPath, Mathf.Clamp(distMeters, 0f, fullEscortLen), out fwdDir);
            }

            void PositionBrideEscortAtDist(float brideDist, float time, bool enableEscortVisible = true)
            {
                float dBride = Mathf.Clamp(brideDist, 0f, fullEscortLen);
                Vector3 bSmooth = SampleEscortSmoothPos(dBride, out Vector3 bDir);
                Vector3 bRight = Vector3.Cross(Vector3.up, bDir).normalized;
                bool brideOnStairs = dBride < stairEndDist - 0.35f;

                // Place Bride slightly right of stair center so Mother fits comfortably beside her holding her left hand!
                float brideLat = brideOnStairs ? 0.16f : 0.22f;
                Vector3 bPos = new(
                    bSmooth.x + bRight.x * brideLat,
                    SampleActorStairY(bSmooth.x + bRight.x * brideLat, bSmooth.z + bRight.z * brideLat, bSmooth.y),
                    bSmooth.z + bRight.z * brideLat);

                // Mother walks gently beside/just behind Bopha holding Bopha's left hand with Mother's right hand!
                float dMother = Mathf.Clamp(dBride - (brideOnStairs ? 0.30f : 0.18f), 0f, fullEscortLen);
                Vector3 mSmooth = SampleEscortSmoothPos(dMother, out Vector3 mDir);
                Vector3 mRight = Vector3.Cross(Vector3.up, mDir).normalized;
                bool motherOnStairs = dMother < stairEndDist - 0.35f;
                float motherLat = motherOnStairs ? -0.22f : -0.34f;
                Vector3 mPos = new(
                    mSmooth.x + mRight.x * motherLat,
                    SampleActorStairY(mSmooth.x + mRight.x * motherLat, mSmooth.z + mRight.z * motherLat, mSmooth.y),
                    mSmooth.z + mRight.z * motherLat);

                // Shared stable world midpoint for warm Mother-Daughter hand hold!
                Vector3 handMid = 0.5f * (bPos + mPos) + Vector3.up * 0.88f + bDir * 0.06f + Vector3.up * Mathf.Sin(time * 1.4f) * 0.006f;

                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.dignifiedGait = true;
                    cast.Bride.enableFootIK = !brideOnStairs;
                    cast.Bride.mode = brideOnStairs ? KhmerAnimMode.WalkStairsDown : KhmerAnimMode.WalkNatural;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.holdLeftHandWorldPos = enableEscortVisible ? handMid - bRight * 0.010f : (Vector3?)null;
                    cast.Bride.holdRightHandWorldPos = null;
                    cast.Bride.transform.SetPositionAndRotation(bPos, Quaternion.LookRotation(bDir, Vector3.up));
                    brideCurrentPos = bPos;
                    cast.Bride.lookWorldPos = groomCurrentPos + Vector3.up * 1.54f;
                }

                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(enableEscortVisible);
                    if (enableEscortVisible)
                    {
                        cast.Mother.dignifiedGait = true;
                        cast.Mother.enableFootIK = !motherOnStairs;
                        cast.Mother.mode = motherOnStairs ? KhmerAnimMode.WalkStairsDown : KhmerAnimMode.WalkNatural;
                        cast.Mother.emotion = KhmerEmotion.Joyful;
                        cast.Mother.holdRightHandWorldPos = handMid + bRight * 0.010f;
                        cast.Mother.holdLeftHandWorldPos = null;
                        cast.Mother.transform.SetPositionAndRotation(mPos, Quaternion.LookRotation(mDir, Vector3.up));
                        cast.Mother.lookWorldPos = bPos + Vector3.up * 1.40f;
                    }
                }

                // 3 Sub-Brides walk respectfully behind Bopha & Mother down the stairs and across the courtyard (clear sightlines!)
                float[] sbTrailMeters = { 1.18f, 2.02f, 2.86f };
                float[] sbLatStairs   = { -0.14f, 0.16f, -0.12f };
                float[] sbLatYard     = { -1.25f, 0.36f,  1.24f };
                for (int s = 0; s < subBrides.Count; s++)
                {
                    var sb = subBrides[s];
                    if (!sb) continue;
                    float dSb = dBride - sbTrailMeters[s];
                    bool visible = enableEscortVisible && dSb >= -0.05f;
                    sb.gameObject.SetActive(visible);
                    if (!visible) continue;

                    float clampedD = Mathf.Max(0f, dSb);
                    Vector3 sp = SampleEscortSmoothPos(clampedD, out Vector3 sDir);
                    Vector3 sRight = Vector3.Cross(Vector3.up, sDir).normalized;
                    bool sbOnStairs = clampedD < stairEndDist - 0.35f;
                    float lat = sbOnStairs ? sbLatStairs[s] : sbLatYard[s];
                    Vector3 pos = new(
                        sp.x + sRight.x * lat,
                        SampleActorStairY(sp.x + sRight.x * lat, sp.z + sRight.z * lat, sp.y),
                        sp.z + sRight.z * lat);
                    sb.dignifiedGait = true;
                    sb.enableFootIK = !sbOnStairs;
                    sb.mode = sbOnStairs ? KhmerAnimMode.WalkStairsDown : KhmerAnimMode.WalkNatural;
                    sb.emotion = KhmerEmotion.Joyful;
                    sb.holdLeftHandWorldPos = null;
                    sb.holdRightHandWorldPos = null;
                    sb.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(sDir, Vector3.up));
                    sb.lookWorldPos = bPos + Vector3.up * 1.38f;
                }
            }

            // =========================================================================
            // HELPER: LIVE IN-GAME 3D CEREMONY SNAPSHOT ("EVENT BASE ON GAME SHOT AS IMAGE")
            // Stages the real 3D game ceremony tableau off-frame -> renders ONE crisp 1280x720
            // still photograph directly from the game camera -> restores staircase cast ->
            // presents the still photograph full-frame on Clayface OFF cut!
            // =========================================================================
            Texture2D CaptureLiveGamePhoto(Vector3 eye, Vector3 lookTarget, float focalMm, float focusRange = 2.6f, float bokeh = 0.28f)
            {
                if (cam == null || cam.Cam == null) return null;
                var unityCam = cam.Cam;
                cam.SetLensTrack(focalMm, eye, lookTarget, focusRange, bokeh);
                cam.SnapPose(eye, lookTarget);

                const int w = 1280, h = 720;
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var prevTarget = unityCam.targetTexture;
                var prevActive = RenderTexture.active;
                unityCam.targetTexture = rt;
                unityCam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply(false, false);
                unityCam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                rt.Release();
                UnityEngine.Object.Destroy(rt);
                return tex;
            }

            IEnumerator RunInGameEventSnapshotOffBeat(
                string shotId,
                float dur,
                PictureTransitionStyle style,
                Vector2 pan,
                Action onStartAudio,
                Func<Texture2D> stageAndShootPhoto)
            {
                // Save live staircase/courtyard state so we restore seamlessly on the exact same frame!
                Vector3 savedBPos = cast.Bride ? cast.Bride.transform.position : Vector3.zero;
                Quaternion savedBRot = cast.Bride ? cast.Bride.transform.rotation : Quaternion.identity;
                bool savedBAct = cast.Bride && cast.Bride.gameObject.activeSelf;
                KhmerAnimMode savedBMode = cast.Bride ? cast.Bride.mode : KhmerAnimMode.IdleWarm;
                Vector3? savedBLHold = cast.Bride ? cast.Bride.holdLeftHandWorldPos : null;
                Vector3? savedBRHold = cast.Bride ? cast.Bride.holdRightHandWorldPos : null;
                Vector3? savedBLook  = cast.Bride ? cast.Bride.lookWorldPos : null;

                Vector3 savedGPos = cast.Groom ? cast.Groom.transform.position : groomEntPos;
                Quaternion savedGRot = cast.Groom ? cast.Groom.transform.rotation : Quaternion.identity;
                bool savedGAct = cast.Groom && cast.Groom.gameObject.activeSelf;
                KhmerAnimMode savedGMode = cast.Groom ? cast.Groom.mode : KhmerAnimMode.IdleWarm;
                Vector3? savedGLHold = cast.Groom ? cast.Groom.holdLeftHandWorldPos : null;
                Vector3? savedGRHold = cast.Groom ? cast.Groom.holdRightHandWorldPos : null;
                Vector3? savedGLook  = cast.Groom ? cast.Groom.lookWorldPos : null;

                Vector3 savedMPos = cast.Mother ? cast.Mother.transform.position : Vector3.zero;
                Quaternion savedMRot = cast.Mother ? cast.Mother.transform.rotation : Quaternion.identity;
                bool savedMAct = cast.Mother && cast.Mother.gameObject.activeSelf;
                KhmerAnimMode savedMMode = cast.Mother ? cast.Mother.mode : KhmerAnimMode.IdleWarm;
                Vector3? savedMLHold = cast.Mother ? cast.Mother.holdLeftHandWorldPos : null;
                Vector3? savedMRHold = cast.Mother ? cast.Mother.holdRightHandWorldPos : null;
                Vector3? savedMLook  = cast.Mother ? cast.Mother.lookWorldPos : null;

                var savedGuestActive = new bool[cast.CoreGuests.Count];
                var savedGuestPos = new Vector3[cast.CoreGuests.Count];
                var savedGuestRot = new Quaternion[cast.CoreGuests.Count];
                var savedGuestMode = new KhmerAnimMode[cast.CoreGuests.Count];
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    var g = cast.CoreGuests[i];
                    if (!g) continue;
                    savedGuestActive[i] = g.gameObject.activeSelf;
                    savedGuestPos[i] = g.transform.position;
                    savedGuestRot[i] = g.transform.rotation;
                    savedGuestMode[i] = g.mode;
                }

                // Clear all hand-holds & look targets before staging photo so ZERO stale IK leaks into the snapshot!
                cast.ClearAllHandHolds();
                cast.ClearAllLookTargets();

                // Temporarily ensure overlay is off while shooting the 3D scene photo!
                picOverlay?.Hide();
                Texture2D photoTex = stageAndShootPhoto != null ? stageAndShootPhoto() : null;

                // Restore Bride, Groom, Mother, Sub-Brides & Morning attire immediately (zero neck jewelry!)
                houseWarmGo.SetActive(false);
                cast.ClearAllHandHolds();
                cast.ClearAllLookTargets();
                cast.HideBuddhistMonks();
                cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.MorningProcession_GoldMaroon);
                cast.SetHeroNecklaceVisible(false);

                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(savedBAct);
                    cast.Bride.transform.SetPositionAndRotation(savedBPos, savedBRot);
                    cast.Bride.mode = savedBMode;
                    cast.Bride.holdLeftHandWorldPos = savedBLHold;
                    cast.Bride.holdRightHandWorldPos = savedBRHold;
                    cast.Bride.lookWorldPos = savedBLook;
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(savedGAct);
                    cast.Groom.transform.SetPositionAndRotation(savedGPos, savedGRot);
                    cast.Groom.mode = savedGMode;
                    cast.Groom.holdLeftHandWorldPos = savedGLHold;
                    cast.Groom.holdRightHandWorldPos = savedGRHold;
                    cast.Groom.lookWorldPos = savedGLook;
                }
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(savedMAct);
                    cast.Mother.transform.SetPositionAndRotation(savedMPos, savedMRot);
                    cast.Mother.mode = savedMMode;
                    cast.Mother.holdLeftHandWorldPos = savedMLHold;
                    cast.Mother.holdRightHandWorldPos = savedMRHold;
                    cast.Mother.lookWorldPos = savedMLook;
                }
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    var g = cast.CoreGuests[i];
                    if (!g) continue;
                    g.gameObject.SetActive(savedGuestActive[i]);
                    g.transform.SetPositionAndRotation(savedGuestPos[i], savedGuestRot[i]);
                    g.mode = savedGuestMode[i];
                }
                cast.SnapAllPosesImmediate();

                // Smooth unbroken photo beat: keeps single Clayface sound flowing smoothly + clearly audible Hae Jomnon in background!
                ctx.Audio.TriggerStareOffBeat(cutSfxVol: 0f, haeOffVol: 0.24f);
                onStartAudio?.Invoke();

                // Disable bokeh & keep neutral grade while showing the flat still photograph quad so DoF never blurs it!
                float savedHorror = cam.EnvCam ? cam.EnvCam.cinematicHorrorBlend : 0f;
                float savedWarmth = cam.EnvCam ? cam.EnvCam.cinematicWarmthShift : 0f;
                float savedExp    = cam.EnvCam ? cam.EnvCam.cinematicExposure : 1f;
                cam.SetLens(50f, 0.42f, 20f, 0f);
                cam.SetGrade(0f, 0f, 1.0f, 0f);

                float scaledDur = Mathf.Max(0.24f, dur * ctx.DurationScale) + 0.18f;
                picOverlay?.ShowTexture(photoTex, scaledDur, style, pan, zStart: 1.03f, zEnd: 1.09f, takeOwnership: true);

                // Show authentic Khmer + English bracketed event name underneath each ceremony snapshot: [ ពិធី... ]
                (string khEvent, string enEvent) = GetCeremonyEventLabels(style);
                ctx.SetEventName(khEvent, enEvent);

                yield return ctx.RunShot(shotId, dur, (u, dt) =>
                {
                    picOverlay?.Advance(dt);
                }, captureAtU: 0.48f);

                ctx.ClearEventName();
                picOverlay?.Hide();
                cam.SetGrade(savedHorror, savedWarmth, savedExp, 0f);
            }

            static (string khmer, string english) GetCeremonyEventLabels(PictureTransitionStyle s) => s switch
            {
                PictureTransitionStyle.CountFruitsGoldenSweep => ("ពិធីរាប់ផ្លែឈើ", "Present & Count Ceremonial Offerings"),
                PictureTransitionStyle.BetelLeafWarmDrift     => ("ពិធីពិសាស្លា", "Families Share Betel & Areca"),
                PictureTransitionStyle.RingDiamondLensGlint   => ("ពិធីបំពាក់ចិញ្ចៀន", "Bride & Groom Exchange Rings"),
                PictureTransitionStyle.ScissorsDiagonalSnip   => ("ពិធីកាត់សក់បង្កក់សិរី", "Symbolic Hair-Cutting Ceremony"),
                PictureTransitionStyle.CurtainPartingReveal   => ("ពិធីបើកវាំងនន", "Curtain-Opening Ceremony"),
                PictureTransitionStyle.SompeahReverentIris    => ("ពិធីសំពះផ្ទឹម", "Bride & Groom Perform Sompeah Together"),
                PictureTransitionStyle.PopilCandleOrbitGlow   => ("ពិធីបង្វិលពពិល", "Passing the Ceremonial Popil Candle"),
                PictureTransitionStyle.RedThreadRibbonWrap    => ("ពិធីចងដៃ", "Tying Blessing Strings Around Wrists"),
                PictureTransitionStyle.ArecaBlossomCascade    => ("ពិធីបាចផ្កាស្លា", "Showering the Couple with Areca Flowers"),
                PictureTransitionStyle.GoldenSbaiSilkTrail    => ("ពិធីព្រះថោងតោងស្បៃនាងនាគ", "Groom Holds the Bride's Golden Sbai"),
                _                                             => ("ពិធីមង្គលការ", "Traditional Khmer Wedding")
            };

            // =========================================================================
            // C01 - C02: EVENT #4 ពិធីហែកូនកម្លោះចូលរោង & EVENT #5 ពិធីទទួលកូនកម្លោះ
            // (Lowered comfortable Hae Jomnon volume + Bride's family welcoming Groom at archway!)
            // =========================================================================
            const float procSpeed = 0.88f;
            const float c01Dur = 4.4f;
            const float c02Dur = 4.6f;
            float arriveS   = roadLen - 0.55f;
            float c02StartS = arriveS - c02Dur * procSpeed;
            float c01StartS = c02StartS - c01Dur * procSpeed;

            yield return ctx.BlackBeat(0.24f, () =>
            {
                ctx.HideBanner();
                ctx.Light.ApplySunrise();
                // Lowered, comfortable traditional Chao Pream Hae Jomnon morning procession music (starts from 0s)!
                ctx.Audio.PlayHaeKonKomlosMarch(0.38f, lowPassHz: 22000f, snapImmediate: true, fadeSpeed: 1.5f);
                ctx.Audio.SetClayfacePulseLow(0f, snapImmediate: true);
                ctx.Audio.PlayMorningBirds(0.18f);
                ctx.Audio.PlayCrowdAmbience(0.24f);

                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                cast.HideAllCoreGuests();
                cast.CleanupProcessionOnlyCast();
                cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.MorningProcession_GoldMaroon);
                cast.SetCoupleNightEscapeAttire(false);
                cast.SetHeroNecklaceVisible(false);

                if (cast.Bride) cast.Bride.gameObject.SetActive(false);

                // Event #5 ពិធីទទួលកូនកម្លោះ: Mother & Achar Om Seng stand warmly at the entrance archway welcoming Groom!
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.enableFootIK = true;
                    cast.Mother.mode = KhmerAnimMode.SampeahBow;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    Vector3 mWelc = new(-1.45f, CinematicCameraRig.GroundHeightAt(-1.45f, -13.15f, SiteLayout.HillElevation) + 0.02f, -13.15f);
                    cast.Mother.transform.SetPositionAndRotation(mWelc, Quaternion.Euler(0f, 162f, 0f));
                    cast.Mother.lookWorldPos = groomEntPos + Vector3.up * 1.52f;
                }
                if (cast.CoreGuests.Count > 1 && cast.CoreGuests[1])
                {
                    var achar = cast.CoreGuests[1];
                    achar.gameObject.SetActive(true);
                    achar.enableFootIK = true;
                    achar.mode = KhmerAnimMode.SampeahBow;
                    achar.emotion = KhmerEmotion.Joyful;
                    Vector3 aWelc = new(1.45f, CinematicCameraRig.GroundHeightAt(1.45f, -13.15f, SiteLayout.HillElevation) + 0.02f, -13.15f);
                    achar.transform.SetPositionAndRotation(aWelc, Quaternion.Euler(0f, -162f, 0f));
                    achar.lookWorldPos = groomEntPos + Vector3.up * 1.52f;
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.dignifiedGait = true;
                    cast.Groom.enableFootIK = true;
                    cast.Groom.mode = KhmerAnimMode.WalkNatural;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    walkers.Add(new RoadWalker { Anim = cast.Groom, RelArcOffset = 0f, LatOffset = 0f, WalkMode = KhmerAnimMode.WalkNatural });
                }

                // Authentic Cambodian Hae Jomnon front formation:
                // 2 Kids carrying golden Jerng Pean in front -> Groom -> 2 Sub-Grooms -> 2 Pka Sla holders -> 28 relatives!
                float[] kidLat = { -0.76f, 0.76f };
                KhmerCharacterStyle[] kidStyles = { KhmerCharacterStyle.ChildJerngPeanBoy, KhmerCharacterStyle.ChildJerngPeanGirl };
                for (int k = 0; k < 2; k++)
                {
                    var kid = cast.SpawnProcessionOnlyActor(male: k == 0, kidStyles[k], $"HaeJomnon_Kid_{k + 1}", k * 0.61f, castShadows: true, uniqueVariantId: 22 + k);
                    if (!kid) continue;
                    kid.dignifiedGait = true;
                    kid.enableFootIK = true;
                    kid.emotion = KhmerEmotion.Joyful;
                    var jp = props.CreateJerngPeanTray(kid.transform);
                    CinematicPropFactory.BindPropGrips(kid, jp);
                    processionProps.Add(jp);
                    walkers.Add(new RoadWalker { Anim = kid, RelArcOffset = 1.50f, LatOffset = kidLat[k], WalkMode = KhmerAnimMode.CarryTrayWalk });
                }

                float[] sgLat = { -1.16f, 1.16f };
                for (int s = 0; s < 2; s++)
                {
                    var sg = cast.SpawnProcessionOnlyActor(male: true, KhmerCharacterStyle.SubGroom, $"HaeJomnon_SubGroom_{s + 1}", 1.1f + s * 0.55f, castShadows: true, uniqueVariantId: -1);
                    if (!sg) continue;
                    sg.dignifiedGait = true;
                    sg.enableFootIK = true;
                    sg.emotion = KhmerEmotion.Joyful;
                    walkers.Add(new RoadWalker { Anim = sg, RelArcOffset = -0.35f, LatOffset = sgLat[s], WalkMode = KhmerAnimMode.WalkNatural });
                }

                float[] pkaLat = { -2.08f, 2.08f };
                KhmerCharacterStyle[] pkaStyles = { KhmerCharacterStyle.PkaBearerFemale, KhmerCharacterStyle.PkaBearerMale };
                for (int p = 0; p < 2; p++)
                {
                    var ph = cast.SpawnProcessionOnlyActor(male: p == 1, pkaStyles[p], $"HaeJomnon_PkaHolder_{p + 1}", 1.8f + p * 0.67f, castShadows: true, uniqueVariantId: 21 + p * 2);
                    if (!ph) continue;
                    ph.dignifiedGait = true;
                    ph.enableFootIK = true;
                    ph.emotion = KhmerEmotion.Joyful;
                    var pka = props.CreateCeremonialPkaSla(ph.transform);
                    CinematicPropFactory.BindPropGrips(ph, pka);
                    processionProps.Add(pka);
                    walkers.Add(new RoadWalker { Anim = ph, RelArcOffset = -0.65f, LatOffset = pkaLat[p], WalkMode = KhmerAnimMode.HoldPkaWalk });
                }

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
                for (int i = 0; i < 28; i++)
                {
                    bool male = (i % 2 == 0);
                    var st = male ? maleStyles[(i / 2) % maleStyles.Length] : femStyles[(i / 2) % femStyles.Length];
                    var a = cast.SpawnProcessionOnlyActor(male, st,
                        $"HaeKonWalker_{i}", phase: i * 0.43f, castShadows: i < 10, uniqueVariantId: i + 1);
                    if (!a) continue;
                    a.dignifiedGait = true;
                    a.enableFootIK = i < 8;
                    a.emotion = KhmerEmotion.Joyful;
                    bool carriesTray = (i % 2 == 0);
                    if (carriesTray)
                    {
                        var tray = props.CreateKhmerOfferingTray(a.transform, i, i < 10);
                        CinematicPropFactory.BindPropGrips(a, tray);
                        processionProps.Add(tray);
                    }
                    int row = (i / 2) + 1;
                    float lat = (i % 2 == 0 ? -1.12f : 1.12f) + Mathf.Sin(i * 1.7f) * 0.14f;
                    walkers.Add(new RoadWalker
                    {
                        Anim = a,
                        RelArcOffset = -row * 1.35f - 1.15f,
                        LatOffset = lat,
                        YawJitter = Mathf.Sin(i * 1.3f) * 2.2f,
                        WalkMode = carriesTray ? KhmerAnimMode.CarryTrayWalk : KhmerAnimMode.WalkNatural
                    });
                }
            });

            void PositionProcession(float leadArc)
            {
                for (int i = 0; i < walkers.Count; i++)
                {
                    var w = walkers[i];
                    if (!w.Anim) continue;
                    float s = Mathf.Clamp(leadArc + w.RelArcOffset, 0.5f, roadLen - 0.25f);
                    Vector3 c = CinematicCameraRig.SampleSplineAtDistance(roadSpline, s, out Vector3 fwd);
                    Vector3 r = Vector3.Cross(Vector3.up, fwd).normalized;
                    Vector3 p = c + r * w.LatOffset;
                    p.y = SiteLayout.HillHeight(p.x, p.z) + 0.02f;
                    w.Anim.transform.SetPositionAndRotation(p, Quaternion.LookRotation(fwd, Vector3.up) * Quaternion.Euler(0f, w.YawJitter, 0f));
                    w.Anim.mode = w.WalkMode;
                }
            }

            // Pre-roll 10 frames hidden in pure black at exact 0.88 m/s so stride cadence & IK are locked on Frame 0!
            float preRollS = c01StartS - 0.90f;
            PositionProcession(preRollS);
            cast.SnapAllPosesImmediate();
            for (int pre = 0; pre < 10; pre++)
            {
                PositionProcession(Mathf.Lerp(preRollS, c01StartS, (pre + 1) / 10f));
                yield return null;
            }

            // C01 (4.4s): Sweeping High Crane over Dignified Hae Jomnon Climbing HillRoad (0.88 m/s!)
            ctx.SetEventName("ពិធីហែកូនកម្លោះចូលរោង", "Groom's Procession Arrives");
            yield return ctx.RunShot("C01_HaeKonKomlos_Crane", c01Dur, (u, dt) =>
            {
                float leadS = c01StartS + u * (c01Dur * procSpeed);
                PositionProcession(leadS);
                Vector3 gPos = cast.Groom ? cast.Groom.transform.position : groomEntPos;
                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 eye = gPos + new Vector3(Mathf.Lerp(3.8f, -1.6f, e), Mathf.Lerp(5.4f, 3.4f, e), Mathf.Lerp(8.8f, 5.8f, e));
                Vector3 look = gPos + Vector3.up * 1.12f;
                cam.SetLensTrack(Mathf.Lerp(38f, 44f, e), eye, look, 6.0f, 0.18f);
                cam.SetCinemaPose(eye, look, Time.time, 0.004f, 0.07f);
            }, fadeInDur: 0.40f, captureAtU: 0.52f);

            // C02 (4.6s): Smooth Heroic Groom Lead Arriving at Entrance (0.88 m/s!) — full-face centered framing!
            ctx.SetEventName("ពិធីទទួលកូនកម្លោះ", "Bride's Family Welcomes the Groom");
            ctx.Audio.PlayFootsteps(0.28f);
            yield return ctx.RunDialogueShot("C02_HaeKonKomlos_GroomLead", c02Dur, new[]
            {
                new CinematicCue(0.08f, DialogueSpeaker.Guest, "Achar", "The groom's procession has arrived! Welcome to the bride's home with joy and blessings!", "C01_Achar_01")
            }, (u, dt) =>
            {
                float leadS = c02StartS + u * (c02Dur * procSpeed);
                PositionProcession(leadS);
                Vector3 gPos = cast.Groom ? cast.Groom.transform.position : groomEntPos;
                Vector3 gFace = (cast.Groom && cast.Groom.HeadBone) ? cast.Groom.HeadBone.position + Vector3.up * 0.05f : gPos + Vector3.up * 1.56f;
                Vector3 gFwd = cast.Groom ? cast.Groom.transform.forward : Vector3.forward;
                Vector3 gRight = cast.Groom ? cast.Groom.transform.right : Vector3.right;
                float e = CinematicCameraRig.CinemaEase(u, 0.22f);
                Vector3 eye = gPos + gFwd * Mathf.Lerp(3.35f, 2.55f, e) + gRight * Mathf.Lerp(0.38f, -0.14f, e) + Vector3.up * 1.56f;
                cam.SetLensTrack(Mathf.Lerp(40f, 46f, e), eye, gFace, 2.8f, 0.26f);
                cam.SetCinemaPose(eye, gFace, Time.time, 0.003f, 0.05f);
            }, captureAtU: 0.55f);

            ctx.ClearEventName();

            // =========================================================================
            // C03 - C04: GROOM HALTS & SEES BRIDE EMERGING WITH MOTHER HOLDING HER + 3 SUB-BRIDES!
            // AUDIO TRANSITION: Hae Jomnon stays clearly audible as warm muffled background (820 Hz)
            // while ONE smooth continuous Clayface tension sound glides in underneath!
            // =========================================================================
            ctx.Audio.DuckAmbience(0.08f);
            ctx.Audio.SetStareLowBeat(level01: 0.18f, haeBedVol: 0.22f, haeLowPassHz: 1850f, fadeSpeed: 1.4f);

            // Clear archway welcomer Achar now that Mother escorts Bopha out of the stilt house
            if (cast.CoreGuests.Count > 1 && cast.CoreGuests[1])
                cast.CoreGuests[1].gameObject.SetActive(false);
            cast.SetHouseFrontDoorsOpen(true);

            groomCurrentPos = groomEntPos;
            brideCurrentPos = stairTopPt;
            if (cast.Groom)
            {
                Vector3 toStairs = (stairTopPt - groomCurrentPos); toStairs.y = 0f;
                cast.Groom.transform.SetPositionAndRotation(groomCurrentPos, Quaternion.LookRotation(toStairs.normalized, Vector3.up));
                cast.Groom.mode = KhmerAnimMode.IdleWarm;
                cast.Groom.emotion = KhmerEmotion.Joyful;
                cast.Groom.lookWorldPos = stairTopPt + Vector3.up * 1.45f;
            }
            PositionBrideEscortAtDist(0.25f, Time.time, enableEscortVisible: true);
            cast.SnapAllPosesImmediate();

            // C03 (3.0s): Smooth Over-the-Shoulder from Groom at Entrance gazing up as doors open & Bride appears!
            yield return ctx.RunShot("C03_GroomAtEntrance_LooksUpStairs", 3.0f, (u, dt) =>
            {
                Vector3 gToBride = brideCurrentPos - groomCurrentPos; gToBride.y = 0f; gToBride.Normalize();
                Vector3 gRightNow = Vector3.Cross(Vector3.up, gToBride).normalized;
                float e = CinematicCameraRig.CinemaEase(u, 0.24f);
                Vector3 eye = groomCurrentPos - gToBride * Mathf.Lerp(1.60f, 1.26f, e) + gRightNow * Mathf.Lerp(0.56f, 0.44f, e) + Vector3.up * 1.60f;
                Vector3 look = Vector3.Lerp(stairTopPt + Vector3.up * 0.85f, stairTopPt + Vector3.up * 1.38f, e);
                cam.SetLensTrack(Mathf.Lerp(40f, 48f, e), eye, look, 18f, 0.20f);
                cam.SetCinemaPose(eye, look, Time.time, 0.0020f, 0.032f);
            }, captureAtU: 0.52f);

            // C04 (3.2s): Bride Steps Out at Top of Wooden Stairs with Mother Holding Her Hand & Sub-Brides Behind!
            // Decoupled smooth world-space Bezier camera (ZERO stair-step bob!) synced with underwater bed + Clayface LOW (+)
            ctx.Audio.PlayWoodStairCreak(0.62f);
            ctx.Audio.SetStareLowBeat(level01: 0.24f, haeBedVol: 0.22f, haeLowPassHz: 1800f, fadeSpeed: 1.5f);
            Vector3 c04Eye0 = new(2.48f, 24.48f, 10.65f);
            Vector3 c04Eye1 = new(2.26f, 24.42f, 10.95f);
            Vector3 c04Eye2 = new(2.04f, 24.36f, 11.25f);

            yield return ctx.RunShot("C04_BrideStepsOut_TopStairs", 3.2f, (u, dt) =>
            {
                float dist = Mathf.Lerp(0.18f, 1.55f, u);
                PositionBrideEscortAtDist(dist, Time.time, enableEscortVisible: true);
                Vector3 smoothB = SampleEscortSmoothPos(dist, out _);
                float e = CinematicCameraRig.CinemaEase(u, 0.24f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(c04Eye0, c04Eye1, c04Eye2, e);
                Vector3 look = smoothB + Vector3.up * 1.30f;
                cam.SetLensTrack(Mathf.Lerp(42f, 48f, e), eye, look, 3.0f, 0.30f);
                cam.SetCinemaPose(eye, look, Time.time, 0.0020f, 0.032f);
            }, captureAtU: 0.58f);

            // =========================================================================
            // HELPER: SMOOTH GROOM STARE BEAT (EYELINE-MATCHED, PROGRESSIVELY CLOSER & TIGHTER!)
            // =========================================================================
            IEnumerator RunGroomLowBeat(
                string id, float dur, float groomZ,
                float dist0, float dist1, float side0, float side1,
                float fov0, float fov1, float lowLevel01, float haeBedVol, float haeLowPassHz, float bokeh = 0.42f)
            {
                groomCurrentPos = new Vector3(0.0f, CinematicCameraRig.GroundHeightAt(0.0f, groomZ, SiteLayout.HillElevation) + 0.02f, groomZ);
                ctx.Audio.SetStareLowBeat(lowLevel01, haeBedVol * 0.82f, haeLowPassHz, fadeSpeed: 4.0f);

                yield return ctx.RunShot(id, dur, (u, dt) =>
                {
                    Vector3 toBrideFlat = brideCurrentPos - groomCurrentPos; toBrideFlat.y = 0f;
                    if (toBrideFlat.sqrMagnitude < 0.001f) toBrideFlat = Vector3.forward;
                    toBrideFlat.Normalize();
                    Vector3 gRightNow = Vector3.Cross(Vector3.up, toBrideFlat).normalized;

                    if (cast.Groom)
                    {
                        cast.Groom.gameObject.SetActive(true);
                        cast.Groom.transform.SetPositionAndRotation(groomCurrentPos, Quaternion.LookRotation(toBrideFlat, Vector3.up));
                        cast.Groom.mode = KhmerAnimMode.IdleWarm;
                        cast.Groom.emotion = KhmerEmotion.Joyful;
                        cast.Groom.lookWorldPos = brideCurrentPos + Vector3.up * 1.44f;
                    }

                    // Live full-face target using actual HeadBone (+0.055m up to eyes/nose center) so eyes & brow are NEVER cropped!
                    Vector3 gFace = (cast.Groom && cast.Groom.HeadBone)
                        ? cast.Groom.HeadBone.position + Vector3.up * 0.055f
                        : groomCurrentPos + Vector3.up * 1.58f;
                    float e = CinematicCameraRig.CinemaEase(u, 0.25f);
                    float dCur = Mathf.Max(1.12f, Mathf.Lerp(dist0, dist1, e));
                    float fovCur = Mathf.Min(54f, Mathf.Lerp(fov0, fov1, e));
                    Vector3 eye = new Vector3(
                        groomCurrentPos.x + toBrideFlat.x * dCur + gRightNow.x * Mathf.Lerp(side0, side1, e),
                        gFace.y + Mathf.Lerp(-0.02f, 0.01f, e),
                        groomCurrentPos.z + toBrideFlat.z * dCur + gRightNow.z * Mathf.Lerp(side0, side1, e));
                    cam.SetLensTrack(fovCur, eye, gFace, dCur, bokeh);
                    cam.SetCinemaPose(eye, gFace, Time.time, 0.0016f, 0.025f);
                }, captureAtU: 0.50f);
            }

            // =========================================================================
            // HELPER: BUTTER-SMOOTH DECOUPLED BRIDE ESCORT BEAT (UNDERWATER BED + CLAYFACE PULSE!)
            // =========================================================================
            IEnumerator RunBrideSmoothEscortBeat(
                string id, float dur, float dist0, float dist1,
                Vector3 eyeP0, Vector3 eyeP1, Vector3 eyeP2,
                float lookYOff, float fov0, float fov1, float bokeh,
                float lowLevel01, float haeBedVol, float haeLowPassHz)
            {
                ctx.Audio.SetStareLowBeat(lowLevel01, haeBedVol * 0.82f, haeLowPassHz, fadeSpeed: 3.8f);
                yield return ctx.RunShot(id, dur, (u, dt) =>
                {
                    float d = Mathf.Lerp(dist0, dist1, u);
                    PositionBrideEscortAtDist(d, Time.time, enableEscortVisible: true);
                    Vector3 smoothB = SampleEscortSmoothPos(d, out _);
                    Vector3 look = smoothB + Vector3.up * lookYOff;
                    float e = CinematicCameraRig.CinemaEase(u, 0.25f);
                    Vector3 eye = CinematicCameraRig.EvaluateBezier(eyeP0, eyeP1, eyeP2, e);
                    cam.SetLensTrack(Mathf.Lerp(fov0, fov1, e), eye, look, Vector3.Distance(eye, look), bokeh);
                    cam.SetCinemaPose(eye, look, Time.time, 0.0016f, 0.028f);
                }, captureAtU: 0.52f);
            }

            // =========================================================================
            // EVENT #6 (OFF #1) — ពិធីរាប់ផ្លែឈើ (REDESIGNED: Warm balanced family fruit-counting tableau!)
            // =========================================================================
            yield return RunInGameEventSnapshotOffBeat(
                "C05_Event06_CountFruits", 1.65f,
                PictureTransitionStyle.CountFruitsGoldenSweep, new Vector2(0.42f, 0f),
                onStartAudio: () => { ctx.Audio.PlaySilkWhipWhoosh(0.42f); ctx.Audio.PlayCrowdCheer(0.30f); },
                stageAndShootPhoto: () =>
                {
                    Vector3 ringCenter = new(-1.35f, 23.70f, 20.85f);
                    Quaternion ringRot = Quaternion.Euler(0f, 180f, 0f);
                    cast.HideAllCoreGuests();
                    cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.RingExchange_SilverBlue);
                    houseWarmGo.SetActive(true);
                    houseWarmLt.intensity = 1.25f;
                    houseWarmGo.transform.position = ringCenter + ringRot * new Vector3(0f, 2.20f, 2.25f);

                    var setGo = props.CreateFruitCountingAndRingSet(ringCenter, ringRot);
                    Vector3 fruitFocus = ringCenter + ringRot * new Vector3(0f, 0.56f, 0.92f);

                    // Bride, Groom, Mother & Elder Uncle seated gracefully on golden thrones smiling warmly toward the counted fruit trays!
                    if (cast.Groom) { cast.Groom.gameObject.SetActive(true); cast.Groom.enableFootIK = false; cast.Groom.mode = KhmerAnimMode.SeatedSampeahGreet; cast.Groom.emotion = KhmerEmotion.Joyful; cast.Groom.transform.SetPositionAndRotation(ringCenter + ringRot * new Vector3(-0.44f, 0.04f, -0.32f), ringRot * Quaternion.Euler(0f, 8f, 0f)); cast.Groom.lookWorldPos = fruitFocus; }
                    if (cast.Bride) { cast.Bride.gameObject.SetActive(true); cast.Bride.enableFootIK = false; cast.Bride.mode = KhmerAnimMode.SeatedSampeahGreet; cast.Bride.emotion = KhmerEmotion.Joyful; cast.Bride.transform.SetPositionAndRotation(ringCenter + ringRot * new Vector3(0.44f, 0.08f, -0.32f), ringRot * Quaternion.Euler(0f, -8f, 0f)); cast.Bride.lookWorldPos = fruitFocus; }
                    if (cast.Mother) { cast.Mother.gameObject.SetActive(true); cast.Mother.enableFootIK = false; cast.Mother.mode = KhmerAnimMode.SeatedChairCalm; cast.Mother.emotion = KhmerEmotion.Joyful; cast.Mother.transform.SetPositionAndRotation(ringCenter + ringRot * new Vector3(1.38f, 0.08f, -0.20f), ringRot * Quaternion.Euler(0f, -18f, 0f)); cast.Mother.lookWorldPos = fruitFocus; }
                    if (cast.CoreGuests.Count > 5 && cast.CoreGuests[5]) { var eu = cast.CoreGuests[5]; eu.gameObject.SetActive(true); eu.enableFootIK = false; eu.mode = KhmerAnimMode.SeatedChairCalm; eu.emotion = KhmerEmotion.Joyful; eu.transform.SetPositionAndRotation(ringCenter + ringRot * new Vector3(-1.38f, 0.04f, -0.20f), ringRot * Quaternion.Euler(0f, 18f, 0f)); eu.lookWorldPos = fruitFocus; }
                    // Achar kneels respectfully inside right foreground gesturing gently over the ceremonial fruit trays (NO cropped off-screen arms!)
                    if (cast.CoreGuests.Count > 1 && cast.CoreGuests[1]) { var ac = cast.CoreGuests[1]; ac.gameObject.SetActive(true); ac.enableFootIK = false; ac.mode = KhmerAnimMode.KneelSampeah; ac.emotion = KhmerEmotion.Joyful; ac.transform.SetPositionAndRotation(ringCenter + ringRot * new Vector3(-1.18f, 0f, 1.38f), ringRot * Quaternion.Euler(0f, 128f, 0f)); ac.lookWorldPos = fruitFocus; }
                    cast.SnapAllPosesImmediate();

                    Vector3 eye = ringCenter + ringRot * new Vector3(0.06f, 1.56f, 3.85f);
                    Vector3 look = ringCenter + ringRot * new Vector3(0f, 0.88f, 0.20f);
                    Texture2D snap = CaptureLiveGamePhoto(eye, look, 34f, 4.0f, 0.18f);
                    if (setGo) setGo.SetActive(false);
                    return snap;
                });

            // =========================================================================
            // LOW (++) — Groom Awe CU (z = -12.6) -> EVENT #7 ពិធីពិសាស្លា (Share Betel & Areca)
            // =========================================================================
            yield return RunGroomLowBeat(
                "C06_Loop1_GroomCU", 1.95f, groomZ: -12.6f,
                dist0: 1.42f, dist1: 1.22f, side0: 0.24f, side1: 0.14f,
                fov0: 50f, fov1: 56f, lowLevel01: 0.30f, haeBedVol: 0.27f, haeLowPassHz: 1750f, bokeh: 0.40f);

            // EVENT #7 (OFF #2) — ពិធីពិសាស្លា (REDESIGNED: Warm family betel-leaf offering & grateful Sampeah exchange!)
            yield return RunInGameEventSnapshotOffBeat(
                "C07_Event07_PisaSlaBetelAreca", 1.60f,
                PictureTransitionStyle.BetelLeafWarmDrift, new Vector2(-0.32f, 0f),
                onStartAudio: () => { ctx.Audio.PlaySacredBellChime(0.45f); ctx.Audio.PlayCrowdCheer(0.24f); },
                stageAndShootPhoto: () =>
                {
                    Vector3 betelCenter = new(-1.35f, 23.70f, 20.15f);
                    Quaternion betelRot = Quaternion.Euler(0f, 180f, 0f);
                    cast.HideAllCoreGuests();
                    cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.MorningProcession_GoldMaroon);
                    houseWarmGo.SetActive(true);
                    houseWarmLt.intensity = 1.28f;
                    houseWarmGo.transform.position = betelCenter + betelRot * new Vector3(0f, 2.05f, 1.85f);

                    var betelSet = props.CreateBetelAndArecaSharingSet(betelCenter, betelRot);
                    Vector3 trayFocus = betelCenter + betelRot * new Vector3(0f, 0.26f, 0.26f);

                    // Mother & Groom's Elder Uncle kneel facing each other across the golden Betel tray — Mother offers betel, Uncle receives in Sampeah!
                    if (cast.Mother)
                    {
                        cast.Mother.gameObject.SetActive(true); cast.Mother.enableFootIK = false;
                        cast.Mother.mode = KhmerAnimMode.KneelSampeah; cast.Mother.emotion = KhmerEmotion.Joyful;
                        cast.Mother.transform.SetPositionAndRotation(betelCenter + betelRot * new Vector3(0.68f, 0f, -0.22f), betelRot * Quaternion.Euler(0f, -44f, 0f));
                        cast.Mother.holdRightHandWorldPos = betelCenter + betelRot * new Vector3(0.16f, 0.34f, 0.22f);
                        cast.Mother.lookWorldPos = trayFocus;
                    }
                    if (cast.CoreGuests.Count > 5 && cast.CoreGuests[5])
                    {
                        var eu = cast.CoreGuests[5]; eu.gameObject.SetActive(true); eu.enableFootIK = false;
                        eu.mode = KhmerAnimMode.KneelSampeah; eu.emotion = KhmerEmotion.Joyful;
                        eu.transform.SetPositionAndRotation(betelCenter + betelRot * new Vector3(-0.68f, 0f, -0.22f), betelRot * Quaternion.Euler(0f, 44f, 0f));
                        eu.lookWorldPos = trayFocus;
                    }
                    if (cast.CoreGuests.Count > 1 && cast.CoreGuests[1]) { var ac = cast.CoreGuests[1]; ac.gameObject.SetActive(true); ac.enableFootIK = false; ac.mode = KhmerAnimMode.KneelSampeah; ac.emotion = KhmerEmotion.Joyful; ac.transform.SetPositionAndRotation(betelCenter + betelRot * new Vector3(-1.26f, 0f, 0.36f), betelRot * Quaternion.Euler(0f, 76f, 0f)); ac.lookWorldPos = trayFocus; }
                    if (cast.CoreGuests.Count > 8 && cast.CoreGuests[8]) { var au = cast.CoreGuests[8]; au.gameObject.SetActive(true); au.enableFootIK = false; au.mode = KhmerAnimMode.KneelSampeah; au.emotion = KhmerEmotion.Joyful; au.transform.SetPositionAndRotation(betelCenter + betelRot * new Vector3(1.26f, 0f, 0.36f), betelRot * Quaternion.Euler(0f, -76f, 0f)); au.lookWorldPos = trayFocus; }
                    if (cast.Groom) cast.Groom.gameObject.SetActive(false);
                    if (cast.Bride) cast.Bride.gameObject.SetActive(false);
                    cast.SnapAllPosesImmediate();

                    Vector3 eye = betelCenter + betelRot * new Vector3(0.04f, 1.38f, 2.58f);
                    Vector3 look = betelCenter + betelRot * new Vector3(0f, 0.60f, 0.14f);
                    Texture2D snap = CaptureLiveGamePhoto(eye, look, 36f, 2.8f, 0.22f);
                    if (betelSet) betelSet.SetActive(false);
                    return snap;
                });

            // =========================================================================
            // LOW (+++) — Bride Upper Stairs Glide -> EVENT #8 ពិធីបំពាក់ចិញ្ចៀន (Ring Exchange)
            // =========================================================================
            yield return RunBrideSmoothEscortBeat(
                "C08_Loop2_BrideUpperStairs", 2.25f, 1.55f, 3.05f,
                new Vector3(3.15f, 24.05f, 10.75f),
                new Vector3(3.00f, 23.92f, 10.45f),
                new Vector3(2.85f, 23.78f, 10.15f),
                lookYOff: 1.32f, fov0: 44f, fov1: 50f, bokeh: 0.34f,
                lowLevel01: 0.38f, haeBedVol: 0.27f, haeLowPassHz: 1700f);

            // EVENT #8 (OFF #3) — ពិធីបំពាក់ចិញ្ចៀន (REDESIGNED: Intimate facing pair — Groom actually slipping gleaming diamond ring onto Bride's hand!)
            yield return RunInGameEventSnapshotOffBeat(
                "C09_Event08_RingExchange", 1.65f,
                PictureTransitionStyle.RingDiamondLensGlint, new Vector2(0.20f, 0f),
                onStartAudio: () => { ctx.Audio.PlayRingShimmer(0.84f); },
                stageAndShootPhoto: () =>
                {
                    Vector3 ringCenter = new(-1.35f, 23.70f, 20.85f);
                    Quaternion ringRot = Quaternion.Euler(0f, 180f, 0f);
                    cast.HideAllCoreGuests();
                    cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.RingExchange_SilverBlue);
                    houseWarmGo.SetActive(true);
                    houseWarmLt.intensity = 1.22f;
                    houseWarmGo.transform.position = ringCenter + ringRot * new Vector3(0f, 2.05f, 1.75f);

                    var setGo = props.CreateFruitCountingAndRingSet(ringCenter, ringRot);
                    // Shared exact world contact point where Groom's hands hold Bride's left hand and slip the diamond wedding ring on!
                    Vector3 ringPoint = ringCenter + ringRot * new Vector3(0.02f, 1.02f, 0.08f);
                    var ringProp = props.CreateCeremonyRingProp(ringPoint);

                    if (cast.Bride)
                    {
                        cast.Bride.gameObject.SetActive(true); cast.Bride.enableFootIK = false;
                        cast.Bride.mode = KhmerAnimMode.SeatedChairCalm; cast.Bride.emotion = KhmerEmotion.Joyful;
                        cast.Bride.transform.SetPositionAndRotation(ringCenter + ringRot * new Vector3(0.32f, 0.08f, -0.24f), ringRot * Quaternion.Euler(0f, -54f, 0f));
                        cast.Bride.holdLeftHandWorldPos = ringPoint + ringRot * new Vector3(0.02f, -0.01f, 0f);
                        cast.Bride.lookWorldPos = ringPoint + Vector3.up * 0.04f;
                    }
                    if (cast.Groom)
                    {
                        cast.Groom.gameObject.SetActive(true); cast.Groom.enableFootIK = false;
                        cast.Groom.mode = KhmerAnimMode.SeatedChairCalm; cast.Groom.emotion = KhmerEmotion.Joyful;
                        cast.Groom.transform.SetPositionAndRotation(ringCenter + ringRot * new Vector3(-0.32f, 0.04f, -0.24f), ringRot * Quaternion.Euler(0f, 54f, 0f));
                        cast.Groom.holdLeftHandWorldPos  = ringPoint + ringRot * new Vector3(0.01f, -0.045f, -0.015f);
                        cast.Groom.holdRightHandWorldPos = ringPoint + ringRot * new Vector3(-0.02f, 0.022f, 0.015f);
                        cast.Groom.lookWorldPos = ringPoint + Vector3.up * 0.04f;
                    }
                    if (cast.Mother) { cast.Mother.gameObject.SetActive(true); cast.Mother.enableFootIK = false; cast.Mother.mode = KhmerAnimMode.SeatedChairCalm; cast.Mother.emotion = KhmerEmotion.Joyful; cast.Mother.transform.SetPositionAndRotation(ringCenter + ringRot * new Vector3(1.36f, 0.08f, -0.20f), ringRot * Quaternion.Euler(0f, -26f, 0f)); cast.Mother.lookWorldPos = ringPoint; }
                    cast.SnapAllPosesImmediate();

                    Vector3 eye = ringCenter + ringRot * new Vector3(0.02f, 1.38f, 2.08f);
                    Vector3 look = ringCenter + ringRot * new Vector3(0.0f, 1.13f, -0.08f);
                    Texture2D snap = CaptureLiveGamePhoto(eye, look, 46f, 2.2f, 0.30f);
                    if (setGo) setGo.SetActive(false);
                    if (ringProp) ringProp.SetActive(false);
                    return snap;
                });

            // =========================================================================
            // LOW (++++) — Groom Reaction (z = -10.8) + Bride Mid-Stairs -> EVENT #9 ពិធីកាត់សក់បង្កក់សិរី (Hair Cutting)
            // =========================================================================
            yield return RunGroomLowBeat(
                "C10_Loop3_GroomReaction", 1.70f, groomZ: -10.8f,
                dist0: 1.36f, dist1: 1.18f, side0: -0.34f, side1: -0.22f,
                fov0: 52f, fov1: 58f, lowLevel01: 0.46f, haeBedVol: 0.26f, haeLowPassHz: 1650f, bokeh: 0.42f);

            ctx.Audio.PlayWoodStairCreak(0.54f);
            yield return RunBrideSmoothEscortBeat(
                "C11_Loop3_BrideMidStairsEscort", 2.15f, 3.05f, 4.75f,
                new Vector3(0.15f, 23.16f, 7.10f),
                new Vector3(-0.55f, 22.94f, 6.75f),
                new Vector3(-1.25f, 22.74f, 6.45f),
                lookYOff: 1.26f, fov0: 38f, fov1: 44f, bokeh: 0.24f,
                lowLevel01: 0.52f, haeBedVol: 0.26f, haeLowPassHz: 1620f);

            // EVENT #9 (OFF #4) — ពិធីកាត់សក់បង្កក់សិរី (REDESIGNED: Clear low table, Mother & Achar close beside couple holding real golden scissors at their hair!)
            yield return RunInGameEventSnapshotOffBeat(
                "C12_Event09_HairCutting", 1.65f,
                PictureTransitionStyle.ScissorsDiagonalSnip, new Vector2(-0.30f, 0.06f),
                onStartAudio: () => { ctx.Audio.PlayScissorsSnip(0.94f); },
                stageAndShootPhoto: () =>
                {
                    Vector3 stageCenter = new(13.20f, 21.24f, 2.20f);
                    Quaternion stageRot = Quaternion.Euler(0f, 180f, 0f);
                    cast.HideAllCoreGuests();
                    cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.HairCutting_PeachGold);

                    // Temporarily hide built-in stage chairs/tray so ONLY our clean golden thrones appear (zero double-chair edge overlap!)
                    var builtInChairs = GameObject.Find("Ceremonial hair cutting chairs - Bride Groom and Attendants");
                    var builtInTray   = GameObject.Find("Ceremonial hair cutting tray and blessing tools");
                    bool hadChairs = builtInChairs && builtInChairs.activeSelf;
                    bool hadTray   = builtInTray && builtInTray.activeSelf;
                    if (builtInChairs) builtInChairs.SetActive(false);
                    if (builtInTray)   builtInTray.SetActive(false);

                    var stageTableGo = props.CreateCleanHairCuttingStageSet(stageCenter);

                    // Seat Bride & Groom cleanly in the EXACT MIDDLE of their golden chair cushions (z = -0.09 tucked comfortably toward backrest!)
                    Vector3 bCrownPt = stageCenter + stageRot * new Vector3(0.52f, 1.30f, -0.05f);
                    Vector3 gCrownPt = stageCenter + stageRot * new Vector3(-0.52f, 1.38f, -0.05f);
                    var scisB = props.CreateCeremonyScissorsProp(bCrownPt, stageRot * Quaternion.Euler(0f, -72f, 16f));
                    var scisG = props.CreateCeremonyScissorsProp(gCrownPt, stageRot * Quaternion.Euler(0f, 72f, -16f));

                    if (cast.Bride) { cast.Bride.gameObject.SetActive(true); cast.Bride.enableFootIK = false; cast.Bride.mode = KhmerAnimMode.SeatedSampeahGreet; cast.Bride.emotion = KhmerEmotion.Reverent; cast.Bride.transform.SetPositionAndRotation(stageCenter + stageRot * new Vector3(0.42f, 0.05f, -0.09f), stageRot * Quaternion.Euler(0f, -6f, 0f)); cast.Bride.lookWorldPos = stageCenter + stageRot * new Vector3(0.35f, 1.08f, 2.2f); }
                    if (cast.Groom) { cast.Groom.gameObject.SetActive(true); cast.Groom.enableFootIK = false; cast.Groom.mode = KhmerAnimMode.SeatedSampeahGreet; cast.Groom.emotion = KhmerEmotion.Reverent; cast.Groom.transform.SetPositionAndRotation(stageCenter + stageRot * new Vector3(-0.42f, 0.02f, -0.09f), stageRot * Quaternion.Euler(0f, 6f, 0f)); cast.Groom.lookWorldPos = stageCenter + stageRot * new Vector3(-0.35f, 1.14f, 2.2f); }
                    // Mother & Achar stand close right beside Bride & Groom's shoulders holding golden ceremonial scissors right beside their crowns!
                    if (cast.Mother)
                    {
                        cast.Mother.gameObject.SetActive(true); cast.Mother.enableFootIK = false;
                        cast.Mother.mode = KhmerAnimMode.IdleWarm; cast.Mother.emotion = KhmerEmotion.Joyful;
                        cast.Mother.transform.SetPositionAndRotation(stageCenter + stageRot * new Vector3(0.96f, 0f, -0.10f), stageRot * Quaternion.Euler(0f, -66f, 0f));
                        cast.Mother.holdRightHandWorldPos = bCrownPt + stageRot * new Vector3(0.06f, -0.02f, 0f);
                        cast.Mother.lookWorldPos = bCrownPt;
                    }
                    if (cast.CoreGuests.Count > 1 && cast.CoreGuests[1])
                    {
                        var ac = cast.CoreGuests[1]; ac.gameObject.SetActive(true); ac.enableFootIK = false;
                        ac.mode = KhmerAnimMode.IdleWarm; ac.emotion = KhmerEmotion.Joyful;
                        ac.transform.SetPositionAndRotation(stageCenter + stageRot * new Vector3(-0.96f, 0f, -0.10f), stageRot * Quaternion.Euler(0f, 66f, 0f));
                        ac.holdLeftHandWorldPos = gCrownPt + stageRot * new Vector3(-0.06f, -0.02f, 0f);
                        ac.lookWorldPos = gCrownPt;
                    }
                    cast.SnapAllPosesImmediate();

                    Vector3 eye = stageCenter + stageRot * new Vector3(0f, 1.48f, 3.15f);
                    Vector3 look = stageCenter + stageRot * new Vector3(0f, 1.16f, -0.05f);
                    Texture2D snap = CaptureLiveGamePhoto(eye, look, 36f, 3.4f, 0.22f);
                    if (stageTableGo) stageTableGo.SetActive(false);
                    if (scisB) scisB.SetActive(false);
                    if (scisG) scisG.SetActive(false);
                    if (builtInChairs) builtInChairs.SetActive(hadChairs);
                    if (builtInTray)   builtInTray.SetActive(hadTray);
                    return snap;
                });

            // =========================================================================
            // LATE MORNING BLESSING CEREMONIES (#10..#15)
            // LOW (+++++) — Groom Smile CU (z = -8.6) -> EVENT #10 ពិធីបើកវាំងនន (Curtain-Opening Ceremony)
            // =========================================================================
            yield return RunGroomLowBeat(
                "C13_Loop4_GroomSmile", 1.50f, groomZ: -8.6f,
                dist0: 1.12f, dist1: 0.96f, side0: 0.18f, side1: 0.10f,
                fov0: 58f, fov1: 64f, lowLevel01: 0.60f, haeBedVol: 0.25f, haeLowPassHz: 1580f, bokeh: 0.44f);

            // EVENT #10 (OFF #5) — ពិធីបើកវាំងនន (REDESIGNED: Mother & Sub-Bride holding open the real parted curtains revealing radiant Bride to Groom!)
            yield return RunInGameEventSnapshotOffBeat(
                "C14_Event10_CurtainOpening", 1.65f,
                PictureTransitionStyle.CurtainPartingReveal, new Vector2(0f, 0.08f),
                onStartAudio: () => { ctx.Audio.PlaySilkWhipWhoosh(0.68f); ctx.Audio.PlayRingShimmer(0.45f); },
                stageAndShootPhoto: () =>
                {
                    Vector3 curCenter = new(-1.35f, 23.70f, 21.15f);
                    Quaternion curRot = Quaternion.Euler(0f, 180f, 0f);
                    cast.HideAllCoreGuests();
                    cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.AfternoonRoyal_BurgundyGold);
                    houseWarmGo.SetActive(true);
                    houseWarmLt.intensity = 1.32f;
                    houseWarmGo.transform.position = curCenter + curRot * new Vector3(0f, 2.15f, 1.95f);

                    var curtainSet = props.CreateCurtainOpeningArchSet(curCenter, curRot);
                    Vector3 brideFaceFocus = curCenter + curRot * new Vector3(0f, 1.44f, -0.05f);
                    Vector3 groomPos10 = curCenter + curRot * new Vector3(-0.78f, 0f, 1.52f);

                    if (cast.Bride) { cast.Bride.gameObject.SetActive(true); cast.Bride.enableFootIK = false; cast.Bride.mode = KhmerAnimMode.SampeahBow; cast.Bride.emotion = KhmerEmotion.Joyful; cast.Bride.transform.SetPositionAndRotation(curCenter + curRot * new Vector3(0f, 0f, -0.06f), curRot); cast.Bride.lookWorldPos = groomPos10 + Vector3.up * 1.50f; }
                    if (cast.Mother)
                    {
                        cast.Mother.gameObject.SetActive(true); cast.Mother.enableFootIK = false;
                        cast.Mother.mode = KhmerAnimMode.IdleWarm; cast.Mother.emotion = KhmerEmotion.Joyful;
                        cast.Mother.transform.SetPositionAndRotation(curCenter + curRot * new Vector3(0.92f, 0f, 0.24f), curRot * Quaternion.Euler(0f, -32f, 0f));
                        // Mother's right hand gently holds open the crimson-gold curtain sash!
                        cast.Mother.holdRightHandWorldPos = curCenter + curRot * new Vector3(0.84f, 1.15f, 0.08f);
                        cast.Mother.lookWorldPos = brideFaceFocus;
                    }
                    if (cast.CoreGuests.Count > 0 && cast.CoreGuests[0])
                    {
                        var sb = cast.CoreGuests[0]; sb.gameObject.SetActive(true); sb.enableFootIK = false;
                        sb.mode = KhmerAnimMode.IdleWarm; sb.emotion = KhmerEmotion.Joyful;
                        sb.transform.SetPositionAndRotation(curCenter + curRot * new Vector3(-0.92f, 0f, 0.24f), curRot * Quaternion.Euler(0f, 32f, 0f));
                        // Sub-Bride's left hand gently holds open the opposite crimson-gold curtain sash!
                        sb.holdLeftHandWorldPos = curCenter + curRot * new Vector3(-0.84f, 1.15f, 0.08f);
                        sb.lookWorldPos = brideFaceFocus;
                    }
                    // Groom stands respectfully in foreground right gazing in awe as the curtains part to reveal Bride!
                    if (cast.Groom)
                    {
                        cast.Groom.gameObject.SetActive(true); cast.Groom.enableFootIK = false;
                        cast.Groom.mode = KhmerAnimMode.SampeahBow; cast.Groom.emotion = KhmerEmotion.Joyful;
                        Vector3 toBride = (brideFaceFocus - groomPos10); toBride.y = 0f;
                        cast.Groom.transform.SetPositionAndRotation(groomPos10, Quaternion.LookRotation(toBride.normalized));
                        cast.Groom.lookWorldPos = brideFaceFocus;
                    }
                    cast.SnapAllPosesImmediate();

                    Vector3 eye = curCenter + curRot * new Vector3(0.32f, 1.54f, 3.15f);
                    Vector3 look = curCenter + curRot * new Vector3(-0.08f, 1.30f, 0.05f);
                    Texture2D snap = CaptureLiveGamePhoto(eye, look, 38f, 3.2f, 0.24f);
                    if (curtainSet) curtainSet.SetActive(false);
                    return snap;
                });

            // =========================================================================
            // LOW (++++++) — Bride Lower Stairs Glide -> EVENT #11 ពិធីសំពះផ្ទឹម (Sompeah Phtim Together)
            // =========================================================================
            yield return RunBrideSmoothEscortBeat(
                "C15_Loop4_BrideLowerStairs", 1.85f, 4.75f, 6.25f,
                new Vector3(-1.55f, 22.44f, 6.75f),
                new Vector3(-1.35f, 22.38f, 6.25f),
                new Vector3(-1.15f, 22.32f, 5.75f),
                lookYOff: 1.26f, fov0: 42f, fov1: 48f, bokeh: 0.26f,
                lowLevel01: 0.68f, haeBedVol: 0.25f, haeLowPassHz: 1550f);

            // EVENT #11 (OFF #6) — ពិធីសំពះផ្ទឹម (REDESIGNED: Synchronized kneeling lotus Sompeah over twin crimson-gold bolster pillows!)
            yield return RunInGameEventSnapshotOffBeat(
                "C16_Event11_SompeahPhtim", 1.65f,
                PictureTransitionStyle.SompeahReverentIris, new Vector2(0f, -0.22f),
                onStartAudio: () => { ctx.Audio.PlayTempleBellChime(0.76f); },
                stageAndShootPhoto: () =>
                {
                    Vector3 phtimCenter = new(-1.35f, 23.70f, 20.65f);
                    Quaternion phtimRot = Quaternion.Euler(0f, 180f, 0f);
                    Vector3 pFwd = phtimRot * Vector3.forward;
                    Vector3 pRight = phtimRot * Vector3.right;
                    cast.HideAllCoreGuests();
                    cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.AfternoonRoyal_BurgundyGold);
                    houseWarmGo.SetActive(true);
                    houseWarmLt.intensity = 1.30f;
                    houseWarmGo.transform.position = phtimCenter + pFwd * 1.65f + Vector3.up * 2.10f;

                    var cushions = props.CreateSompeahAndWristTieCushions(phtimCenter, phtimRot, withRedThreads: false);
                    Vector3 altarFocus = phtimCenter + pFwd * 1.45f + Vector3.up * 0.85f;

                    if (cast.Bride) { cast.Bride.gameObject.SetActive(true); cast.Bride.enableFootIK = false; cast.Bride.mode = KhmerAnimMode.KneelSampeah; cast.Bride.emotion = KhmerEmotion.Reverent; cast.Bride.transform.SetPositionAndRotation(phtimCenter + pRight * 0.36f, phtimRot); cast.Bride.lookWorldPos = altarFocus; }
                    if (cast.Groom) { cast.Groom.gameObject.SetActive(true); cast.Groom.enableFootIK = false; cast.Groom.mode = KhmerAnimMode.KneelSampeah; cast.Groom.emotion = KhmerEmotion.Reverent; cast.Groom.transform.SetPositionAndRotation(phtimCenter - pRight * 0.36f, phtimRot); cast.Groom.lookWorldPos = altarFocus; }
                    if (cast.Mother) { cast.Mother.gameObject.SetActive(true); cast.Mother.enableFootIK = false; cast.Mother.mode = KhmerAnimMode.KneelSampeah; cast.Mother.emotion = KhmerEmotion.Joyful; cast.Mother.transform.SetPositionAndRotation(phtimCenter - pFwd * 0.58f + pRight * 0.98f, phtimRot * Quaternion.Euler(0f, -14f, 0f)); cast.Mother.lookWorldPos = altarFocus; }
                    if (cast.CoreGuests.Count > 1 && cast.CoreGuests[1]) { var ac = cast.CoreGuests[1]; ac.gameObject.SetActive(true); ac.enableFootIK = false; ac.mode = KhmerAnimMode.KneelSampeah; ac.emotion = KhmerEmotion.Joyful; ac.transform.SetPositionAndRotation(phtimCenter - pFwd * 0.58f - pRight * 0.98f, phtimRot * Quaternion.Euler(0f, 14f, 0f)); ac.lookWorldPos = altarFocus; }
                    cast.SnapAllPosesImmediate();

                    Vector3 eye = phtimCenter + pFwd * 2.48f + Vector3.up * 1.36f;
                    Vector3 look = phtimCenter + pFwd * 0.18f + Vector3.up * 0.86f;
                    Texture2D snap = CaptureLiveGamePhoto(eye, look, 38f, 2.6f, 0.24f);
                    if (cushions) cushions.SetActive(false);
                    return snap;
                });

            // =========================================================================
            // LOW (+++++++) — Groom & Bride FULL-FACE Close-Ups -> EVENT #12 ពិធីបង្វិលពពិល (Bongvil Popil Candle Circle!)
            // =========================================================================
            yield return RunGroomLowBeat(
                "C17_Loop5_GroomEyesECU", 1.35f, groomZ: -6.4f,
                dist0: 1.24f, dist1: 1.12f, side0: -0.06f, side1: 0.02f,
                fov0: 48f, fov1: 54f, lowLevel01: 0.76f, haeBedVol: 0.24f, haeLowPassHz: 1500f, bokeh: 0.40f);

            // Full-face portrait on Bopha stepping gracefully off the bottom wooden step (eyes, smile & crown cleanly framed!)
            yield return RunBrideSmoothEscortBeat(
                "C18_Loop5_BrideEyesECU", 1.40f, 6.25f, 6.95f,
                new Vector3(-1.32f, 22.64f, 7.18f),
                new Vector3(-1.22f, 22.60f, 7.00f),
                new Vector3(-1.12f, 22.56f, 6.82f),
                lookYOff: 1.52f, fov0: 46f, fov1: 52f, bokeh: 0.38f,
                lowLevel01: 0.80f, haeBedVol: 0.24f, haeLowPassHz: 1480f);

            // EVENT #12 (OFF #7) — ពិធីបង្វិលពពិល (REDESIGNED: Open-front blessing semicircle — Mother holds glowing Popil candle & waves sacred smoke!)
            yield return RunInGameEventSnapshotOffBeat(
                "C19_Event12_BongvilPopil", 1.65f,
                PictureTransitionStyle.PopilCandleOrbitGlow, new Vector2(0f, -0.25f),
                onStartAudio: () => { ctx.Audio.PlaySacredBellChime(0.68f); },
                stageAndShootPhoto: () =>
                {
                    Vector3 popilCenter = new(-1.35f, 23.70f, 20.65f);
                    Quaternion popilRot = Quaternion.Euler(0f, 180f, 0f);
                    Vector3 tFwd = popilRot * Vector3.forward;
                    Vector3 tRight = popilRot * Vector3.right;
                    cast.HideAllCoreGuests();
                    cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.AfternoonRoyal_BurgundyGold);
                    houseWarmGo.SetActive(true);
                    houseWarmLt.intensity = 1.24f;
                    houseWarmGo.transform.position = popilCenter + tFwd * 0.95f + Vector3.up * 1.90f;

                    var popilSet = props.CreatePopilFloralCenterpieceAndSmoke(popilCenter + tFwd * 0.50f);
                    Vector3 momPopilPos = popilCenter + tFwd * 0.88f + tRight * 1.02f;
                    Vector3 candleWorldPos = popilCenter + tFwd * 0.62f + tRight * 0.68f + Vector3.up * 0.74f;
                    var popilCandle = props.CreatePopilCandleHolder(candleWorldPos);

                    if (cast.Bride) { cast.Bride.gameObject.SetActive(true); cast.Bride.enableFootIK = false; cast.Bride.mode = KhmerAnimMode.KneelSampeah; cast.Bride.emotion = KhmerEmotion.Reverent; cast.Bride.transform.SetPositionAndRotation(popilCenter + tRight * 0.34f, popilRot); cast.Bride.lookWorldPos = candleWorldPos; }
                    if (cast.Groom) { cast.Groom.gameObject.SetActive(true); cast.Groom.enableFootIK = false; cast.Groom.mode = KhmerAnimMode.KneelSampeah; cast.Groom.emotion = KhmerEmotion.Reverent; cast.Groom.transform.SetPositionAndRotation(popilCenter - tRight * 0.34f, popilRot); cast.Groom.lookWorldPos = candleWorldPos; }

                    // 4 married relatives seated cleanly in an open-front horseshoe behind/flanking the couple (ZERO camera blockage!)
                    Vector3[] ringOffsets = {
                        -tFwd * 0.85f + tRight * 1.05f,
                        -tFwd * 1.05f + tRight * 0.35f,
                        -tFwd * 1.05f - tRight * 0.35f,
                        -tFwd * 0.85f - tRight * 1.05f
                    };
                    int[] guestSlots = { 0, 1, 5, 8 };
                    for (int k = 0; k < ringOffsets.Length; k++)
                    {
                        int slot = guestSlots[k];
                        if (slot >= cast.CoreGuests.Count || !cast.CoreGuests[slot]) continue;
                        var g = cast.CoreGuests[slot];
                        g.gameObject.SetActive(true); g.enableFootIK = false;
                        g.mode = KhmerAnimMode.KneelSampeah; g.emotion = KhmerEmotion.Joyful;
                        Vector3 gp = popilCenter + ringOffsets[k];
                        Vector3 toC = popilCenter - gp; toC.y = 0f;
                        g.transform.SetPositionAndRotation(gp, Quaternion.LookRotation(toC.normalized));
                        g.lookWorldPos = popilCenter + Vector3.up * 0.90f;
                    }
                    // Mother sits front-left 3/4 cradling the glowing brass Popil candle directly in her left hand while sweeping smoke inward!
                    if (cast.Mother)
                    {
                        cast.Mother.gameObject.SetActive(true); cast.Mother.enableFootIK = false;
                        cast.Mother.mode = KhmerAnimMode.PopilWaveSmoke; cast.Mother.emotion = KhmerEmotion.Joyful;
                        Vector3 toC = popilCenter - momPopilPos; toC.y = 0f;
                        cast.Mother.transform.SetPositionAndRotation(momPopilPos, Quaternion.LookRotation(toC.normalized));
                        cast.Mother.holdLeftHandWorldPos = candleWorldPos + Vector3.down * 0.06f;
                        cast.Mother.lookWorldPos = popilCenter + Vector3.up * 0.92f;
                    }
                    cast.SnapAllPosesImmediate();

                    Vector3 eye = popilCenter + tFwd * 2.68f - tRight * 0.56f + Vector3.up * 1.56f;
                    Vector3 look = popilCenter + tFwd * 0.15f + Vector3.up * 0.82f;
                    Texture2D snap = CaptureLiveGamePhoto(eye, look, 34f, 3.2f, 0.22f);
                    if (popilSet) popilSet.SetActive(false);
                    if (popilCandle) popilCandle.SetActive(false);
                    return snap;
                });

            // =========================================================================
            // LOW (++++++++) — Groom Walks Courtyard -> EVENT #13 ពិធីចងដៃ (Wrist Tying)
            //                 -> Bride Courtyard Escort -> EVENT #14 ពិធីបាចផ្កាស្លា (Areca Shower)
            //                 -> EVENT #15 ពិធីព្រះថោងតោងស្បៃនាងនាគ (Groom Holds Bride's Sbai)
            // =========================================================================
            ctx.Audio.SetStareLowBeat(0.86f, haeBedVol: 0.24f, haeLowPassHz: 1450f, fadeSpeed: 3.0f);
            yield return ctx.RunShot("C20A_Loop6_GroomStepsForward", 1.95f, (u, dt) =>
            {
                Vector3 gp = Vector3.Lerp(groomWalkStart, groomMeet, u);
                groomCurrentPos = gp;
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.dignifiedGait = true;
                    cast.Groom.enableFootIK = true;
                    cast.Groom.mode = u < 0.92f ? KhmerAnimMode.WalkNatural : KhmerAnimMode.IdleWarm;
                    cast.Groom.transform.SetPositionAndRotation(gp, Quaternion.LookRotation((brideMeet - gp).normalized, Vector3.up));
                    cast.Groom.lookWorldPos = brideMeet + Vector3.up * 1.46f;
                }
                float e = CinematicCameraRig.CinemaEase(u, 0.24f);
                Vector3 eye = Vector3.Lerp(groomWalkStart + new Vector3(-1.45f, 1.46f, 1.60f), groomMeet + new Vector3(-1.25f, 1.48f, 1.30f), e);
                Vector3 look = gp + Vector3.up * 1.46f;
                cam.SetLensTrack(Mathf.Lerp(48f, 55f, e), eye, look, 2.2f, 0.36f);
                cam.SetCinemaPose(eye, look, Time.time, 0.0020f, 0.036f);
            }, captureAtU: 0.50f);

            // EVENT #13 (OFF #8) — ពិធីចងដៃ (REDESIGNED: Clean wooden hall, couple kneeling facing camera with wrists on bolsters, Mother & Uncle tying visible red threads!)
            yield return RunInGameEventSnapshotOffBeat(
                "C20B_Event13_ChongDaiWristTie", 1.60f,
                PictureTransitionStyle.RedThreadRibbonWrap, new Vector2(0f, 0.20f),
                onStartAudio: () => { ctx.Audio.PlayCrowdCheer(0.42f); ctx.Audio.PlaySilkWhipWhoosh(0.46f); },
                stageAndShootPhoto: () =>
                {
                    Vector3 tieCenter = new(-1.35f, 23.70f, 20.65f);
                    Quaternion tieRot = Quaternion.Euler(0f, 180f, 0f);
                    Vector3 tFwd = tieRot * Vector3.forward;
                    Vector3 tRight = tieRot * Vector3.right;
                    cast.HideAllCoreGuests();
                    cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.AfternoonRoyal_BurgundyGold);
                    houseWarmGo.SetActive(true);
                    houseWarmLt.intensity = 1.28f;
                    houseWarmGo.transform.position = tieCenter + tFwd * 1.55f + Vector3.up * 2.10f;

                    Vector3 brideWristPt = tieCenter + tRight * 0.42f + tFwd * 0.42f + Vector3.up * 0.38f;
                    Vector3 groomWristPt = tieCenter - tRight * 0.42f + tFwd * 0.42f + Vector3.up * 0.38f;
                    var cushionsAndThreads = props.CreateSompeahAndWristTieCushions(tieCenter, tieRot, withRedThreads: true, brideWristWorld: brideWristPt, groomWristWorld: groomWristPt);

                    // Bride & Groom kneel warmly facing camera, wrists resting cleanly atop the crimson-gold bolster pillows!
                    if (cast.Bride)
                    {
                        cast.Bride.gameObject.SetActive(true); cast.Bride.enableFootIK = false;
                        cast.Bride.mode = KhmerAnimMode.ChongDaiReceive; cast.Bride.emotion = KhmerEmotion.Joyful;
                        cast.Bride.transform.SetPositionAndRotation(tieCenter + tRight * 0.38f, tieRot * Quaternion.Euler(0f, -8f, 0f));
                        cast.Bride.holdRightHandWorldPos = brideWristPt;
                        cast.Bride.lookWorldPos = brideWristPt + Vector3.up * 0.08f;
                    }
                    if (cast.Groom)
                    {
                        cast.Groom.gameObject.SetActive(true); cast.Groom.enableFootIK = false;
                        cast.Groom.mode = KhmerAnimMode.ChongDaiReceive; cast.Groom.emotion = KhmerEmotion.Joyful;
                        cast.Groom.transform.SetPositionAndRotation(tieCenter - tRight * 0.38f, tieRot * Quaternion.Euler(0f, 8f, 0f));
                        cast.Groom.holdLeftHandWorldPos = groomWristPt;
                        cast.Groom.lookWorldPos = groomWristPt + Vector3.up * 0.08f;
                    }
                    // Mother & Elder Uncle kneel at wide 3/4 side-front angles (so their smiling profiles & tying hands are clearly visible, NOT blocking the camera!)
                    if (cast.Mother)
                    {
                        cast.Mother.gameObject.SetActive(true); cast.Mother.enableFootIK = false;
                        cast.Mother.mode = KhmerAnimMode.WristTieBless; cast.Mother.emotion = KhmerEmotion.Joyful;
                        Vector3 mp = tieCenter + tRight * 1.06f + tFwd * 0.62f;
                        Vector3 toB = brideWristPt - mp; toB.y = 0f;
                        cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(toB.normalized));
                        cast.Mother.holdLeftHandWorldPos  = brideWristPt + tFwd * 0.03f + Vector3.up * 0.04f;
                        cast.Mother.holdRightHandWorldPos = brideWristPt - tFwd * 0.03f + Vector3.up * 0.04f;
                        cast.Mother.lookWorldPos = brideWristPt;
                    }
                    if (cast.CoreGuests.Count > 5 && cast.CoreGuests[5])
                    {
                        var eu = cast.CoreGuests[5]; eu.gameObject.SetActive(true); eu.enableFootIK = false;
                        eu.mode = KhmerAnimMode.WristTieBless; eu.emotion = KhmerEmotion.Joyful;
                        Vector3 ep = tieCenter - tRight * 1.06f + tFwd * 0.62f;
                        Vector3 toG = groomWristPt - ep; toG.y = 0f;
                        eu.transform.SetPositionAndRotation(ep, Quaternion.LookRotation(toG.normalized));
                        eu.holdLeftHandWorldPos  = groomWristPt - tFwd * 0.03f + Vector3.up * 0.04f;
                        eu.holdRightHandWorldPos = groomWristPt + tFwd * 0.03f + Vector3.up * 0.04f;
                        eu.lookWorldPos = groomWristPt;
                    }
                    cast.SnapAllPosesImmediate();

                    Vector3 eye = tieCenter + tFwd * 2.55f + Vector3.up * 1.48f;
                    Vector3 look = tieCenter + tFwd * 0.28f + Vector3.up * 0.78f;
                    Texture2D snap = CaptureLiveGamePhoto(eye, look, 36f, 2.8f, 0.22f);
                    if (cushionsAndThreads) cushionsAndThreads.SetActive(false);
                    return snap;
                });

            // Smooth Hero Courtyard Walk — Bride escorted by Mother holding her hand + 3 Sub-Brides behind!
            yield return RunBrideSmoothEscortBeat(
                "C20C_Loop6_BrideCourtyardEscort", 2.25f, fullEscortLen - 2.35f, fullEscortLen - 0.15f,
                new Vector3(-1.55f, 22.38f, -2.95f),
                new Vector3(-1.32f, 22.38f, -3.35f),
                new Vector3(-1.08f, 22.38f, -3.75f),
                lookYOff: 1.32f, fov0: 40f, fov1: 48f, bokeh: 0.28f,
                lowLevel01: 0.92f, haeBedVol: 0.24f, haeLowPassHz: 1420f);

            // EVENT #14 (OFF #9) — ពិធីបាចផ្កាស្លា (REDESIGNED: Joyful open-front horseshoe showering golden Pka Sla blossoms over smiling kneeling couple!)
            yield return RunInGameEventSnapshotOffBeat(
                "C20D_Event14_BachPkaSlaShower", 1.60f,
                PictureTransitionStyle.ArecaBlossomCascade, new Vector2(0.25f, 0f),
                onStartAudio: () => { ctx.Audio.PlayCrowdCheer(0.50f); ctx.Audio.PlayRingShimmer(0.62f); },
                stageAndShootPhoto: () =>
                {
                    Vector3 pkaCenter = new(-1.35f, 23.70f, 20.65f);
                    Quaternion pkaRot = Quaternion.Euler(0f, 180f, 0f);
                    Vector3 pFwd = pkaRot * Vector3.forward;
                    Vector3 pRight = pkaRot * Vector3.right;
                    cast.HideAllCoreGuests();
                    cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.AfternoonRoyal_BurgundyGold);
                    houseWarmGo.SetActive(true);
                    houseWarmLt.intensity = 1.34f;
                    houseWarmGo.transform.position = pkaCenter + pFwd * 1.55f + Vector3.up * 2.20f;

                    var blossomShower = props.CreateFrozenPkaSlaBlossomShowerSet(pkaCenter);
                    Vector3 coupleMid = pkaCenter + Vector3.up * 0.96f;

                    if (cast.Bride) { cast.Bride.gameObject.SetActive(true); cast.Bride.enableFootIK = false; cast.Bride.mode = KhmerAnimMode.KneelSampeah; cast.Bride.emotion = KhmerEmotion.Joyful; cast.Bride.transform.SetPositionAndRotation(pkaCenter + pRight * 0.36f, pkaRot); cast.Bride.lookWorldPos = pkaCenter + pFwd * 1.4f + Vector3.up * 1.35f; }
                    if (cast.Groom) { cast.Groom.gameObject.SetActive(true); cast.Groom.enableFootIK = false; cast.Groom.mode = KhmerAnimMode.KneelSampeah; cast.Groom.emotion = KhmerEmotion.Joyful; cast.Groom.transform.SetPositionAndRotation(pkaCenter - pRight * 0.36f, pkaRot); cast.Groom.lookWorldPos = pkaCenter + pFwd * 1.4f + Vector3.up * 1.35f; }
                    // Open-front joyful family horseshoe tossing blossoms cleanly toward the couple (ZERO camera blockage!)
                    if (cast.Mother) { cast.Mother.gameObject.SetActive(true); cast.Mother.enableFootIK = false; cast.Mother.mode = KhmerAnimMode.BachPkaThrowSeated; cast.Mother.emotion = KhmerEmotion.Joyful; Vector3 mp = pkaCenter + pRight * 1.12f + pFwd * 0.34f; cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation((pkaCenter - mp).normalized)); cast.Mother.lookWorldPos = coupleMid; }
                    if (cast.CoreGuests.Count > 1 && cast.CoreGuests[1]) { var ac = cast.CoreGuests[1]; ac.gameObject.SetActive(true); ac.enableFootIK = false; ac.mode = KhmerAnimMode.BachPkaThrowSeated; ac.emotion = KhmerEmotion.Joyful; Vector3 ap = pkaCenter - pRight * 1.12f + pFwd * 0.34f; ac.transform.SetPositionAndRotation(ap, Quaternion.LookRotation((pkaCenter - ap).normalized)); ac.lookWorldPos = coupleMid; }
                    if (cast.CoreGuests.Count > 3 && cast.CoreGuests[3]) { var g3 = cast.CoreGuests[3]; g3.gameObject.SetActive(true); g3.enableFootIK = false; g3.mode = KhmerAnimMode.BachPkaThrowSeated; g3.emotion = KhmerEmotion.Joyful; Vector3 gp = pkaCenter + pRight * 0.78f - pFwd * 0.78f; g3.transform.SetPositionAndRotation(gp, Quaternion.LookRotation((pkaCenter - gp).normalized)); g3.lookWorldPos = coupleMid; }
                    if (cast.CoreGuests.Count > 5 && cast.CoreGuests[5]) { var g5 = cast.CoreGuests[5]; g5.gameObject.SetActive(true); g5.enableFootIK = false; g5.mode = KhmerAnimMode.BachPkaThrowSeated; g5.emotion = KhmerEmotion.Joyful; Vector3 gp = pkaCenter - pRight * 0.78f - pFwd * 0.78f; g5.transform.SetPositionAndRotation(gp, Quaternion.LookRotation((pkaCenter - gp).normalized)); g5.lookWorldPos = coupleMid; }
                    cast.SnapAllPosesImmediate();

                    Vector3 eye = pkaCenter + pFwd * 2.75f + Vector3.up * 1.54f;
                    Vector3 look = pkaCenter + Vector3.up * 0.94f;
                    Texture2D snap = CaptureLiveGamePhoto(eye, look, 36f, 3.0f, 0.22f);
                    if (blossomShower) blossomShower.SetActive(false);
                    return snap;
                });

            // EVENT #15 (OFF #10) — ពិធីព្រះថោងតោងស្បៃនាងនាគ (REDESIGNED: Bride leads with golden Phan glancing warmly back; Groom grips visible golden Sbai ribbon!)
            yield return RunInGameEventSnapshotOffBeat(
                "C20E_Event15_PreahThongTaongSbai", 1.70f,
                PictureTransitionStyle.GoldenSbaiSilkTrail, new Vector2(-0.35f, 0f),
                onStartAudio: () => { ctx.Audio.PlaySilkWhipWhoosh(0.56f); ctx.Audio.PlayTempleBellChime(0.60f); },
                stageAndShootPhoto: () =>
                {
                    Vector3 brideLeadPos  = new(-4.52f, 23.70f, 20.58f);
                    Vector3 groomTrailPos = new(-3.86f, 23.70f, 20.32f);
                    Vector3 walkDir = (brideLeadPos - groomTrailPos); walkDir.y = 0f; walkDir.Normalize();
                    Quaternion walkRot = Quaternion.LookRotation(walkDir, Vector3.up);
                    Vector3 walkRight = Vector3.Cross(Vector3.up, walkDir).normalized;

                    cast.HideAllCoreGuests();
                    cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.AfternoonRoyal_BurgundyGold);
                    houseWarmGo.SetActive(true);
                    houseWarmLt.intensity = 1.32f;
                    houseWarmGo.transform.position = 0.5f * (brideLeadPos + groomTrailPos) + Vector3.up * 2.15f - walkRight * 1.25f;

                    Vector3 sbaiStartPt = brideLeadPos - walkRight * 0.14f - walkDir * 0.06f + Vector3.up * 1.24f;
                    Vector3 sbaiHoldPt  = Vector3.Lerp(brideLeadPos, groomTrailPos, 0.56f) - walkRight * 0.10f + Vector3.up * 1.04f;
                    var sbaiRibbon = props.CreateGoldenSbaiHoldLink(sbaiStartPt, sbaiHoldPt);

                    GameObject heldPhan = null;
                    if (cast.Bride)
                    {
                        cast.Bride.gameObject.SetActive(true);
                        cast.Bride.enableFootIK = false;
                        cast.Bride.mode = KhmerAnimMode.BrideCarryPhanWalk;
                        cast.Bride.emotion = KhmerEmotion.Joyful;
                        cast.Bride.transform.SetPositionAndRotation(brideLeadPos, walkRot);
                        // Bride glances affectionately back over her shoulder at Groom holding her golden Sbai!
                        cast.Bride.lookWorldPos = groomTrailPos + Vector3.up * 1.50f;
                        heldPhan = props.CreateBrideHandheldGoldenPhan(cast.Bride.transform);
                        CinematicPropFactory.BindPropGrips(cast.Bride, heldPhan);
                    }
                    if (cast.Groom)
                    {
                        cast.Groom.gameObject.SetActive(true);
                        cast.Groom.enableFootIK = false;
                        cast.Groom.mode = KhmerAnimMode.IdleWarm;
                        cast.Groom.emotion = KhmerEmotion.Joyful;
                        cast.Groom.transform.SetPositionAndRotation(groomTrailPos, walkRot);
                        cast.Groom.holdRightHandWorldPos = sbaiHoldPt;
                        cast.Groom.lookWorldPos = brideLeadPos + Vector3.up * 1.44f;
                    }
                    if (cast.Mother)
                    {
                        cast.Mother.gameObject.SetActive(true);
                        cast.Mother.enableFootIK = false;
                        cast.Mother.mode = KhmerAnimMode.ClapCheer;
                        cast.Mother.emotion = KhmerEmotion.Joyful;
                        Vector3 mp = 0.5f * (brideLeadPos + groomTrailPos) + walkRight * 1.35f;
                        cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(-walkRight));
                        cast.Mother.lookWorldPos = 0.5f * (brideLeadPos + groomTrailPos) + Vector3.up * 1.36f;
                    }
                    cast.SnapAllPosesImmediate();

                    Vector3 mid = 0.5f * (brideLeadPos + groomTrailPos);
                    Vector3 eye = mid - walkRight * 2.15f + walkDir * 0.62f + Vector3.up * 1.44f;
                    Vector3 look = mid + Vector3.up * 1.18f;
                    Texture2D snap = CaptureLiveGamePhoto(eye, look, 40f, 2.6f, 0.24f);
                    if (cast.Bride) cast.Bride.ClearPropGrips();
                    if (cast.Groom) cast.Groom.holdRightHandWorldPos = null;
                    if (heldPhan) heldPhan.SetActive(false);
                    if (sbaiRibbon) sbaiRibbon.SetActive(false);
                    return snap;
                });

            // =========================================================================
            // LOW (++++++++) -> INTIMATE EYE-LOCK SURGE -> SEAMLESS MATCHED SOMPEAH CLIMAX!
            // =========================================================================
            cast.SetHouseFrontDoorsOpen(false);
            cast.ClearAllHandHolds();
            cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.AfternoonRoyal_BurgundyGold);
            cast.SetHeroNecklaceVisible(false);

            Vector3 pairDir  = (brideMeet - groomMeet).normalized; // +Z
            Vector3 pairSide = Vector3.Cross(Vector3.up, pairDir).normalized; // +X (East)

            if (cast.Bride)
            {
                cast.Bride.gameObject.SetActive(true);
                cast.Bride.enableFootIK = true;
                cast.Bride.transform.SetPositionAndRotation(brideMeet, Quaternion.LookRotation(-pairDir, Vector3.up));
                // Hold radiant loving eye-lock first during C21A/C21B before raising hands together into Sompeah on C22!
                cast.Bride.mode = KhmerAnimMode.IdleWarm;
                cast.Bride.emotion = KhmerEmotion.Joyful;
                cast.Bride.lookWorldPos = groomMeet + Vector3.up * 1.54f;
            }
            if (cast.Groom)
            {
                cast.Groom.gameObject.SetActive(true);
                cast.Groom.enableFootIK = true;
                cast.Groom.transform.SetPositionAndRotation(groomMeet, Quaternion.LookRotation(pairDir, Vector3.up));
                cast.Groom.mode = KhmerAnimMode.IdleWarm;
                cast.Groom.emotion = KhmerEmotion.Joyful;
                cast.Groom.lookWorldPos = brideMeet + Vector3.up * 1.46f;
            }
            // Mother steps proudly behind-East of Bride smiling warmly; 3 Sub-Brides frame gracefully behind Bride!
            if (cast.Mother)
            {
                cast.Mother.gameObject.SetActive(true);
                cast.Mother.enableFootIK = true;
                Vector3 momWait = brideMeet + pairDir * 1.25f + pairSide * 1.15f;
                momWait.y = yardY;
                cast.Mother.transform.SetPositionAndRotation(momWait, Quaternion.LookRotation((sampeahMid - momWait).normalized, Vector3.up));
                cast.Mother.mode = KhmerAnimMode.SampeahBow;
                cast.Mother.emotion = KhmerEmotion.Joyful;
                cast.Mother.lookWorldPos = sampeahMid + Vector3.up * 1.44f;
            }
            float[] sbWaitX = { -1.60f, -0.45f, 2.00f };
            float[] sbWaitZ = {  1.95f, 2.35f, 2.05f };
            for (int s = 0; s < subBrides.Count; s++)
            {
                var sb = subBrides[s];
                if (!sb) continue;
                Vector3 sp = brideMeet + pairSide * sbWaitX[s] + pairDir * sbWaitZ[s];
                sp.y = yardY;
                sb.gameObject.SetActive(true);
                sb.enableFootIK = true;
                sb.transform.SetPositionAndRotation(sp, Quaternion.LookRotation(-pairDir, Vector3.up));
                sb.mode = KhmerAnimMode.SampeahBow;
                sb.emotion = KhmerEmotion.Joyful;
                sb.lookWorldPos = sampeahMid + Vector3.up * 1.44f;
            }
            cast.SnapAllPosesImmediate();

            // Matched mirror Groom <-> Bride FULL-FACE eye-lock right before Sompeah (smooth peak Clayface + audible Hae Jomnon!)
            ctx.Audio.SetStareLowBeat(0.96f, haeBedVol: 0.19f, haeLowPassHz: 1400f, fadeSpeed: 3.0f);
            yield return ctx.RunShot("C21A_Rapid_Groom", 1.10f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.24f);
                Vector3 gFace = (cast.Groom && cast.Groom.HeadBone) ? cast.Groom.HeadBone.position + Vector3.up * 0.055f : groomMeet + Vector3.up * 1.58f;
                Vector3 eye = new Vector3(
                    groomMeet.x + pairDir.x * Mathf.Lerp(1.38f, 1.22f, e) - pairSide.x * Mathf.Lerp(0.22f, 0.14f, e),
                    gFace.y,
                    groomMeet.z + pairDir.z * Mathf.Lerp(1.38f, 1.22f, e) - pairSide.z * Mathf.Lerp(0.22f, 0.14f, e));
                cam.SetLensTrack(Mathf.Lerp(48f, 54f, e), eye, gFace, 1.30f, 0.40f);
                cam.SetCinemaPose(eye, gFace, Time.time, 0.0016f, 0.024f);
            }, captureAtU: 0.50f);

            ctx.Audio.SetStareLowBeat(1.00f, haeBedVol: 0.18f, haeLowPassHz: 1380f, fadeSpeed: 3.0f);
            yield return ctx.RunShot("C21B_Rapid_Bride", 1.10f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.24f);
                Vector3 bFace = (cast.Bride && cast.Bride.HeadBone) ? cast.Bride.HeadBone.position + Vector3.up * 0.055f : brideMeet + Vector3.up * 1.50f;
                Vector3 eye = new Vector3(
                    brideMeet.x - pairDir.x * Mathf.Lerp(1.38f, 1.22f, e) + pairSide.x * Mathf.Lerp(0.22f, 0.14f, e),
                    bFace.y,
                    brideMeet.z - pairDir.z * Mathf.Lerp(1.38f, 1.22f, e) + pairSide.z * Mathf.Lerp(0.22f, 0.14f, e));
                cam.SetLensTrack(Mathf.Lerp(48f, 54f, e), eye, bFace, 1.30f, 0.40f);
                cam.SetCinemaPose(eye, bFace, Time.time, 0.0016f, 0.024f);
            }, captureAtU: 0.50f);

            // =========================================================================
            // C22 - C25: SYMMETRICAL SOMPEAH CLIMAX — SEAMLESS HARMONIC HANDOFF FROM LOW ++++++++!
            //            NO jarring HardSilenceAll before Sompeah! Key-matched swell blooms across
            //            C22 (2.9s) + C23 (2.7s) + C24 (4.7s) = 10.30s -> apex -> 1.80s Pure Black Silence!
            // =========================================================================
            ctx.Audio.BeginSompeahClimaxSwell(0.96f);

            // C22 (2.9s): Groom-Side OTS gliding smoothly as Bride & Groom both raise hands in synced Sompeah!
            yield return ctx.RunShot("C22_Sampeah_GroomSideEdge", 2.9f, (u, dt) =>
            {
                bool bowNow = u >= 0.08f;
                if (cast.Bride) cast.Bride.mode = bowNow ? KhmerAnimMode.SampeahBow : KhmerAnimMode.IdleWarm;
                if (cast.Groom) cast.Groom.mode = bowNow ? KhmerAnimMode.SampeahBow : KhmerAnimMode.IdleWarm;

                Vector3 bLook = brideMeet + Vector3.up * 1.38f;
                float e = CinematicCameraRig.CinemaEase(u, 0.22f);
                Vector3 eye = groomMeet - pairDir * Mathf.Lerp(0.66f, 0.56f, e) - pairSide * Mathf.Lerp(0.46f, 0.66f, e) + Vector3.up * 1.52f;
                cam.SetLensTrack(Mathf.Lerp(50f, 58f, e), eye, bLook, 2.4f, 0.42f);
                cam.SetCinemaPose(eye, bLook, Time.time, 0.0018f, 0.026f);
            }, captureAtU: 0.55f);

            // C23 (2.7s): Mirror Bride-Side OTS gliding smoothly onto Groom returning heartfelt Sompeah!
            yield return ctx.RunShot("C23_Sampeah_BrideSideEdge", 2.7f, (u, dt) =>
            {
                if (cast.Bride) cast.Bride.mode = KhmerAnimMode.SampeahBow;
                if (cast.Groom) cast.Groom.mode = KhmerAnimMode.SampeahBow;

                Vector3 gLook = groomMeet + Vector3.up * 1.46f;
                float e = CinematicCameraRig.CinemaEase(u, 0.22f);
                Vector3 eye = brideMeet + pairDir * Mathf.Lerp(0.66f, 0.56f, e) + pairSide * Mathf.Lerp(0.46f, 0.66f, e) + Vector3.up * 1.48f;
                cam.SetLensTrack(Mathf.Lerp(50f, 58f, e), eye, gLook, 2.4f, 0.42f);
                cam.SetCinemaPose(eye, gLook, Time.time, 0.0018f, 0.026f);
            }, captureAtU: 0.55f);

            // C24 (4.7s): POLE-FREE SYMMETRICAL SIDE-PROFILE OF BOTH PERFORMING SOMPEAH (West -> East view!)
            // Subtle warm golden bloom synced with the 10.10s harmonic swell climax apex + delicate jasmine petals!
            var petalGo = new GameObject("ClayfaceBachPkaPetals");
            props.AllCreated.Add(petalGo);
            var petalDrift = petalGo.AddComponent<PkaSlaPetalDrift>();
            petalDrift.Init(sampeahMid + Vector3.up * 1.85f);

            yield return ctx.RunShot("C24_Sampeah_WideSymmetrical", 4.7f, (u, dt) =>
            {
                if (cast.Bride) cast.Bride.mode = KhmerAnimMode.SampeahBow;
                if (cast.Groom) cast.Groom.mode = KhmerAnimMode.SampeahBow;

                float e = CinematicCameraRig.CinemaEase(u, 0.22f);
                // Smooth warm cinematic glow rising gently in sync with the Sompeah musical swell!
                float bloom = Mathf.SmoothStep(0f, 1f, u);
                cam.SetGrade(horrorBlend: 0f, warmthShift: Mathf.Lerp(0.14f, 0.24f, bloom), exposure: Mathf.Lerp(1.03f, 1.09f, bloom));

                // West side (-pairSide) looking East across open golden marquee aisle — ZERO dark pole between Groom & Bride!
                Vector3 eye = sampeahMid - pairSide * Mathf.Lerp(2.30f, 3.12f, e) + Vector3.up * Mathf.Lerp(1.38f, 1.48f, e);
                Vector3 look = sampeahMid + Vector3.up * 1.32f;
                cam.SetLensTrack(Mathf.Lerp(42f, 34f, e), eye, look, 3.0f, 0.22f);
                cam.SetCinemaPose(eye, look, Time.time, 0.0018f, 0.025f);
            }, captureAtU: 0.60f);

            // C25: IMMEDIATE HARD CUT TO PURE BLACK SCREEN FOR EXACT 1.80 SECONDS WITH 100% TOTAL SILENCE!
            ctx.ClearEventName();
            ctx.Audio.HardSilenceAll();
            ctx.Director.SetFadeImmediate(1f);
            cam.SetGrade(horrorBlend: 0f, warmthShift: 0.14f, exposure: 1.02f);
            if (petalGo) petalGo.SetActive(false);
            foreach (var p in processionProps) if (p) UnityEngine.Object.Destroy(p);
            processionProps.Clear();
            yield return new WaitForSeconds(1.80f * ctx.DurationScale);
        }
    }
}
