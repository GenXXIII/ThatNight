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

        // Unified continuous Bride escort path:
        //   0..2   : Inside stilt-house living hall (3.6m behind doorway so all 3 Sub-Brides walk out smoothly — ZERO teleporting!)
        //   3..16  : Stilt House Wooden Stairs (exact HouseStairPath)
        //   17..22 : Red Carpet through marquee -> through Entrance Archway (z = -14.0) -> front forecourt to waiting Groom (z = -20.0)!
        static readonly Vector3[] BrideEscortFullPath =
        {
            new(-0.16f, 23.70f,  17.14f), // 0: Inside living hall
            new( 0.32f, 23.70f,  16.04f), // 1: Approaching open double doors inside
            new( 0.81f, 23.70f,  14.95f), // 2: Just inside open entrance doorway
            new( 1.30f, 23.59f,  13.85f), // 3: Top doorway threshold
            new( 1.50f, 23.22f,  13.45f), // 4: Upper steps
            new( 1.70f, 22.85f,  12.95f), // 5
            new( 1.90f, 22.66f,  12.45f), // 6
            new( 2.05f, 22.30f,  11.85f), // 7: Approaching mid-landing
            new( 2.05f, 22.30f,  11.30f), // 8: Mid-landing turn
            new( 1.65f, 22.30f,  11.02f), // 9
            new( 1.25f, 22.25f,  10.82f), // 10: Lower stairs begin
            new( 0.90f, 21.92f,  10.65f), // 11
            new( 0.55f, 21.73f,  10.45f), // 12
            new( 0.20f, 21.55f,  10.25f), // 13
            new(-0.15f, 21.18f,  10.05f), // 14
            new(-0.48f, 21.07f,   9.78f), // 15: Bottom stair step
            new(-0.35f, 20.90f,   8.85f), // 16: Ground courtyard step-off
            new(-0.20f, 20.90f,   4.00f), // 17: Upper marquee red carpet
            new(-0.10f, 20.90f,  -2.50f), // 18: Mid marquee red carpet
            new( 0.00f, 20.90f,  -9.50f), // 19: Approaching entrance archway from inside
            new( 0.00f, 20.90f, -14.00f), // 20: Passing right through the banana-palm Entrance Archway!
            new( 0.00f, 20.88f, -16.60f), // 21: Stepping out onto front red carpet toward waiting Groom
            new( 0.00f, 20.88f, -18.30f), // 22: Bride meet position (0.90m face-to-face with waiting Groom at z = -19.20!)
        };

        static readonly Vector3[] IndoorDoorwayLeadPath =
        {
            new(-0.16f, 23.70f, 17.14f),
            new( 0.32f, 23.70f, 16.04f),
            new( 0.81f, 23.70f, 14.95f),
            new( 1.30f, 23.59f, 13.85f),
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

            // Build HillRoad procession spline arriving cleanly on the flat entrance forecourt (5.2m IN FRONT OF entrance archway at z = -19.20, facing +Z!)
            Vector3[] roadSpline = SiteLayout.BuildHillRoadSpline(
                startProgress: 0.34f,
                endProgress: 0.84f,
                samples: 34,
                new Vector3(8.5f, SiteLayout.HillElevation - 0.12f, -22.2f),
                new Vector3(3.5f, SiteLayout.HillElevation - 0.12f, -22.0f),
                new Vector3(0.6f, SiteLayout.HillElevation - 0.12f, -21.2f),
                new Vector3(0.0f, SiteLayout.HillElevation - 0.12f, -20.3f),
                new Vector3(0.0f, SiteLayout.HillElevation - 0.12f, -19.20f));
            float roadLen = CinematicCameraRig.MeasureSplineLength(roadSpline);

            // Exact stair tread raycaster for actor FEET ONLY (camera NEVER reads raw stepped raycast Y!)
            var stairHits = new RaycastHit[16];
            float SampleActorStairY(float x, float z, float splineY)
            {
                if (z >= 14.08f)
                    return 23.70f; // Inside stilt-house wooden living hall floor!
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

            // Authentic Hae Jomnun waiting & meeting positions 5.2m IN FRONT OF the Entrance Archway (arch at z = -14.0)!
            // Clean flat forecourt right in front of red carpet: Groom stands patiently at z = -19.20 shaded by Sub-Groom's umbrella
            // until Bride walks through the entrance archway to meet him at z = -18.30!
            float groomWaitY = CinematicCameraRig.GroundHeightAt(0.0f, -19.20f, SiteLayout.HillElevation) + 0.015f;
            float brideMeetY = CinematicCameraRig.GroundHeightAt(0.0f, -18.30f, SiteLayout.HillElevation) + 0.015f;
            Vector3 groomEntPos = new(0.0f, groomWaitY, -19.20f);
            Vector3 stairTopPt  = MorningWeddingSection.HouseStairPath[0];
            Vector3 groomMeet   = groomEntPos;
            Vector3 brideMeet   = new(0.0f, brideMeetY, -18.30f);
            Vector3 sampeahMid  = 0.5f * (groomMeet + brideMeet);
            // Live shared Groom & Bride focus anchors so both always lock true eye-to-eye as Bride approaches the entrance!
            Vector3 groomCurrentPos = groomEntPos;
            Vector3 brideCurrentPos = stairTopPt;

            var walkers = new List<RoadWalker>(40);
            var processionProps = new List<GameObject>(44);
            var subBrides = new List<KhmerHumanAnimator>(3);
            for (int i = 0; i < MorningWeddingSection.SubBrideIndices.Length; i++)
            {
                int idx = MorningWeddingSection.SubBrideIndices[i];
                if (idx < cast.CoreGuests.Count && cast.CoreGuests[idx])
                    subBrides.Add(cast.CoreGuests[idx]);
            }

            // Hae Jomnun Hero Props & Attendants (Groom's Cheung Pean + Flower Necklaces, Sub-Groom's Umbrella!)
            KhmerHumanAnimator umbrellaSubGroom = null;
            KhmerHumanAnimator traySubGroom = null;
            var kidWalkers = new List<KhmerHumanAnimator>(2);
            GameObject groomCheungPean = null;
            GameObject trayGarlandForBride = null;
            GameObject trayGarlandForGroom = null;
            GameObject subGroomUmbrella = null;
            GameObject wornBrideGarland = null;
            GameObject wornGroomGarland = null;
            GameObject animGarlandForBride = null;
            GameObject animGarlandForGroom = null;
            bool groomHoldingCheungPean = true;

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
            // HELPERS: BRIDE ESCORT PARTY (MOTHER HOLDING HAND + 3 SUB-BRIDES BEHIND — ZERO TELEPORT!)
            // =========================================================================
            float indoorLeadLen = CinematicCameraRig.MeasureSplineLength(IndoorDoorwayLeadPath);
            float fullEscortLen = CinematicCameraRig.MeasureSplineLength(BrideEscortFullPath);
            float stairEndDist  = indoorLeadLen + CinematicCameraRig.MeasureSplineLength(MorningWeddingSection.HouseStairPath);

            Vector3 SampleEscortSmoothPos(float distMeters, out Vector3 fwdDir)
            {
                return CinematicCameraRig.SampleSplineAtDistance(BrideEscortFullPath, Mathf.Clamp(distMeters, 0f, fullEscortLen), out fwdDir);
            }

            void PositionBrideEscortAtDist(float brideDist, float time, bool enableEscortVisible = true)
            {
                float dBride = Mathf.Clamp(brideDist, 0f, fullEscortLen);
                Vector3 bSmooth = SampleEscortSmoothPos(dBride, out Vector3 bDir);
                Vector3 bRight = Vector3.Cross(Vector3.up, bDir).normalized;
                bool brideOnStairs = dBride >= indoorLeadLen - 0.08f && dBride < stairEndDist - 0.35f;
                float brideDoorClear = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(indoorLeadLen - 0.25f, indoorLeadLen + 0.55f, dBride));
                float brideYardBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(stairEndDist - 0.45f, stairEndDist + 2.00f, dBride));
                // Smooth lateral offset: centered inside doorway -> slight right on stairs -> clear right beside Mother on carpet -> centered facing Groom at entrance!
                float brideApproachCenter = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(fullEscortLen - 2.60f, fullEscortLen - 0.30f, dBride));
                float brideLat = Mathf.Lerp(0.0f, Mathf.Lerp(0.16f, 0.22f, brideYardBlend), brideDoorClear) * brideApproachCenter;
                Vector3 bPos = new(
                    bSmooth.x + bRight.x * brideLat,
                    SampleActorStairY(bSmooth.x + bRight.x * brideLat, bSmooth.z + bRight.z * brideLat, bSmooth.y),
                    bSmooth.z + bRight.z * brideLat);

                // Mother walks gently beside/just behind Bopha holding Bopha's left hand with Mother's right hand!
                float dMother = Mathf.Clamp(dBride - Mathf.Lerp(.42f, .12f, brideDoorClear), 0f, fullEscortLen);
                Vector3 mSmooth = SampleEscortSmoothPos(dMother, out Vector3 mDir);
                Vector3 mRight = Vector3.Cross(Vector3.up, mDir).normalized;
                bool motherOnStairs = dMother >= indoorLeadLen - 0.08f && dMother < stairEndDist - 0.35f;
                float motherDoorClear = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(indoorLeadLen - 0.25f, indoorLeadLen + 0.55f, dMother));
                float motherYardBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(stairEndDist - 0.45f, stairEndDist + 2.00f, dMother));
                float motherLat = Mathf.Lerp(0.0f, Mathf.Lerp(-0.22f, -0.44f, motherYardBlend), motherDoorClear);
                Vector3 mPos = new(
                    mSmooth.x + mRight.x * motherLat,
                    SampleActorStairY(mSmooth.x + mRight.x * motherLat, mSmooth.z + mRight.z * motherLat, mSmooth.y),
                    mSmooth.z + mRight.z * motherLat);

                // Shared stable world midpoint for warm Mother-Daughter hand hold (relaxed natural height on stairs & yard!)
                float escortGrip = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.22f, .39f, brideLat - motherLat));
                Vector3 handMid = 0.5f * (bPos + mPos) + Vector3.up * (brideOnStairs ? .90f : .89f) + bDir * .19f + Vector3.up * Mathf.Sin(time * 1.4f) * 0.005f;

                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.dignifiedGait = true;
                    cast.Bride.enableFootIK = !brideOnStairs && dBride >= indoorLeadLen;
                    cast.Bride.mode = brideOnStairs ? KhmerAnimMode.WalkStairsDown : KhmerAnimMode.WalkNatural;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.escortGrip = escortGrip;
                    cast.Bride.holdLeftHandWorldPos = enableEscortVisible && escortGrip > 0f ? handMid - bRight * 0.010f : (Vector3?)null;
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
                        cast.Mother.enableFootIK = !motherOnStairs && dMother >= indoorLeadLen;
                        cast.Mother.mode = motherOnStairs ? KhmerAnimMode.WalkStairsDown : KhmerAnimMode.WalkNatural;
                        cast.Mother.emotion = KhmerEmotion.Joyful;
                        cast.Mother.escortGrip = escortGrip;
                        cast.Mother.holdRightHandWorldPos = escortGrip > 0f ? handMid + bRight * 0.010f : (Vector3?)null;
                        cast.Mother.holdLeftHandWorldPos = null;
                        cast.Mother.transform.SetPositionAndRotation(mPos, Quaternion.LookRotation(mDir, Vector3.up));
                        cast.Mother.lookWorldPos = bPos + Vector3.up * 1.40f;
                    }
                }

                // 3 Sub-Brides walk smoothly out from INSIDE the living hall through the open wooden doors behind Bride & Mother:
                // ALWAYS active when escort is visible (NEVER toggled off & popped on mid-shot!) with smooth lateral fanning!
                float[] sbTrailMeters = { 1.18f, 2.02f, 2.86f };
                float[] sbLatStairs   = { -0.14f, 0.16f, -0.12f };
                float[] sbLatYard     = { -1.20f, 0.18f,  1.28f };
                for (int s = 0; s < subBrides.Count; s++)
                {
                    var sb = subBrides[s];
                    if (!sb) continue;
                    sb.gameObject.SetActive(enableEscortVisible);
                    if (!enableEscortVisible) continue;

                    float clampedD = Mathf.Max(0f, dBride - sbTrailMeters[s]);
                    Vector3 sp = SampleEscortSmoothPos(clampedD, out Vector3 sDir);
                    Vector3 sRight = Vector3.Cross(Vector3.up, sDir).normalized;
                    bool sbOnStairs = clampedD >= indoorLeadLen - 0.08f && clampedD < stairEndDist - 0.35f;
                    // Smooth zero-snap lateral blend: dead-center through the wooden door jambs -> stairs -> wide red carpet!
                    float sbDoorClear = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(indoorLeadLen - 0.15f, indoorLeadLen + 0.55f, clampedD));
                    float sbYardBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(stairEndDist - 0.45f, stairEndDist + 2.20f, clampedD));
                    float lat = Mathf.Lerp(0.0f, Mathf.Lerp(sbLatStairs[s], sbLatYard[s], sbYardBlend), sbDoorClear);
                    Vector3 pos = new(
                        sp.x + sRight.x * lat,
                        SampleActorStairY(sp.x + sRight.x * lat, sp.z + sRight.z * lat, sp.y),
                        sp.z + sRight.z * lat);
                    sb.dignifiedGait = true;
                    sb.enableFootIK = !sbOnStairs && clampedD >= indoorLeadLen;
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
                if (ctx.IsSceneSkipRequested)
                    yield break;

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

                bool savedCheungPeanAct = groomCheungPean && groomCheungPean.activeSelf;
                bool savedWornBrideAct  = wornBrideGarland && wornBrideGarland.activeSelf;
                bool savedWornGroomAct  = wornGroomGarland && wornGroomGarland.activeSelf;
                if (groomCheungPean && groomHoldingCheungPean) groomCheungPean.SetActive(false);
                if (wornBrideGarland) wornBrideGarland.SetActive(false);
                if (wornGroomGarland) wornGroomGarland.SetActive(false);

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
                    if (groomCheungPean && groomHoldingCheungPean)
                    {
                        groomCheungPean.SetActive(savedCheungPeanAct);
                        CinematicPropFactory.BindPropGrips(cast.Groom, groomCheungPean);
                    }
                }
                if (wornBrideGarland) wornBrideGarland.SetActive(savedWornBrideAct);
                if (wornGroomGarland) wornGroomGarland.SetActive(savedWornGroomAct);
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
            // Groom holds Golden Cheung Pean with 2 Wedding Flower Necklaces; Lead Sub-Groom holds
            // Ceremonial Wedding Umbrella shading Groom; halting 6.0m IN FRONT OF the Entrance Archway!
            // =========================================================================
            const float procSpeed = 0.88f;
            const float c01Dur = 4.4f;
            const float c02Dur = 4.6f;
            float arriveS   = roadLen - 0.05f;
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

                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.transform.SetPositionAndRotation(BrideEscortFullPath[0], Quaternion.identity);
                    cast.Bride.mode = KhmerAnimMode.IdleWarm;
                    cast.Bride.SnapPoseImmediate();
                    wornBrideGarland = props.AttachWornWeddingFlowerNecklace(cast.Bride.transform, isMale: false);
                    if (wornBrideGarland) wornBrideGarland.SetActive(false);
                    cast.Bride.gameObject.SetActive(false);
                }

                // Event #5 ពិធីទទួលកូនកម្លោះ: Mother & Achar Om Seng stand warmly at the Entrance Archway welcoming Groom!
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.enableFootIK = true;
                    cast.Mother.mode = KhmerAnimMode.SampeahBow;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    Vector3 mWelc = new(-1.55f, CinematicCameraRig.GroundHeightAt(-1.55f, -14.65f, SiteLayout.HillElevation) + 0.015f, -14.65f);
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
                    Vector3 aWelc = new(1.55f, CinematicCameraRig.GroundHeightAt(1.55f, -14.65f, SiteLayout.HillElevation) + 0.015f, -14.65f);
                    achar.transform.SetPositionAndRotation(aWelc, Quaternion.Euler(0f, -162f, 0f));
                    achar.lookWorldPos = groomEntPos + Vector3.up * 1.52f;
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.dignifiedGait = true;
                    cast.Groom.enableFootIK = true;
                    cast.Groom.transform.SetPositionAndRotation(groomEntPos, Quaternion.identity);
                    cast.Groom.mode = KhmerAnimMode.IdleWarm;
                    cast.Groom.SnapPoseImmediate();
                    wornGroomGarland = props.AttachWornWeddingFlowerNecklace(cast.Groom.transform, isMale: true);
                    if (wornGroomGarland) wornGroomGarland.SetActive(false);

                    // Groom holds the Golden Cheung Pean (ជើងពាន) carrying BOTH Wedding Flower Necklaces!
                    groomCheungPean = props.CreateGroomCheungPeanWithFlowerNecklaces(cast.Groom.transform, out trayGarlandForBride, out trayGarlandForGroom);
                    CinematicPropFactory.BindPropGrips(cast.Groom, groomCheungPean);
                    processionProps.Add(groomCheungPean);
                    groomHoldingCheungPean = true;

                    cast.Groom.mode = KhmerAnimMode.CarryTrayWalk;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    walkers.Add(new RoadWalker { Anim = cast.Groom, RelArcOffset = 0f, LatOffset = 0f, WalkMode = KhmerAnimMode.CarryTrayWalk });
                }

                // Authentic Cambodian Hae Jomnun front formation:
                // 2 Kids carrying golden Jerng Pean -> Groom holding Cheung Pean w/ Flower Necklaces ->
                // Lead Sub-Groom right beside Groom holding Ceremonial Umbrella shading him -> 2nd Sub-Groom -> Pka Sla -> 28 relatives!
                float[] kidLat = { -0.78f, 0.78f };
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
                    kidWalkers.Add(kid);
                    walkers.Add(new RoadWalker { Anim = kid, RelArcOffset = 1.45f, LatOffset = kidLat[k], WalkMode = KhmerAnimMode.CarryTrayWalk });
                }

                // Lead Sub-Groom (on Groom's Right, +X): holds the traditional Ceremonial Wedding Umbrella shading Groom!
                umbrellaSubGroom = cast.SpawnProcessionOnlyActor(male: true, KhmerCharacterStyle.SubGroom, "HaeJomnon_SubGroom_Umbrella", 1.10f, castShadows: true, uniqueVariantId: -1);
                if (umbrellaSubGroom)
                {
                    umbrellaSubGroom.dignifiedGait = true;
                    umbrellaSubGroom.enableFootIK = true;
                    umbrellaSubGroom.emotion = KhmerEmotion.Joyful;
                    subGroomUmbrella = props.CreateCeremonialWeddingUmbrella(umbrellaSubGroom.transform, tiltTowardLeft: true);
                    CinematicPropFactory.BindPropGrips(umbrellaSubGroom, subGroomUmbrella);
                    processionProps.Add(subGroomUmbrella);
                    walkers.Add(new RoadWalker { Anim = umbrellaSubGroom, RelArcOffset = -0.45f, LatOffset = 0.66f, WalkMode = KhmerAnimMode.HoldPkaWalk });
                }

                // 2nd Sub-Groom (on Groom's Left, -X): accompanies Groom and later holds the Cheung Pean during flower exchange & Sampeah!
                traySubGroom = cast.SpawnProcessionOnlyActor(male: true, KhmerCharacterStyle.SubGroom, "HaeJomnon_SubGroom_Attendant", 1.65f, castShadows: true, uniqueVariantId: -1);
                if (traySubGroom)
                {
                    traySubGroom.dignifiedGait = true;
                    traySubGroom.enableFootIK = true;
                    traySubGroom.emotion = KhmerEmotion.Joyful;
                    walkers.Add(new RoadWalker { Anim = traySubGroom, RelArcOffset = -0.52f, LatOffset = -0.86f, WalkMode = KhmerAnimMode.WalkNatural });
                }

                float[] pkaLat = { -2.02f, 2.02f };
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
                    walkers.Add(new RoadWalker { Anim = ph, RelArcOffset = -1.10f, LatOffset = pkaLat[p], WalkMode = KhmerAnimMode.HoldPkaWalk });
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
                        RelArcOffset = -row * 1.35f - 1.35f,
                        LatOffset = lat,
                        YawJitter = Mathf.Sin(i * 1.3f) * 2.2f,
                        WalkMode = carriesTray ? KhmerAnimMode.CarryTrayWalk : KhmerAnimMode.WalkNatural
                    });
                }

                // Standalone animated flower garlands for the Hae Jomnun mutual exchange ("wear flower to each other")
                animGarlandForBride = props.CreateHandheldWeddingFlowerNecklace("AnimFlowerNecklace_ToBride");
                animGarlandForBride.SetActive(false);
                animGarlandForGroom = props.CreateHandheldWeddingFlowerNecklace("AnimFlowerNecklace_ToGroom");
                animGarlandForGroom.SetActive(false);
            });

            void PositionProcession(float leadArc)
            {
                for (int i = 0; i < walkers.Count; i++)
                {
                    var w = walkers[i];
                    if (!w.Anim) continue;
                    float s = Mathf.Clamp(leadArc + w.RelArcOffset, 0.5f, roadLen - 0.05f);
                    Vector3 c = CinematicCameraRig.SampleSplineAtDistance(roadSpline, s, out Vector3 fwd);
                    Vector3 r = Vector3.Cross(Vector3.up, fwd).normalized;
                    Vector3 p = c + r * w.LatOffset;
                    p.y = SiteLayout.HillHeight(p.x, p.z) + 0.015f;
                    w.Anim.transform.SetPositionAndRotation(p, Quaternion.LookRotation(fwd, Vector3.up) * Quaternion.Euler(0f, w.YawJitter, 0f));
                    w.Anim.mode = w.WalkMode;
                }
            }

            // Positions Groom (z = -20.0, 6m in front of entrance), Umbrella Sub-Groom right beside him,
            // 2nd Sub-Groom on left, flanking Kids, and the entire Hae Jomnun procession waiting cleanly at the entrance!
            void StageWaitingHaeJomnunAtEntrance()
            {
                PositionProcession(arriveS);
                groomCurrentPos = groomEntPos;

                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.enableFootIK = true;
                    cast.Groom.transform.SetPositionAndRotation(groomEntPos, Quaternion.identity);
                    cast.Groom.mode = groomHoldingCheungPean ? KhmerAnimMode.CarryTrayWalk : KhmerAnimMode.IdleWarm;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.lookWorldPos = brideCurrentPos + Vector3.up * 1.46f;
                    if (groomHoldingCheungPean && groomCheungPean)
                    {
                        groomCheungPean.SetActive(true);
                        CinematicPropFactory.BindPropGrips(cast.Groom, groomCheungPean);
                    }
                }
                if (umbrellaSubGroom)
                {
                    Vector3 uPos = new(0.66f, CinematicCameraRig.GroundHeightAt(0.66f, groomEntPos.z - 0.34f, SiteLayout.HillElevation) + 0.015f, groomEntPos.z - 0.34f);
                    umbrellaSubGroom.gameObject.SetActive(true);
                    umbrellaSubGroom.enableFootIK = true;
                    umbrellaSubGroom.transform.SetPositionAndRotation(uPos, Quaternion.identity);
                    umbrellaSubGroom.mode = KhmerAnimMode.HoldPkaWalk;
                    umbrellaSubGroom.emotion = KhmerEmotion.Joyful;
                    umbrellaSubGroom.lookWorldPos = brideCurrentPos + Vector3.up * 1.46f;
                    if (subGroomUmbrella)
                    {
                        subGroomUmbrella.SetActive(true);
                        CinematicPropFactory.BindPropGrips(umbrellaSubGroom, subGroomUmbrella);
                    }
                }
                if (traySubGroom)
                {
                    Vector3 tPos = new(-0.96f, CinematicCameraRig.GroundHeightAt(-0.96f, groomEntPos.z - 0.68f, SiteLayout.HillElevation) + 0.015f, groomEntPos.z - 0.68f);
                    traySubGroom.gameObject.SetActive(true);
                    traySubGroom.enableFootIK = true;
                    traySubGroom.transform.SetPositionAndRotation(tPos, Quaternion.identity);
                    traySubGroom.mode = groomHoldingCheungPean ? KhmerAnimMode.IdleWarm : KhmerAnimMode.CarryTrayWalk;
                    traySubGroom.emotion = KhmerEmotion.Joyful;
                    traySubGroom.lookWorldPos = brideCurrentPos + Vector3.up * 1.46f;
                }
                // Move the 2 Jerng Pean Kids neatly to the left/right flanks behind Groom so the front entrance aisle is 100% open for Bride!
                float[] flankX = { -1.82f, 1.82f };
                for (int k = 0; k < kidWalkers.Count; k++)
                {
                    var kid = kidWalkers[k];
                    if (!kid) continue;
                    Vector3 kp = new(flankX[k], CinematicCameraRig.GroundHeightAt(flankX[k], groomEntPos.z - 0.85f, SiteLayout.HillElevation) + 0.015f, groomEntPos.z - 0.85f);
                    kid.transform.SetPositionAndRotation(kp, Quaternion.identity);
                    kid.mode = KhmerAnimMode.CarryTrayWalk;
                    kid.emotion = KhmerEmotion.Joyful;
                    kid.lookWorldPos = brideCurrentPos + Vector3.up * 1.44f;
                }
                // Halt remaining procession walkers cleanly facing the entrance archway
                for (int i = 0; i < walkers.Count; i++)
                {
                    var w = walkers[i];
                    if (!w.Anim || w.Anim == cast.Groom || w.Anim == umbrellaSubGroom || w.Anim == traySubGroom || kidWalkers.Contains(w.Anim))
                        continue;
                    if (w.WalkMode == KhmerAnimMode.WalkNatural)
                        w.Anim.mode = KhmerAnimMode.IdleWarm;
                    w.Anim.lookWorldPos = new Vector3(0.0f, SiteLayout.HillElevation + 1.45f, -14.0f);
                }
            }

            // Pre-roll 10 frames hidden in pure black at exact 0.88 m/s so stride cadence & IK are locked on Frame 0!
            float preRollS = c01StartS - 0.90f;
            PositionProcession(preRollS);
            cast.SnapAllPosesImmediate();
            for (int pre = 0; pre < 10 && !ctx.IsSceneSkipRequested; pre++)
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
                Vector3 look = gPos + Vector3.up * 1.18f;
                cam.SetLensTrack(Mathf.Lerp(38f, 44f, e), eye, look, 6.0f, 0.18f);
                cam.SetCinemaPose(eye, look, Time.time, 0.004f, 0.07f);
            }, fadeInDur: 0.40f, captureAtU: 0.52f);

            // C02 (4.6s): Smooth Heroic Groom Lead Arriving in Front of Entrance (holding Cheung Pean + Umbrella shading him!)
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
                Vector3 gLook = gPos + Vector3.up * 1.34f;
                Vector3 gFwd = cast.Groom ? cast.Groom.transform.forward : Vector3.forward;
                Vector3 gRight = cast.Groom ? cast.Groom.transform.right : Vector3.right;
                float e = CinematicCameraRig.CinemaEase(u, 0.22f);
                Vector3 eye = gPos + gFwd * Mathf.Lerp(3.85f, 3.15f, e) - gRight * Mathf.Lerp(0.55f, 0.30f, e) + Vector3.up * 1.54f;
                cam.SetLensTrack(Mathf.Lerp(36f, 42f, e), eye, gLook, 3.4f, 0.22f);
                cam.SetCinemaPose(eye, gLook, Time.time, 0.003f, 0.05f);
            }, captureAtU: 0.55f);

            ctx.ClearEventName();

            // Scene 4 boundary (Hae Konlos Procession Arrival -> Bride Walk & Ceremony Montage)
            ctx.ConsumeSceneSkip();

            // =========================================================================
            // C03 - C04: GROOM & UMBRELLA SUB-GROOM STAND WAITING 6m IN FRONT OF ENTRANCE
            //            WHILE BRIDE EMERGES FROM OPEN HOUSE DOOR WITH MOTHER & 3 SUB-BRIDES!
            // =========================================================================
            ctx.Audio.DuckAmbience(0.08f);
            ctx.Audio.SetStareLowBeat(level01: 0.18f, haeBedVol: 0.22f, haeLowPassHz: 1850f, fadeSpeed: 1.4f);

            // Clear archway welcomer Achar now that Mother escorts Bopha out of the stilt house
            if (cast.CoreGuests.Count > 1 && cast.CoreGuests[1])
                cast.CoreGuests[1].gameObject.SetActive(false);
            cast.SetHouseFrontDoorsOpen(true);

            brideCurrentPos = stairTopPt;
            StageWaitingHaeJomnunAtEntrance();
            PositionBrideEscortAtDist(indoorLeadLen + 0.12f, Time.time, enableEscortVisible: true);
            cast.SnapAllPosesImmediate();

            // C03 (3.0s): Clean Over-the-Shoulder from behind Groom & Umbrella Sub-Groom 5.2m IN FRONT OF Entrance gazing through archway to Bride!
            yield return ctx.RunShot("C03_GroomAtEntrance_LooksUpStairs", 3.0f, (u, dt) =>
            {
                Vector3 gToArch = new Vector3(0.0f, groomEntPos.y + 1.65f, -14.0f) - groomEntPos;
                Vector3 gDir = new Vector3(gToArch.x, 0f, gToArch.z).normalized;
                Vector3 gRightNow = Vector3.Cross(Vector3.up, gDir).normalized;
                float e = CinematicCameraRig.CinemaEase(u, 0.24f);
                // Positioned slightly behind-left between Groom and Sub-Groom 2 so BOTH Groom & Umbrella Sub-Groom frame the Entrance Archway cleanly!
                Vector3 eye = groomEntPos - gDir * Mathf.Lerp(1.85f, 1.50f, e) - gRightNow * Mathf.Lerp(0.46f, 0.36f, e) + Vector3.up * 1.66f;
                Vector3 look = Vector3.Lerp(new Vector3(0.25f, SiteLayout.HillElevation + 1.85f, -8.5f), stairTopPt + Vector3.up * 1.15f, e);
                cam.SetLensTrack(Mathf.Lerp(34f, 40f, e), eye, look, 18f, 0.14f);
                cam.SetCinemaPose(eye, look, Time.time, 0.0020f, 0.032f);
            }, captureAtU: 0.52f);

            // C04 (3.2s): Bride Steps Out at Top of Wooden Stairs (calm 0.45 m/s) with Mother Holding Her Hand & Sub-Brides Walking Smoothly Out the Doorway!
            // Flowing rising-arc Steadicam glide from East-low across to front-center for dynamic doorway reveal.
            ctx.Audio.PlayWoodStairCreak(0.62f);
            ctx.Audio.SetStareLowBeat(level01: 0.24f, haeBedVol: 0.22f, haeLowPassHz: 1800f, fadeSpeed: 1.5f);
            Vector3 c04Eye0 = new(2.75f, 24.08f, 10.65f);
            Vector3 c04Eye1 = new(2.25f, 24.16f, 11.00f);
            Vector3 c04Eye2 = new(1.72f, 24.22f, 11.35f);

            yield return ctx.RunShot("C04_BrideStepsOut_TopStairs", 3.2f, (u, dt) =>
            {
                float dist = Mathf.Lerp(indoorLeadLen + 0.12f, indoorLeadLen + 1.55f, u);
                PositionBrideEscortAtDist(dist, Time.time, enableEscortVisible: true);
                Vector3 smoothB = SampleEscortSmoothPos(dist, out _);
                Vector3 brideLookAnchor = new(brideCurrentPos.x, smoothB.y, brideCurrentPos.z);
                float e = CinematicCameraRig.CinemaEase(u, 0.24f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(c04Eye0, c04Eye1, c04Eye2, e);
                Vector3 look = brideLookAnchor + Vector3.up * 1.24f;
                cam.SetLensTrack(Mathf.Lerp(40f, 48f, e), eye, look, 3.0f, 0.30f);
                cam.SetCinemaPose(eye, look, Time.time, 0.0020f, 0.032f);
            }, captureAtU: 0.58f);

            // =========================================================================
            // HELPER: GROOM WAITING PATIENTLY IN FRONT OF ENTRANCE (z = -20.0, NEVER MOVES AWAY!)
            // Holds Cheung Pean with Wedding Flower Necklaces while Sub-Groom Shades Him with Umbrella!
            // =========================================================================
            IEnumerator RunGroomLowBeat(
                string id, float dur,
                float dist0, float dist1, float side0, float side1,
                float fov0, float fov1, float lowLevel01, float haeBedVol, float haeLowPassHz, float bokeh = 0.34f, float lookYOffset = 0.0f)
            {
                if (ctx.IsSceneSkipRequested) yield break;
                groomCurrentPos = groomEntPos;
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
                        cast.Groom.mode = KhmerAnimMode.CarryTrayWalk;
                        cast.Groom.emotion = KhmerEmotion.Joyful;
                        cast.Groom.lookWorldPos = brideCurrentPos + Vector3.up * 1.44f;
                        if (groomCheungPean && groomHoldingCheungPean)
                        {
                            groomCheungPean.SetActive(true);
                            CinematicPropFactory.BindPropGrips(cast.Groom, groomCheungPean);
                        }
                    }
                    if (umbrellaSubGroom)
                    {
                        umbrellaSubGroom.mode = KhmerAnimMode.HoldPkaWalk;
                        umbrellaSubGroom.lookWorldPos = brideCurrentPos + Vector3.up * 1.44f;
                    }

                    Vector3 gFace = (cast.Groom && cast.Groom.HeadBone)
                        ? cast.Groom.HeadBone.position + Vector3.up * (0.045f + lookYOffset)
                        : groomCurrentPos + Vector3.up * (1.56f + lookYOffset);
                    float e = CinematicCameraRig.CinemaEase(u, 0.25f);
                    float dCur = Mathf.Max(1.22f, Mathf.Lerp(dist0, dist1, e));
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
                if (ctx.IsSceneSkipRequested) yield break;
                ctx.Audio.SetStareLowBeat(lowLevel01, haeBedVol * 0.82f, haeLowPassHz, fadeSpeed: 3.8f);
                yield return ctx.RunShot(id, dur, (u, dt) =>
                {
                    float d = Mathf.Lerp(dist0, dist1, u);
                    PositionBrideEscortAtDist(d, Time.time, enableEscortVisible: true);
                    Vector3 smoothB = SampleEscortSmoothPos(d, out _);
                    // Track Bride's exact horizontal position while keeping spline-smoothed Y so there is zero stair-step camera jitter.
                    Vector3 look = new Vector3(brideCurrentPos.x, smoothB.y, brideCurrentPos.z) + Vector3.up * lookYOff;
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
            // LOW (++) — Groom Waiting at Entrance Holding Cheung Pean + Umbrella -> EVENT #7 ពិធីពិសាស្លា
            // =========================================================================
            yield return RunGroomLowBeat(
                "C06_Loop1_GroomCU", 1.95f,
                dist0: 2.35f, dist1: 2.05f, side0: -0.45f, side1: -0.28f,
                fov0: 42f, fov1: 46f, lowLevel01: 0.30f, haeBedVol: 0.27f, haeLowPassHz: 1750f, bokeh: 0.28f, lookYOffset: -0.14f);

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
            // LOW (+++) — Bride Upper Stairs Glide (calm 0.51 m/s + sweeping Steadicam parallax arc!) -> EVENT #8 Ring Exchange
            // =========================================================================
            yield return RunBrideSmoothEscortBeat(
                "C08_Loop2_BrideUpperStairs", 2.35f, indoorLeadLen + 1.55f, indoorLeadLen + 2.75f,
                new Vector3(3.65f, 24.18f, 11.25f),
                new Vector3(3.15f, 23.92f, 10.45f),
                new Vector3(2.55f, 23.62f,  9.70f),
                lookYOff: 1.30f, fov0: 42f, fov1: 50f, bokeh: 0.32f,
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
            // LOW (++++) — Groom Waiting at Entrance + Bride Mid-Stairs -> EVENT #9 ពិធីកាត់សក់បង្កក់សិរី (Hair Cutting)
            // =========================================================================
            yield return RunGroomLowBeat(
                "C10_Loop3_GroomReaction", 1.70f,
                dist0: 1.85f, dist1: 1.62f, side0: -0.42f, side1: -0.26f,
                fov0: 46f, fov1: 50f, lowLevel01: 0.46f, haeBedVol: 0.26f, haeLowPassHz: 1650f, bokeh: 0.34f, lookYOffset: -0.06f);

            if (!ctx.IsSceneSkipRequested) ctx.Audio.PlayWoodStairCreak(0.54f);
            // Calm 0.54 m/s mid-landing descent with sweeping East-to-West crane glide showcasing Bride, Mother & all 3 Sub-Brides!
            yield return RunBrideSmoothEscortBeat(
                "C11_Loop3_BrideMidStairsEscort", 2.60f, indoorLeadLen + 2.75f, indoorLeadLen + 4.15f,
                new Vector3( 0.85f, 23.45f, 7.55f),
                new Vector3(-0.45f, 23.02f, 6.85f),
                new Vector3(-1.75f, 22.68f, 6.30f),
                lookYOff: 1.26f, fov0: 36f, fov1: 44f, bokeh: 0.22f,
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
            // LOW (+++++) — Groom Smile Waiting at Entrance -> EVENT #10 ពិធីបើកវាំងនន (Curtain-Opening Ceremony)
            // =========================================================================
            yield return RunGroomLowBeat(
                "C13_Loop4_GroomSmile", 1.50f,
                dist0: 1.55f, dist1: 1.36f, side0: -0.22f, side1: -0.14f,
                fov0: 48f, fov1: 52f, lowLevel01: 0.60f, haeBedVol: 0.25f, haeLowPassHz: 1580f, bokeh: 0.36f);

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
            // LOW (++++++) — Bride Lower Stairs Glide (calm 0.55 m/s + low rising Steadicam pullback!) -> EVENT #11 Sompeah Phtim
            // =========================================================================
            yield return RunBrideSmoothEscortBeat(
                "C15_Loop4_BrideLowerStairs", 2.35f, indoorLeadLen + 4.15f, indoorLeadLen + 5.45f,
                new Vector3(-1.95f, 22.30f, 7.25f),
                new Vector3(-1.45f, 22.18f, 6.45f),
                new Vector3(-0.95f, 22.05f, 5.65f),
                lookYOff: 1.24f, fov0: 38f, fov1: 44f, bokeh: 0.24f,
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
                "C17_Loop5_GroomEyesECU", 1.35f,
                dist0: 1.38f, dist1: 1.24f, side0: -0.16f, side1: -0.06f,
                fov0: 48f, fov1: 54f, lowLevel01: 0.76f, haeBedVol: 0.24f, haeLowPassHz: 1500f, bokeh: 0.38f);

            // Full-face portrait on Bopha stepping gracefully off the bottom wooden step (calm 0.53 m/s + gliding tracking push-in!)
            yield return RunBrideSmoothEscortBeat(
                "C18_Loop5_BrideEyesECU", 1.70f, indoorLeadLen + 5.45f, indoorLeadLen + 6.35f,
                new Vector3(-1.35f, 22.46f, 7.60f),
                new Vector3(-1.12f, 22.40f, 7.15f),
                new Vector3(-0.88f, 22.34f, 6.72f),
                lookYOff: 1.42f, fov0: 48f, fov1: 56f, bokeh: 0.36f,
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
            // LOW (++++++++) — Groom Waits Patiently in Front of Entrance (Holding Cheung Pean + Shaded by Umbrella!)
            //                 -> EVENT #13 ពិធីចងដៃ -> Bride Walks Through Entrance Archway to Reach Groom!
            //                 -> EVENT #14 ពិធីបាចផ្កាស្លា -> EVENT #15 ពិធីព្រះថោងតោងស្បៃនាងនាគ
            // =========================================================================
            if (!ctx.IsSceneSkipRequested)
                ctx.Audio.SetStareLowBeat(0.86f, haeBedVol: 0.24f, haeLowPassHz: 1450f, fadeSpeed: 3.0f);
            yield return ctx.RunShot("C20A_Loop6_GroomWaitsAtEntrance", 2.15f, (u, dt) =>
            {
                groomCurrentPos = groomEntPos;
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.dignifiedGait = true;
                    cast.Groom.enableFootIK = true;
                    cast.Groom.mode = KhmerAnimMode.CarryTrayWalk;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.transform.SetPositionAndRotation(groomEntPos, Quaternion.identity);
                    cast.Groom.lookWorldPos = brideMeet + Vector3.up * 1.46f;
                    if (groomCheungPean && groomHoldingCheungPean)
                    {
                        groomCheungPean.SetActive(true);
                        CinematicPropFactory.BindPropGrips(cast.Groom, groomCheungPean);
                    }
                }
                if (umbrellaSubGroom)
                {
                    umbrellaSubGroom.mode = KhmerAnimMode.HoldPkaWalk;
                    umbrellaSubGroom.lookWorldPos = brideMeet + Vector3.up * 1.46f;
                }
                float e = CinematicCameraRig.CinemaEase(u, 0.24f);
                // Clean hero 3/4 view showing Groom standing 6m in front of entrance holding Cheung Pean + Flower Necklaces under Sub-Groom's Umbrella!
                Vector3 eye = Vector3.Lerp(groomEntPos + new Vector3(-1.85f, 1.56f, 2.55f), groomEntPos + new Vector3(-1.35f, 1.52f, 2.25f), e);
                Vector3 look = groomEntPos + new Vector3(0.18f, 1.32f, 0.05f);
                cam.SetLensTrack(Mathf.Lerp(34f, 40f, e), eye, look, 2.8f, 0.24f);
                cam.SetCinemaPose(eye, look, Time.time, 0.0020f, 0.032f);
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
                        Vector3 mp = tieCenter + tRight * .89f + tFwd * .55f;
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
                        Vector3 ep = tieCenter - tRight * .89f + tFwd * .55f;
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

            // =========================================================================
            // HERO 3-BEAT FLOWING ENTRANCE WALK (CALM NATURAL 0.80 m/s KHMER BRIDAL PACE!)
            // Dynamic multi-angle camera choreography so the graceful slow walk feels rich, emotional & never boring:
            //   Beat 1 (C20C1): Low-to-eye Steadicam pullback down the marquee red carpet approaching the Entrance Archway.
            //   Beat 2 (C20C2): Golden-sunlight East-side tracking arc as Bride, Mother & 3 Sub-Brides emerge through the banana-palm archway.
            //   Beat 3 (C20C3): Emotional West-foreground push-in past waiting Groom (under umbrella holding Cheung Pean) as Bride eases gently to a stop face-to-face!
            // =========================================================================
            // Beat 1 (2.45s, 1.96m @ 0.80 m/s): Marquee red carpet lead pullback crossing gently East -> West framed cleanly through the archway
            yield return RunBrideSmoothEscortBeat(
                "C20C1_BrideMarqueeCarpetGlide", 2.45f, fullEscortLen - 5.90f, fullEscortLen - 3.94f,
                new Vector3( 0.48f, groomWaitY + 1.26f, -15.35f),
                new Vector3( 0.02f, groomWaitY + 1.38f, -16.10f),
                new Vector3(-0.42f, groomWaitY + 1.48f, -16.85f),
                lookYOff: 1.28f, fov0: 36f, fov1: 42f, bokeh: 0.24f,
                lowLevel01: 0.89f, haeBedVol: 0.24f, haeLowPassHz: 1440f);

            // Beat 2 (2.35s, 1.88m @ 0.80 m/s): Golden-sunlight East-side lateral tracking arc emerging right through the banana-palm Entrance Archway!
            yield return RunBrideSmoothEscortBeat(
                "C20C2_BridePassesEntranceArch", 2.35f, fullEscortLen - 3.94f, fullEscortLen - 2.06f,
                new Vector3( 2.60f, groomWaitY + 1.34f, -16.20f),
                new Vector3( 2.32f, groomWaitY + 1.44f, -17.25f),
                new Vector3( 1.98f, groomWaitY + 1.52f, -18.20f),
                lookYOff: 1.30f, fov0: 34f, fov1: 40f, bokeh: 0.22f,
                lowLevel01: 0.92f, haeBedVol: 0.24f, haeLowPassHz: 1420f);

            // Beat 3 (2.65s, 2.01m @ ~0.80 m/s easing gently to a poised stop!): West-side foreground push-in past Groom & Umbrella watching Bride arrive!
            if (!ctx.IsSceneSkipRequested)
                ctx.Audio.SetStareLowBeat(0.95f * 0.82f, haeBedVol: 0.24f, haeLowPassHz: 1400f, fadeSpeed: 3.5f);
            Vector3 c20c3P0 = new(-1.82f, groomWaitY + 1.56f, -19.62f);
            Vector3 c20c3P1 = new(-1.58f, groomWaitY + 1.52f, -19.42f);
            Vector3 c20c3P2 = new(-1.32f, groomWaitY + 1.48f, -19.16f);
            yield return ctx.RunShot("C20C3_BrideArrivesAtGroom", 2.65f, (u, dt) =>
            {
                // Steady natural 0.80 m/s walk easing smoothly into a gentle poised halt right in front of Groom!
                float walkEase = 1f - Mathf.Pow(1f - u, 1.28f);
                float d = Mathf.Lerp(fullEscortLen - 2.06f, fullEscortLen - 0.05f, walkEase);
                PositionBrideEscortAtDist(d, Time.time, enableEscortVisible: true);
                Vector3 smoothB = SampleEscortSmoothPos(d, out _);
                Vector3 brideLookPos = new(brideCurrentPos.x, smoothB.y, brideCurrentPos.z);
                if (cast.Groom)
                {
                    cast.Groom.mode = KhmerAnimMode.CarryTrayWalk;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.lookWorldPos = brideLookPos + Vector3.up * 1.46f;
                }
                if (umbrellaSubGroom)
                    umbrellaSubGroom.lookWorldPos = brideLookPos + Vector3.up * 1.46f;

                float e = CinematicCameraRig.CinemaEase(u, 0.22f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(c20c3P0, c20c3P1, c20c3P2, e);
                // Frame smoothly across Groom's foreground silhouette & umbrella onto Bride's radiant smiling approach!
                Vector3 look = Vector3.Lerp(brideLookPos + Vector3.up * 1.34f, 0.72f * (brideLookPos + Vector3.up * 1.38f) + 0.28f * (groomEntPos + Vector3.up * 1.44f), e);
                cam.SetLensTrack(Mathf.Lerp(34f, 40f, e), eye, brideLookPos + Vector3.up * 1.36f, 2.8f, 0.22f);
                cam.SetCinemaPose(eye, look, Time.time, 0.0018f, 0.026f);
            }, captureAtU: 0.52f);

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

            // Scene 5 boundary (Bride Walk & Ceremony Montage -> Hae Jomnun Flower Garland Exchange & Sampeah)
            ctx.ConsumeSceneSkip();

            // =========================================================================
            // HAE JOMNUN ENTRANCE MEETING -> MUTUAL FLOWER GARLAND EXCHANGE -> SOMPEAH CLIMAX!
            // Groom stands at z = -20.0 (6m in front of entrance archway) shaded by Sub-Groom 1's umbrella;
            // Bride stands face-to-face at z = -18.85 (1.15m apart) -> wear flower necklaces on each other -> Sampeah!
            // =========================================================================
            cast.SetHouseFrontDoorsOpen(false);
            cast.ClearAllHandHolds();
            cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.MorningProcession_GoldMaroon);
            cast.SetHeroNecklaceVisible(false);

            Vector3 pairDir  = (brideMeet - groomMeet).normalized; // +Z (North toward entrance archway)
            Vector3 pairSide = Vector3.Cross(Vector3.up, pairDir).normalized; // +X (East)

            brideCurrentPos = brideMeet;
            groomHoldingCheungPean = true;
            StageWaitingHaeJomnunAtEntrance();

            if (cast.Bride)
            {
                cast.Bride.gameObject.SetActive(true);
                cast.Bride.enableFootIK = true;
                cast.Bride.transform.SetPositionAndRotation(brideMeet, Quaternion.LookRotation(-pairDir, Vector3.up));
                cast.Bride.mode = KhmerAnimMode.IdleWarm;
                cast.Bride.emotion = KhmerEmotion.Joyful;
                cast.Bride.lookWorldPos = groomMeet + Vector3.up * 1.54f;
            }
            if (cast.Groom)
            {
                cast.Groom.gameObject.SetActive(true);
                cast.Groom.enableFootIK = true;
                cast.Groom.transform.SetPositionAndRotation(groomMeet, Quaternion.LookRotation(pairDir, Vector3.up));
                cast.Groom.mode = KhmerAnimMode.CarryTrayWalk;
                cast.Groom.emotion = KhmerEmotion.Joyful;
                cast.Groom.lookWorldPos = brideMeet + Vector3.up * 1.46f;
                if (groomCheungPean)
                {
                    groomCheungPean.transform.SetParent(cast.Groom.transform, false);
                    groomCheungPean.transform.localPosition = new Vector3(0f, 1.00f, 0.29f);
                    groomCheungPean.transform.localRotation = Quaternion.identity;
                    groomCheungPean.SetActive(true);
                    if (trayGarlandForBride) trayGarlandForBride.SetActive(true);
                    if (trayGarlandForGroom) trayGarlandForGroom.SetActive(true);
                    CinematicPropFactory.BindPropGrips(cast.Groom, groomCheungPean);
                }
            }
            // Mother steps proudly behind-East of Bride smiling warmly; 3 Sub-Brides frame gracefully behind Bride outside archway!
            if (cast.Mother)
            {
                cast.Mother.gameObject.SetActive(true);
                cast.Mother.enableFootIK = true;
                Vector3 momWait = brideMeet + pairDir * 1.15f + pairSide * 1.12f;
                momWait.y = CinematicCameraRig.GroundHeightAt(momWait.x, momWait.z, SiteLayout.HillElevation) + 0.015f;
                cast.Mother.transform.SetPositionAndRotation(momWait, Quaternion.LookRotation((sampeahMid - momWait).normalized, Vector3.up));
                cast.Mother.mode = KhmerAnimMode.SampeahBow;
                cast.Mother.emotion = KhmerEmotion.Joyful;
                cast.Mother.lookWorldPos = sampeahMid + Vector3.up * 1.44f;
            }
            float[] sbWaitX = { -1.55f, -0.45f, 1.78f };
            float[] sbWaitZ = {  1.95f,  2.35f, 2.05f };
            for (int s = 0; s < subBrides.Count; s++)
            {
                var sb = subBrides[s];
                if (!sb) continue;
                Vector3 sp = brideMeet + pairSide * sbWaitX[s] + pairDir * sbWaitZ[s];
                sp.y = CinematicCameraRig.GroundHeightAt(sp.x, sp.z, SiteLayout.HillElevation) + 0.015f;
                sb.gameObject.SetActive(true);
                sb.enableFootIK = true;
                sb.transform.SetPositionAndRotation(sp, Quaternion.LookRotation(-pairDir, Vector3.up));
                sb.mode = KhmerAnimMode.SampeahBow;
                sb.emotion = KhmerEmotion.Joyful;
                sb.lookWorldPos = sampeahMid + Vector3.up * 1.44f;
            }
            cast.SnapAllPosesImmediate();

            // Matched mirror Groom <-> Bride FULL-FACE OTS eye-lock right at the entrance before exchanging flower necklaces!
            if (!ctx.IsSceneSkipRequested)
                ctx.Audio.SetStareLowBeat(0.94f, haeBedVol: 0.22f, haeLowPassHz: 1500f, fadeSpeed: 3.0f);
            yield return ctx.RunShot("C21A_Rapid_Groom", 1.15f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.24f);
                Vector3 gFace = (cast.Groom && cast.Groom.HeadBone) ? cast.Groom.HeadBone.position + Vector3.up * 0.04f : groomMeet + Vector3.up * 1.56f;
                Vector3 eye = new Vector3(
                    groomMeet.x + pairDir.x * Mathf.Lerp(1.36f, 1.24f, e) - pairSide.x * Mathf.Lerp(0.72f, 0.60f, e),
                    gFace.y - 0.02f,
                    groomMeet.z + pairDir.z * Mathf.Lerp(1.36f, 1.24f, e) - pairSide.z * Mathf.Lerp(0.72f, 0.60f, e));
                cam.SetLensTrack(Mathf.Lerp(46f, 52f, e), eye, gFace, 1.45f, 0.32f);
                cam.SetCinemaPose(eye, gFace, Time.time, 0.0016f, 0.024f);
            }, captureAtU: 0.50f);

            if (!ctx.IsSceneSkipRequested)
                ctx.Audio.SetStareLowBeat(0.98f, haeBedVol: 0.22f, haeLowPassHz: 1500f, fadeSpeed: 3.0f);
            yield return ctx.RunShot("C21B_Rapid_Bride", 1.15f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.24f);
                Vector3 bFace = (cast.Bride && cast.Bride.HeadBone) ? cast.Bride.HeadBone.position + Vector3.up * 0.04f : brideMeet + Vector3.up * 1.48f;
                // Shoot from the clean unobstructed West (-pairSide) OTS so the East umbrella pole NEVER crosses Bride's face!
                Vector3 eye = new Vector3(
                    brideMeet.x - pairDir.x * Mathf.Lerp(1.32f, 1.20f, e) - pairSide.x * Mathf.Lerp(0.78f, 0.68f, e),
                    bFace.y,
                    brideMeet.z - pairDir.z * Mathf.Lerp(1.32f, 1.20f, e) - pairSide.z * Mathf.Lerp(0.78f, 0.68f, e));
                cam.SetLensTrack(Mathf.Lerp(46f, 52f, e), eye, bFace, 1.45f, 0.32f);
                cam.SetCinemaPose(eye, bFace, Time.time, 0.0016f, 0.024f);
            }, captureAtU: 0.50f);

            // =========================================================================
            // C21C & C21D — HAE JOMNUN MUTUAL FLOWER NECKLACE EXCHANGE ("WEAR FLOWER TO EACH OTHER")!
            // Sub-Groom 2 stands cleanly BEHIND-LEFT holding the Golden Cheung Pean (zero camera blocking!) while:
            //   1) C21C: Groom steps gently closer (0.60m chest-to-chest) so BOTH hands physically place Garland #1 around Bride's neck!
            //   2) C21D: Bride steps gently closer (0.60m chest-to-chest) so BOTH hands physically place Garland #2 around Groom's neck!
            // =========================================================================
            groomHoldingCheungPean = false;
            if (cast.Groom)
            {
                cast.Groom.ClearPropGrips();
                cast.Groom.mode = KhmerAnimMode.IdleWarm;
            }
            if (traySubGroom && groomCheungPean)
            {
                // Positioned cleanly BEHIND-LEFT of Groom so neither West nor East cameras are EVER blocked!
                Vector3 tHoldPos = groomMeet - pairSide * 1.05f - pairDir * 0.78f;
                tHoldPos.y = CinematicCameraRig.GroundHeightAt(tHoldPos.x, tHoldPos.z, SiteLayout.HillElevation) + 0.015f;
                traySubGroom.transform.SetPositionAndRotation(tHoldPos, Quaternion.LookRotation((sampeahMid - tHoldPos).normalized, Vector3.up));
                groomCheungPean.transform.SetParent(traySubGroom.transform, false);
                groomCheungPean.transform.localPosition = new Vector3(0f, 1.00f, 0.29f);
                groomCheungPean.transform.localRotation = Quaternion.identity;
                groomCheungPean.SetActive(true);
                CinematicPropFactory.BindPropGrips(traySubGroom, groomCheungPean);
                traySubGroom.mode = KhmerAnimMode.CarryTrayWalk;
                traySubGroom.lookWorldPos = sampeahMid + Vector3.up * 1.42f;
                traySubGroom.SnapPoseImmediate();
            }

            Vector3 groomClosePos = groomMeet + pairDir * 0.28f; // 0.62m face-to-face reach!
            groomClosePos.y = groomWaitY;
            Vector3 brideClosePos = brideMeet - pairDir * 0.28f; // 0.62m face-to-face reach!
            brideClosePos.y = brideMeetY;

            // C21C (3.8s): Groom steps gently closer & physically places jasmine-marigold flower garland over Bride's head onto her neck!
            if (!ctx.IsSceneSkipRequested)
            {
                ctx.SetEventName("ពិធីបំពាក់កម្រងផ្កា", "Exchanging Wedding Flower Garlands");
                ctx.Audio.PlayRingShimmer(0.45f);
                if (trayGarlandForBride) trayGarlandForBride.SetActive(false);
                if (animGarlandForBride) animGarlandForBride.SetActive(true);
            }

            yield return ctx.RunShot("C21C_HaeJomnun_GroomWearsFlowerOnBride", 3.8f, (u, dt) =>
            {
                // Groom steps gently forward into comfortable real-human arm reach (0.62m) and steps gracefully back once settled!
                float stepIn  = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.26f));
                float stepOut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.84f) / 0.16f));
                Vector3 gCurPos = Vector3.Lerp(groomMeet, groomClosePos, stepIn * (1f - stepOut));
                if (cast.Groom)
                    cast.Groom.transform.SetPositionAndRotation(gCurPos, Quaternion.LookRotation(pairDir, Vector3.up));

                Vector3 bHead = (cast.Bride && cast.Bride.HeadBone) ? cast.Bride.HeadBone.position : (brideMeet + Vector3.up * 1.48f);
                Vector3 gHead = (cast.Groom && cast.Groom.HeadBone) ? cast.Groom.HeadBone.position : (gCurPos + Vector3.up * 1.56f);

                Vector3 gStartPt = gCurPos + pairDir * 0.28f + Vector3.up * 1.24f;
                Vector3 bCrownPt = bHead + Vector3.up * 0.20f - pairDir * 0.03f;
                Vector3 bNeckPt  = brideMeet + Vector3.up * 1.32f - pairDir * 0.02f;

                if (u < 0.80f)
                {
                    Vector3 garlandPos;
                    Quaternion garlandRot;
                    if (u < 0.26f)
                    {
                        float t = Mathf.SmoothStep(0f, 1f, u / 0.26f);
                        garlandPos = Vector3.Lerp(gCurPos + pairDir * 0.22f + Vector3.up * 1.08f, gStartPt, t);
                        garlandRot = Quaternion.LookRotation(-pairDir, Vector3.up) * Quaternion.Euler(Mathf.Lerp(-26f, -14f, t), 0f, 0f);
                    }
                    else if (u < 0.62f)
                    {
                        float t = Mathf.SmoothStep(0f, 1f, (u - 0.26f) / 0.36f);
                        Vector3 arcMid = 0.5f * (gStartPt + bCrownPt) + Vector3.up * 0.10f;
                        garlandPos = CinematicCameraRig.EvaluateBezier(gStartPt, arcMid, bCrownPt, t);
                        garlandRot = Quaternion.LookRotation(-pairDir, Vector3.up) * Quaternion.Euler(Mathf.Lerp(-14f, -8f, t), 0f, 0f);
                    }
                    else
                    {
                        float t = Mathf.SmoothStep(0f, 1f, (u - 0.62f) / 0.18f);
                        garlandPos = Vector3.Lerp(bCrownPt, bNeckPt, t);
                        garlandRot = Quaternion.LookRotation(-pairDir, Vector3.up) * Quaternion.Euler(Mathf.Lerp(-8f, 0f, t), 0f, 0f);
                    }

                    if (animGarlandForBride)
                    {
                        animGarlandForBride.SetActive(true);
                        animGarlandForBride.transform.SetPositionAndRotation(garlandPos, garlandRot);
                        animGarlandForBride.transform.localScale = Vector3.one * 1.05f;
                    }
                    if (cast.Groom)
                    {
                        cast.Groom.mode = KhmerAnimMode.IdleWarm;
                        cast.Groom.emotion = KhmerEmotion.Joyful;
                        // Both hands physically grip the left & right sides of the flower garland loop!
                        cast.Groom.holdLeftHandWorldPos  = garlandPos - pairSide * 0.11f + Vector3.up * 0.01f;
                        cast.Groom.holdRightHandWorldPos = garlandPos + pairSide * 0.11f + Vector3.up * 0.01f;
                        cast.Groom.lookWorldPos = bHead;
                    }
                }
                else
                {
                    if (animGarlandForBride) animGarlandForBride.SetActive(false);
                    if (wornBrideGarland) wornBrideGarland.SetActive(true);
                    if (cast.Groom)
                    {
                        cast.Groom.holdLeftHandWorldPos = null;
                        cast.Groom.holdRightHandWorldPos = null;
                        cast.Groom.lookWorldPos = bHead;
                    }
                }

                if (cast.Bride)
                {
                    cast.Bride.mode = KhmerAnimMode.IdleWarm;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    // Bride bows her head gently as Groom drapes the jasmine garland over her crown, then smiles warmly up at him!
                    float dip = Mathf.Sin(Mathf.Clamp01((u - 0.34f) / 0.46f) * Mathf.PI);
                    cast.Bride.lookWorldPos = gHead - Vector3.up * (dip * 0.36f);
                }

                float e = CinematicCameraRig.CinemaEase(u, 0.20f);
                // Clean unobstructed West-front 3/4 view (clear of Sub-Groom 2 behind-left!) showing BOTH Groom & Bride + umbrella + Cheung Pean!
                Vector3 eye = sampeahMid - pairSide * Mathf.Lerp(2.15f, 1.92f, e) + pairDir * Mathf.Lerp(0.32f, 0.18f, e) + Vector3.up * 1.44f;
                Vector3 look = sampeahMid + Vector3.up * 1.38f;
                cam.SetLensTrack(Mathf.Lerp(42f, 46f, e), eye, look, 2.2f, 0.24f);
                cam.SetCinemaPose(eye, look, Time.time, 0.0018f, 0.024f);
            }, captureAtU: 0.54f);

            if (animGarlandForBride) animGarlandForBride.SetActive(false);
            if (wornBrideGarland) wornBrideGarland.SetActive(true);
            if (cast.Groom)
            {
                cast.Groom.transform.SetPositionAndRotation(groomMeet, Quaternion.LookRotation(pairDir, Vector3.up));
                cast.Groom.holdLeftHandWorldPos = null;
                cast.Groom.holdRightHandWorldPos = null;
            }

            // C21D (3.8s): Bride steps gently closer & physically places the 2nd flower garland over Groom's head onto his shoulders!
            if (!ctx.IsSceneSkipRequested)
            {
                ctx.Audio.PlayRingShimmer(0.45f);
                if (trayGarlandForGroom) trayGarlandForGroom.SetActive(false);
                if (animGarlandForGroom) animGarlandForGroom.SetActive(true);
            }

            yield return ctx.RunShot("C21D_HaeJomnun_BrideWearsFlowerOnGroom", 3.8f, (u, dt) =>
            {
                float stepIn  = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.26f));
                float stepOut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.84f) / 0.16f));
                Vector3 bCurPos = Vector3.Lerp(brideMeet, brideClosePos, stepIn * (1f - stepOut));
                if (cast.Bride)
                    cast.Bride.transform.SetPositionAndRotation(bCurPos, Quaternion.LookRotation(-pairDir, Vector3.up));

                Vector3 bHead = (cast.Bride && cast.Bride.HeadBone) ? cast.Bride.HeadBone.position : (bCurPos + Vector3.up * 1.48f);
                Vector3 gHead = (cast.Groom && cast.Groom.HeadBone) ? cast.Groom.HeadBone.position : (groomMeet + Vector3.up * 1.56f);

                Vector3 bStartPt = bCurPos - pairDir * 0.28f + Vector3.up * 1.24f;
                Vector3 gCrownPt = gHead + Vector3.up * 0.18f + pairDir * 0.03f;
                Vector3 gNeckPt  = groomMeet + Vector3.up * 1.38f + pairDir * 0.04f;

                if (u < 0.80f)
                {
                    Vector3 garlandPos;
                    Quaternion garlandRot;
                    if (u < 0.26f)
                    {
                        float t = Mathf.SmoothStep(0f, 1f, u / 0.26f);
                        garlandPos = Vector3.Lerp(bCurPos - pairDir * 0.22f + Vector3.up * 1.08f, bStartPt, t);
                        garlandRot = Quaternion.LookRotation(pairDir, Vector3.up) * Quaternion.Euler(Mathf.Lerp(-26f, -14f, t), 0f, 0f);
                    }
                    else if (u < 0.62f)
                    {
                        float t = Mathf.SmoothStep(0f, 1f, (u - 0.26f) / 0.36f);
                        Vector3 arcMid = 0.5f * (bStartPt + gCrownPt) + Vector3.up * 0.10f;
                        garlandPos = CinematicCameraRig.EvaluateBezier(bStartPt, arcMid, gCrownPt, t);
                        garlandRot = Quaternion.LookRotation(pairDir, Vector3.up) * Quaternion.Euler(Mathf.Lerp(-14f, -8f, t), 0f, 0f);
                    }
                    else
                    {
                        float t = Mathf.SmoothStep(0f, 1f, (u - 0.62f) / 0.18f);
                        garlandPos = Vector3.Lerp(gCrownPt, gNeckPt, t);
                        garlandRot = Quaternion.LookRotation(pairDir, Vector3.up) * Quaternion.Euler(Mathf.Lerp(-8f, 0f, t), 0f, 0f);
                    }

                    if (animGarlandForGroom)
                    {
                        animGarlandForGroom.SetActive(true);
                        animGarlandForGroom.transform.SetPositionAndRotation(garlandPos, garlandRot);
                        animGarlandForGroom.transform.localScale = new Vector3(1.16f, 1.06f, 1.20f);
                    }
                    if (cast.Bride)
                    {
                        cast.Bride.mode = KhmerAnimMode.IdleWarm;
                        cast.Bride.emotion = KhmerEmotion.Joyful;
                        // Both of Bride's hands stay physically locked on the left & right sides of the flower garland!
                        cast.Bride.holdLeftHandWorldPos  = garlandPos + pairSide * 0.12f + Vector3.up * 0.01f;
                        cast.Bride.holdRightHandWorldPos = garlandPos - pairSide * 0.12f + Vector3.up * 0.01f;
                        cast.Bride.lookWorldPos = gHead;
                    }
                }
                else
                {
                    if (animGarlandForGroom) animGarlandForGroom.SetActive(false);
                    if (wornGroomGarland) wornGroomGarland.SetActive(true);
                    if (cast.Bride)
                    {
                        cast.Bride.holdLeftHandWorldPos = null;
                        cast.Bride.holdRightHandWorldPos = null;
                        cast.Bride.lookWorldPos = gHead;
                    }
                }

                if (cast.Groom)
                {
                    cast.Groom.mode = KhmerAnimMode.IdleWarm;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    // Groom bows his head gently forward so Bride easily drapes the garland over his head!
                    float dip = Mathf.Sin(Mathf.Clamp01((u - 0.34f) / 0.46f) * Mathf.PI);
                    cast.Groom.lookWorldPos = bHead - Vector3.up * (dip * 0.42f);
                }

                float e = CinematicCameraRig.CinemaEase(u, 0.20f);
                Vector3 eye = sampeahMid + pairSide * Mathf.Lerp(2.22f, 1.98f, e) + pairDir * Mathf.Lerp(0.38f, 0.22f, e) + Vector3.up * 1.48f;
                Vector3 look = sampeahMid + Vector3.up * 1.40f;
                cam.SetLensTrack(Mathf.Lerp(42f, 46f, e), eye, look, 2.2f, 0.24f);
                cam.SetCinemaPose(eye, look, Time.time, 0.0018f, 0.024f);
            }, captureAtU: 0.54f);

            if (animGarlandForGroom) animGarlandForGroom.SetActive(false);
            if (wornGroomGarland) wornGroomGarland.SetActive(true);
            if (cast.Bride)
            {
                cast.Bride.transform.SetPositionAndRotation(brideMeet, Quaternion.LookRotation(-pairDir, Vector3.up));
                cast.Bride.holdLeftHandWorldPos = null;
                cast.Bride.holdRightHandWorldPos = null;
            }
            if (cast.Groom)
            {
                cast.Groom.transform.SetPositionAndRotation(groomMeet, Quaternion.LookRotation(pairDir, Vector3.up));
                cast.Groom.holdLeftHandWorldPos = null;
                cast.Groom.holdRightHandWorldPos = null;
            }

            // =========================================================================
            // C22 - C25: HAE JOMNUN SOMPEAH CLIMAX RIGHT IN FRONT OF ENTRANCE ARCHWAY!
            // Both Bride & Groom wear their jasmine-marigold wedding flower necklaces,
            // Sub-Groom 1 shades Groom with the umbrella, Sub-Groom 2 holds the Cheung Pean!
            // =========================================================================
            if (!ctx.IsSceneSkipRequested)
            {
                ctx.SetEventName("ពិធីហែជំនូន — សំពះគ្នា", "Hae Jomnun — Couple Performs Sampeah");
                ctx.Audio.BeginSompeahClimaxSwell(0.96f);
            }

            // C22 (2.9s): Groom-Side OTS gliding smoothly as Bride & Groom (wearing flower necklaces!) raise hands in synced Sompeah!
            yield return ctx.RunShot("C22_Sampeah_GroomSideEdge", 2.9f, (u, dt) =>
            {
                bool bowNow = u >= 0.08f;
                if (cast.Bride) { cast.Bride.mode = bowNow ? KhmerAnimMode.SampeahBow : KhmerAnimMode.IdleWarm; cast.Bride.lookWorldPos = groomMeet + Vector3.up * 1.50f; }
                if (cast.Groom) { cast.Groom.mode = bowNow ? KhmerAnimMode.SampeahBow : KhmerAnimMode.IdleWarm; cast.Groom.lookWorldPos = brideMeet + Vector3.up * 1.44f; }

                Vector3 bLook = brideMeet + Vector3.up * 1.34f;
                float e = CinematicCameraRig.CinemaEase(u, 0.22f);
                Vector3 eye = groomMeet - pairDir * Mathf.Lerp(0.68f, 0.56f, e) - pairSide * Mathf.Lerp(0.80f, 0.96f, e) + Vector3.up * 1.48f;
                cam.SetLensTrack(Mathf.Lerp(44f, 50f, e), eye, bLook, 2.2f, 0.30f);
                cam.SetCinemaPose(eye, bLook, Time.time, 0.0018f, 0.026f);
            }, captureAtU: 0.55f);

            // C23 (2.7s): Mirror Bride-Side OTS gliding smoothly onto Groom (wearing flower necklace under umbrella!) returning Sampeah!
            yield return ctx.RunShot("C23_Sampeah_BrideSideEdge", 2.7f, (u, dt) =>
            {
                if (cast.Bride) cast.Bride.mode = KhmerAnimMode.SampeahBow;
                if (cast.Groom) cast.Groom.mode = KhmerAnimMode.SampeahBow;

                Vector3 gLook = groomMeet + Vector3.up * 1.44f;
                float e = CinematicCameraRig.CinemaEase(u, 0.22f);
                Vector3 eye = brideMeet + pairDir * Mathf.Lerp(0.74f, 0.62f, e) + pairSide * Mathf.Lerp(0.56f, 0.72f, e) + Vector3.up * 1.48f;
                cam.SetLensTrack(Mathf.Lerp(46f, 52f, e), eye, gLook, 2.2f, 0.34f);
                cam.SetCinemaPose(eye, gLook, Time.time, 0.0018f, 0.026f);
            }, captureAtU: 0.55f);

            // C24 (4.7s): WIDE SYMMETRICAL HAE JOMNUN SOMPEAH IN FRONT OF ENTRANCE ARCHWAY (West -> East view!)
            var petalGo = new GameObject("ClayfaceBachPkaPetals");
            props.AllCreated.Add(petalGo);
            var petalDrift = petalGo.AddComponent<PkaSlaPetalDrift>();
            petalDrift.Init(sampeahMid + Vector3.up * 1.85f);

            yield return ctx.RunShot("C24_Sampeah_WideSymmetrical", 4.7f, (u, dt) =>
            {
                if (cast.Bride) cast.Bride.mode = KhmerAnimMode.SampeahBow;
                if (cast.Groom) cast.Groom.mode = KhmerAnimMode.SampeahBow;

                float e = CinematicCameraRig.CinemaEase(u, 0.22f);
                float bloom = Mathf.SmoothStep(0f, 1f, u);
                cam.SetGrade(horrorBlend: 0f, warmthShift: Mathf.Lerp(0.14f, 0.24f, bloom), exposure: Mathf.Lerp(1.03f, 1.09f, bloom));

                // Wide forecourt side-profile (shifted slightly forward +pairDir so Sub-Groom 2 behind-left NEVER blocks Groom!)
                // Clearly frames BOTH Bride & Groom wearing flower necklaces doing Sampeah, Umbrella Sub-Groom, Cheung Pean, and Entrance Archway!
                Vector3 eye = sampeahMid - pairSide * Mathf.Lerp(2.75f, 3.45f, e) + pairDir * Mathf.Lerp(0.48f, 0.62f, e) + Vector3.up * Mathf.Lerp(1.44f, 1.56f, e);
                Vector3 look = sampeahMid + Vector3.up * 1.38f;
                cam.SetLensTrack(Mathf.Lerp(38f, 32f, e), eye, look, 3.4f, 0.18f);
                cam.SetCinemaPose(eye, look, Time.time, 0.0018f, 0.025f);
            }, captureAtU: 0.60f);

            // C25: IMMEDIATE HARD CUT TO PURE BLACK SCREEN FOR EXACT 1.80 SECONDS WITH 100% TOTAL SILENCE!
            ctx.ClearEventName();
            ctx.Audio.HardSilenceAll();
            ctx.Director.SetFadeImmediate(1f);
            cam.SetGrade(horrorBlend: 0f, warmthShift: 0.14f, exposure: 1.02f);
            cast.ClearAllHandHolds();
            if (petalGo) petalGo.SetActive(false);
            if (wornBrideGarland) { wornBrideGarland.SetActive(false); UnityEngine.Object.Destroy(wornBrideGarland); }
            if (wornGroomGarland) { wornGroomGarland.SetActive(false); UnityEngine.Object.Destroy(wornGroomGarland); }
            if (animGarlandForBride) { animGarlandForBride.SetActive(false); UnityEngine.Object.Destroy(animGarlandForBride); }
            if (animGarlandForGroom) { animGarlandForGroom.SetActive(false); UnityEngine.Object.Destroy(animGarlandForGroom); }
            foreach (var p in processionProps) if (p) UnityEngine.Object.Destroy(p);
            processionProps.Clear();

            // Scene 6 boundary (Flower Exchange & Sampeah -> Evening Entrance Display)
            if (!ctx.ConsumeSceneSkip())
                yield return ctx.WaitSeconds(1.80f);
            ctx.ConsumeSceneSkip();
        }
    }
}
