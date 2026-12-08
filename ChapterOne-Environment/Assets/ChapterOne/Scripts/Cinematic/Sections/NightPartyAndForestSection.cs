using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// ACT VI — EVENING PARTY, SUPERNATURAL TRANCE ESCAPE &amp; FOREST CLUE DISCOVERY (RESIDENT EVIL CINEMA EDITION):
    /// 1. Shots 33A &amp; 33B: Mother &amp; Auntie Sreymom chat warmly across 2 dynamic angles with spinning Romvong dancers behind.
    /// 2. Shot 34: Festive guest calls them over; both laugh and walk into the Romvong dance circle.
    /// 3. Shots 35A / 35B / 35C: Joyous evening Romvong dancing -> stilt-house porch light flickers coldly &amp; double doors
    ///    swing open on their own with a chilling AAA rack-focus pull.
    /// 4. Shot 36: Auntie Sreymom freezes, points at the house, and shouts to Mother ("What is wrong with Bopha?!").
    /// 5. Shot 37A (NEW RE Horror Close-Up): Tight telephoto lens on the upper stilt-house stairs — Bopha (changed out of
    ///    heavy Chada crown/coat into evening silk, HeroNecklace glinting) steps out in unblinking supernatural trance
    ///    (TranceWalkAndBolt) as Vanna bursts out behind her lunging desperately (PanickedChaseReach).
    /// 6. Shot 37B: Whip-pan tracking both bolting down the wooden stairs onto the dark soil -> visceral camera impulse
    ///    onto Mother screaming in terror while wedding guests recoil in ShockedGasp.
    /// 7. Shot 38: Low Resident Evil shoulder-mounted sprint chase behind Mother racing across the yard at full speed.
    /// 8. Shot 39: Hitchcock Vertigo Dolly-Zoom as Mother reaches the house corner watching Bopha &amp; Vanna vanish into the dark jungle.
    /// 9. Shots 40A / 40B / 40C: Volumetric flashlight search in the deep midnight forest -> Lead Villager kneels in the mud
    ///    discovering Bopha's fallen golden jasmine hair ornament &amp; torn silk ribbon -> Mother rushes &amp; collapses to her knees
    ///    reaching for her daughter's ornament as the camera cranes into the haunted misty canopy -> "THAT NIGHT".
    /// </summary>
    public sealed class NightPartyAndForestSection
    {
        // Evening Romvong dance floor & party chat placed right in front of the Evening Bass Stacks (13.20, 20.88, 1.85)
        // where the daytime Gaat Sah stage, Pinpeat music place, and all 45 front-of-stage chairs were removed!
        static readonly Vector3 DanceCenter     = new(12.60f, 20.90f, -2.60f);
        static readonly Vector3 MotherChatSpot  = new( 7.85f, 20.90f, -5.40f);
        static readonly Vector3 FriendChatSpot  = new( 8.68f, 20.90f, -5.75f);
        static readonly Vector3 MotherDanceSpot = new(10.55f, 20.90f, -2.10f);
        static readonly Vector3 FriendDanceSpot = new(11.35f, 20.90f, -1.35f);

        static readonly Vector3[] MotherSprintToHousePath =
        {
            new( 10.55f, 20.90f, -2.10f),
            new(  5.60f, 20.90f,  2.80f),
            new(  0.60f, 20.90f,  8.20f),
            new( -4.80f, 20.90f, 13.20f),
            new(-10.35f, 20.90f, 18.00f),
        };

        static readonly Vector3[] YardToForestSprintPath =
        {
            new( -0.35f, 20.90f,  8.85f), // Foot of wooden house stairs on the soil
            new( -5.20f, 20.90f, 11.40f), // Racing past front yard corner
            new(-11.80f, 20.90f, 17.50f), // Passing west side of stilt house
            new(-19.50f, 20.90f, 24.00f), // Heading straight toward dark tree line
            new(-29.00f, 20.90f, 31.50f), // Crossing forest edge
            new(-42.00f, 20.90f, 41.00f), // Vanishing deep into dark woods
        };

        // Verified trunk-free deep Cambodian jungle clearing surrounded by towering 100m jungle trees
        static readonly Vector3 MiddleForestCenter = new(-104.0f, 20.88f, 62.0f);

        struct ForestSearcher
        {
            public KhmerHumanAnimator Anim;
            public DynamicFlashlightBeam Beam;
            public Vector3 StartPos;
            public Vector3 EndPos;
            public float Speed;
        }

        public IEnumerator Play(WeddingCinematicContext ctx, bool startAtHorrorAlertOnly = false)
        {
            var cast = ctx.Cast;
            var props = ctx.Props;
            var cam = ctx.Cam;

            var sectionLights = new List<Light>(8);
            var sectionProps  = new List<GameObject>(18);
            var dancers       = new List<KhmerHumanAnimator>(8);
            KhmerHumanAnimator motherFriend = null;
            Light housePorchLight = null;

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
                sectionLights.Add(lt);
                return lt;
            }

            HingedOpening[] entranceDoors = FindHouseEntranceDoors();
            var stairHits = new RaycastHit[16];
            float SampleStairTopY(float x, float z, float splineY)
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
                    if (hy >= splineY - 0.18f && hy <= splineY + 0.58f && hy > bestY)
                        bestY = hy;
                }
                return bestY > -900f ? Mathf.Max(bestY + 0.015f, splineY + 0.03f) : (splineY + 0.06f);
            }

            // =====================================================================
            // STAGE EVENING PARTY & DANCE FLOOR IN PURE BLACK
            // =====================================================================
            yield return ctx.BlackBeat(0.35f, () =>
            {
                ctx.HideBanner();
                ctx.ClearSubtitle();
                ctx.Light.ApplyEveningReception();
                // Full booming Cambodian Romvong bass & lively reception crowd from frame 0 (never muted!)
                ctx.Audio.PlayKhmerDiscoEvening(0.76f, instantHit: false, lowPassHz: 22000f);
                ctx.Audio.PlayCrowdAmbience(0.28f);

                // Upstairs, Bopha & Vanna have now changed out of their heavy morning Chada crown & royal coat!
                cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.AfternoonRoyal_BurgundyGold);
                cast.SetCoupleNightEscapeAttire(true);
                cast.SetHeroNecklaceVisible(true);

                Color warmGold = new(1.0f, 0.78f, 0.44f);
                Color housePorchWarm = new(1.0f, 0.74f, 0.40f);
                SpawnLight("PartyChatKey",    new Vector3( 8.25f, 23.65f, -5.55f), 1.45f, 9.5f, warmGold);
                SpawnLight("DanceFloorKeyL",  new Vector3(10.80f, 24.20f, -2.50f), 1.65f, 12.5f, warmGold);
                SpawnLight("DanceFloorKeyR",  new Vector3(14.40f, 24.20f, -2.50f), 1.65f, 12.5f, warmGold);
                housePorchLight = SpawnLight("HousePorchGlow", new Vector3(0.95f, 25.45f, 13.55f), 1.45f, 12.0f, housePorchWarm);
                SpawnLight("HouseYardPath",   new Vector3(-1.50f, 23.60f, 9.50f), 1.10f, 11.5f, warmGold);

                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                cast.CleanupProcessionOnlyCast();

                if (cast.Bride) cast.Bride.gameObject.SetActive(false);
                if (cast.Groom) cast.Groom.gameObject.SetActive(false);

                foreach (var d in entranceDoors)
                    if (d && d.isOpen) d.Close();

                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.enableFootIK = true;
                    cast.Mother.dignifiedGait = true;
                    cast.Mother.mode = KhmerAnimMode.StandingConverse;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    Vector3 toF = FriendChatSpot - MotherChatSpot; toF.y = 0f;
                    cast.Mother.transform.SetPositionAndRotation(MotherChatSpot, Quaternion.LookRotation(toF.normalized));
                    cast.Mother.lookWorldPos = FriendChatSpot + Vector3.up * 1.48f;
                }

                motherFriend = cast.SpawnProcessionOnlyActor(
                    male: false, KhmerCharacterStyle.GuestFemale5_PurpleElderAunt,
                    "Auntie Sreymom - Mother's Friend", phase: 0.42f, castShadows: true, uniqueVariantId: 31);
                if (motherFriend)
                {
                    motherFriend.dialogueRole = DialogueSpeaker.Guest;
                    motherFriend.dialogueName = "Auntie Sreymom";
                    motherFriend.enableFootIK = true;
                    motherFriend.dignifiedGait = true;
                    motherFriend.mode = KhmerAnimMode.StandingConverse;
                    motherFriend.emotion = KhmerEmotion.Joyful;
                    Vector3 toM = MotherChatSpot - FriendChatSpot; toM.y = 0f;
                    motherFriend.transform.SetPositionAndRotation(FriendChatSpot, Quaternion.LookRotation(toM.normalized));
                    motherFriend.lookWorldPos = MotherChatSpot + Vector3.up * 1.48f;
                }

                int placed = 0;
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    var g = cast.CoreGuests[i];
                    if (!g) continue;
                    if (placed < 8)
                    {
                        float ang = (placed / 8f) * Mathf.PI * 2f + 0.35f;
                        float rad = 2.25f + (placed % 2) * 0.32f;
                        Vector3 gp = DanceCenter + new Vector3(Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad);
                        gp.y = CinematicCameraRig.GroundHeightAt(gp.x, gp.z, SiteLayout.HillElevation) + 0.01f;
                        Vector3 toCtr = DanceCenter - gp; toCtr.y = 0f;
                        g.gameObject.SetActive(true);
                        g.enableFootIK = false;
                        g.mode = (placed % 2 == 0) ? KhmerAnimMode.RomvongDance : KhmerAnimMode.HappyPartyDance;
                        g.emotion = KhmerEmotion.Joyful;
                        g.transform.SetPositionAndRotation(gp, Quaternion.LookRotation(toCtr.normalized));
                        dancers.Add(g);
                        // The cue uses the male guest voice; dancer 1 is the male cast slot.
                        if (placed == 1)
                        {
                            g.dialogueRole = DialogueSpeaker.Guest;
                            g.dialogueName = "Dancing Guest";
                        }
                        placed++;
                    }
                    else
                    {
                        g.gameObject.SetActive(false);
                    }
                }
            });

            Vector3 houseFrontLook = new(0.85f, 23.85f, 13.40f);

            void UpdateDancingCircle(float dt, bool orbitSlowly, bool includeMotherAndFriend)
            {
                float spinRate = orbitSlowly ? 0.22f : 0f;
                for (int i = 0; i < dancers.Count; i++)
                {
                    var g = dancers[i];
                    if (!g || !g.gameObject.activeSelf) continue;
                    if (spinRate > 0f && (g.mode == KhmerAnimMode.RomvongDance || g.mode == KhmerAnimMode.HappyPartyDance))
                    {
                        Vector3 rel = g.transform.position - DanceCenter;
                        rel.y = 0f;
                        float r = Mathf.Max(1.95f, rel.magnitude);
                        float ang = Mathf.Atan2(rel.z, rel.x) + spinRate * dt;
                        Vector3 np = DanceCenter + new Vector3(Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r);
                        np.y = CinematicCameraRig.GroundHeightAt(np.x, np.z, SiteLayout.HillElevation) + 0.01f;
                        Vector3 tangent = new Vector3(-Mathf.Sin(ang), 0f, Mathf.Cos(ang));
                        Vector3 inward = (DanceCenter - np); inward.y = 0f;
                        Vector3 faceDir = (tangent * 0.55f + inward.normalized * 0.85f).normalized;
                        g.transform.SetPositionAndRotation(np, Quaternion.LookRotation(faceDir));
                    }
                }
                if (includeMotherAndFriend)
                {
                    if (cast.Mother)
                    {
                        cast.Mother.mode = KhmerAnimMode.RomvongDance;
                        cast.Mother.emotion = KhmerEmotion.Joyful;
                    }
                    if (motherFriend)
                    {
                        motherFriend.mode = KhmerAnimMode.RomvongDance;
                        motherFriend.emotion = KhmerEmotion.Joyful;
                    }
                }
            }

            if (!startAtHorrorAlertOnly)
            {
                // =====================================================================
                // SHOT 33A — AUNTIE SREYMOM PRAISES BOPHA; MOTHER REPLIES PROUDLY [16.8s]
                // Clips: S33_Friend_01 (6.94s), S33_Mother_02 (8.55s)
                // =====================================================================
                var s33ACues = new[]
                {
                    new CinematicCue(0.04f, DialogueSpeaker.Guest,  "Auntie Sreymom", "What a grand wedding, Sister! Every elder in the village said Bopha looked just like an Apsara today.", "S33_Friend_01"),
                    new CinematicCue(0.47f, DialogueSpeaker.Mother, "Mother",         "My heart feels so full, Sreymom... Vanna is such a kind, respectful boy. Seeing them smile together makes every tired hour worth it.", "S33_Mother_02"),
                };
                // Framed looking NE past Mother & Auntie Sreymom toward the spinning Romvong circle & Bass Towers in warm bokeh!
                Vector3 s33AP0 = new(6.85f, 22.42f, -7.45f);
                Vector3 s33AP1 = new(6.55f, 22.42f, -7.15f);
                Vector3 s33AP2 = new(6.28f, 22.42f, -6.85f);
                Vector3 s33ALook = new(8.30f, 22.28f, -5.50f);

                yield return ctx.RunDialogueShot("S33A_Party_MotherTalksFriend", 16.8f, s33ACues, (u, dt) =>
                {
                    UpdateDancingCircle(dt, orbitSlowly: true, includeMotherAndFriend: false);
                    float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                    Vector3 eye = CinematicCameraRig.EvaluateBezier(s33AP0, s33AP1, s33AP2, e);
                    cam.SetLensTrack(Mathf.Lerp(41f, 46f, e), eye, s33ALook, focusRange: 2.5f, bokehStrength: 0.36f);
                    cam.SetCinemaPose(eye, s33ALook, Time.time, swayAmp: 0.003f, rollAmp: 0.07f);
                }, captureAtU: 0.48f, fadeInDur: 0.50f, fadeOutDur: 0f);

                // =====================================================================
                // SHOT 33B — REVERSE ANGLE PLANTING THE UPSTAIRS STILT HOUSE BEHIND THEM [5.8s]
                // Clip: S33_Friend_03 (4.86s)
                // =====================================================================
                var s33BCues = new[]
                {
                    new CinematicCue(0.07f, DialogueSpeaker.Guest, "Auntie Sreymom", "Truly a blessed match! They're upstairs changing clothes right now, aren't they?", "S33_Friend_03"),
                };
                Vector3 s33BP0 = new(10.05f, 22.40f, -6.75f);
                Vector3 s33BP1 = new( 9.85f, 22.41f, -6.58f);
                Vector3 s33BP2 = new( 9.65f, 22.42f, -6.42f);

                yield return ctx.RunDialogueShot("S33B_Party_UpstairsChangingMention", 5.8f, s33BCues, (u, dt) =>
                {
                    UpdateDancingCircle(dt, orbitSlowly: true, includeMotherAndFriend: false);
                    float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                    Vector3 eye = CinematicCameraRig.EvaluateBezier(s33BP0, s33BP1, s33BP2, e);
                    Vector3 look = MotherChatSpot + new Vector3(0.25f, 1.40f, -0.10f);
                    cam.SetLensTrack(Mathf.Lerp(42f, 46f, e), eye, look, focusRange: 2.4f, bokehStrength: 0.38f);
                    cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
                }, captureAtU: 0.50f);

                // =====================================================================
                // SHOT 34 — DANCING GUESTS CALL BOTH MOTHER & SREYMOM -> WALK TO BASS DANCE FLOOR [16.2s]
                // Clips: S34_Guest_01 (6.68s), S34_Friend_02 (4.63s), S34_Mother_03 (3.46s)
                // =====================================================================
                var s34Cues = new[]
                {
                    new CinematicCue(0.03f, DialogueSpeaker.Guest,  "Dancing Guest",  "Auntie! Auntie Sreymom! Don't just stand over there—come dance Romvong with us!", "S34_Guest_01"),
                    new CinematicCue(0.46f, DialogueSpeaker.Guest,  "Auntie Sreymom", "Haha! Hear them calling us, Sister? Come on—let's dance!", "S34_Friend_02"),
                    new CinematicCue(0.76f, DialogueSpeaker.Mother, "Mother",         "Alright, alright, we're coming! Save a spot for us!", "S34_Mother_03"),
                };
                Vector3 s34P0 = new(6.80f, 22.80f, -8.35f);
                Vector3 s34P1 = new(7.95f, 22.76f, -7.25f);
                Vector3 s34P2 = new(9.15f, 22.72f, -6.10f);

                yield return ctx.RunDialogueShot("S34_Party_GuestsCallWalk", 16.2f, s34Cues, (u, dt) =>
                {
                    for (int k = 0; k < 2 && k < dancers.Count; k++)
                    {
                        if (!dancers[k]) continue;
                        if (u < 0.45f)
                        {
                            dancers[k].mode = k == 1 ? KhmerAnimMode.StandingConverse : KhmerAnimMode.ClapCheer;
                            Vector3 toM = MotherChatSpot - dancers[k].transform.position; toM.y = 0f;
                            dancers[k].transform.rotation = Quaternion.Slerp(dancers[k].transform.rotation, Quaternion.LookRotation(toM.normalized), dt * 6f);
                            dancers[k].lookWorldPos = MotherChatSpot + Vector3.up * 1.48f;
                        }
                        else
                        {
                            dancers[k].mode = KhmerAnimMode.RomvongDance;
                            dancers[k].lookWorldPos = null;
                        }
                    }
                    UpdateDancingCircle(dt, orbitSlowly: u >= 0.45f, includeMotherAndFriend: false);

                    if (u < 0.56f)
                    {
                        if (cast.Mother) cast.Mother.lookWorldPos = DanceCenter + Vector3.up * 1.42f;
                        if (motherFriend) motherFriend.lookWorldPos = DanceCenter + Vector3.up * 1.42f;
                    }
                    else
                    {
                        float wU = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.56f) / 0.40f));
                        Vector3 mp = Vector3.Lerp(MotherChatSpot, MotherDanceSpot, wU);
                        Vector3 fp = Vector3.Lerp(FriendChatSpot, FriendDanceSpot, wU);
                        mp.y = CinematicCameraRig.GroundHeightAt(mp.x, mp.z, SiteLayout.HillElevation) + 0.01f;
                        fp.y = CinematicCameraRig.GroundHeightAt(fp.x, fp.z, SiteLayout.HillElevation) + 0.01f;
                        if (cast.Mother)
                        {
                            cast.Mother.mode = wU < 0.96f ? KhmerAnimMode.WalkNatural : KhmerAnimMode.RomvongDance;
                            Vector3 dir = wU < 0.96f ? (MotherDanceSpot - MotherChatSpot) : (DanceCenter - mp); dir.y = 0f;
                            cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(dir.normalized));
                            cast.Mother.lookWorldPos = DanceCenter + Vector3.up * 1.42f;
                        }
                        if (motherFriend)
                        {
                            motherFriend.mode = wU < 0.96f ? KhmerAnimMode.WalkNatural : KhmerAnimMode.RomvongDance;
                            Vector3 dir = wU < 0.96f ? (FriendDanceSpot - FriendChatSpot) : (DanceCenter - fp); dir.y = 0f;
                            motherFriend.transform.SetPositionAndRotation(fp, Quaternion.LookRotation(dir.normalized));
                            motherFriend.lookWorldPos = DanceCenter + Vector3.up * 1.42f;
                        }
                    }

                    float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                    Vector3 eye = CinematicCameraRig.EvaluateBezier(s34P0, s34P1, s34P2, e);
                    Vector3 look = Vector3.Lerp(new Vector3(9.8f, 22.25f, -4.2f), DanceCenter + new Vector3(0.2f, 1.34f, 0.8f), e);
                    cam.SetLensTrack(Mathf.Lerp(31f, 34f, e), eye, look, focusRange: 6.0f, bokehStrength: 0.16f);
                    cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
                });

                // =====================================================================
                // SHOTS 35A / 35B / 35C — JOYOUS ROMVONG IN FRONT OF BASS -> DOORWAY DREAD!
                // =====================================================================
                ctx.Audio.PlayKhmerDiscoEvening(0.78f, instantHit: false, lowPassHz: 22000f);
                if (cast.Mother) { cast.Mother.mode = KhmerAnimMode.RomvongDance; cast.Mother.lookWorldPos = DanceCenter + Vector3.up * 1.38f; }
                if (motherFriend) { motherFriend.mode = KhmerAnimMode.RomvongDance; motherFriend.lookWorldPos = DanceCenter + Vector3.up * 1.38f; }

                // 35A (5.4s): Orbit from South-West to South-East showcasing the 10 dancers & Towering Bass Stacks behind them!
                yield return ctx.RunShot("S35A_Party_DanceCircleOrbit", 5.4f, (u, dt) =>
                {
                    UpdateDancingCircle(dt, orbitSlowly: true, includeMotherAndFriend: true);
                    float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                    Vector3 eye = CinematicCameraRig.EvaluateOrbit(DanceCenter, 5.15f, 4.80f, 232f, 302f, 1.96f, 1.84f, e);
                    Vector3 look = DanceCenter + new Vector3(0.15f, 1.34f, 0.65f);
                    cam.SetLensTrack(31f, eye, look, focusRange: 7.0f, bokehStrength: 0.16f);
                    cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.005f, rollAmp: 0.10f);
                });

                // 35B (4.6s): Warm medium close-up on Mother & Auntie Sreymom dancing side by side
                Vector3 m35P0 = new(13.15f, 22.45f, -3.55f);
                Vector3 m35P1 = new(12.75f, 22.42f, -3.75f);
                Vector3 m35P2 = new(12.25f, 22.40f, -3.85f);
                yield return ctx.RunShot("S35B_Party_MotherFriendDance", 4.6f, (u, dt) =>
                {
                    UpdateDancingCircle(dt, orbitSlowly: true, includeMotherAndFriend: true);
                    if (cast.Mother && motherFriend)
                    {
                        cast.Mother.lookWorldPos = motherFriend.transform.position + Vector3.up * 1.48f;
                        motherFriend.lookWorldPos = cast.Mother.transform.position + Vector3.up * 1.48f;
                    }
                    float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                    Vector3 eye = CinematicCameraRig.EvaluateBezier(m35P0, m35P1, m35P2, e);
                    Vector3 look = 0.5f * (MotherDanceSpot + FriendDanceSpot) + Vector3.up * 1.42f;
                    cam.SetLensTrack(Mathf.Lerp(44f, 49f, e), eye, look, focusRange: 2.8f, bokehStrength: 0.34f);
                    cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
                });

                // 35C (6.2s): Elevated wide festive night marquee (zero foreground head clipping!) -> porch light flickers & doors creak open!
                Vector3 w35P0 = new(16.10f, 23.38f, -6.20f);
                Vector3 w35P1 = new(15.25f, 23.28f, -5.45f);
                Vector3 w35P2 = new(14.40f, 23.18f, -4.65f);
                bool doorsOpenedEarly = false;

                yield return ctx.RunShot("S35C_Party_WideFestiveNight", 6.2f, (u, dt) =>
                {
                    UpdateDancingCircle(dt, orbitSlowly: true, includeMotherAndFriend: true);
                    if (!doorsOpenedEarly && u > 0.56f)
                    {
                        doorsOpenedEarly = true;
                        ctx.Audio.SetHorrorDrone(0.28f);
                        ctx.Audio.PlayDoorCreakOpen(0.60f);
                        ctx.Audio.PlayRumble(0.32f);
                        foreach (var d in entranceDoors)
                            if (d && !d.isOpen) d.Open();
                        cast.SetHouseFrontDoorsOpen(true);
                    }
                    float dreadRack = Mathf.Clamp01((u - 0.62f) / 0.34f);
                    if (housePorchLight && dreadRack > 0.01f)
                    {
                        float flk = Mathf.Sin(Time.time * 24f) * 0.25f * dreadRack;
                        housePorchLight.intensity = Mathf.Max(0.45f, 1.45f - dreadRack * 0.45f + flk);
                    }
                    float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                    Vector3 eye = CinematicCameraRig.EvaluateBezier(w35P0, w35P1, w35P2, e);
                    Vector3 look = Vector3.Lerp(DanceCenter + Vector3.up * 1.35f, new Vector3(6.8f, 22.85f, 3.6f), e);
                    cam.SetRackFocus(Mathf.Lerp(28f, 34f, dreadRack), eye, DanceCenter + Vector3.up * 1.35f, houseFrontLook, dreadRack, focusRange: 7.5f, bokehStrength: 0.24f);
                    cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f, dutchDeg: dreadRack * 1.4f);
                });
                if (housePorchLight) housePorchLight.intensity = 1.45f;
            }
            else
            {
                foreach (var d in entranceDoors)
                    if (d && !d.isOpen) d.Open();
                cast.SetHouseFrontDoorsOpen(true);
                if (cast.Mother)
                {
                    Vector3 mp = MotherDanceSpot; mp.y = CinematicCameraRig.GroundHeightAt(mp.x, mp.z, SiteLayout.HillElevation) + 0.01f;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation((DanceCenter - mp).normalized));
                }
                if (motherFriend)
                {
                    Vector3 fp = FriendDanceSpot; fp.y = CinematicCameraRig.GroundHeightAt(fp.x, fp.z, SiteLayout.HillElevation) + 0.01f;
                    motherFriend.transform.SetPositionAndRotation(fp, Quaternion.LookRotation((DanceCenter - fp).normalized));
                }
                cast.SnapAllPosesImmediate();
            }

            // Step background dancers clear of Mother & Auntie Sreymom's silhouettes for S36
            for (int i = 0; i < dancers.Count; i++)
            {
                var g = dancers[i];
                if (!g) continue;
                Vector3 gp = g.transform.position;
                if (Vector3.Distance(new Vector3(gp.x, 0f, gp.z), new Vector3(MotherDanceSpot.x, 0f, MotherDanceSpot.z)) < 1.85f ||
                    Vector3.Distance(new Vector3(gp.x, 0f, gp.z), new Vector3(FriendDanceSpot.x, 0f, FriendDanceSpot.z)) < 1.85f)
                {
                    Vector3 push = (gp - DanceCenter); push.y = 0f;
                    if (push.sqrMagnitude < 0.01f) push = Vector3.back;
                    Vector3 moved = DanceCenter + Quaternion.Euler(0f, 55f, 0f) * push.normalized * 2.75f;
                    moved.y = CinematicCameraRig.GroundHeightAt(moved.x, moved.z, SiteLayout.HillElevation) + 0.01f;
                    g.transform.position = moved;
                }
            }

            // =====================================================================
            // SHOT 36 — AUNTIE SREYMOM SPOTS BOPHA AT THE DOORWAY & ALERTS MOTHER! [5.6s]
            // Clip: S36_FriendAlert_01 (4.85s)
            // =====================================================================
            ctx.Audio.DuckMusic(0.10f);
            ctx.Audio.SetHorrorDrone(0.36f);
            ctx.Audio.PlayShockGasp(0.45f);
            cam.TriggerImpulse(0.032f, 1.9f, 3.8f);
            var s36Cues = new[]
            {
                new CinematicCue(0.05f, DialogueSpeaker.Guest, "Auntie Sreymom", "Wait—Sister!! Look at the house doorway!! What is wrong with Bopha?!", "S36_FriendAlert_01"),
            };
            // Front-facing NW -> SE horror close-up so BOTH Auntie Sreymom's pointing arm/terrified face & Mother's gasp are 100% clear!
            Vector3 s36P0 = new(9.20f, 22.38f,  0.05f);
            Vector3 s36P1 = new(9.42f, 22.39f, -0.18f);
            Vector3 s36P2 = new(9.64f, 22.40f, -0.40f);

            yield return ctx.RunDialogueShot("S36_Horror_FriendAlertsMother", 5.6f, s36Cues, (u, dt) =>
            {
                UpdateDancingCircle(dt, orbitSlowly: false, includeMotherAndFriend: false);
                if (motherFriend)
                {
                    motherFriend.mode = KhmerAnimMode.UrgentPointAlert;
                    motherFriend.emotion = KhmerEmotion.Terrified;
                    motherFriend.pointWorldPos = houseFrontLook;
                    Vector3 fLook = (u > 0.18f && u < 0.58f)
                        ? MotherDanceSpot + Vector3.up * 1.50f
                        : houseFrontLook;
                    Vector3 toHouse = houseFrontLook - motherFriend.transform.position; toHouse.y = 0f;
                    motherFriend.transform.rotation = Quaternion.Slerp(motherFriend.transform.rotation, Quaternion.LookRotation(toHouse.normalized), dt * 7f);
                    motherFriend.lookWorldPos = fLook;
                }
                if (cast.Mother)
                {
                    cast.Mother.mode = u < 0.22f ? KhmerAnimMode.StandingConverse : KhmerAnimMode.ShockedGasp;
                    cast.Mother.emotion = KhmerEmotion.Terrified;
                    Vector3 mLook = u < 0.30f
                        ? FriendDanceSpot + Vector3.up * 1.50f
                        : houseFrontLook;
                    if (u >= 0.30f)
                    {
                        Vector3 toHouse = houseFrontLook - cast.Mother.transform.position; toHouse.y = 0f;
                        cast.Mother.transform.rotation = Quaternion.Slerp(cast.Mother.transform.rotation, Quaternion.LookRotation(toHouse.normalized), dt * 9f);
                    }
                    cast.Mother.lookWorldPos = mLook;
                }

                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s36P0, s36P1, s36P2, e);
                Vector3 look = 0.5f * (MotherDanceSpot + FriendDanceSpot) + Vector3.up * 1.44f;
                cam.SetLensTrack(Mathf.Lerp(45f, 55f, e), eye, look, focusRange: 2.4f, bokehStrength: 0.38f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.008f, rollAmp: 0.18f, dutchDeg: Mathf.Lerp(1.2f, 2.6f, e));
            }, captureAtU: 0.52f);

            // =====================================================================
            // SHOT 37A — NEW RESIDENT EVIL HORROR CLOSE-UP AT UPPER STILT-HOUSE DOORWAY! [4.0s]
            // Bopha (in lighter evening attire, flowing hair, glinting HeroNecklace) steps out in hollow
            // unblinking supernatural trance (TranceWalkAndBolt) -> suddenly bolts as Vanna lunges out behind her!
            // =====================================================================
            float yardSprintLen = CinematicCameraRig.MeasureSplineLength(YardToForestSprintPath);
            cast.SetCoupleNightEscapeAttire(true);
            cast.SetHeroNecklaceVisible(true);

            // Focused cold-amber porch rim so Bopha's unblinking trance eyes & HeroNecklace gleam crisply at night!
            SpawnLight("TranceVerandaKey", new Vector3(2.25f, 24.85f, 12.10f), 1.55f, 6.5f, new Color(0.92f, 0.86f, 0.78f));

            if (cast.Bride)
            {
                cast.Bride.gameObject.SetActive(true);
                cast.Bride.enableFootIK = true;
                cast.Bride.dignifiedGait = false;
                cast.Bride.mode = KhmerAnimMode.TranceWalkAndBolt;
                cast.Bride.emotion = KhmerEmotion.Entranced;
                cast.Bride.lookWorldPos = null;
                Vector3 p0 = MorningWeddingSection.HouseStairPath[0];
                p0.y = SampleStairTopY(p0.x, p0.z, p0.y);
                cast.Bride.transform.SetPositionAndRotation(p0, Quaternion.Euler(0f, 152f, 0f));
                cast.Bride.ResetMotionTracking();
                cast.Bride.SnapPoseImmediate();
            }
            if (cast.Groom)
            {
                cast.Groom.gameObject.SetActive(true);
                cast.Groom.enableFootIK = true;
                cast.Groom.dignifiedGait = false;
                cast.Groom.mode = KhmerAnimMode.PanickedChaseReach;
                cast.Groom.emotion = KhmerEmotion.Terrified;
                Vector3 g0 = MorningWeddingSection.HouseStairPath[0] + new Vector3(-0.35f, 0f, 0.55f);
                g0.y = SampleStairTopY(g0.x, g0.z, MorningWeddingSection.HouseStairPath[0].y);
                cast.Groom.transform.SetPositionAndRotation(g0, Quaternion.Euler(0f, 152f, 0f));
                cast.Groom.ResetMotionTracking();
                cast.Groom.SnapPoseImmediate();
            }

            ctx.Audio.PlayWhisper(0.36f);
            ctx.Audio.PlayFlashbackPulse(0.28f);
            cam.TriggerImpulse(0.028f, -1.8f, 3.6f);

            // Elevated eye-level corridor right down the open upper stairwell (above mid-landing rail y=23.2, below porch eave y=25.7!)
            Vector3 s37AP0 = new(1.74f, 24.68f, 10.85f);
            Vector3 s37AP1 = new(1.80f, 24.54f, 10.60f);
            Vector3 s37AP2 = new(1.86f, 24.40f, 10.35f);

            yield return ctx.RunShot("S37A_Horror_TranceDoorwayCloseUp", 4.0f, (u, dt) =>
            {
                // Slow uncanny trance walk for first 52% in the clear upper doorway zone, then sudden bolt!
                float bStairU = u < 0.52f
                    ? Mathf.Lerp(0.01f, 0.09f, u / 0.52f)
                    : Mathf.Lerp(0.09f, 0.30f, Mathf.SmoothStep(0f, 1f, (u - 0.52f) / 0.48f));

                Vector3 bp = CinematicCameraRig.SampleSmoothSpline(MorningWeddingSection.HouseStairPath, bStairU, out Vector3 bDir);
                bp.y = SampleStairTopY(bp.x, bp.z, bp.y);
                if (cast.Bride)
                {
                    cast.Bride.mode = KhmerAnimMode.TranceWalkAndBolt;
                    cast.Bride.emotion = KhmerEmotion.Entranced;
                    cast.Bride.transform.SetPositionAndRotation(bp, Quaternion.LookRotation(new Vector3(bDir.x, 0f, bDir.z).normalized));
                }

                // Vanna bursts through the open doorway right behind her at u > 0.22 reaching desperately for her shoulder!
                if (cast.Groom)
                {
                    float gStairU = Mathf.Max(0.0f, bStairU - 0.11f);
                    Vector3 gp = u < 0.22f
                        ? Vector3.Lerp(MorningWeddingSection.HouseStairPath[0] + new Vector3(-0.35f, 0f, 0.60f), MorningWeddingSection.HouseStairPath[0], u / 0.22f)
                        : CinematicCameraRig.SampleSmoothSpline(MorningWeddingSection.HouseStairPath, gStairU, out _);
                    gp.y = SampleStairTopY(gp.x, gp.z, gp.y);
                    Vector3 toBride = (bp - gp); toBride.y = 0f;
                    if (toBride.sqrMagnitude < 1e-4f) toBride = Vector3.back;
                    cast.Groom.mode = KhmerAnimMode.PanickedChaseReach;
                    cast.Groom.emotion = KhmerEmotion.Terrified;
                    cast.Groom.pointWorldPos = bp + Vector3.up * 1.28f;
                    cast.Groom.lookWorldPos = bp + Vector3.up * 1.42f;
                    cast.Groom.transform.SetPositionAndRotation(gp, Quaternion.LookRotation(toBride.normalized));
                }

                cam.SetGrade(horrorBlend: Mathf.Lerp(0.28f, 0.48f, u), warmthShift: -0.14f, exposure: 1.02f);
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s37AP0, s37AP1, s37AP2, e);
                Vector3 bHead = (cast.Bride && cast.Bride.HeadBone) ? cast.Bride.HeadBone.position : bp + Vector3.up * 1.42f;
                Vector3 look = bHead + Vector3.down * 0.08f;
                cam.SetLensTrack(Mathf.Lerp(52f, 58f, e), eye, bHead, focusRange: 1.8f, bokehStrength: 0.38f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.006f, rollAmp: 0.14f, dutchDeg: Mathf.Lerp(-1.6f, -2.8f, e));
            }, captureAtU: 0.36f);

            // =====================================================================
            // SHOT 37B — BOTH BOLT DOWN STAIRS TO SOIL -> MOTHER SCREAMS IN TERROR! [11.2s]
            // Clips: S37_GroomChase_01 (4.66s), S37_MotherScream_02 (5.37s)
            // =====================================================================
            bool motherScreamTriggered = false;
            var s37BCues = new[]
            {
                new CinematicCue(0.04f, DialogueSpeaker.Groom,  "Vanna",  "Bopha!! Stop—wake up, Bopha!! Where are you running?!", "S37_GroomChase_01"),
                new CinematicCue(0.49f, DialogueSpeaker.Mother, "Mother", "WHAT HAPPENED TO BOTH OF YOU?! BOPHA!! VANNA!! STOP!!", "S37_MotherScream_02"),
            };

            void PlaceCoupleBoltingDownAndOut(float uNorm)
            {
                // Seamless continuation from S37A (stair u = 0.34 -> 1.0 during uNorm [0..0.46], then soil sprint!)
                if (cast.Bride)
                {
                    if (uNorm < 0.46f)
                    {
                        float bu = Mathf.Lerp(0.34f, 1.0f, Mathf.Clamp01(uNorm / 0.46f));
                        Vector3 p = CinematicCameraRig.SampleSmoothSpline(MorningWeddingSection.HouseStairPath, bu, out Vector3 d);
                        p.y = SampleStairTopY(p.x, p.z, p.y);
                        cast.Bride.mode = KhmerAnimMode.RunStairsDown;
                        cast.Bride.emotion = KhmerEmotion.Entranced;
                        cast.Bride.transform.SetPositionAndRotation(p, Quaternion.LookRotation(new Vector3(d.x, 0f, d.z).normalized));
                    }
                    else
                    {
                        float dist = (uNorm - 0.46f) * 24.5f;
                        Vector3 p = CinematicCameraRig.SampleSplineAtDistance(YardToForestSprintPath, Mathf.Min(dist, yardSprintLen), out Vector3 d);
                        p.y = SiteLayout.HillHeight(p.x, p.z) + 0.01f;
                        cast.Bride.mode = KhmerAnimMode.TranceWalkAndBolt;
                        cast.Bride.emotion = KhmerEmotion.Entranced;
                        cast.Bride.transform.SetPositionAndRotation(p, Quaternion.LookRotation(d));
                    }
                }
                if (cast.Groom)
                {
                    float gU = Mathf.Max(0f, uNorm - 0.07f);
                    if (gU < 0.46f)
                    {
                        float gu = Mathf.Lerp(0.23f, 1.0f, Mathf.Clamp01(gU / 0.46f));
                        Vector3 p = CinematicCameraRig.SampleSmoothSpline(MorningWeddingSection.HouseStairPath, gu, out Vector3 d);
                        p.y = SampleStairTopY(p.x, p.z, p.y);
                        cast.Groom.mode = KhmerAnimMode.RunStairsDown;
                        cast.Groom.emotion = KhmerEmotion.Terrified;
                        cast.Groom.transform.SetPositionAndRotation(p, Quaternion.LookRotation(new Vector3(d.x, 0f, d.z).normalized));
                    }
                    else
                    {
                        float dist = (gU - 0.46f) * 24.5f;
                        Vector3 p = CinematicCameraRig.SampleSplineAtDistance(YardToForestSprintPath, Mathf.Min(dist, yardSprintLen), out Vector3 d);
                        p.y = SiteLayout.HillHeight(p.x, p.z) + 0.01f;
                        cast.Groom.mode = KhmerAnimMode.PanickedChaseReach;
                        cast.Groom.emotion = KhmerEmotion.Terrified;
                        cast.Groom.transform.SetPositionAndRotation(p, Quaternion.LookRotation(d));
                    }
                    if (cast.Bride)
                    {
                        Vector3 bChest = cast.Bride.transform.position + Vector3.up * 1.28f;
                        cast.Groom.pointWorldPos = bChest;
                        cast.Groom.lookWorldPos = bChest + Vector3.up * 0.14f;
                    }
                }
            }

            ctx.Audio.PlayWoodStairRun(0.56f);
            yield return ctx.RunDialogueShot("S37B_Horror_BrideGroomRunFromHouse", 11.2f, s37BCues, (u, dt) =>
            {
                PlaceCoupleBoltingDownAndOut(u);

                if (u < 0.48f)
                {
                    Vector3 povEye = MotherDanceSpot + new Vector3(-0.85f, 1.62f, 0.55f);
                    Vector3 target = (cast.Bride && cast.Groom)
                        ? 0.5f * (cast.Bride.transform.position + cast.Groom.transform.position) + Vector3.up * 1.15f
                        : houseFrontLook;
                    float zoomU = u / 0.48f;
                    cam.SetLensTrack(Mathf.Lerp(42f, 66f, zoomU), povEye, target, focusRange: 9.0f, bokehStrength: 0.20f);
                    cam.SetCinemaPose(povEye, target, Time.time, swayAmp: 0.010f, rollAmp: 0.22f, dutchDeg: Mathf.Lerp(1.6f, -2.4f, zoomU));
                }
                else
                {
                    if (!motherScreamTriggered)
                    {
                        motherScreamTriggered = true;
                        cam.ForceSnapNextFrame();
                        ctx.Audio.DuckMusic(0.0f);
                        ctx.Audio.SetHorrorDrone(0.54f);
                        ctx.Audio.PlayTensionClimb(0.42f);
                        cam.TriggerImpulse(0.058f, -3.6f, 7.8f);
                    }
                    if (cast.Mother)
                    {
                        cast.Mother.mode = KhmerAnimMode.DesperateCall;
                        cast.Mother.emotion = KhmerEmotion.Terrified;
                        if (cast.Bride) cast.Mother.lookWorldPos = cast.Bride.transform.position + Vector3.up * 1.40f;
                    }
                    for (int i = 0; i < dancers.Count; i++)
                    {
                        if (!dancers[i]) continue;
                        dancers[i].mode = KhmerAnimMode.ShockedGasp;
                        dancers[i].emotion = KhmerEmotion.Terrified;
                        dancers[i].lookWorldPos = houseFrontLook;
                    }
                    if (motherFriend)
                    {
                        motherFriend.mode = KhmerAnimMode.ShockedGasp;
                        motherFriend.emotion = KhmerEmotion.Terrified;
                        motherFriend.pointWorldPos = null;
                        motherFriend.lookWorldPos = houseFrontLook;
                    }
                    Vector3 momHead = (cast.Mother && cast.Mother.HeadBone) ? cast.Mother.HeadBone.position : MotherDanceSpot + Vector3.up * 1.48f;
                    Vector3 eye = MotherDanceSpot + new Vector3(-1.35f, 1.50f, 0.95f);
                    cam.SetLensTrack(58f, eye, momHead, focusRange: 1.35f, bokehStrength: 0.48f);
                    cam.SetCinemaPose(eye, momHead, Time.time, swayAmp: 0.014f, rollAmp: 0.34f, dutchDeg: -3.4f);
                }
            }, captureAtU: 0.30f);

            // =====================================================================
            // SHOT 38 — MOTHER SPRINTS ACROSS YARD (RESIDENT EVIL SHOULDER CHASE RIG) [6.2s]
            // Clip: S38_MotherRun_01 (5.22s)
            // =====================================================================
            float motherSprintLen = CinematicCameraRig.MeasureSplineLength(MotherSprintToHousePath);
            if (cast.Mother)
            {
                cast.Mother.dignifiedGait = false;
                cast.Mother.mode = KhmerAnimMode.SprintRun;
                cast.Mother.emotion = KhmerEmotion.Terrified;
                cast.Mother.ResetMotionTracking();
            }
            ctx.Audio.PlaySprintDirt(0.56f);
            var s38Cues = new[]
            {
                new CinematicCue(0.06f, DialogueSpeaker.Mother, "Mother", "BOPHA!! VANNA!! WAIT FOR MOM!! DON'T RUN THAT WAY!!", "S38_MotherRun_01"),
            };

            yield return ctx.RunDialogueShot("S38_Horror_MotherRunsSameSpeed", 6.2f, s38Cues, (u, dt) =>
            {
                float mDist = motherSprintLen * Mathf.Clamp01(u);
                Vector3 mp = CinematicCameraRig.SampleSplineAtDistance(MotherSprintToHousePath, mDist, out Vector3 mFwd);
                mp.y = SiteLayout.HillHeight(mp.x, mp.z) + 0.01f;
                if (cast.Mother)
                {
                    cast.Mother.mode = KhmerAnimMode.SprintRun;
                    cast.Mother.emotion = KhmerEmotion.Terrified;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(mFwd));
                }

                float coupleBaseDist = 13.0f + u * motherSprintLen * 0.94f;
                if (cast.Bride)
                {
                    Vector3 bp = CinematicCameraRig.SampleSplineAtDistance(YardToForestSprintPath, Mathf.Min(coupleBaseDist, yardSprintLen), out Vector3 bFwd);
                    bp.y = SiteLayout.HillHeight(bp.x, bp.z) + 0.01f;
                    cast.Bride.mode = KhmerAnimMode.TranceWalkAndBolt;
                    cast.Bride.transform.SetPositionAndRotation(bp, Quaternion.LookRotation(bFwd));
                }
                if (cast.Groom)
                {
                    Vector3 gp = CinematicCameraRig.SampleSplineAtDistance(YardToForestSprintPath, Mathf.Min(Mathf.Max(0f, coupleBaseDist - 2.4f), yardSprintLen), out Vector3 gFwd);
                    gp.y = SiteLayout.HillHeight(gp.x, gp.z) + 0.01f;
                    cast.Groom.mode = KhmerAnimMode.PanickedChaseReach;
                    if (cast.Bride) cast.Groom.pointWorldPos = cast.Bride.transform.position + Vector3.up * 1.28f;
                    cast.Groom.transform.SetPositionAndRotation(gp, Quaternion.LookRotation(gFwd));
                }

                Vector3 mRight = Vector3.Cross(Vector3.up, mFwd).normalized;
                Vector3 eye = mp - mFwd * 1.95f + mRight * 0.68f + Vector3.up * 1.48f;
                Vector3 look = mp + mFwd * 2.85f + Vector3.up * 1.24f;
                cam.SetLensTrack(32f, eye, mp + Vector3.up * 1.32f, focusRange: 5.5f, bokehStrength: 0.20f);
                cam.SetChaseHandheldPose(eye, look, Time.time, strideSpeed: 4.3f, bankDeg: 1.6f, dutchDeg: -2.2f, panicAmp: 1.05f);
            }, captureAtU: 0.48f);

            // =====================================================================
            // SHOT 39 — HITCHCOCK VERTIGO DOLLY-ZOOM AS BOTH VANISH INTO DARK FOREST! [8.8s]
            // Clips: S39_MotherForest_01 (2.99s), S39_MotherForest_02 (4.62s)
            // =====================================================================
            Vector3 motherStopPos = MotherSprintToHousePath[MotherSprintToHousePath.Length - 1];
            ctx.Audio.PlayRumble(0.36f);
            cam.TriggerImpulse(0.036f, -2.4f, 4.2f);
            var s39Cues = new[]
            {
                new CinematicCue(0.04f, DialogueSpeaker.Mother, "Mother", "NO!! DON'T GO INTO THE DARK FOREST!!", "S39_MotherForest_01"),
                new CinematicCue(0.43f, DialogueSpeaker.Mother, "Mother", "SOMEBODY HELP US!! PLEASE—THEY RAN STRAIGHT INTO THE FOREST!!", "S39_MotherForest_02"),
            };

            yield return ctx.RunDialogueShot("S39_Horror_MotherGlancesForest", 8.8f, s39Cues, (u, dt) =>
            {
                ctx.Light.BlendSupernaturalShift(Mathf.SmoothStep(0f, 1f, u));

                float startDist = Mathf.Min(yardSprintLen - 16.0f, 22.0f);
                float endDist   = yardSprintLen;
                float bDist = Mathf.Lerp(startDist, endDist, u);
                float gDist = Mathf.Lerp(Mathf.Max(0f, startDist - 2.6f), Mathf.Max(0f, endDist - 2.6f), u);

                Vector3 bp = CinematicCameraRig.SampleSplineAtDistance(YardToForestSprintPath, bDist, out Vector3 bFwd);
                bp.y = SiteLayout.HillHeight(bp.x, bp.z) + 0.01f;
                Vector3 gp = CinematicCameraRig.SampleSplineAtDistance(YardToForestSprintPath, gDist, out Vector3 gFwd);
                gp.y = SiteLayout.HillHeight(gp.x, gp.z) + 0.01f;

                if (cast.Bride)
                {
                    cast.Bride.mode = KhmerAnimMode.TranceWalkAndBolt;
                    cast.Bride.transform.SetPositionAndRotation(bp, Quaternion.LookRotation(bFwd));
                }
                if (cast.Groom)
                {
                    cast.Groom.mode = KhmerAnimMode.PanickedChaseReach;
                    cast.Groom.pointWorldPos = bp + Vector3.up * 1.28f;
                    cast.Groom.transform.SetPositionAndRotation(gp, Quaternion.LookRotation(gFwd));
                }
                Vector3 pairMid = 0.5f * (bp + gp) + Vector3.up * 1.18f;
                if (cast.Mother)
                {
                    cast.Mother.mode = u < 0.44f ? KhmerAnimMode.UrgentPointAlert : KhmerAnimMode.DesperateCall;
                    cast.Mother.emotion = KhmerEmotion.Terrified;
                    Vector3 toPair = pairMid - motherStopPos; toPair.y = 0f;
                    cast.Mother.transform.SetPositionAndRotation(motherStopPos, Quaternion.LookRotation(toPair.normalized));
                    cast.Mother.pointWorldPos = pairMid;
                    cast.Mother.lookWorldPos = pairMid;
                }

                Vector3 toForest = pairMid - motherStopPos; toForest.y = 0f;
                if (toForest.sqrMagnitude < 1e-4f) toForest = new Vector3(-1f, 0f, 0.7f);
                toForest.Normalize();
                cam.SetDollyZoomPose(
                    subjectAnchor: motherStopPos + Vector3.up * 1.44f,
                    lookTarget: pairMid,
                    cameraForwardFromSubject: -toForest,
                    startDist: 1.45f,
                    endDist: 2.40f,
                    startFocalMm: 30f,
                    u: u,
                    time: Time.time,
                    heightOffset: 0.14f,
                    sideOffset: 0.76f,
                    swayAmp: 0.011f,
                    rollAmp: 0.26f,
                    dutchDeg: Mathf.Lerp(-1.8f, -3.8f, u),
                    focusRange: 8.5f,
                    bokehStrength: 0.24f);
            }, captureAtU: 0.50f, fadeInDur: 0f, fadeOutDur: 0.30f);


            // =====================================================================
            // SHOTS 40A / 40B / 40C — VOLUMETRIC FLASHLIGHT FOREST SEARCH & CLUE DISCOVERY!
            // =====================================================================
            var searchers = new List<ForestSearcher>(11);
            DynamicFlashlightBeam motherBeam = null;
            GameObject droppedOrnamentGo = null;
            Vector3 clueWorldPos = MiddleForestCenter + new Vector3(-2.10f, 0f, 1.85f);
            clueWorldPos.y = SiteLayout.HillHeight(clueWorldPos.x, clueWorldPos.z) + 0.012f;

            yield return ctx.BlackBeat(0.32f, () =>
            {
                foreach (var lt in sectionLights)
                    if (lt) lt.gameObject.SetActive(false);

                ctx.Light.ApplyMoonlitHorrorForest();
                ctx.Audio.DuckMusic(0f);
                ctx.Audio.StopTensionClimb(immediate: false); // Cleanly stops S37B tension climb — ZERO bleed into midnight forest!
                ctx.Audio.PlayForestWind(0.34f);              // Layers ClearWindOnly + NightInsectsForest!
                ctx.Audio.SetHorrorDrone(0.54f);
                ctx.Audio.PlayFlashlightClick(0.46f);
                ctx.Audio.PlayFlashbackPulse(0.28f);

                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                cast.CleanupProcessionOnlyCast();

                // Bride & Groom have completely vanished into the dark midnight forest (Story Canon!)
                if (cast.Bride) cast.Bride.gameObject.SetActive(false);
                if (cast.Groom) cast.Groom.gameObject.SetActive(false);

                SpawnLight("ForestMoonMistKey", MiddleForestCenter + new Vector3(0f, 10.0f, 0f), 0.14f, 36.0f, new Color(0.32f, 0.50f, 0.76f));

                // Spawn Bopha's fallen golden jasmine hair ornament & torn silk ribbon on the damp forest floor
                droppedOrnamentGo = props.CreateDroppedBridalJasmineOrnament(clueWorldPos);
                droppedOrnamentGo.SetActive(false); // Activated cleanly for S40B & S40C clue discovery
                sectionProps.Add(droppedOrnamentGo);

                if (cast.Mother)
                {
                    Vector3 mStart = MiddleForestCenter + new Vector3(2.8f, 0f, -4.6f);
                    Vector3 mEnd   = MiddleForestCenter + new Vector3(-0.6f, 0f, 0.8f);
                    mStart.y = SiteLayout.HillHeight(mStart.x, mStart.z) + 0.01f;
                    mEnd.y   = SiteLayout.HillHeight(mEnd.x, mEnd.z) + 0.01f;
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.enableFootIK = true;
                    cast.Mother.dignifiedGait = true;
                    cast.Mother.mode = KhmerAnimMode.SearchFlashlight;
                    cast.Mother.emotion = KhmerEmotion.Terrified;
                    cast.Mother.transform.SetPositionAndRotation(mStart, Quaternion.LookRotation((mEnd - mStart).normalized));
                    cast.Mother.ResetMotionTracking();
                    var mTorch = props.AttachVillagerFlashlight(cast.Mother.transform, addSpotLight: true);
                    motherBeam = mTorch.GetComponent<DynamicFlashlightBeam>();
                    sectionProps.Add(mTorch);
                    searchers.Add(new ForestSearcher { Anim = cast.Mother, Beam = motherBeam, StartPos = mStart, EndPos = mEnd, Speed = 1.65f });
                }

                Vector2[] startOffsets =
                {
                    new(-5.4f, -4.8f), new( 6.8f, -4.4f), new(-9.8f,  0.8f), new( 8.8f,  2.4f), new(-3.6f,  4.8f),
                    new( 4.6f,  6.2f), new(-7.8f,  8.0f), new( 1.2f, -7.8f), new(-11.8f,-2.2f), new(11.4f, -1.2f),
                };
                Vector2[] marchDirs =
                {
                    new( 0.32f, 0.94f), new(-0.55f, 0.83f), new( 0.25f, 0.96f), new(-0.40f, 0.92f), new(-0.20f, 0.98f),
                    new(-0.48f, 0.88f), new( 0.10f, 0.99f), new(-0.15f, 0.98f), new( 0.30f, 0.95f), new(-0.62f, 0.78f),
                };

                KhmerCharacterStyle[] fStyles = { KhmerCharacterStyle.GuestFemale1_EmeraldBridesmaid, KhmerCharacterStyle.GuestFemale2_LotusPinkCousin, KhmerCharacterStyle.GuestFemale4_MarigoldAuntKrama, KhmerCharacterStyle.GuestFemale5_PurpleElderAunt };
                KhmerCharacterStyle[] mStyles = { KhmerCharacterStyle.GuestMale1_ElderAcharWhite, KhmerCharacterStyle.GuestMale2_YoungFriendNavy, KhmerCharacterStyle.GuestMale3_UncleBurgundyKrama, KhmerCharacterStyle.GuestMale4_YoungCousinOlive, KhmerCharacterStyle.GuestMale5_SeniorUncleGlasses };

                for (int i = 0; i < 10; i++)
                {
                    KhmerHumanAnimator v;
                    if (i < cast.CoreGuests.Count && cast.CoreGuests[i])
                    {
                        v = cast.CoreGuests[i];
                        v.gameObject.SetActive(true);
                    }
                    else
                    {
                        bool male = i % 2 == 0;
                        v = cast.SpawnProcessionOnlyActor(male, male ? mStyles[i % mStyles.Length] : fStyles[i % fStyles.Length],
                            $"Forest Search Villager {i + 1}", phase: i * 0.57f, castShadows: i < 2, uniqueVariantId: 40 + i);
                    }
                    if (!v) continue;

                    // The lead villager/finder uses the male voice and cast slot 1.
                    v.dialogueRole = i == 1 ? DialogueSpeaker.Guest : null;
                    v.dialogueName = i == 1 ? "Villager" : null;
                    Vector3 sp = MiddleForestCenter + new Vector3(startOffsets[i].x, 0f, startOffsets[i].y);
                    Vector3 ep = sp + new Vector3(marchDirs[i].x, 0f, marchDirs[i].y) * (8.5f + (i % 3) * 2.0f);
                    sp.y = SiteLayout.HillHeight(sp.x, sp.z) + 0.01f;
                    ep.y = SiteLayout.HillHeight(ep.x, ep.z) + 0.01f;

                    v.enableFootIK = i < 2;
                    v.mode = KhmerAnimMode.SearchFlashlight;
                    v.emotion = KhmerEmotion.Worried;
                    v.transform.SetPositionAndRotation(sp, Quaternion.LookRotation((ep - sp).normalized));
                    v.ResetMotionTracking();
                    var vTorch = props.AttachVillagerFlashlight(v.transform, addSpotLight: i < 3);
                    sectionProps.Add(vTorch);
                    searchers.Add(new ForestSearcher
                    {
                        Anim = v,
                        Beam = vTorch.GetComponent<DynamicFlashlightBeam>(),
                        StartPos = sp,
                        EndPos = ep,
                        Speed = 1.45f + (i % 3) * 0.25f
                    });
                }
            });

            void UpdateForestSearchers(float uTotal)
            {
                for (int i = 0; i < searchers.Count; i++)
                {
                    var s = searchers[i];
                    if (!s.Anim) continue;
                    Vector3 p = Vector3.Lerp(s.StartPos, s.EndPos, Mathf.Clamp01(uTotal));
                    p.y = SiteLayout.HillHeight(p.x, p.z) + 0.01f;
                    Vector3 dir = (s.EndPos - s.StartPos); dir.y = 0f;
                    s.Anim.mode = KhmerAnimMode.SearchFlashlight;
                    s.Anim.transform.SetPositionAndRotation(p, Quaternion.LookRotation(dir.normalized));
                }
            }

            // ---------------------------------------------------------------------
            // SHOT 40A — GROUND-LEVEL VOLUMETRIC FLASHLIGHT JUNGLE SEARCH [11.8s]
            // Clips: S40_MotherSearch_01 (6.03s), S40_VillagerSearch_02 (4.57s)
            // ---------------------------------------------------------------------
            ctx.Audio.PlayForestFootsteps(0.42f);
            var s40ACues = new[]
            {
                new CinematicCue(0.04f, DialogueSpeaker.Mother, "Mother",   "BOPHA!! VANNA!! CAN YOU HEAR MOM?! PLEASE ANSWER ME!!", "S40_MotherSearch_01"),
                new CinematicCue(0.57f, DialogueSpeaker.Guest,  "Villager", "Spread out through the trees! Shine your lights along the ground for footprints!", "S40_VillagerSearch_02"),
            };
            Vector3 fAP0 = MiddleForestCenter + new Vector3(-6.4f, 1.82f, -2.6f);
            Vector3 fAP1 = MiddleForestCenter + new Vector3(-5.0f, 1.88f, -0.6f);
            Vector3 fAP2 = MiddleForestCenter + new Vector3(-3.6f, 1.94f,  1.2f);

            yield return ctx.RunDialogueShot("S40A_Forest_VillagersSearchGround", 11.8f, s40ACues, (u, dt) =>
            {
                UpdateForestSearchers(u * 0.72f);
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(fAP0, fAP1, fAP2, e);
                Vector3 look = MiddleForestCenter + new Vector3(-0.8f, 1.32f, 3.6f);
                cam.SetLensTrack(Mathf.Lerp(27f, 30f, e), eye, look, focusRange: 9.5f, bokehStrength: 0.18f);
                cam.SetChaseHandheldPose(eye, look, Time.time, strideSpeed: 1.9f, bankDeg: 0f, dutchDeg: -2.4f, panicAmp: 0.65f);
            }, captureAtU: 0.50f, fadeInDur: 0.35f, fadeOutDur: 0f);

            // ---------------------------------------------------------------------
            // SHOT 40B — MALE VILLAGER KNEELS & FINDS BOPHA'S DROPPED BRIDAL JASMINE ORNAMENT! [7.6s]
            // Clip: S40_VillagerFind_03 (6.57s) — Uses searchers[2] (male CoreGuests[1]!) & preserves Mother's dialogueRole!
            // ---------------------------------------------------------------------
            if (droppedOrnamentGo) droppedOrnamentGo.SetActive(true);
            ForestSearcher finder = default;
            for (int si = 1; si < searchers.Count; si++)
            {
                if (searchers[si].Anim && searchers[si].Anim.isMale)
                {
                    finder = searchers[si];
                    break;
                }
            }
            if (!finder.Anim && searchers.Count > 1) finder = searchers[1];

            Vector3 finderKneelPos = clueWorldPos + new Vector3(-0.76f, 0f, -0.36f);
            finderKneelPos.y = SiteLayout.HillHeight(finderKneelPos.x, finderKneelPos.z) + 0.01f;
            Vector3 motherApproachStart = clueWorldPos + new Vector3(2.15f, 0f, -1.65f);
            motherApproachStart.y = SiteLayout.HillHeight(motherApproachStart.x, motherApproachStart.z) + 0.01f;
            Vector3 motherKneelSpot = clueWorldPos + new Vector3(0.68f, 0f, -0.38f);
            motherKneelSpot.y = SiteLayout.HillHeight(motherKneelSpot.x, motherKneelSpot.z) + 0.01f;

            if (finder.Anim)
            {
                finder.Anim.dialogueRole = DialogueSpeaker.Guest;
                finder.Anim.dialogueName = "Villager";
                finder.Anim.enableFootIK = false;
                finder.Anim.mode = KhmerAnimMode.KneelSearchInspect;
                finder.Anim.emotion = KhmerEmotion.Terrified;
                Vector3 toClue = clueWorldPos - finderKneelPos; toClue.y = 0f;
                finder.Anim.transform.SetPositionAndRotation(finderKneelPos, Quaternion.LookRotation(toClue.normalized));
                finder.Anim.holdLeftHandWorldPos = clueWorldPos + new Vector3(-0.08f, 0.09f, -0.04f);
                finder.Anim.SnapPoseImmediate();
            }
            if (finder.Beam)
                finder.Beam.FocusWorldTarget = clueWorldPos + Vector3.up * 0.03f;

            // Ground background searchers cleanly on the jungle floor behind the clearing (zero floating characters behind finder!)
            int bgPlaced = 0;
            for (int k = 1; k < searchers.Count; k++)
            {
                var sv = searchers[k];
                if (!sv.Anim || sv.Anim == finder.Anim) continue;
                if (bgPlaced < 2)
                {
                    Vector3 vp = clueWorldPos + new Vector3(bgPlaced == 0 ? -2.35f : 2.25f, 0f, 2.75f);
                    vp.y = SiteLayout.HillHeight(vp.x, vp.z) + 0.01f;
                    Vector3 toC = clueWorldPos - vp; toC.y = 0f;
                    sv.Anim.enableFootIK = true;
                    sv.Anim.mode = KhmerAnimMode.IdleWarm;
                    sv.Anim.emotion = KhmerEmotion.Worried;
                    sv.Anim.transform.SetPositionAndRotation(vp, Quaternion.LookRotation(toC.normalized));
                    sv.Anim.SnapPoseImmediate();
                    if (sv.Beam) sv.Beam.FocusWorldTarget = null;
                    bgPlaced++;
                }
                else
                {
                    Vector3 vp = clueWorldPos + new Vector3(-4.5f + bgPlaced * 2.1f, 0f, 5.2f);
                    vp.y = SiteLayout.HillHeight(vp.x, vp.z) + 0.01f;
                    sv.Anim.transform.position = vp;
                }
            }
            if (cast.Mother)
            {
                cast.Mother.transform.SetPositionAndRotation(motherApproachStart, Quaternion.LookRotation((clueWorldPos - motherApproachStart).normalized));
                cast.Mother.mode = KhmerAnimMode.SearchFlashlight;
                if (motherBeam) motherBeam.FocusWorldTarget = clueWorldPos + new Vector3(-0.6f, 0.1f, 2.5f);
            }

            ctx.Audio.PlayShockGasp(0.36f);
            cam.TriggerImpulse(0.020f, 0.9f, 2.5f);
            var s40BCues = new[]
            {
                new CinematicCue(0.06f, DialogueSpeaker.Guest, "Villager", "Auntie!! Hurry—over here!! I found Bopha's golden jasmine ornament dropped right here!!", "S40_VillagerFind_03"),
            };
            // Balanced Resident Evil discovery framing: full kneeling villager + volumetric flashlight + fallen golden jasmine ornament!
            Vector3 fBP0 = clueWorldPos + new Vector3(1.05f, 1.06f, -2.28f);
            Vector3 fBP1 = clueWorldPos + new Vector3(0.88f, 0.96f, -2.02f);
            Vector3 fBP2 = clueWorldPos + new Vector3(0.72f, 0.88f, -1.80f);

            yield return ctx.RunDialogueShot("S40B_Forest_VillagerFindsClue", 7.6f, s40BCues, (u, dt) =>
            {
                if (finder.Anim)
                {
                    finder.Anim.mode = KhmerAnimMode.KneelSearchInspect;
                    finder.Anim.lookWorldPos = (u > 0.34f && u < 0.82f)
                        ? motherApproachStart + Vector3.up * 1.42f
                        : clueWorldPos + Vector3.up * 0.04f;
                }
                if (cast.Mother && u > 0.45f)
                {
                    float mw = Mathf.SmoothStep(0f, 1f, (u - 0.45f) / 0.55f);
                    Vector3 mp = Vector3.Lerp(motherApproachStart, Vector3.Lerp(motherApproachStart, motherKneelSpot, 0.72f), mw);
                    mp.y = SiteLayout.HillHeight(mp.x, mp.z) + 0.01f;
                    Vector3 toC = clueWorldPos - mp; toC.y = 0f;
                    cast.Mother.mode = KhmerAnimMode.WalkNatural;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(toC.normalized));
                    cast.Mother.lookWorldPos = clueWorldPos;
                }

                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(fBP0, fBP1, fBP2, e);
                Vector3 look = clueWorldPos + new Vector3(-0.30f, 0.44f, 0.02f);
                cam.SetLensTrack(Mathf.Lerp(35f, 40f, e), eye, clueWorldPos + Vector3.up * 0.22f, focusRange: 2.1f, bokehStrength: 0.32f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.004f, rollAmp: 0.09f, dutchDeg: -1.8f);
            }, captureAtU: 0.26f);

            // ---------------------------------------------------------------------
            // SHOT 40C — MOTHER COLLAPSES ON KNEES IN GRIEF BESIDE ORNAMENT -> HAUNTED CANOPY CRANE! [8.4s]
            // Clip: S40_MotherSearch_04 (6.38s) — Mother's dialogueRole & full sobbing lip-sync 100% preserved!
            // ---------------------------------------------------------------------
            if (cast.Mother)
            {
                cast.Mother.dialogueRole = DialogueSpeaker.Mother;
                cast.Mother.dialogueName = "Mother";
                cast.Mother.enableFootIK = false;
                cast.Mother.mode = KhmerAnimMode.ForestCollapseGrief;
                cast.Mother.emotion = KhmerEmotion.Terrified;
                Vector3 toClue = clueWorldPos - motherKneelSpot; toClue.y = 0f;
                cast.Mother.transform.SetPositionAndRotation(motherKneelSpot, Quaternion.LookRotation(toClue.normalized));
                cast.Mother.holdLeftHandWorldPos = null;
                cast.Mother.lookWorldPos = clueWorldPos;
                cast.Mother.SnapPoseImmediate();
            }
            if (motherBeam)
                motherBeam.FocusWorldTarget = clueWorldPos + new Vector3(-0.5f, 0.15f, 2.2f);

            ctx.Audio.PlayMournfulTroLament(0.78f);
            var s40CCues = new[]
            {
                new CinematicCue(0.10f, DialogueSpeaker.Mother, "Mother", "Bopha... my sweet child... where did you go...? Please answer me...", "S40_MotherSearch_04"),
            };
            Vector3 fCP0 = clueWorldPos + new Vector3(-0.35f, 1.28f, -2.55f);
            Vector3 fCP1 = clueWorldPos + new Vector3(-2.60f, 4.10f, -6.10f);
            Vector3 fCP2 = clueWorldPos + new Vector3(-5.80f, 7.65f, -9.80f);
            bool forestWhisperFired = false;

            yield return ctx.RunDialogueShot("S40C_Forest_MotherClueAndCrane", 8.4f, s40CCues, (u, dt) =>
            {
                if (!forestWhisperFired && u > 0.58f)
                {
                    forestWhisperFired = true;
                    ctx.Audio.PlayWhisper(0.42f);
                    ctx.Audio.PlayRumble(0.30f);
                }
                if (cast.Mother)
                {
                    cast.Mother.mode = KhmerAnimMode.ForestCollapseGrief;
                    cast.Mother.emotion = KhmerEmotion.Terrified;
                    cast.Mother.lookWorldPos = u < 0.45f
                        ? clueWorldPos
                        : clueWorldPos + new Vector3(-1.2f, 1.35f, 5.5f); // Lifts tearful eyes into the pitch-black jungle
                }

                // Background searchers continue sweeping deeper around the perimeter
                for (int i = 4; i < searchers.Count; i++)
                {
                    var s = searchers[i];
                    if (!s.Anim) continue;
                    Vector3 p = Vector3.Lerp(s.StartPos, s.EndPos, Mathf.Clamp01(0.72f + u * 0.28f));
                    p.y = SiteLayout.HillHeight(p.x, p.z) + 0.01f;
                    Vector3 dir = (s.EndPos - s.StartPos); dir.y = 0f;
                    s.Anim.mode = KhmerAnimMode.SearchFlashlight;
                    s.Anim.transform.SetPositionAndRotation(p, Quaternion.LookRotation(dir.normalized));
                }

                float e = CinematicCameraRig.CinemaEase(u, 0.22f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(fCP0, fCP1, fCP2, e);
                Vector3 look = Vector3.Lerp(clueWorldPos + Vector3.up * 0.48f, clueWorldPos + new Vector3(-0.4f, 0.85f, 1.6f), e);
                cam.SetLensTrack(Mathf.Lerp(34f, 26f, e), eye, look, focusRange: Mathf.Lerp(2.6f, 16.0f, e), bokehStrength: Mathf.Lerp(0.32f, 0.08f, e));
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.005f, rollAmp: 0.10f, dutchDeg: Mathf.Lerp(-2.2f, 0f, e));
            }, captureAtU: 0.42f, fadeInDur: 0f, fadeOutDur: 0.88f);

            if (finder.Anim) finder.Anim.holdLeftHandWorldPos = null;
            if (cast.Mother) cast.Mother.holdLeftHandWorldPos = null;
            foreach (var p in sectionProps)   if (p) p.SetActive(false);
            foreach (var lt in sectionLights) if (lt) lt.gameObject.SetActive(false);

            // =====================================================================
            // FINAL CLIMAX TITLE CARD — "THAT NIGHT"
            // =====================================================================
            ctx.SetHardBlack();
            ctx.HideBanner();
            ctx.ClearSubtitle();
            ctx.Audio.HardSilenceAll();
            ctx.Audio.PlayTitleSlamCold(0.95f);
            ctx.Director.SetCinematicLetterbox(false);
            yield return new WaitForSeconds(0.95f * ctx.DurationScale);

            ctx.Director.SetTitleCard(true);
            yield return new WaitForSeconds(4.2f * ctx.DurationScale);
            ctx.Director.SetTitleCard(false);
            ctx.Audio.HardSilenceAll();
        }

        static HingedOpening[] FindHouseEntranceDoors()
        {
            var found = new List<HingedOpening>(2);
            var doors = Object.FindObjectsByType<HingedOpening>(FindObjectsSortMode.None);
            for (int i = 0; i < doors.Length; i++)
            {
                string n = doors[i].name.ToLower();
                string d = doors[i].displayName != null ? doors[i].displayName.ToLower() : "";
                if (n.Contains("entrance door") || d.Contains("entrance door"))
                    found.Add(doors[i]);
            }
            return found.ToArray();
        }
    }
}
