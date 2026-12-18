using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// កម្មវិធីពេលព្រឹក (MORNING PROGRAM — ALL 5 TRADITIONAL KHMER MORNING CEREMONIES):
    ///   1. ពិធីហែជំនូន (ហែកូនកំលោះ) — Sunrise Groom's Procession &amp; Archway Welcome + Bridal Stair Descent
    ///   2. ពិធីរាប់ផ្លែឈើ និងពិធីបំពាក់ចិញ្ចៀន — Elder Fruit Counting &amp; Golden Throne Ring Exchange (Photo 7)
    ///   3. ពិធីសែនដូនតា — Ancestral Incense Prayer &amp; Subtle Resident Evil Cold-Draft Foreshadowing
    ///   4. ពិធីសូត្រមន្ត — 4 Saffron-Robed Buddhist Monks Chanting &amp; Sprinkling Holy Water (Photo 2)
    ///   5. ពិធីកាត់សក់បង្កក់សិរី — Symbolic Hair-Cutting Blessing on the Carved Gold Table Stage (Photos 1 &amp; 5)
    /// </summary>
    public sealed class MorningWeddingSection
    {
        public const string HeaderMorningKhmer = "កម្មវិធីពេលព្រឹក";

        static Vector3[] BuildProcessionRoadSpline() =>
            SiteLayout.BuildHillRoadSpline(
                startProgress: 0.30f,
                endProgress: 1.00f,
                samples: 40,
                new Vector3(0.0f, SiteLayout.HillElevation - 0.12f, -14.8f));

        public static readonly Vector3[] HouseStairPath =
        {
            new( 1.30f, 23.59f, 13.85f),
            new( 1.50f, 23.22f, 13.45f),
            new( 1.70f, 22.85f, 12.95f),
            new( 1.90f, 22.66f, 12.45f),
            new( 2.05f, 22.30f, 11.85f),
            new( 2.05f, 22.30f, 11.30f),
            new( 1.65f, 22.30f, 11.02f),
            new( 1.25f, 22.25f, 10.82f),
            new( 0.90f, 21.92f, 10.65f),
            new( 0.55f, 21.73f, 10.45f),
            new( 0.20f, 21.55f, 10.25f),
            new(-0.15f, 21.18f, 10.05f),
            new(-0.48f, 21.07f,  9.78f),
            new(-0.35f, 20.90f,  8.85f),
        };

        public const float WaitingGroomZ = -14.45f;
        public static readonly int[] SubBrideIndices = { 0, 2, 4 };

        static readonly (Vector3 pos, float rotY)[] SixAttendantStageChairs =
        {
            (new(11.70f, 21.24f, 1.98f), 164f),
            (new(14.70f, 21.24f, 1.98f), 196f),
            (new(10.98f, 21.24f, 1.62f), 150f),
            (new(15.42f, 21.24f, 1.62f), 210f),
            (new(10.35f, 21.24f, 1.15f), 135f),
            (new(16.05f, 21.24f, 1.15f), 225f),
        };

        sealed class RoadWalker
        {
            public KhmerHumanAnimator Anim;
            public float RelArcOffset;
            public float LatOffset;
            public float YawJitter;
            public KhmerAnimMode WalkMode;
        }

        public IEnumerator Play(WeddingCinematicContext ctx)
        {
            var cast = ctx.Cast;
            var props = ctx.Props;
            var cam = ctx.Cam;

            ctx.Director.currentScene = GameScene.Scene06_Ceremony;
            ctx.Light.ApplySunrise();
            ctx.Audio.PlayMorningBirds(0.24f);
            cast.SetHouseFruitFloorPropVisible(false);
            cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.MorningProcession_GoldMaroon);

            KhmerHumanAnimator achar = cast.CoreGuests.Count > 1 ? cast.CoreGuests[1] : null;
            KhmerHumanAnimator elderUncle = cast.CoreGuests.Count > 5 ? cast.CoreGuests[5] : null;

            // Reusable warm indoor fill light for morning house ceremonies (Events 2, 3, 4)
            var indoorKeyGo = new GameObject("MorningHouseCeremonyWarmLight");
            props.AllCreated.Add(indoorKeyGo);
            var indoorKey = indoorKeyGo.AddComponent<Light>();
            indoorKey.type = LightType.Point;
            indoorKey.color = new Color(1.0f, 0.91f, 0.75f);
            indoorKey.intensity = 1.15f;
            indoorKey.range = 11.5f;
            indoorKey.shadows = LightShadows.None;
            indoorKeyGo.SetActive(false);

            // =====================================================================
            // EVENT 1 — ពិធីហែជំនូន (ហែកូនកំលោះ)
            // គ្រួសារខាងប្រុសដង្ហែផ្លែឈើ និងគ្រឿងបណ្ណាការចូលមកផ្ទះខាងស្រី ដើម្បីសម្តែងការគោរព និងរាប់អានសាច់ញាតិ។
            // =====================================================================
            Vector3[] roadSpline = BuildProcessionRoadSpline();
            float roadLen = CinematicCameraRig.MeasureSplineLength(roadSpline);
            float groomStartS = roadLen - 19.6f;
            var walkers = new List<RoadWalker>(88);
            var processionProps = new List<GameObject>(88);

            if (cast.Groom)
            {
                cast.Groom.gameObject.SetActive(true);
                cast.Groom.dignifiedGait = true;
                cast.Groom.enableFootIK = true;
                cast.Groom.emotion = KhmerEmotion.Joyful;
                walkers.Add(new RoadWalker
                {
                    Anim = cast.Groom,
                    RelArcOffset = 0f,
                    LatOffset = 0f,
                    WalkMode = KhmerAnimMode.WalkNatural
                });
            }
            if (cast.Bride) cast.Bride.gameObject.SetActive(false);
            if (cast.Mother)
            {
                cast.Mother.gameObject.SetActive(true);
                cast.Mother.mode = KhmerAnimMode.SampeahBow;
                cast.Mother.emotion = KhmerEmotion.Joyful;
                Vector3 mp = new(-1.35f, CinematicCameraRig.GroundHeightAt(-1.35f, -13.2f, SiteLayout.HillElevation) + 0.02f, -13.2f);
                cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.Euler(0f, 165f, 0f));
            }

            float[] kidLat = { -0.78f, 0.78f };
            KhmerCharacterStyle[] kidStyles = { KhmerCharacterStyle.ChildJerngPeanBoy, KhmerCharacterStyle.ChildJerngPeanGirl };
            for (int k = 0; k < 2; k++)
            {
                var kid = cast.SpawnProcessionOnlyActor(male: k == 0, kidStyles[k], $"Hae Junun - Kid Jerng Pean {k + 1}", k * 0.61f, castShadows: true, uniqueVariantId: 22 + k);
                if (!kid) continue;
                kid.dignifiedGait = true;
                kid.enableFootIK = true;
                var jp = props.CreateJerngPeanTray(kid.transform);
                CinematicPropFactory.BindPropGrips(kid, jp);
                processionProps.Add(jp);
                walkers.Add(new RoadWalker { Anim = kid, RelArcOffset = 1.55f, LatOffset = kidLat[k], WalkMode = KhmerAnimMode.CarryTrayWalk });
            }

            float[] sgLat = { -1.16f, 1.16f };
            for (int s = 0; s < 2; s++)
            {
                var sg = cast.SpawnProcessionOnlyActor(male: true, KhmerCharacterStyle.SubGroom, $"Hae Junun - Sub-Groom {s + 1}", 1.1f + s * 0.55f, castShadows: true, uniqueVariantId: -1);
                if (!sg) continue;
                sg.dignifiedGait = true;
                sg.enableFootIK = true;
                walkers.Add(new RoadWalker { Anim = sg, RelArcOffset = -0.25f, LatOffset = sgLat[s], WalkMode = KhmerAnimMode.WalkNatural });
            }

            float[] pkaLat = { -2.08f, 2.08f };
            KhmerCharacterStyle[] pkaStyles = { KhmerCharacterStyle.PkaBearerFemale, KhmerCharacterStyle.PkaBearerMale };
            int[] pkaVars = { 21, 23 };
            for (int p = 0; p < 2; p++)
            {
                var ph = cast.SpawnProcessionOnlyActor(male: p == 1, pkaStyles[p], $"Hae Junun - Pka Holder {p + 1}", 1.8f + p * 0.67f, castShadows: true, uniqueVariantId: pkaVars[p]);
                if (!ph) continue;
                ph.dignifiedGait = true;
                ph.enableFootIK = true;
                var pka = props.CreateCeremonialPkaSla(ph.transform);
                CinematicPropFactory.BindPropGrips(ph, pka);
                processionProps.Add(pka);
                walkers.Add(new RoadWalker { Anim = ph, RelArcOffset = -0.52f, LatOffset = pkaLat[p], WalkMode = KhmerAnimMode.HoldPkaWalk });
            }

            // Keep Achar Om Seng (CoreGuests[1]) standing proudly beside Mother at the archway to welcome the procession!
            if (achar)
            {
                achar.gameObject.SetActive(true);
                achar.mode = KhmerAnimMode.StandingConverse;
                achar.emotion = KhmerEmotion.Joyful;
                Vector3 ap = new(1.35f, CinematicCameraRig.GroundHeightAt(1.35f, -13.2f, SiteLayout.HillElevation) + 0.02f, -13.2f);
                achar.transform.SetPositionAndRotation(ap, Quaternion.Euler(0f, -165f, 0f));
            }

            const int processionCount = 72;
            KhmerCharacterStyle[] fStyles = { KhmerCharacterStyle.GuestFemale1_EmeraldBridesmaid, KhmerCharacterStyle.GuestFemale2_LotusPinkCousin, KhmerCharacterStyle.GuestFemale3_PeacockBobFriend, KhmerCharacterStyle.GuestFemale4_MarigoldAuntKrama, KhmerCharacterStyle.GuestFemale5_PurpleElderAunt };
            KhmerCharacterStyle[] mStyles = { KhmerCharacterStyle.GuestMale1_ElderAcharWhite, KhmerCharacterStyle.GuestMale2_YoungFriendNavy, KhmerCharacterStyle.GuestMale3_UncleBurgundyKrama, KhmerCharacterStyle.GuestMale4_YoungCousinOlive, KhmerCharacterStyle.GuestMale5_SeniorUncleGlasses };
            int nextF = 5, nextM = 5;

            for (int i = 0; i < processionCount; i++)
            {
                int row = i / 2;
                bool isLeft = (i % 2 == 0);
                KhmerHumanAnimator gAnim;
                if (i < cast.CoreGuests.Count && i != 1)
                {
                    gAnim = cast.CoreGuests[i];
                    gAnim.gameObject.SetActive(true);
                }
                else
                {
                    bool makeMale = ((row + (isLeft ? 0 : 1)) % 2 == 1);
                    int vId = makeMale ? nextM++ : nextF++;
                    var st = makeMale ? mStyles[vId % 5] : fStyles[vId % 5];
                    gAnim = cast.SpawnProcessionOnlyActor(makeMale, st, $"Hae Junun - Guest {i + 1}", i * 0.43f, castShadows: row < 6, uniqueVariantId: vId);
                    if (!gAnim) continue;
                }
                gAnim.dignifiedGait = true;
                gAnim.enableFootIK = row < 6;
                var tray = props.CreateKhmerOfferingTray(gAnim.transform, i, castShadows: row < 6);
                CinematicPropFactory.BindPropGrips(gAnim, tray);
                processionProps.Add(tray);
                walkers.Add(new RoadWalker
                {
                    Anim = gAnim,
                    RelArcOffset = -2.15f - row * 0.94f + Mathf.Cos(i * 1.73f) * 0.06f,
                    LatOffset = (isLeft ? -1.06f : 1.06f) + Mathf.Sin(i * 2.17f) * 0.07f,
                    YawJitter = Mathf.Sin(i * 1.3f) * 2.5f,
                    WalkMode = KhmerAnimMode.CarryTrayWalk
                });
            }

            void UpdateProcessionOnRoad(float groomArcS)
            {
                for (int i = 0; i < walkers.Count; i++)
                {
                    var w = walkers[i];
                    if (!w.Anim) continue;
                    float sPos = groomArcS + w.RelArcOffset;
                    Vector3 center = CinematicCameraRig.SampleSplineAtDistance(roadSpline, sPos, out Vector3 fwd);
                    Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                    Vector3 p = center + right * w.LatOffset;
                    p.y = SiteLayout.HillHeight(p.x, p.z) + 0.01f;
                    w.Anim.transform.SetPositionAndRotation(p, Quaternion.LookRotation(fwd) * Quaternion.Euler(0f, w.YawJitter, 0f));
                    w.Anim.mode = w.WalkMode;
                }
            }

            const float procSpeed = 0.96f;
            float preRollS = groomStartS - 1.4f;
            UpdateProcessionOnRoad(preRollS);
            cast.SnapAllPosesImmediate();
            for (int pre = 0; pre < 14; pre++)
            {
                UpdateProcessionOnRoad(Mathf.Lerp(preRollS, groomStartS, (pre + 1) / 14f));
                yield return null;
            }

            ctx.SetBanner(
                HeaderMorningKhmer,
                "ពិធីហែជំនូន (ហែកូនកំលោះ)",
                "គ្រួសារខាងប្រុសដង្ហែផ្លែឈើ និងគ្រឿងបណ្ណាការចូលមកផ្ទះខាងស្រី ដើម្បីសម្តែងការគោរព និងរាប់អានសាច់ញាតិ។");
            ctx.Audio.PlayPhlengKar(0.32f);
            ctx.Audio.PlayMorningBirds(0.24f);

            // S01 — Resident Evil Atmospheric Crane Drop over misty Cambodian countryside onto the Groom's Procession
            Vector3 topP0 = new( 3.6f, SiteLayout.HillElevation + 9.0f, SiteLayout.RoofFront - 0.8f);
            Vector3 topP1 = new( 0.9f, SiteLayout.HillElevation + 7.4f, SiteLayout.RoofFront - 1.5f);
            Vector3 topP2 = new(-1.6f, SiteLayout.HillElevation + 6.2f, SiteLayout.RoofFront - 1.6f);
            Vector2 midRoad = SiteLayout.RoadCenter(0.76f);
            Vector2 nearRoad = SiteLayout.RoadCenter(0.89f);
            Vector3 topLookA = new(midRoad.x, SiteLayout.HillHeight(midRoad.x, midRoad.y) + 1.0f, midRoad.y);
            Vector3 topLookB = new(nearRoad.x, SiteLayout.HillHeight(nearRoad.x, nearRoad.y) + 1.25f, nearRoad.y);

            yield return ctx.RunShot("S01_Morning_HaeJunun_Crane", 4.8f, (u, dt) =>
            {
                UpdateProcessionOnRoad(groomStartS + u * (4.8f * procSpeed));
                float e = CinematicCameraRig.CinemaEase(u, 0.22f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(topP0, topP1, topP2, e);
                Vector3 look = Vector3.Lerp(topLookA, topLookB, e);
                cam.SetLens(Mathf.Lerp(24f, 30f, e), focusDist: 18f, focusRange: 40f, bokehStrength: 0.04f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.005f, rollAmp: 0.11f);
            }, fadeInDur: 0.65f, fadeOutDur: 0f);

            // S02 — Grounded Steadicam Flank Track alongside Gift Trays + Achar Om Seng's Joyful Announcement
            float cam2StartS = groomStartS + 4.8f * procSpeed;
            ctx.Audio.PlayFootsteps(0.24f);
            var c01FlankCues = new[]
            {
                new CinematicCue(0.06f, DialogueSpeaker.Guest, "Achar Om Seng", "The groom's family procession has arrived! Welcome to the bride's home with auspicious blessings!", "C01_Achar_01"),
            };
            yield return ctx.RunDialogueShot("S02_Morning_HaeJunun_Flank", 5.6f, c01FlankCues, (u, dt) =>
            {
                float curS = cam2StartS + u * (5.6f * procSpeed);
                UpdateProcessionOnRoad(curS);
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 anchor = CinematicCameraRig.SampleSplineAtDistance(roadSpline, curS - Mathf.Lerp(4.0f, 1.4f, e), out Vector3 fwd);
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                Vector3 eye = anchor - right * Mathf.Lerp(4.65f, 4.20f, e);
                eye.y = Mathf.Max(SiteLayout.HillHeight(anchor.x, anchor.z) + 2.10f, SiteLayout.HillHeight(eye.x, eye.z) + 1.55f);
                Vector3 lookAnchor = CinematicCameraRig.SampleSplineAtDistance(roadSpline, curS - Mathf.Lerp(9.5f, 5.0f, e), out _);
                Vector3 look = new(lookAnchor.x, SiteLayout.HillHeight(lookAnchor.x, lookAnchor.z) + 1.24f, lookAnchor.z);
                cam.SetLensTrack(Mathf.Lerp(38f, 42f, e), eye, look, focusRange: 8.5f, bokehStrength: 0.22f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.006f, rollAmp: 0.12f);
            }, captureAtU: 0.52f);

            // S03 — Hero Front Lead on Groom Vanna Approaching Archway with Respectful Khmer Greeting
            float cam3StartS = cam2StartS + 5.6f * procSpeed;
            var c01FrontCues = new[]
            {
                new CinematicCue(0.08f, DialogueSpeaker.Groom, "Vanna", "With deep respect to our parents and elders on both sides, we bring these wedding gifts to unite our families.", "C01_Groom_02"),
            };
            yield return ctx.RunDialogueShot("S03_Morning_HaeJunun_GroomLead", 5.6f, c01FrontCues, (u, dt) =>
            {
                float curS = cam3StartS + u * (5.6f * procSpeed);
                UpdateProcessionOnRoad(curS);
                if (cast.Groom && u > 0.72f) cast.Groom.mode = KhmerAnimMode.WalkSompeah;
                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 gPos = cast.Groom ? cast.Groom.transform.position : CinematicCameraRig.SampleSplineAtDistance(roadSpline, curS, out _);
                float camArcS = Mathf.Min(curS + Mathf.Lerp(4.80f, 3.85f, e), roadLen - 0.15f);
                Vector3 roadAhead = CinematicCameraRig.SampleSplineAtDistance(roadSpline, camArcS, out Vector3 aheadFwd);
                Vector3 aheadRight = Vector3.Cross(Vector3.up, aheadFwd).normalized;
                Vector3 eye = roadAhead + aheadRight * Mathf.Lerp(0.18f, -0.06f, e);
                eye.y = Mathf.Max(gPos.y + Mathf.Lerp(1.58f, 1.72f, e), SiteLayout.HillHeight(eye.x, eye.z) + 1.58f);
                Vector3 look = gPos + Vector3.up * 1.38f;
                cam.SetLensTrack(Mathf.Lerp(42f, 48f, e), eye, look, focusRange: 4.4f, bokehStrength: 0.28f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.005f, rollAmp: 0.10f);
            }, captureAtU: 0.50f, fadeOutDur: 0.18f);

            // S04 — Regal Bridal Welcome Descent on the Stilt-House Wooden Stairs (Mother holding Bopha's hand)
            var stairHits = new RaycastHit[16];
            float SampleTopStairY(float x, float z, float splineY)
            {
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
                    if (hy >= splineY - 0.18f && hy <= splineY + 0.58f && hy > bestY) bestY = hy;
                }
                return bestY > -900f ? Mathf.Max(bestY + 0.015f, splineY + 0.03f) : (splineY + 0.06f);
            }

            void UpdateStairBrideAndMother(float brideU, float time)
            {
                Vector3 bp = CinematicCameraRig.SampleSmoothSpline(HouseStairPath, brideU, out Vector3 bDir);
                Vector3 bRight = Vector3.Cross(Vector3.up, bDir).normalized;
                Vector3 bridePos = new(bp.x + bRight.x * 0.16f, SampleTopStairY(bp.x + bRight.x * 0.16f, bp.z + bRight.z * 0.16f, bp.y), bp.z + bRight.z * 0.16f);

                float mU = Mathf.Clamp01(brideU - 0.035f);
                Vector3 mpRaw = CinematicCameraRig.SampleSmoothSpline(HouseStairPath, mU, out Vector3 mDir);
                Vector3 mRight = Vector3.Cross(Vector3.up, mDir).normalized;
                Vector3 motherPos = new(mpRaw.x - mRight.x * 0.20f, SampleTopStairY(mpRaw.x - mRight.x * 0.20f, mpRaw.z - mRight.z * 0.20f, mpRaw.y), mpRaw.z - mRight.z * 0.20f);

                Vector3 handMid = 0.5f * (bridePos + motherPos) + Vector3.up * 0.88f + bDir * 0.06f + Vector3.up * Mathf.Sin(time * 1.4f) * 0.008f;
                if (cast.Bride)
                {
                    cast.Bride.mode = brideU < 0.91f ? KhmerAnimMode.WalkStairsDown : KhmerAnimMode.WalkNatural;
                    cast.Bride.holdLeftHandWorldPos = handMid - bRight * 0.010f;
                    cast.Bride.transform.SetPositionAndRotation(bridePos, Quaternion.LookRotation(bDir));
                }
                if (cast.Mother)
                {
                    cast.Mother.mode = mU < 0.91f ? KhmerAnimMode.WalkStairsDown : KhmerAnimMode.WalkNatural;
                    cast.Mother.holdRightHandWorldPos = handMid + bRight * 0.010f;
                    cast.Mother.transform.SetPositionAndRotation(motherPos, Quaternion.LookRotation(mDir));
                }
            }

            yield return ctx.BlackBeat(0.18f, () =>
            {
                foreach (var p in processionProps) if (p) Object.Destroy(p);
                processionProps.Clear();
                cast.CleanupProcessionOnlyCast();
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                cast.HideAllCoreGuests();
                cast.SetHouseFrontDoorsOpen(true);

                if (cast.Bride) { cast.Bride.gameObject.SetActive(true); cast.Bride.dignifiedGait = true; cast.Bride.emotion = KhmerEmotion.Joyful; }
                if (cast.Mother) { cast.Mother.gameObject.SetActive(true); cast.Mother.dignifiedGait = true; cast.Mother.emotion = KhmerEmotion.Joyful; }
                if (cast.Groom)
                {
                    Vector3 gp = new(0.0f, CinematicCameraRig.GroundHeightAt(0f, -2.5f, SiteLayout.HillElevation) + 0.02f, -2.5f);
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.SampeahBow;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.transform.SetPositionAndRotation(gp, Quaternion.identity);
                }
                UpdateStairBrideAndMother(0.70f, Time.time);
            });

            Vector3 stP0 = new(-3.55f, SiteLayout.HillElevation + 1.52f, 7.50f);
            Vector3 stP1 = new(-3.00f, SiteLayout.HillElevation + 1.52f, 6.75f);
            Vector3 stP2 = new(-2.35f, SiteLayout.HillElevation + 1.52f, 6.05f);
            Vector3 s4LookA = CinematicCameraRig.SampleSmoothSpline(HouseStairPath, 0.70f, out _) + Vector3.up * 1.24f;
            Vector3 s4LookB = CinematicCameraRig.SampleSmoothSpline(HouseStairPath, 0.96f, out _) + Vector3.up * 1.24f;
            yield return ctx.RunShot("S04_Morning_BrideStairsWelcome", 4.4f, (u, dt) =>
            {
                UpdateStairBrideAndMother(Mathf.Lerp(0.70f, 0.96f, u), Time.time);
                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(stP0, stP1, stP2, e);
                Vector3 look = Vector3.Lerp(s4LookA, s4LookB, e);
                cam.SetLensTrack(Mathf.Lerp(38f, 42f, e), eye, look, focusRange: 4.8f, bokehStrength: 0.22f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
            }, fadeInDur: 0.16f, fadeOutDur: 0.22f);
            cast.SetHouseFrontDoorsOpen(false);

            // =====================================================================
            // EVENT 2 — ពិធីរាប់ផ្លែឈើ និងពិធីបំពាក់ចិញ្ចៀន (PHOTO 7 SILVER-BLUE ATTIRE & 4 GOLDEN THRONES)
            // ចាស់ទុំទាំងសងខាងពិនិត្យមើលគ្រឿងបណ្ណាការ រួចបំពាក់ចិញ្ចៀនភ្ជាប់និស្ស័យឱ្យកូនកំលោះកូនក្រមុំ។
            // =====================================================================
            Vector3 ringCenter = new(-1.35f, 23.70f, 20.85f);
            Quaternion ringRot = Quaternion.Euler(0f, 180f, 0f); // Facing South (-Z) into open 4.8m main hall!
            GameObject ringSetGo = null;
            var ringJewelry = new List<GameObject>(2);

            yield return ctx.BlackBeat(0.22f, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                cast.HideAllCoreGuests();
                cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.RingExchange_SilverBlue);

                ctx.Light.ApplyLateMorning();
                ctx.Audio.PlayPhlengKar(0.28f);
                ctx.Audio.PlaySacredBellChime(0.32f);
                ctx.SetBanner(
                    HeaderMorningKhmer,
                    "ពិធីរាប់ផ្លែឈើ និងពិធីបំពាក់ចិញ្ចៀន",
                    "ចាស់ទុំទាំងសងខាងពិនិត្យមើលគ្រឿងបណ្ណាការ រួចបំពាក់ចិញ្ចៀនភ្ជាប់និស្ស័យឱ្យកូនកំលោះកូនក្រមុំ។");

                indoorKeyGo.SetActive(true);
                indoorKey.intensity = 1.25f;
                indoorKeyGo.transform.position = ringCenter + ringRot * new Vector3(0f, 2.05f, 1.85f);

                ringSetGo = props.CreateFruitCountingAndRingSet(ringCenter, ringRot);
                ringJewelry.AddRange(props.AttachWeddingRings(cast.Bride ? cast.Bride.transform : null, cast.Groom ? cast.Groom.transform : null));

                // 4 Golden Thrones (Photo 7): Groom center-left, Bride center-right, Elder Uncle left, Mother right!
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.enableFootIK = false;
                    cast.Groom.mode = KhmerAnimMode.SeatedChairCalm;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.transform.SetPositionAndRotation(ringCenter + ringRot * new Vector3(-0.44f, 0.04f, -0.32f), ringRot * Quaternion.Euler(0f, 6f, 0f));
                }
                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.enableFootIK = false;
                    cast.Bride.mode = KhmerAnimMode.SeatedChairCalm;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.transform.SetPositionAndRotation(ringCenter + ringRot * new Vector3(0.44f, 0.08f, -0.32f), ringRot * Quaternion.Euler(0f, -6f, 0f));
                }
                if (elderUncle)
                {
                    elderUncle.gameObject.SetActive(true);
                    elderUncle.enableFootIK = false;
                    elderUncle.mode = KhmerAnimMode.ElderInspectCountTrays;
                    elderUncle.emotion = KhmerEmotion.Joyful;
                    elderUncle.transform.SetPositionAndRotation(ringCenter + ringRot * new Vector3(-1.38f, 0.04f, -0.20f), ringRot * Quaternion.Euler(0f, 16f, 0f));
                }
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.enableFootIK = false;
                    cast.Mother.mode = KhmerAnimMode.SeatedConverse;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    cast.Mother.transform.SetPositionAndRotation(ringCenter + ringRot * new Vector3(1.38f, 0.08f, -0.20f), ringRot * Quaternion.Euler(0f, -16f, 0f));
                }
                if (achar)
                {
                    // Achar Om Seng kneels beside the 8 counted fruit trays inspecting & announcing the count!
                    achar.gameObject.SetActive(true);
                    achar.enableFootIK = false;
                    achar.mode = KhmerAnimMode.ElderInspectCountTrays;
                    achar.emotion = KhmerEmotion.Joyful;
                    Vector3 ap = ringCenter + ringRot * new Vector3(-1.58f, 0f, 1.25f);
                    achar.transform.SetPositionAndRotation(ap, ringRot * Quaternion.Euler(0f, 68f, 0f));
                }
            });

            // S05 — Wide Cinema Slider across the 4 Foreground Bai Sei & 8 Counted Fruit Trays (Photo 7 Framing)
            var c02CountCues = new[]
            {
                new CinematicCue(0.05f, DialogueSpeaker.Guest, "Achar Om Seng", "Thirty-six pairs of auspicious fruits and wedding gifts—every tray is complete and blessed by the elders!", "C02_Achar_01"),
                new CinematicCue(0.56f, DialogueSpeaker.Guest, "Elder Uncle",   "Both families accept these offerings with full hearts. Now place the rings of destiny upon each other's hands.", "C02_Uncle_02"),
            };
            Vector3 s5P0 = ringCenter + ringRot * new Vector3(-0.78f, 1.54f, 3.20f);
            Vector3 s5P1 = ringCenter + ringRot * new Vector3( 0.00f, 1.56f, 3.26f);
            Vector3 s5P2 = ringCenter + ringRot * new Vector3( 0.78f, 1.54f, 3.20f);
            Vector3 s5Look = ringCenter + ringRot * new Vector3(0f, 0.94f, 0.05f);
            yield return ctx.RunDialogueShot("S05_Morning_CountFruits", 8.8f, c02CountCues, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s5P0, s5P1, s5P2, e);
                cam.SetLensTrack(Mathf.Lerp(35f, 38f, e), eye, s5Look, focusRange: 3.4f, bokehStrength: 0.24f);
                cam.SetCinemaPose(eye, s5Look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
            }, captureAtU: 0.45f, fadeInDur: 0.22f);

            // S06 — Intimate Telephoto Push-In: Vanna & Bopha Exchanging Wedding Rings & Smiling (Photo 7!)
            if (cast.Groom) cast.Groom.mode = KhmerAnimMode.SeatedRingExchange;
            if (cast.Bride) cast.Bride.mode = KhmerAnimMode.SeatedRingExchange;
            if (achar) achar.gameObject.SetActive(false); // Clear foreground left edge for tight portrait push-in
            var c02RingCues = new[]
            {
                new CinematicCue(0.10f, DialogueSpeaker.Groom, "Vanna", "With this ring, Bopha, my heart and my life belong with yours from this morning onward.", "C02_Groom_03"),
            };
            Vector3 s6P0 = ringCenter + ringRot * new Vector3(-0.18f, 1.24f, 1.72f);
            Vector3 s6P1 = ringCenter + ringRot * new Vector3( 0.00f, 1.25f, 1.58f);
            Vector3 s6P2 = ringCenter + ringRot * new Vector3( 0.16f, 1.25f, 1.48f);
            Vector3 s6Look = ringCenter + ringRot * new Vector3(0f, 1.06f, -0.26f);
            yield return ctx.RunDialogueShot("S06_Morning_RingExchange", 6.4f, c02RingCues, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.20f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s6P0, s6P1, s6P2, e);
                cam.SetLensTrack(Mathf.Lerp(58f, 68f, e), eye, s6Look, focusRange: 1.6f, bokehStrength: 0.44f);
                cam.SetCinemaPose(eye, s6Look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            }, captureAtU: 0.68f, fadeOutDur: 0.22f);

            if (ringSetGo) ringSetGo.SetActive(false);

            // =====================================================================
            // EVENT 3 — ពិធីសែនដូនតា (ANCESTRAL INCENSE PRAYER + RE HORROR FORESHADOWING)
            // គូស្វាមីភរិយាអុជធូបថ្វាយគ្រឿងសំណែន ដើម្បីរំឭកគុណ និងសុំសេចក្តីសុខពីបុព្វការីជន។
            // =====================================================================
            Vector3 altarTablePos = new(-2.45f, 23.70f, 21.65f);
            Quaternion faceAltar = SiteLayout.HouseRotation; // Facing Riean Preah ancestral wall shrine!
            Vector3 altarFwd = faceAltar * Vector3.forward;
            Vector3 altarRight = faceAltar * Vector3.right;
            GameObject ancestralSetGo = null;
            var heldIncense = new List<GameObject>(4);

            yield return ctx.BlackBeat(0.22f, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                cast.HideAllCoreGuests();
                cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.MonkAndAncestor_WhiteTurquoise);

                ctx.Light.ApplyLateMorning();
                ctx.Audio.PlayPhlengKar(0.24f);
                ctx.SetBanner(
                    HeaderMorningKhmer,
                    "ពិធីសែនដូនតា",
                    "គូស្វាមីភរិយាអុជធូបថ្វាយគ្រឿងសំណែន ដើម្បីរំឭកគុណ និងសុំសេចក្តីសុខពីបុព្វការីជន។");

                indoorKeyGo.SetActive(true);
                indoorKey.intensity = 0.98f;
                indoorKeyGo.transform.position = altarTablePos - altarFwd * 1.25f + Vector3.up * 1.95f;

                ancestralSetGo = props.CreateAncestralOfferingAltarSet(altarTablePos, faceAltar);

                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.KneelIncensePray;
                    cast.Groom.emotion = KhmerEmotion.Reverent;
                    cast.Groom.lookWorldPos = altarTablePos + Vector3.up * 1.15f;
                    cast.Groom.transform.SetPositionAndRotation(altarTablePos - altarFwd * 1.08f - altarRight * 0.42f, faceAltar);
                    heldIncense.AddRange(props.AttachLitIncenseSticks(cast.Groom.transform));
                }
                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.KneelIncensePray;
                    cast.Bride.emotion = KhmerEmotion.Reverent;
                    cast.Bride.lookWorldPos = altarTablePos + Vector3.up * 1.15f;
                    cast.Bride.transform.SetPositionAndRotation(altarTablePos - altarFwd * 1.08f + altarRight * 0.42f, faceAltar);
                    heldIncense.AddRange(props.AttachLitIncenseSticks(cast.Bride.transform));
                }
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.KneelSampeah;
                    cast.Mother.emotion = KhmerEmotion.Reverent;
                    cast.Mother.lookWorldPos = altarTablePos + Vector3.up * 0.95f;
                    cast.Mother.transform.SetPositionAndRotation(altarTablePos - altarFwd * 1.95f + altarRight * 0.62f, faceAltar);
                }
                float[] ancLat = { -1.35f, -0.52f, 1.42f };
                for (int i = 0; i < ancLat.Length && i < cast.CoreGuests.Count; i++)
                {
                    var g = cast.CoreGuests[i];
                    if (!g) continue;
                    g.gameObject.SetActive(true);
                    g.mode = KhmerAnimMode.SeatedFloorNormal;
                    g.emotion = KhmerEmotion.Reverent;
                    g.transform.SetPositionAndRotation(altarTablePos - altarFwd * 2.45f + altarRight * ancLat[i], faceAltar);
                }
            });

            var c03AncCues = new[]
            {
                new CinematicCue(0.06f, DialogueSpeaker.Mother, "Mother", "Dear spirits of our ancestors and grandparents... today Bopha and Vanna light this incense to ask for your protection and peace.", "C03_Mother_01"),
            };
            Vector3 s7P0 = altarTablePos + altarRight * 1.82f - altarFwd * 0.15f + Vector3.up * 1.16f;
            Vector3 s7P1 = altarTablePos + altarRight * 1.56f - altarFwd * 0.48f + Vector3.up * 1.18f;
            Vector3 s7P2 = altarTablePos + altarRight * 1.30f - altarFwd * 0.82f + Vector3.up * 1.14f;
            Vector3 s7Look = altarTablePos - altarFwd * 0.72f + Vector3.up * 0.86f;
            bool s7DraftTriggered = false;

            yield return ctx.RunDialogueShot("S07_Morning_SienDoanTaa", 7.8f, c03AncCues, (u, dt) =>
            {
                // Subtle Resident Evil psychological horror beat: unexplained cold draft flickers altar light as Bopha senses a presence!
                float foreshadow = ctx.Config.horrorForeshadowing;
                float draft = (u > 0.68f && foreshadow > 0.05f) ? Mathf.Sin(((u - 0.68f) / 0.32f) * Mathf.PI) * foreshadow : 0f;
                if (!s7DraftTriggered && u > 0.70f && foreshadow > 0.05f)
                {
                    s7DraftTriggered = true;
                    ctx.Audio.PlayWhisper(0.16f * foreshadow);
                }
                if (indoorKey)
                    indoorKey.intensity = 0.98f - draft * 0.28f + Mathf.Sin(Time.time * 23f) * 0.08f * draft;
                if (cast.Bride)
                    cast.Bride.emotion = draft > 0.25f ? KhmerEmotion.Uneasy : KhmerEmotion.Reverent;
                cam.SetGrade(horrorBlend: draft * 0.26f, warmthShift: Mathf.Lerp(0.14f, -0.10f, draft), exposure: Mathf.Lerp(1.04f, 0.95f, draft));

                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s7P0, s7P1, s7P2, e);
                cam.SetLensTrack(Mathf.Lerp(40f, 46f, e), eye, s7Look, focusRange: 2.2f, bokehStrength: 0.36f);
                cam.SetCinemaPose(eye, s7Look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f, dutchDeg: draft * -0.8f);
            }, captureAtU: 0.46f, fadeInDur: 0.22f, fadeOutDur: 0.22f);

            foreach (var inc in heldIncense) if (inc) inc.SetActive(false);
            if (ancestralSetGo) ancestralSetGo.SetActive(false);
            cam.SetGrade(horrorBlend: 0f, warmthShift: 0.14f, exposure: 1.05f);

            // =====================================================================
            // EVENT 4 — ពិធីសូត្រមន្ត (4 SAFFRON BUDDHIST MONKS CHANTING & SPRINKLING HOLY WATER — PHOTO 2!)
            // ព្រះសង្ឃសូត្រធម៌ប្រសិទ្ធពរជ័យ និងប្រោះទឹកមន្តលើគូស្វាមីភរិយា ដើម្បីលើករាសី និងនាំមកនូវសិរីសួស្តី។
            // =====================================================================
            Vector3 monkDaisPos = new(1.20f, 23.70f, 21.35f);
            Quaternion monkRot = Quaternion.Euler(0f, -126f, 0f); // Facing WSW into wide-open wooden hall!
            Vector3 monkFwd = monkRot * Vector3.forward;
            Vector3 monkRight = monkRot * Vector3.right;
            GameObject monkSetGo = null;
            GameObject monkWhiskGo = null;
            GameObject holyWaterFx = null;
            Vector3 coupleKneelMid = monkDaisPos + monkFwd * 1.62f;

            yield return ctx.BlackBeat(0.22f, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                cast.HideAllCoreGuests();
                cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.MonkAndAncestor_WhiteTurquoise);
                cast.EnsureBuddhistMonksSpawned(4);

                ctx.Light.ApplyLateMorning();
                ctx.Audio.PlayMonkChanting(0.38f);
                ctx.Audio.PlaySacredBellChime(0.36f);
                ctx.SetBanner(
                    HeaderMorningKhmer,
                    "ពិធីសូត្រមន្ត",
                    "ព្រះសង្ឃសូត្រធម៌ប្រសិទ្ធពរជ័យ និងប្រោះទឹកមន្តលើគូស្វាមីភរិយា ដើម្បីលើករាសី និងនាំមកនូវសិរីសួស្តី។");

                indoorKeyGo.SetActive(true);
                indoorKey.intensity = 1.20f;
                indoorKeyGo.transform.position = monkDaisPos + monkFwd * 1.15f + Vector3.up * 2.15f;

                monkSetGo = props.CreateMonkBlessingDaisSet(monkDaisPos, monkRot);

                for (int m = 0; m < cast.Monks.Count && m < 4; m++)
                {
                    var monk = cast.Monks[m];
                    if (!monk) continue;
                    monk.gameObject.SetActive(true);
                    monk.enableFootIK = false;
                    monk.mode = KhmerAnimMode.MonkSeatedChant;
                    monk.emotion = KhmerEmotion.Reverent;
                    float mx = -1.20f + m * 0.80f;
                    Vector3 mp = monkDaisPos + monkRot * new Vector3(mx, 0.16f, -0.55f);
                    monk.lookWorldPos = coupleKneelMid + Vector3.up * 0.78f;
                    monk.transform.SetPositionAndRotation(mp, monkRot);
                }

                Quaternion faceMonks = Quaternion.LookRotation(-monkFwd);
                // Photo 2 exact seating: Bride foreground-left (closer to camera on +monkRight), Groom beside her!
                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.KneelSampeah;
                    cast.Bride.emotion = KhmerEmotion.Reverent;
                    cast.Bride.lookWorldPos = monkDaisPos + Vector3.up * 0.85f;
                    cast.Bride.transform.SetPositionAndRotation(coupleKneelMid + monkRight * 0.42f, faceMonks);
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.KneelSampeah;
                    cast.Groom.emotion = KhmerEmotion.Reverent;
                    cast.Groom.lookWorldPos = monkDaisPos + Vector3.up * 0.85f;
                    cast.Groom.transform.SetPositionAndRotation(coupleKneelMid - monkRight * 0.42f, faceMonks);
                }
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.KneelSampeah;
                    cast.Mother.emotion = KhmerEmotion.Reverent;
                    cast.Mother.transform.SetPositionAndRotation(coupleKneelMid + monkFwd * 1.15f + monkRight * 0.55f, faceMonks);
                }
                if (achar)
                {
                    achar.gameObject.SetActive(true);
                    achar.mode = KhmerAnimMode.KneelSampeah;
                    achar.emotion = KhmerEmotion.Reverent;
                    achar.transform.SetPositionAndRotation(coupleKneelMid + monkFwd * 1.15f - monkRight * 0.65f, faceMonks);
                }
            });

            // S08 — Photo-2 Diagonal Master Composition: Couple in White/Turquoise kneeling before 4 Golden Boxes & 4 Saffron Monks!
            var c04ChantCues = new[]
            {
                new CinematicCue(0.06f, DialogueSpeaker.Guest, "Head Monk", "May all blessings of the Triple Gem bring longevity, harmony, radiant fortune, and peace to this husband and wife.", "C04_Monk_01"),
            };
            Vector3 s8P0 = monkDaisPos + monkRight * 2.25f + monkFwd * 1.95f + Vector3.up * 1.18f;
            Vector3 s8P1 = monkDaisPos + monkRight * 2.05f + monkFwd * 1.68f + Vector3.up * 1.20f;
            Vector3 s8P2 = monkDaisPos + monkRight * 1.85f + monkFwd * 1.42f + Vector3.up * 1.18f;
            Vector3 s8Look = monkDaisPos + monkFwd * 0.55f + Vector3.up * 0.72f;
            yield return ctx.RunDialogueShot("S08_Morning_SotrMun_Chant", 6.8f, c04ChantCues, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s8P0, s8P1, s8P2, e);
                cam.SetLensTrack(Mathf.Lerp(36f, 40f, e), eye, s8Look, focusRange: 3.2f, bokehStrength: 0.28f);
                cam.SetCinemaPose(eye, s8Look, Time.time, swayAmp: 0.0035f, rollAmp: 0.07f);
            }, captureAtU: 0.50f, fadeInDur: 0.22f);

            // S09 — Head Monk Sprinkling Sacred Holy Water (ប្រោះទឹកមន្ត) over Bowing Bopha & Vanna!
            if (cast.Monks.Count > 0 && cast.Monks[0])
            {
                cast.Monks[0].mode = KhmerAnimMode.MonkSprinkleHolyWater;
                monkWhiskGo = props.AttachMonkHolyWaterWhisk(cast.Monks[0].transform);
                holyWaterFx = props.CreateHolyWaterSprinkleParticles(cast.Monks[0].transform, coupleKneelMid);
            }
            ctx.Audio.PlayHolyWaterSprinkle(0.42f);
            var c04WaterCues = new[]
            {
                new CinematicCue(0.08f, DialogueSpeaker.Guest, "Head Monk", "May this sacred water wash away every shadow and shield your home with auspicious light.", "C04_Monk_02"),
            };
            Vector3 s9P0 = monkDaisPos + monkRight * 1.52f + monkFwd * 1.22f + Vector3.up * 1.12f;
            Vector3 s9P1 = monkDaisPos + monkRight * 1.38f + monkFwd * 1.08f + Vector3.up * 1.14f;
            Vector3 s9Look = monkDaisPos + monkFwd * 0.42f - monkRight * 0.35f + Vector3.up * 0.80f;
            bool secondSplash = false;
            yield return ctx.RunDialogueShot("S09_Morning_SotrMun_HolyWater", 5.8f, c04WaterCues, (u, dt) =>
            {
                if (!secondSplash && u > 0.52f)
                {
                    secondSplash = true;
                    ctx.Audio.PlayHolyWaterSprinkle(0.38f);
                }
                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 eye = Vector3.Lerp(s9P0, s9P1, e);
                cam.SetLensTrack(Mathf.Lerp(46f, 52f, e), eye, s9Look, focusRange: 2.4f, bokehStrength: 0.34f);
                cam.SetCinemaPose(eye, s9Look, Time.time, swayAmp: 0.0035f, rollAmp: 0.07f);
            }, captureAtU: 0.52f, fadeOutDur: 0.22f);

            if (monkWhiskGo) monkWhiskGo.SetActive(false);
            if (holyWaterFx) holyWaterFx.SetActive(false);
            if (monkSetGo) monkSetGo.SetActive(false);
            cast.HideBuddhistMonks();
            indoorKeyGo.SetActive(false);

            // =====================================================================
            // EVENT 5 — ពិធីកាត់សក់បង្កក់សិរី (HAIR-CUTTING BLESSING ON FLORAL STAGE — PHOTOS 1 & 5!)
            // ជាការកាត់សក់ជានិមិត្តរូប ដើម្បីជម្រះភាពសៅហ្មងចាស់ៗ និងចាប់ផ្តើមជីវិតថ្មីដ៏ស្រស់បំព្រង។
            // =====================================================================
            Vector3 stageCenter = new(13.20f, 21.24f, 2.15f);
            GameObject gaatSahTableSet = null;
            var gaatSahTools = new List<GameObject>(4);

            yield return ctx.BlackBeat(0.22f, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                cast.HideAllCoreGuests();
                cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.HairCutting_PeachGold);

                ctx.Light.ApplyLateMorning();
                ctx.Audio.PlayPhlengKar(0.34f);
                ctx.Audio.PlayCrowdAmbience(0.18f);
                ctx.SetBanner(
                    HeaderMorningKhmer,
                    "ពិធីកាត់សក់បង្កក់សិរី",
                    "ជាការកាត់សក់ជានិមិត្តរូប ដើម្បីជម្រះភាពសៅហ្មងចាស់ៗ និងចាប់ផ្តើមជីវិតថ្មីដ៏ស្រស់បំព្រង។");

                gaatSahTableSet = props.CreateHairCuttingGoldenTableSet(stageCenter);

                Vector3 groomChairPos = new(12.62f, 21.30f, 2.02f);
                Vector3 brideChairPos = new(13.78f, 21.38f, 2.02f);
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.SeatedChairCalm;
                    cast.Groom.emotion = KhmerEmotion.Reverent;
                    cast.Groom.transform.SetPositionAndRotation(groomChairPos, Quaternion.Euler(0f, 180f, 0f));
                }
                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.SeatedChairCalm;
                    cast.Bride.emotion = KhmerEmotion.Reverent;
                    cast.Bride.transform.SetPositionAndRotation(brideChairPos, Quaternion.Euler(0f, 180f, 0f));
                }
                if (cast.Mother)
                {
                    // Photo 1: Mother in emerald silk standing behind/beside Bride snipping symbolically with golden scissors & comb!
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.GaatSahCut;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    cast.Mother.lookWorldPos = brideChairPos + Vector3.up * 1.24f;
                    cast.Mother.transform.SetPositionAndRotation(new Vector3(14.32f, 21.24f, 1.94f), Quaternion.Euler(0f, -76f, 0f));
                    gaatSahTools.AddRange(props.AttachGaatSahTools(cast.Mother.transform));
                }
                if (elderUncle)
                {
                    // Photo 1: Suit-clad Elder Uncle standing behind/beside Groom snipping symbolically!
                    elderUncle.gameObject.SetActive(true);
                    elderUncle.mode = KhmerAnimMode.GaatSahCut;
                    elderUncle.emotion = KhmerEmotion.Joyful;
                    elderUncle.lookWorldPos = groomChairPos + Vector3.up * 1.28f;
                    elderUncle.transform.SetPositionAndRotation(new Vector3(12.06f, 21.24f, 1.94f), Quaternion.Euler(0f, 76f, 0f));
                    gaatSahTools.AddRange(props.AttachGaatSahTools(elderUncle.transform));
                }

                int seatIdx = 0;
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    var g = cast.CoreGuests[i];
                    if (!g || g == elderUncle) continue;
                    if (g == achar)
                    {
                        g.gameObject.SetActive(true);
                        g.mode = KhmerAnimMode.StandingConverse;
                        g.emotion = KhmerEmotion.Joyful;
                        g.transform.SetPositionAndRotation(new Vector3(10.65f, 21.24f, 1.40f), Quaternion.Euler(0f, 138f, 0f));
                        g.lookWorldPos = stageCenter + Vector3.up * 1.1f;
                        continue;
                    }
                    if (seatIdx < SixAttendantStageChairs.Length)
                    {
                        var (cPos, cRotY) = SixAttendantStageChairs[seatIdx++];
                        g.gameObject.SetActive(true);
                        g.mode = KhmerAnimMode.SeatedChairCalm;
                        g.emotion = KhmerEmotion.Joyful;
                        g.transform.SetPositionAndRotation(cPos, Quaternion.Euler(0f, cRotY, 0f));
                    }
                }
            });

            // S10 — Photo-5 Wide Front Dolly across Carved Golden Table, Twin Bai Sei, and Hair-Cutting Stage
            var c05WideCues = new[]
            {
                new CinematicCue(0.06f, DialogueSpeaker.Guest, "Achar Om Seng", "With golden scissors and comb, we trim away every past sorrow so the bride and groom begin a bright, pure new life!", "C05_Achar_01"),
            };
            Vector3 s10P0 = new(14.35f, 22.50f, -1.95f);
            Vector3 s10P1 = new(13.20f, 22.58f, -2.18f);
            Vector3 s10P2 = new(12.05f, 22.52f, -1.95f);
            Vector3 s10Look = stageCenter + new Vector3(0f, 0.94f, -0.22f);
            yield return ctx.RunDialogueShot("S10_Morning_GaatSah_Stage", 6.2f, c05WideCues, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s10P0, s10P1, s10P2, e);
                cam.SetLensTrack(Mathf.Lerp(40f, 44f, e), eye, s10Look, focusRange: 3.6f, bokehStrength: 0.28f);
                cam.SetCinemaPose(eye, s10Look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
            }, captureAtU: 0.50f, fadeInDur: 0.22f);

            // S11 — Photo-1 Intimate Portrait Two-Shot: Mother & Suit Uncle Sharing Warm Blessing with Smiling Couple!
            var c05CloseCues = new[]
            {
                new CinematicCue(0.06f, DialogueSpeaker.Guest,  "Elder Uncle", "Snip, snip! May wealth, sweet words, and grandchildren fill this house!", "C05_Uncle_02"),
                new CinematicCue(0.54f, DialogueSpeaker.Mother, "Mother",      "May my daughter and son-in-law grow old together in happiness forever.", "C05_Mother_03"),
            };
            Vector3 s11P0 = new(13.65f, 22.46f, -0.35f);
            Vector3 s11P1 = new(13.20f, 22.48f, -0.42f);
            Vector3 s11P2 = new(12.75f, 22.46f, -0.35f);
            Vector3 s11Look = new(13.20f, 22.36f, 1.98f);
            bool snipPlayed = false;
            yield return ctx.RunDialogueShot("S11_Morning_GaatSah_Blessing", 7.2f, c05CloseCues, (u, dt) =>
            {
                if (!snipPlayed && u > 0.14f)
                {
                    snipPlayed = true;
                    ctx.Audio.PlayScissorsSnip(0.48f);
                }
                if (u > 0.50f)
                {
                    if (cast.Bride) cast.Bride.emotion = KhmerEmotion.Joyful;
                    if (cast.Groom) cast.Groom.emotion = KhmerEmotion.Joyful;
                }
                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s11P0, s11P1, s11P2, e);
                cam.SetLensTrack(Mathf.Lerp(58f, 64f, e), eye, s11Look, focusRange: 2.0f, bokehStrength: 0.42f);
                cam.SetCinemaPose(eye, s11Look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            }, captureAtU: 0.48f, fadeOutDur: 0.30f);

            foreach (var tool in gaatSahTools) if (tool) tool.SetActive(false);
            if (gaatSahTableSet) gaatSahTableSet.SetActive(false);
        }
    }
}
