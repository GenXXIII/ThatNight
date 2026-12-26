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
            new(-14.80f, 20.90f, 21.90f),
            new(-18.00f, 20.90f, 25.00f),
        };

        static readonly Vector3[] YardToForestSprintPath =
        {
            new( -0.35f, 20.90f,  8.85f), // Foot of wooden house stairs on the soil
            new( -0.42f, 20.90f,  8.20f), // Continue straight off the last step before curving into the yard
            new( -1.12f, 20.90f,  7.98f),
            new( -2.55f, 20.90f,  8.65f),
            new( -5.20f, 20.90f, 11.40f), // Racing past front yard corner
            new(-11.80f, 20.90f, 17.50f), // Passing west side of stilt house
            new(-19.50f, 20.90f, 24.00f), // Heading straight toward dark tree line
            new(-29.00f, 20.90f, 31.50f), // Crossing forest edge
            new(-42.00f, 20.90f, 41.00f), // Vanishing deep into dark woods
            new(-52.00f, 20.90f, 48.00f),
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
            var dancers       = new List<KhmerHumanAnimator>(18);
            var tableGuests   = new List<KhmerHumanAnimator>(20);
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
            // STAGE EVENING PARTY, HAPPY FREESTYLE DANCE FLOOR & BANQUET TABLE GUESTS
            // =====================================================================
            yield return ctx.BlackBeat(0.35f, () =>
            {
                ctx.HideBanner();
                ctx.ClearSubtitle();
                ctx.Light.ApplyEveningReception();
                // Smoothly crossfade into instrumental Neary Maksi right as Mom & Auntie Sreymom talk (clearly audible party background!)
                ctx.Audio.PlayKhmerDiscoEvening(0.42f, instantHit: false, lowPassHz: 4800f, fadeSpeed: 0.95f);
                ctx.Audio.PlayCrowdAmbience(0.44f);

                // Upstairs, Bopha & Vanna have changed into lighter evening clothes (zero neck jewelry!)
                cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.AfternoonRoyal_BurgundyGold);
                cast.SetCoupleNightEscapeAttire(true);
                cast.SetHeroNecklaceVisible(false);

                Color warmGold = new(1.0f, 0.83f, 0.61f);
                Color housePorchWarm = new(1.0f, 0.74f, 0.40f);
                SpawnLight("PartyChatKey",    new Vector3( 8.25f, 23.12f, -6.75f), 1.10f, 8.5f, warmGold);
                SpawnLight("DanceFloorKeyL",  new Vector3(10.80f, 24.20f, -2.50f), 1.28f, 12.5f, warmGold);
                SpawnLight("DanceFloorKeyR",  new Vector3(14.60f, 24.20f, -2.50f), 1.28f, 12.5f, warmGold);
                SpawnLight("BanquetHallGlow", new Vector3(-7.80f, 24.40f, -4.00f), 1.50f, 16.0f, warmGold);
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
                    motherFriend.partnerPhase = Mathf.PI;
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

                // 18 Happy Freestyle Party Dancers arranged in 9 lively facing partner pairs,
                // leaving a wide >= 1.85m dedicated OPEN dance space around MotherDanceSpot (-2.05, +0.50)
                // and FriendDanceSpot (-1.25, +1.25) so Mother & Auntie Sreymom NEVER clip into any dancer!
                Vector2[] happyDanceOffsets =
                {
                    // Pair 0 (front-left, well south of Mother)
                    new(-2.20f, -1.85f), new(-1.15f, -1.95f),
                    // Pair 1 (front-center)
                    new( 0.15f, -2.10f), new( 1.20f, -1.95f),
                    // Pair 2 (front-right)
                    new( 2.35f, -1.75f), new( 3.35f, -1.45f),
                    // Pair 3 (mid-center, clear east of Mother & Friend)
                    new( 0.25f, -0.55f), new( 1.30f, -0.45f),
                    // Pair 4 (mid-right)
                    new( 2.45f, -0.35f), new( 3.45f, -0.15f),
                    // Pair 5 (center-back, clear east of Friend)
                    new( 0.65f,  0.85f), new( 1.70f,  0.90f),
                    // Pair 6 (back-right)
                    new( 2.75f,  1.05f), new( 3.70f,  1.25f),
                    // Pair 7 (upper-center, clear north-east of Friend)
                    new( 0.35f,  2.20f), new( 1.40f,  2.30f),
                    // Pair 8 (upper-right)
                    new( 2.45f,  2.35f), new( 3.45f,  2.15f),
                };
                KhmerCharacterStyle[] dFemStyles = {
                    KhmerCharacterStyle.GuestFemale1_EmeraldBridesmaid, KhmerCharacterStyle.GuestFemale2_LotusPinkCousin,
                    KhmerCharacterStyle.GuestFemale3_PeacockBobFriend, KhmerCharacterStyle.GuestFemale4_MarigoldAuntKrama,
                    KhmerCharacterStyle.GuestFemale5_PurpleElderAunt
                };
                KhmerCharacterStyle[] dMaleStyles = {
                    KhmerCharacterStyle.GuestMale2_YoungFriendNavy, KhmerCharacterStyle.GuestMale3_UncleBurgundyKrama,
                    KhmerCharacterStyle.GuestMale4_YoungCousinOlive, KhmerCharacterStyle.GuestMale5_SeniorUncleGlasses,
                    KhmerCharacterStyle.GuestMale1_ElderAcharWhite
                };

                for (int d = 0; d < happyDanceOffsets.Length; d++)
                {
                    KhmerHumanAnimator g;
                    if (d < cast.CoreGuests.Count && cast.CoreGuests[d])
                    {
                        g = cast.CoreGuests[d];
                        g.gameObject.SetActive(true);
                    }
                    else
                    {
                        bool male = (d % 2 == 1);
                        var st = male ? dMaleStyles[d % dMaleStyles.Length] : dFemStyles[d % dFemStyles.Length];
                        g = cast.SpawnProcessionOnlyActor(male, st, $"Party Happy Dancer {d + 1}", phase: d * 0.47f, castShadows: d < 10, uniqueVariantId: 50 + d);
                    }
                    if (!g) continue;

                    Vector3 gp = DanceCenter + new Vector3(happyDanceOffsets[d].x, 0f, happyDanceOffsets[d].y);
                    gp.y = CinematicCameraRig.GroundHeightAt(gp.x, gp.z, SiteLayout.HillElevation) + 0.01f;
                    // Every dancer faces & smiles directly at their dance partner (pair index d^1) — nobody dances alone facing opposite way!
                    int partnerIdx = (d % 2 == 0) ? Mathf.Min(d + 1, happyDanceOffsets.Length - 1) : (d - 1);
                    Vector3 pp = DanceCenter + new Vector3(happyDanceOffsets[partnerIdx].x, 0f, happyDanceOffsets[partnerIdx].y);
                    pp.y = gp.y;
                    Vector3 toPartner = pp - gp; toPartner.y = 0f;
                    Quaternion facePartnerRot = toPartner.sqrMagnitude > 0.001f ? Quaternion.LookRotation(toPartner.normalized) : Quaternion.identity;

                    // Mirror the partner's weight shift, with a small timing offset between pairs.
                    g.partnerPhase = (d % 2) * Mathf.PI + .22f * Mathf.Sin(d / 2 * 1.7f);
                    g.mode = (d / 2) % 3 == 1 ? KhmerAnimMode.RomvongDance :
                        (d / 2) % 3 == 2 ? KhmerAnimMode.SaravanDance : KhmerAnimMode.HappyPartyDance;
                    g.emotion = KhmerEmotion.Joyful;
                    g.transform.SetPositionAndRotation(gp, facePartnerRot);
                    g.lookWorldPos = pp + Vector3.up * 1.48f;
                    dancers.Add(g);
                    // Dancer 1 is the male guest slot for S34_Guest_01 voice line
                    if (d == 1)
                    {
                        g.dialogueRole = DialogueSpeaker.Guest;
                        g.dialogueName = "Dancing Guest";
                    }
                }
                for (int i = happyDanceOffsets.Length; i < cast.CoreGuests.Count; i++)
                    if (cast.CoreGuests[i]) cast.CoreGuests[i].gameObject.SetActive(false);

                // Seat 20 lively wedding guests at the real round banquet tables across the reception marquee!
                tableGuests = SpawnSeatedBanquetTableGuests(cast, maxSeats: 20);
            });

            Vector3 houseFrontLook = new(0.85f, 23.85f, 13.40f);

            static void FacePartner(KhmerHumanAnimator actor, Vector3 target, float dt)
            {
                Vector3 direction = Vector3.ProjectOnPlane(target - actor.transform.position, Vector3.up);
                if (direction.sqrMagnitude > .001f)
                    actor.transform.rotation = Quaternion.RotateTowards(actor.transform.rotation,
                        Quaternion.LookRotation(direction), dt * 125f);
            }

            void UpdateHappyPartyDancers(float dt, bool livelyGroove, bool includeMotherAndFriend)
            {
                // Natural in-place happy partner freestyle dance (facing each other — gentle subtle rhythm sway, never spinning away!)
                if (livelyGroove)
                {
                    for (int i = 0; i < dancers.Count; i++)
                    {
                        var g = dancers[i];
                        if (!g || !g.gameObject.activeSelf) continue;
                        if (g.mode == KhmerAnimMode.HappyPartyDance || g.mode == KhmerAnimMode.SaravanDance || g.mode == KhmerAnimMode.RomvongDance || g.mode == KhmerAnimMode.ClapCheer)
                        {
                            int partnerIdx = (i % 2 == 0) ? Mathf.Min(i + 1, dancers.Count - 1) : (i - 1);
                            if (partnerIdx >= 0 && partnerIdx < dancers.Count && dancers[partnerIdx])
                            {
                                Vector3 pPos = dancers[partnerIdx].transform.position;
                                Vector3 toP = pPos - g.transform.position; toP.y = 0f;
                                if (toP.sqrMagnitude > 0.001f)
                                {
                                    // The pelvis supplies the sway. Rotating the root here slides both feet.
                                    g.transform.rotation = Quaternion.RotateTowards(g.transform.rotation,
                                        Quaternion.LookRotation(toP), dt * 135f);
                                    var partnerHead = dancers[partnerIdx].HeadBone;
                                    g.lookWorldPos = partnerHead ? partnerHead.position : pPos + Vector3.up * 1.48f;
                                }
                            }
                        }
                    }
                }
                if (includeMotherAndFriend)
                {
                    if (cast.Mother && motherFriend)
                    {
                        FacePartner(cast.Mother, motherFriend.transform.position, dt);
                        FacePartner(motherFriend, cast.Mother.transform.position, dt);
                    }
                    if (cast.Mother)
                    {
                        cast.Mother.mode = KhmerAnimMode.HappyPartyDance;
                        cast.Mother.emotion = KhmerEmotion.Joyful;
                        if (motherFriend) cast.Mother.lookWorldPos = motherFriend.transform.position + Vector3.up * 1.48f;
                    }
                    if (motherFriend)
                    {
                        motherFriend.mode = KhmerAnimMode.HappyPartyDance;
                        motherFriend.emotion = KhmerEmotion.Joyful;
                        if (cast.Mother) motherFriend.lookWorldPos = cast.Mother.transform.position + Vector3.up * 1.48f;
                    }
                }
            }

            float alarmStarted = -1f;
            void TurnAllPartyNpcsToStareAtTarget(float dt, Vector3 stareWorldPos, bool shockFreezeDancers = true)
            {
                if (alarmStarted < 0f) alarmStarted = Time.time;
                float sinceAlarm = Time.time - alarmStarted;
                for (int i = 0; i < dancers.Count; i++)
                {
                    var g = dancers[i];
                    if (!g || !g.gameObject.activeSelf) continue;
                    float delay = .12f + .58f * Mathf.Repeat(i * .618f, 1f);
                    if (sinceAlarm < delay) continue;
                    g.lookWorldPos = stareWorldPos;
                    if (sinceAlarm < delay + .16f) continue;
                    Vector3 toT = stareWorldPos - g.transform.position; toT.y = 0f;
                    if (toT.sqrMagnitude > 0.001f)
                        g.transform.rotation = Quaternion.RotateTowards(g.transform.rotation, Quaternion.LookRotation(toT), dt * (128f + 13f * (i % 5)));
                    if (shockFreezeDancers)
                    {
                        g.mode = i % 4 == 2 ? KhmerAnimMode.IdleWarm : KhmerAnimMode.ShockedGasp;
                        g.emotion = KhmerEmotion.Terrified;
                    }
                    g.lookWorldPos = stareWorldPos;
                }
                for (int i = 0; i < tableGuests.Count; i++)
                {
                    var tg = tableGuests[i];
                    if (!tg || !tg.gameObject.activeSelf || sinceAlarm < .35f + .8f * Mathf.Repeat(i * .73f, 1f)) continue;
                    // Seated banquet guests freeze & crane their heads/upper bodies directly toward the house & Bride running!
                    tg.mode = KhmerAnimMode.SeatedChairCalm;
                    tg.emotion = KhmerEmotion.Terrified;
                    tg.lookWorldPos = stareWorldPos;
                }
                if (motherFriend && motherFriend.gameObject.activeSelf && shockFreezeDancers)
                {
                    Vector3 toT = stareWorldPos - motherFriend.transform.position; toT.y = 0f;
                    if (toT.sqrMagnitude > 0.001f)
                        motherFriend.transform.rotation = Quaternion.Slerp(motherFriend.transform.rotation, Quaternion.LookRotation(toT.normalized), dt * 7f);
                    motherFriend.mode = KhmerAnimMode.ShockedGasp;
                    motherFriend.emotion = KhmerEmotion.Terrified;
                    motherFriend.pointWorldPos = null;
                    motherFriend.lookWorldPos = stareWorldPos;
                }
            }

            void ClearDancersFromCameraSightline(Vector3 camEye, Vector3 subjectPos)
            {
                Vector2 a = new(camEye.x, camEye.z);
                Vector2 b = new(subjectPos.x, subjectPos.z);
                Vector2 ab = b - a;
                float abLenSq = Mathf.Max(0.01f, ab.sqrMagnitude);
                for (int i = 0; i < dancers.Count; i++)
                {
                    var g = dancers[i];
                    if (!g || !g.gameObject.activeSelf) continue;
                    Vector2 p = new(g.transform.position.x, g.transform.position.z);
                    float tSeg = Mathf.Clamp01(Vector2.Dot(p - a, ab) / abLenSq);
                    Vector2 closest = a + ab * tSeg;
                    float distToLine = Vector2.Distance(p, closest);
                    float distToCam  = Vector2.Distance(p, a);
                    // Move any dancer close to the camera lens or blocking the line-of-sight cleanly behind Mother on the dance floor!
                    if (distToLine < 1.35f || distToCam < 2.25f)
                    {
                        float backX = 12.15f + (i % 4) * 0.92f;
                        float backZ = -2.35f - (i / 4) * 0.78f;
                        float gy = CinematicCameraRig.GroundHeightAt(backX, backZ, SiteLayout.HillElevation) + 0.01f;
                        g.transform.position = new Vector3(backX, gy, backZ);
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
                    new CinematicCue(0.04f, DialogueSpeaker.Guest,  "Auntie Sreymom", "What a joyful wedding, Sister! Everyone here can't stop saying how stunning Bopha looked today.", "S33_Friend_01"),
                    new CinematicCue(0.47f, DialogueSpeaker.Mother, "Mother",         "I'm so relieved, Sreymom... Vanna is such a gentle, caring boy. Seeing them this happy makes every bit of hard work worth it.", "S33_Mother_02"),
                };
                // Framed looking NE past Mother & Auntie Sreymom toward the spinning Romvong circle & Bass Towers in warm bokeh!
                Vector3 s33AP0 = new(6.85f, 22.42f, -7.45f);
                Vector3 s33AP1 = new(6.55f, 22.42f, -7.15f);
                Vector3 s33AP2 = new(6.28f, 22.42f, -6.85f);
                Vector3 s33ALook = new(8.30f, 22.28f, -5.50f);

                yield return ctx.RunDialogueShot("S33A_Party_MotherTalksFriend", 16.8f, s33ACues, (u, dt) =>
                {
                    UpdateHappyPartyDancers(dt, livelyGroove: true, includeMotherAndFriend: false);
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
                    new CinematicCue(0.07f, DialogueSpeaker.Guest, "Auntie Sreymom", "They really are made for each other! They're upstairs changing clothes right now, aren't they?", "S33_Friend_03"),
                };
                Vector3 s33BP0 = new(10.05f, 22.40f, -6.75f);
                Vector3 s33BP1 = new( 9.85f, 22.41f, -6.58f);
                Vector3 s33BP2 = new( 9.65f, 22.42f, -6.42f);

                yield return ctx.RunDialogueShot("S33B_Party_UpstairsChangingMention", 5.8f, s33BCues, (u, dt) =>
                {
                    UpdateHappyPartyDancers(dt, livelyGroove: true, includeMotherAndFriend: false);
                    float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                    Vector3 eye = CinematicCameraRig.EvaluateBezier(s33BP0, s33BP1, s33BP2, e);
                    Vector3 look = MotherChatSpot + new Vector3(0.25f, 1.40f, -0.10f);
                    cam.SetLensTrack(Mathf.Lerp(42f, 46f, e), eye, look, focusRange: 2.4f, bokehStrength: 0.38f);
                    cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
                }, captureAtU: 0.50f);

                // =====================================================================
                // SHOT 34A — CAMERA CUTS TO HAPPY FREESTYLE DANCING CROWD! [4.2s]
                // Neary Maksi (instrumental) rises smoothly from lower talk level -> NORMAL lively dance volume!
                // =====================================================================
                ctx.Audio.PlayKhmerDiscoEvening(0.78f, instantHit: false, lowPassHz: 22000f, fadeSpeed: 1.5f);
                ctx.Audio.PlayCrowdAmbience(0.42f);
                Vector3 dCrowdP0 = new( 9.40f, 22.85f, -6.45f);
                Vector3 dCrowdP1 = new(12.20f, 22.72f, -6.85f);
                Vector3 dCrowdP2 = new(15.20f, 22.65f, -6.10f);
                yield return ctx.RunShot("S34A_Party_HappyDancingCrowd", 4.2f, (u, dt) =>
                {
                    UpdateHappyPartyDancers(dt, livelyGroove: true, includeMotherAndFriend: false);
                    float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                    Vector3 eye = CinematicCameraRig.EvaluateBezier(dCrowdP0, dCrowdP1, dCrowdP2, e);
                    Vector3 look = DanceCenter + new Vector3(0.30f, 1.32f, 0.45f);
                    cam.SetLensTrack(Mathf.Lerp(30f, 34f, e), eye, look, focusRange: 6.5f, bokehStrength: 0.16f);
                    cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.0045f, rollAmp: 0.09f);
                }, captureAtU: 0.50f);

                // =====================================================================
                // SHOT 34B — DANCING GUESTS CALL BOTH MOTHER & SREYMOM -> WALK TO HAPPY DANCE FLOOR [16.2s]
                // Clips: S34_Guest_01 (6.68s), S34_Friend_02 (4.63s), S34_Mother_03 (3.46s)
                // =====================================================================
                var s34Cues = new[]
                {
                    new CinematicCue(0.03f, DialogueSpeaker.Guest,  "Dancing Guest",  "Auntie! Auntie Sreymom! This song is so fun—come join us and dance!", "S34_Guest_01"),
                    new CinematicCue(0.46f, DialogueSpeaker.Guest,  "Auntie Sreymom", "Haha! Hear how lively it is, Sister? Come on, let's go dance!", "S34_Friend_02"),
                    new CinematicCue(0.76f, DialogueSpeaker.Mother, "Mother",         "Alright, alright, we're coming! Save some room for us!", "S34_Mother_03"),
                };
                Vector3 s34P0 = new(6.80f, 22.80f, -8.35f);
                Vector3 s34P1 = new(7.95f, 22.76f, -7.25f);
                Vector3 s34P2 = new(9.15f, 22.72f, -6.10f);

                yield return ctx.RunDialogueShot("S34_Party_GuestsCallWalk", 16.2f, s34Cues, (u, dt) =>
                {
                    // Only the speaking guest briefly calls out to Mother & Sreymom, then jumps right back into HappyPartyDance;
                    // ALL other 17 dancers keep dancing non-stop the entire time!
                    if (dancers.Count > 1 && dancers[1])
                    {
                        if (u < s34Cues[1].StartU)
                        {
                            dancers[1].mode = KhmerAnimMode.StandingConverse;
                            FacePartner(dancers[1], MotherChatSpot, dt);
                            dancers[1].lookWorldPos = MotherChatSpot + Vector3.up * 1.48f;
                        }
                        else
                        {
                            dancers[1].mode = KhmerAnimMode.HappyPartyDance;
                            dancers[1].lookWorldPos = null;
                        }
                    }
                    UpdateHappyPartyDancers(dt, livelyGroove: true, includeMotherAndFriend: false);

                    if (u < 0.56f)
                    {
                        Vector3 guest = dancers.Count > 1 && dancers[1] ? dancers[1].transform.position : DanceCenter;
                        if (cast.Mother) cast.Mother.lookWorldPos = (u < s34Cues[1].StartU ? guest : FriendChatSpot) + Vector3.up * 1.48f;
                        if (motherFriend) motherFriend.lookWorldPos = (u < s34Cues[1].StartU ? guest : MotherChatSpot) + Vector3.up * 1.48f;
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
                            cast.Mother.mode = wU < 0.96f ? KhmerAnimMode.WalkNatural : KhmerAnimMode.HappyPartyDance;
                            cast.Mother.transform.position = mp;
                            FacePartner(cast.Mother, wU < .90f ? MotherDanceSpot : fp, dt);
                            cast.Mother.lookWorldPos = (wU < .82f ? DanceCenter : fp) + Vector3.up * 1.42f;
                        }
                        if (motherFriend)
                        {
                            motherFriend.mode = wU < 0.96f ? KhmerAnimMode.WalkNatural : KhmerAnimMode.HappyPartyDance;
                            motherFriend.transform.position = fp;
                            FacePartner(motherFriend, wU < .90f ? FriendDanceSpot : mp, dt);
                            motherFriend.lookWorldPos = (wU < .82f ? DanceCenter : mp) + Vector3.up * 1.42f;
                        }
                    }

                    float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                    Vector3 eye = CinematicCameraRig.EvaluateBezier(s34P0, s34P1, s34P2, e);
                    Vector3 look = Vector3.Lerp(new Vector3(9.8f, 22.25f, -4.2f), DanceCenter + new Vector3(0.2f, 1.34f, 0.8f), e);
                    cam.SetLensTrack(Mathf.Lerp(31f, 34f, e), eye, look, focusRange: 6.0f, bokehStrength: 0.16f);
                    cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
                });

                // =====================================================================
                // SHOTS 35A / 35B / 35C — HAPPY FREESTYLE PARTY IN FRONT OF BASS -> DOORWAY DREAD!
                // =====================================================================
                ctx.Audio.PlayKhmerDiscoEvening(0.80f, instantHit: false, lowPassHz: 22000f, fadeSpeed: 1.4f);
                if (cast.Mother) { cast.Mother.mode = KhmerAnimMode.HappyPartyDance; cast.Mother.lookWorldPos = DanceCenter + Vector3.up * 1.38f; }
                if (motherFriend) { motherFriend.mode = KhmerAnimMode.HappyPartyDance; motherFriend.lookWorldPos = DanceCenter + Vector3.up * 1.38f; }

                // 35A (5.0s): Smooth sweep across the 20 happy party dancers & Towering Bass Stacks!
                yield return ctx.RunShot("S35A_Party_DanceCircleOrbit", 5.0f, (u, dt) =>
                {
                    UpdateHappyPartyDancers(dt, livelyGroove: true, includeMotherAndFriend: true);
                    float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                    Vector3 eye = CinematicCameraRig.EvaluateOrbit(DanceCenter, 5.45f, 5.05f, 232f, 298f, 2.02f, 1.88f, e);
                    Vector3 look = DanceCenter + new Vector3(0.15f, 1.34f, 0.65f);
                    cam.SetLensTrack(30f, eye, look, focusRange: 7.2f, bokehStrength: 0.15f);
                    cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.0045f, rollAmp: 0.09f);
                });

                // 35B (4.4s): Warm medium close-up on Mother & Auntie Sreymom dancing happily side by side
                Vector3 m35P0 = new(12.67f, 22.42f, -3.74f);
                Vector3 m35P1 = new(12.46f, 22.41f, -3.80f);
                Vector3 m35P2 = new(12.25f, 22.40f, -3.85f);
                yield return ctx.RunShot("S35B_Party_MotherFriendDance", 4.4f, (u, dt) =>
                {
                    UpdateHappyPartyDancers(dt, livelyGroove: true, includeMotherAndFriend: true);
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

                // 35C (6.0s): Elevated wide festive night marquee (dancers + seated banquet guests!) -> porch light flickers & doors creak open!
                Vector3 w35P0 = new(16.10f, 23.38f, -6.20f);
                Vector3 w35P1 = new(15.25f, 23.28f, -5.45f);
                Vector3 w35P2 = new(14.40f, 23.18f, -4.65f);
                bool doorsOpenedEarly = false;

                yield return ctx.RunShot("S35C_Party_WideFestiveNight", 6.0f, (u, dt) =>
                {
                    UpdateHappyPartyDancers(dt, livelyGroove: true, includeMotherAndFriend: true);
                    if (!doorsOpenedEarly && u > 0.56f)
                    {
                        doorsOpenedEarly = true;
                        ctx.Audio.SetHorrorDrone(0.24f);
                        ctx.Audio.PlayDoorCreakOpen(0.60f);
                        ctx.Audio.PlayRumble(0.28f);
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

                // Scene boundary (Evening Party & Dance -> Horror Alert & Bride Escape)
                if (ctx.ConsumeSceneSkip())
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

            // Clear dancers cleanly behind Mother & Auntie Sreymom (NEVER pushing anyone into the NW camera sightline!)
            ClearDancersFromCameraSightline(new Vector3(9.20f, 22.38f, 0.05f), MotherDanceSpot);
            ClearDancersFromCameraSightline(new Vector3(9.20f, 22.40f, -1.15f), MotherDanceSpot);

            // =====================================================================
            // SHOT 36 — AUNTIE SREYMOM SPOTS BOPHA AT THE DOORWAY & ALERTS MOTHER! [5.6s]
            // PURE SINGLE DARK SCARY SOUND ONLY (30% -> 70% through Village Find, 80-90% on Title!)
            // Party NPCs keep dancing in the background until MOM SCREAMS in S37B!
            // Clip: S36_FriendAlert_01 (4.85s)
            // =====================================================================
            ctx.Audio.DuckMusic(0f);
            ctx.Audio.DuckAmbience(0f);
            ctx.Audio.SetHorrorDrone(0f);
            ctx.Audio.SetScaryEscalation(0.30f, fadeSpeed: 0.35f);
            cam.TriggerImpulse(0.032f, 1.9f, 3.8f);
            var s36Cues = new[]
            {
                new CinematicCue(0.05f, DialogueSpeaker.Guest, "Auntie Sreymom", "Wait—Sister!! Look up at the house!! What is wrong with Bopha?!", "S36_FriendAlert_01"),
            };
            // Front-facing NW -> SE horror close-up so BOTH Auntie Sreymom's pointing arm/terrified face & Mother's gasp are 100% clear!
            Vector3 s36P0 = new(9.20f, 22.38f,  0.05f);
            Vector3 s36P1 = new(9.42f, 22.39f, -0.18f);
            Vector3 s36P2 = new(9.64f, 22.40f, -0.40f);

            yield return ctx.RunDialogueShot("S36_Horror_FriendAlertsMother", 5.6f, s36Cues, (u, dt) =>
            {
                // Party guests keep dancing happily in background until Mom screams in S37B!
                UpdateHappyPartyDancers(dt, livelyGroove: true, includeMotherAndFriend: false);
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
            // SHOT 37A — BRIDE ALREADY AT MIDDLE OF STAIRS -> CUT/PAN UP TO GROOM BURSTING OUT DOOR! [5.0s]
            // Part 1 (u < 0.52): Bopha ALREADY halfway down the wooden stairs (mid-landing -> lower steps) in trance!
            // Part 2 (u >= 0.52): Crisp horror reveal up at the open upper doorway as Vanna bursts out chasing her!
            // =====================================================================
            float yardSprintLen = CinematicCameraRig.MeasureSplineLength(YardToForestSprintPath);
            cast.SetCoupleNightEscapeAttire(true);
            // Reveal Bopha's mysterious antique heirloom necklace right as she flees down the stairs in trance!
            cast.SetHeroNecklaceVisible(true);

            // Focused cold-amber porch & mid-stair rim lights so both Bopha on mid-stairs & Vanna at doorway read crisply!
            SpawnLight("TranceVerandaKey", new Vector3(2.25f, 24.85f, 12.10f), 1.55f, 6.8f, new Color(0.92f, 0.86f, 0.78f));
            SpawnLight("TranceMidStairKey", new Vector3(0.45f, 23.25f, 9.60f), 1.45f, 6.5f, new Color(0.86f, 0.88f, 0.96f));

            if (cast.Bride)
            {
                cast.Bride.gameObject.SetActive(true);
                cast.Bride.enableFootIK = true;
                cast.Bride.dignifiedGait = false;
                cast.Bride.mode = KhmerAnimMode.TranceWalkAndBolt;
                cast.Bride.emotion = KhmerEmotion.Entranced;
                cast.Bride.lookWorldPos = null;
                Vector3 midP = CinematicCameraRig.SampleSmoothSpline(MorningWeddingSection.HouseStairPath, 0.44f, out Vector3 midDir);
                midP.y = SampleStairTopY(midP.x, midP.z, midP.y);
                cast.Bride.transform.SetPositionAndRotation(midP, Quaternion.LookRotation(new Vector3(midDir.x, 0f, midDir.z).normalized));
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
                Vector3 g0 = MorningWeddingSection.HouseStairPath[0] + new Vector3(-0.30f, 0f, 0.50f);
                g0.y = SampleStairTopY(g0.x, g0.z, MorningWeddingSection.HouseStairPath[0].y);
                cast.Groom.transform.SetPositionAndRotation(g0, Quaternion.Euler(0f, 152f, 0f));
                cast.Groom.ResetMotionTracking();
                cast.Groom.SnapPoseImmediate();
            }

            // Pure single dark scary escalation rising smoothly (~38%) — zero other SFX or music!
            ctx.Audio.SetScaryEscalation(0.38f, fadeSpeed: 0.22f);
            cam.TriggerImpulse(0.028f, -1.8f, 3.6f);

            // Part 1 camera: focused unobstructed view of Bride ALREADY at the middle of the wooden stairs!
            Vector3 s37MidCam0 = new(-0.55f, 23.15f, 8.20f);
            Vector3 s37MidCam1 = new(-0.78f, 22.98f, 7.85f);
            // Part 2 camera: crisp horror cut up to the open upper stilt-house doorway as Groom bursts out!
            Vector3 s37DoorCam0 = new(1.92f, 24.72f, 11.10f);
            Vector3 s37DoorCam1 = new(1.78f, 24.58f, 10.65f);
            bool cutToGroomDoorTriggered = false;

            ctx.SetSubtitle(DialogueSpeaker.Groom, "Vanna", "Bopha!! Stop—wake up!! Where are you running?!", "S37_GroomChase_01");
            yield return ctx.RunShot("S37A_Horror_TranceDoorwayCloseUp", 5.0f, (u, dt) =>
            {
                // Bride is ALREADY halfway down the stairs (0.44 -> 0.62) rushing downward in eerie trance!
                float bStairU = Mathf.Lerp(0.44f, 0.62f, Mathf.SmoothStep(0f, 1f, u));
                Vector3 bp = CinematicCameraRig.SampleSmoothSpline(MorningWeddingSection.HouseStairPath, bStairU, out Vector3 bDir);
                bp.y = SampleStairTopY(bp.x, bp.z, bp.y);
                if (cast.Bride)
                {
                    cast.Bride.mode = u < 0.35f ? KhmerAnimMode.TranceWalkAndBolt : KhmerAnimMode.RunStairsDown;
                    cast.Bride.emotion = KhmerEmotion.Entranced;
                    cast.Bride.transform.SetPositionAndRotation(bp, Quaternion.LookRotation(new Vector3(bDir.x, 0f, bDir.z).normalized));
                }
                // Yard guests keep dancing until Mom screams in S37B!
                UpdateHappyPartyDancers(dt, livelyGroove: true, includeMotherAndFriend: false);

                // Groom bursts out of the open upper house doorway during Part 2 (u >= 0.46) lunging after Bride!
                if (cast.Groom)
                {
                    float gProg = Mathf.Clamp01((u - 0.42f) / 0.58f);
                    Vector3 gp = gProg < 0.38f
                        ? Vector3.Lerp(MorningWeddingSection.HouseStairPath[0] + new Vector3(-0.30f, 0f, 0.52f), MorningWeddingSection.HouseStairPath[0], gProg / 0.38f)
                        : CinematicCameraRig.SampleSmoothSpline(MorningWeddingSection.HouseStairPath, Mathf.Lerp(0.0f, 0.14f, (gProg - 0.38f) / 0.62f), out _);
                    gp.y = SampleStairTopY(gp.x, gp.z, MorningWeddingSection.HouseStairPath[0].y);
                    Vector3 toBride = (bp - gp); toBride.y = 0f;
                    if (toBride.sqrMagnitude < 1e-4f) toBride = Vector3.back;
                    cast.Groom.mode = KhmerAnimMode.PanickedChaseReach;
                    cast.Groom.emotion = KhmerEmotion.Terrified;
                    cast.Groom.pointWorldPos = bp + Vector3.up * 1.28f;
                    cast.Groom.lookWorldPos = bp + Vector3.up * 1.42f;
                    cast.Groom.transform.SetPositionAndRotation(gp, Quaternion.LookRotation(toBride.normalized));
                }

                cam.SetGrade(horrorBlend: Mathf.Lerp(0.30f, 0.52f, u), warmthShift: -0.15f, exposure: 1.02f);

                if (u < 0.52f)
                {
                    // Part 1: Frame Bride already at the middle of the wooden stairs!
                    float p1 = u / 0.52f;
                    Vector3 eye = Vector3.Lerp(s37MidCam0, s37MidCam1, CinematicCameraRig.CinemaEase(p1, 0.20f));
                    Vector3 bHead = (cast.Bride && cast.Bride.HeadBone) ? cast.Bride.HeadBone.position : bp + Vector3.up * 1.44f;
                    cam.SetLensTrack(Mathf.Lerp(44f, 52f, p1), eye, bHead, focusRange: 2.2f, bokehStrength: 0.34f);
                    cam.SetCinemaPose(eye, bHead + Vector3.down * 0.06f, Time.time, swayAmp: 0.006f, rollAmp: 0.14f, dutchDeg: Mathf.Lerp(-1.4f, -2.4f, p1));
                }
                else
                {
                    // Part 2: Snap up to open doorway revealing Groom bursting out after her!
                    if (!cutToGroomDoorTriggered)
                    {
                        cutToGroomDoorTriggered = true;
                        cam.ForceSnapNextFrame();
                        cam.TriggerImpulse(0.022f, 1.4f, 3.0f);
                    }
                    float p2 = (u - 0.52f) / 0.48f;
                    Vector3 eye = Vector3.Lerp(s37DoorCam0, s37DoorCam1, CinematicCameraRig.CinemaEase(p2, 0.20f));
                    Vector3 gHead = (cast.Groom && cast.Groom.HeadBone) ? cast.Groom.HeadBone.position : MorningWeddingSection.HouseStairPath[0] + Vector3.up * 1.50f;
                    cam.SetLensTrack(Mathf.Lerp(46f, 54f, p2), eye, gHead, focusRange: 2.2f, bokehStrength: 0.36f);
                    cam.SetCinemaPose(eye, gHead + Vector3.down * 0.06f, Time.time, swayAmp: 0.007f, rollAmp: 0.16f, dutchDeg: Mathf.Lerp(1.6f, 2.8f, p2));
                }
            }, captureAtU: 0.32f);
            ctx.ClearSubtitle();

            // =====================================================================
            // SHOT 37B — CUT TO MOTHER'S FACE AS BRIDE REACHES LOWER HALF OF STAIRS; MOTHER SCREAMS AND SPRINTS [6.0s]
            // Clip: S37_MotherScream_02 (5.37s); Groom calls out in S37A.
            // =====================================================================
            bool motherScreamTriggered = false;
            bool cutToSideMother = false;
            bool cutBehindMother = false;
            const float motherRunHeadStart = 0.55f;
            float motherSprintLen = CinematicCameraRig.MeasureSplineLength(MotherSprintToHousePath);
            var s37BCues = new[]
            {
                new CinematicCue(0.02f, DialogueSpeaker.Mother, "Mother", "BOPHA!! VANNA!! WHAT HAPPENED?! STOP!! COME BACK!!", "S37_MotherScream_02"),
            };

            void PlaceCoupleBoltingDownAndOut(float uNorm)
            {
                // Bride begins on the lower half of the stairs at the Mother camera cut.
                // The couple finishes the stairs while Mother is already running.
                const float brideLeavesStairsU = 0.20f;
                const float groomLeavesStairsU = 0.34f;
                if (cast.Bride)
                {
                    if (uNorm < brideLeavesStairsU)
                    {
                        float bu = Mathf.Lerp(0.62f, 1.0f, Mathf.Clamp01(uNorm / brideLeavesStairsU));
                        Vector3 p = CinematicCameraRig.SampleSmoothSpline(MorningWeddingSection.HouseStairPath, bu, out Vector3 d);
                        p.y = SampleStairTopY(p.x, p.z, p.y);
                        cast.Bride.mode = KhmerAnimMode.RunStairsDown;
                        cast.Bride.emotion = KhmerEmotion.Entranced;
                        cast.Bride.transform.SetPositionAndRotation(p, Quaternion.LookRotation(new Vector3(d.x, 0f, d.z).normalized));
                    }
                    else
                    {
                        float dist = (uNorm - brideLeavesStairsU) * 26.0f;
                        Vector3 p = CinematicCameraRig.SampleSplineAtDistance(YardToForestSprintPath, Mathf.Min(dist, yardSprintLen), out Vector3 d);
                        p.y = SiteLayout.HillHeight(p.x, p.z) + 0.01f;
                        cast.Bride.mode = KhmerAnimMode.SprintRun;
                        cast.Bride.emotion = KhmerEmotion.Entranced;
                        cast.Bride.transform.SetPositionAndRotation(p, Quaternion.LookRotation(d));
                    }
                }
                if (cast.Groom)
                {
                    if (uNorm < groomLeavesStairsU)
                    {
                        float gu = Mathf.Lerp(0.14f, 1.0f, Mathf.Clamp01(uNorm / groomLeavesStairsU));
                        Vector3 p = CinematicCameraRig.SampleSmoothSpline(MorningWeddingSection.HouseStairPath, gu, out Vector3 d);
                        p.y = SampleStairTopY(p.x, p.z, p.y);
                        cast.Groom.mode = KhmerAnimMode.RunStairsDown;
                        cast.Groom.emotion = KhmerEmotion.Terrified;
                        cast.Groom.transform.SetPositionAndRotation(p, Quaternion.LookRotation(new Vector3(d.x, 0f, d.z).normalized));
                    }
                    else
                    {
                        float dist = (uNorm - groomLeavesStairsU) * 27.0f;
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

            ctx.Audio.SetScaryEscalation(0.44f, fadeSpeed: 0.22f);
            yield return ctx.RunDialogueShot("S37B_Horror_BrideGroomRunFromHouse", 6.0f, s37BCues, (u, dt) =>
            {
                PlaceCoupleBoltingDownAndOut(u);
                Vector3 liveBrideLook = cast.Bride ? cast.Bride.transform.position + Vector3.up * 1.38f : houseFrontLook;

                if (!motherScreamTriggered)
                {
                    motherScreamTriggered = true;
                    if (cast.Mother)
                    {
                        cast.Mother.dignifiedGait = false;
                        cast.Mother.ResetMotionTracking();
                    }
                    cam.ForceSnapNextFrame();
                    ctx.Audio.SetScaryEscalation(0.46f, fadeSpeed: 0.22f);
                    cam.TriggerImpulse(0.058f, -3.6f, 7.8f);
                }
                // Guests freeze on the same frame as Mother's scream and pursuit.
                TurnAllPartyNpcsToStareAtTarget(dt, liveBrideLook, shockFreezeDancers: true);
                if (cast.Mother)
                {
                    cast.Mother.mode = KhmerAnimMode.SprintRun;
                    cast.Mother.emotion = KhmerEmotion.Terrified;
                    cast.Mother.lookTarget = null;
                    cast.Mother.pointWorldPos = null;
                    cast.Mother.lookWorldPos = liveBrideLook;
                    Vector3 runPos = CinematicCameraRig.SampleSplineAtDistance(MotherSprintToHousePath,
                        motherSprintLen * motherRunHeadStart * u, out Vector3 runDir);
                    runPos.y = SiteLayout.HillHeight(runPos.x, runPos.z) + 0.01f;
                    cast.Mother.transform.SetPositionAndRotation(runPos, Quaternion.LookRotation(runDir));
                }
                Vector3 momHead = (cast.Mother && cast.Mother.HeadBone) ? cast.Mother.HeadBone.position : MotherDanceSpot + Vector3.up * 1.48f;
                Vector3 motherToBride = liveBrideLook - momHead;
                motherToBride.y = 0f;
                if (motherToBride.sqrMagnitude < 0.001f) motherToBride = Vector3.forward;
                motherToBride.Normalize();
                Vector3 motherRight = Vector3.Cross(Vector3.up, motherToBride).normalized;
                Vector3 motherPos = cast.Mother ? cast.Mother.transform.position : MotherDanceSpot;
                if (u < 0.24f)
                {
                    Vector3 frontEye = motherPos + motherToBride * 2.75f + motherRight * 0.42f + Vector3.up * 1.60f;
                    if (u < 0.02f) ClearDancersFromCameraSightline(frontEye, motherPos);
                    cam.SetLensTrack(46f, frontEye, momHead, focusRange: 2.8f, bokehStrength: 0.28f);
                    cam.SetCinemaPose(frontEye, momHead, Time.time, swayAmp: 0.011f, rollAmp: 0.25f, dutchDeg: -2.0f);
                }
                else if (u < 0.68f)
                {
                    if (!cutToSideMother)
                    {
                        cutToSideMother = true;
                        cam.ForceSnapNextFrame();
                    }
                    // Follow Mother's sprint from the side while the couple curves away below the stairs.
                    // The turn stays outside this shot's field of view.
                    Vector3 travelDir = cast.Mother ? cast.Mother.transform.forward : motherToBride;
                    Vector3 travelRight = Vector3.Cross(Vector3.up, travelDir).normalized;
                    Vector3 sideEye = motherPos + travelRight * 2.28f - travelDir * 0.12f + Vector3.up * 1.55f;
                    cam.SetLensTrack(37f, sideEye, momHead, focusRange: 2.6f, bokehStrength: 0.30f);
                    cam.SetCinemaPose(sideEye, momHead, Time.time, swayAmp: 0.012f, rollAmp: 0.24f, dutchDeg: 1.3f);
                }
                else
                {
                    if (!cutBehindMother)
                    {
                        cutBehindMother = true;
                        cam.ForceSnapNextFrame();
                    }
                    Vector3 travelDir = cast.Mother ? cast.Mother.transform.forward : motherToBride;
                    Vector3 travelRight = Vector3.Cross(Vector3.up, travelDir).normalized;
                    Vector3 behindEye = motherPos - travelDir * 2.80f + travelRight * 0.48f + Vector3.up * 1.52f;
                    Vector3 housewardLook = motherPos + travelDir * 4.20f + Vector3.up * 1.30f;
                    cam.SetLensTrack(40f, behindEye, momHead, focusRange: 5.0f, bokehStrength: 0.17f);
                    cam.SetChaseHandheldPose(behindEye, housewardLook, Time.time, strideSpeed: 4.3f,
                        bankDeg: 1.2f, dutchDeg: -2.0f, panicAmp: 0.75f);
                }
            }, captureAtU: 0.78f);

            // =====================================================================
            // SHOT 38 — MOTHER'S CONTINUOUS SPRINT ACROSS THE YARD [5.6s]
            // Clip: S38_MotherRun_01 (5.22s)
            // =====================================================================
            if (cast.Mother)
            {
                cast.Mother.dignifiedGait = false;
                cast.Mother.mode = KhmerAnimMode.SprintRun;
                cast.Mother.emotion = KhmerEmotion.Terrified;
                cast.Mother.ResetMotionTracking();
            }
            ctx.Audio.SetScaryEscalation(0.48f, fadeSpeed: 0.20f);
            var s38Cues = new[]
            {
                new CinematicCue(0.06f, DialogueSpeaker.Mother, "Mother", "WAIT FOR MOM!! BOPHA!! DON'T RUN THAT WAY!!", "S38_MotherRun_01"),
            };

            yield return ctx.RunDialogueShot("S38_Horror_MotherRunsSameSpeed", 5.6f, s38Cues, (u, dt) =>
            {
                float mDist = motherSprintLen * Mathf.Lerp(motherRunHeadStart, 1f, Mathf.Clamp01(u));
                Vector3 mp = CinematicCameraRig.SampleSplineAtDistance(MotherSprintToHousePath, mDist, out Vector3 mFwd);
                mp.y = SiteLayout.HillHeight(mp.x, mp.z) + 0.01f;
                if (cast.Mother)
                {
                    cast.Mother.mode = KhmerAnimMode.SprintRun;
                    cast.Mother.emotion = KhmerEmotion.Terrified;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(mFwd));
                }

                float coupleBaseDist = 20.8f + u * 18.2f;
                if (cast.Bride)
                {
                    Vector3 bp = CinematicCameraRig.SampleSplineAtDistance(YardToForestSprintPath, Mathf.Min(coupleBaseDist, yardSprintLen), out Vector3 bFwd);
                    bp.y = SiteLayout.HillHeight(bp.x, bp.z) + 0.01f;
                    cast.Bride.mode = KhmerAnimMode.SprintRun;
                    cast.Bride.transform.SetPositionAndRotation(bp, Quaternion.LookRotation(bFwd));
                    TurnAllPartyNpcsToStareAtTarget(dt, bp + Vector3.up * 1.38f, shockFreezeDancers: true);
                }
                if (cast.Groom)
                {
                    Vector3 gp = CinematicCameraRig.SampleSplineAtDistance(YardToForestSprintPath, Mathf.Min(Mathf.Max(0f, coupleBaseDist - 3.0f), yardSprintLen), out Vector3 gFwd);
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
            ctx.Audio.SetScaryEscalation(0.50f, fadeSpeed: 0.18f);
            cam.TriggerImpulse(0.036f, -2.4f, 4.2f);
            var s39Cues = new[]
            {
                new CinematicCue(0.04f, DialogueSpeaker.Mother, "Mother", "NO!! NOT INTO THE DARK FOREST!!", "S39_MotherForest_01"),
                new CinematicCue(0.43f, DialogueSpeaker.Mother, "Mother", "SOMEBODY HELP US!! PLEASE—THEY RAN STRAIGHT INTO THE WOODS!!", "S39_MotherForest_02"),
            };

            yield return ctx.RunDialogueShot("S39_Horror_MotherGlancesForest", 8.8f, s39Cues, (u, dt) =>
            {
                ctx.Light.BlendSupernaturalShift(Mathf.SmoothStep(0f, 1f, u));

                float startDist = Mathf.Min(yardSprintLen, 39.0f);
                float endDist   = yardSprintLen;
                float bDist = Mathf.Lerp(startDist, endDist, u);
                float gDist = Mathf.Lerp(Mathf.Max(0f, startDist - 3.0f), Mathf.Max(0f, endDist - 3.0f), u);

                Vector3 bp = CinematicCameraRig.SampleSplineAtDistance(YardToForestSprintPath, bDist, out Vector3 bFwd);
                bp.y = SiteLayout.HillHeight(bp.x, bp.z) + 0.01f;
                Vector3 gp = CinematicCameraRig.SampleSplineAtDistance(YardToForestSprintPath, gDist, out Vector3 gFwd);
                gp.y = SiteLayout.HillHeight(gp.x, gp.z) + 0.01f;

                if (cast.Bride)
                {
                    cast.Bride.mode = KhmerAnimMode.SprintRun;
                    cast.Bride.transform.SetPositionAndRotation(bp, Quaternion.LookRotation(bFwd));
                    TurnAllPartyNpcsToStareAtTarget(dt, bp + Vector3.up * 1.38f, shockFreezeDancers: true);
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

            // Scene boundary (Horror Alert & Bride Escape -> Midnight Forest Search)
            ctx.ConsumeSceneSkip();

            // =====================================================================
            // SHOTS 40A / 40B / 40C — VOLUMETRIC FLASHLIGHT FOREST SEARCH & CLUE DISCOVERY!
            // =====================================================================
            var searchers = new List<ForestSearcher>(11);
            DynamicFlashlightBeam motherBeam = null;
            Light searchMoonFill = null;
            GameObject droppedOrnamentGo = null;
            Vector3 clueWorldPos = MiddleForestCenter + new Vector3(-2.10f, 0f, 1.85f);
            clueWorldPos.y = SiteLayout.HillHeight(clueWorldPos.x, clueWorldPos.z) + 0.012f;

            yield return ctx.BlackBeat(0.32f, () =>
            {
                foreach (var lt in sectionLights)
                    if (lt) lt.gameObject.SetActive(false);

                ctx.Light.ApplyMoonlitHorrorForest();
                ctx.Audio.DuckMusic(0f);
                ctx.Audio.DuckAmbience(0f);
                ctx.Audio.SetHorrorDrone(0f);
                ctx.Audio.SetScaryEscalation(0.50f, fadeSpeed: 0.18f);

                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                cast.CleanupProcessionOnlyCast();

                // Bride & Groom have completely vanished into the dark midnight forest (Story Canon!)
                if (cast.Bride) cast.Bride.gameObject.SetActive(false);
                if (cast.Groom) cast.Groom.gameObject.SetActive(false);

                SpawnLight("ForestMoonMistKey", MiddleForestCenter + new Vector3(0f, 10.0f, 0f), 0.14f, 36.0f, new Color(0.32f, 0.50f, 0.76f));
                searchMoonFill = SpawnLight("ForestSearchMoonFill", clueWorldPos + Vector3.up * 2.8f,
                    1.45f, 11.0f, new Color(0.52f, 0.66f, 0.82f));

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
                    new(-5.4f, -4.8f), new( 5.0f, -5.9f), new(-9.8f,  0.8f), new( 8.8f,  2.4f), new(-3.6f,  4.8f),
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

            float ForestSearchProgress(int index, float uTotal)
            {
                float stagger = Mathf.Min(index * 0.025f, 0.25f);
                return Mathf.Clamp01((uTotal - stagger) / (1f - stagger));
            }

            void UpdateForestSearchers(float uTotal)
            {
                for (int i = 0; i < searchers.Count; i++)
                {
                    var s = searchers[i];
                    if (!s.Anim) continue;
                    Vector3 p = Vector3.Lerp(s.StartPos, s.EndPos, ForestSearchProgress(i, uTotal));
                    p.y = SiteLayout.HillHeight(p.x, p.z) + 0.01f;
                    Vector3 dir = (s.EndPos - s.StartPos); dir.y = 0f;
                    s.Anim.mode = KhmerAnimMode.SearchFlashlight;
                    s.Anim.transform.SetPositionAndRotation(p, Quaternion.LookRotation(dir.normalized));
                    Vector3 right = Vector3.Cross(Vector3.up, dir.normalized);
                    Vector3 sweep = p + dir.normalized * 2.8f + right * (Mathf.Sin(uTotal * 10f + i * 1.9f) * 1.4f);
                    sweep.y = SiteLayout.HillHeight(sweep.x, sweep.z) + 0.12f;
                    s.Anim.lookWorldPos = sweep;
                    if (s.Beam) s.Beam.FocusWorldTarget = sweep;
                }
            }

            // ---------------------------------------------------------------------
            // SHOT 40A — HIGH, CLOSE CAMERA DRIFTS ABOVE STAGGERED SEARCHERS AND SWEEPING FLASHLIGHTS [11.8s]
            // Clips: S40_MotherSearch_01 (6.03s), S40_VillagerSearch_02 (4.57s)
            // ---------------------------------------------------------------------
            var s40ACues = new[]
            {
                new CinematicCue(0.04f, DialogueSpeaker.Mother, "Mother",   "BOPHA!! VANNA!! CAN YOU HEAR MOM?! PLEASE ANSWER ME!!", "S40_MotherSearch_01"),
                new CinematicCue(0.57f, DialogueSpeaker.Guest,  "Villager", "Spread out through the trees! Check the ground for footprints!", "S40_VillagerSearch_02"),
            };
            Vector3 fAP2 = clueWorldPos + new Vector3(0.35f, 2.75f, -1.75f);

            yield return ctx.RunDialogueShot("S40A_Forest_VillagersSearchGround", 11.8f, s40ACues, (u, dt) =>
            {
                UpdateForestSearchers(u * 0.72f);
                Vector3 motherLook = cast.Mother ? cast.Mother.transform.position : MiddleForestCenter;
                float settle = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.64f) / 0.36f));
                Vector3 followEye = motherLook + new Vector3(-2.45f, 1.72f, 2.80f);
                Vector3 eye = Vector3.Lerp(followEye, fAP2, settle);
                Vector3 look = Vector3.Lerp(motherLook + Vector3.up * 1.32f, clueWorldPos + Vector3.up * 0.38f, settle);
                if (searchMoonFill) searchMoonFill.transform.position = eye + (look - eye).normalized * 1.2f;
                cam.SetLensTrack(Mathf.Lerp(44f, 40f, settle), eye, look, focusRange: 4.0f, bokehStrength: 0.12f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f, dutchDeg: Mathf.Lerp(-1.4f, -2.2f, settle));
            }, captureAtU: 0.54f, fadeInDur: 0.35f, fadeOutDur: 0f);

            // ---------------------------------------------------------------------
            // SHOT 40B — MALE VILLAGER KNEELS & FINDS BOPHA'S DROPPED BRIDAL JASMINE ORNAMENT! [7.6s]
            // Clip: S40_VillagerFind_03 (6.57s) — Uses searchers[2] (male CoreGuests[1]!) & preserves Mother's dialogueRole!
            // ---------------------------------------------------------------------
            if (droppedOrnamentGo) droppedOrnamentGo.SetActive(false);
            ForestSearcher finder = default;
            int finderIndex = 1;
            for (int si = 1; si < searchers.Count; si++)
            {
                if (searchers[si].Anim && searchers[si].Anim.isMale)
                {
                    finder = searchers[si];
                    finderIndex = si;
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
            Vector3 finderApproachStart = Vector3.Lerp(finder.StartPos, finder.EndPos, ForestSearchProgress(finderIndex, 0.72f));
            finderApproachStart.y = SiteLayout.HillHeight(finderApproachStart.x, finderApproachStart.z) + 0.01f;
            Vector3 motherSearchEnd = searchers.Count > 0 ? Vector3.Lerp(searchers[0].StartPos, searchers[0].EndPos, 0.72f) : motherApproachStart;
            motherSearchEnd.y = SiteLayout.HillHeight(motherSearchEnd.x, motherSearchEnd.z) + 0.01f;
            bool finderKneeDown = false;

            if (finder.Anim)
            {
                finder.Anim.dialogueRole = DialogueSpeaker.Guest;
                finder.Anim.dialogueName = "Villager";
                finder.Anim.enableFootIK = true;
                finder.Anim.mode = KhmerAnimMode.SearchFlashlight;
                finder.Anim.emotion = KhmerEmotion.Terrified;
                Vector3 toClue = clueWorldPos - finderKneelPos; toClue.y = 0f;
                finder.Anim.lookWorldPos = clueWorldPos;
            }
            if (finder.Beam)
                finder.Beam.FocusWorldTarget = clueWorldPos + Vector3.up * 0.03f;

            if (cast.Mother)
            {
                cast.Mother.mode = KhmerAnimMode.SearchFlashlight;
                cast.Mother.lookWorldPos = clueWorldPos;
                if (motherBeam) motherBeam.FocusWorldTarget = clueWorldPos;
            }

            ctx.Audio.SetScaryEscalation(0.50f, fadeSpeed: 0.18f);
            if (searchMoonFill) searchMoonFill.transform.position = clueWorldPos + Vector3.up * 2.7f;
            cam.TriggerImpulse(0.012f, 0.9f, 2.5f);
            var s40BCues = new[]
            {
                new CinematicCue(0.34f, DialogueSpeaker.Guest, "Villager", "Auntie!! Over here!! I found Bopha's golden hair ornament in the mud!!", "S40_VillagerFind_03"),
            };
            // Balanced Resident Evil discovery framing: full kneeling villager + volumetric flashlight + fallen golden jasmine ornament!
            Vector3 fBP0 = fAP2;
            Vector3 fBP1 = clueWorldPos + new Vector3(-0.75f, 3.10f, -1.90f);
            Vector3 fBP2 = clueWorldPos + new Vector3(0.50f, 2.45f, -1.25f);

            yield return ctx.RunDialogueShot("S40B_Forest_VillagerFindsClue", 7.6f, s40BCues, (u, dt) =>
            {
                if (finder.Anim)
                {
                    float approach = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.32f));
                    Vector3 fp = Vector3.Lerp(finderApproachStart, finderKneelPos, approach);
                    fp.y = SiteLayout.HillHeight(fp.x, fp.z) + 0.01f;
                    Vector3 toClue = clueWorldPos - fp; toClue.y = 0f;
                    finder.Anim.transform.SetPositionAndRotation(fp, Quaternion.LookRotation(toClue.normalized));
                    finder.Anim.mode = u < 0.32f ? KhmerAnimMode.SearchFlashlight : KhmerAnimMode.KneelSearchInspect;
                    finder.Anim.enableFootIK = u < 0.32f;
                    finder.Anim.lookWorldPos = cast.Mother && u > 0.40f && u < 0.82f
                        ? cast.Mother.transform.position + Vector3.up * 1.42f
                        : clueWorldPos + Vector3.up * 0.04f;
                    if (u >= 0.32f && !finderKneeDown)
                    {
                        finderKneeDown = true;
                        finder.Anim.holdLeftHandWorldPos = clueWorldPos + new Vector3(-0.08f, 0.09f, -0.04f);
                    }
                }
                if (droppedOrnamentGo && u >= 0.27f && !droppedOrnamentGo.activeSelf)
                    droppedOrnamentGo.SetActive(true);
                for (int i = 1; i < searchers.Count; i++)
                {
                    var s = searchers[i];
                    if (!s.Anim || s.Anim == finder.Anim) continue;
                    float searchU = 0.72f + Mathf.Min(u, 0.35f) * 0.28f;
                    Vector3 p = Vector3.Lerp(s.StartPos, s.EndPos, ForestSearchProgress(i, searchU));
                    p.y = SiteLayout.HillHeight(p.x, p.z) + 0.01f;
                    Vector3 dir = (u < 0.35f ? s.EndPos : clueWorldPos) - p; dir.y = 0f;
                    if (dir.sqrMagnitude > 0.001f)
                        s.Anim.transform.SetPositionAndRotation(p, Quaternion.LookRotation(dir.normalized));
                    if (u >= 0.35f)
                    {
                        s.Anim.mode = i % 3 == 1 ? KhmerAnimMode.IdleWarm : KhmerAnimMode.ShockedGasp;
                        s.Anim.emotion = KhmerEmotion.Worried;
                        s.Anim.lookWorldPos = clueWorldPos;
                        if (s.Beam) s.Beam.FocusWorldTarget = clueWorldPos;
                    }
                }
                if (cast.Mother)
                {
                    Vector3 mp = u < 0.38f
                        ? Vector3.Lerp(motherSearchEnd, motherApproachStart, Mathf.SmoothStep(0f, 1f, u / 0.38f))
                        : Vector3.Lerp(motherApproachStart, motherKneelSpot, Mathf.SmoothStep(0f, 1f, (u - 0.38f) / 0.62f));
                    mp.y = SiteLayout.HillHeight(mp.x, mp.z) + 0.01f;
                    Vector3 toC = clueWorldPos - mp; toC.y = 0f;
                    cast.Mother.mode = u < .91f ? KhmerAnimMode.WalkNatural : KhmerAnimMode.ForestCollapseGrief;
                    cast.Mother.enableFootIK = u < .91f;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(toC.normalized));
                    cast.Mother.lookWorldPos = clueWorldPos;
                }

                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(fBP0, fBP1, fBP2, e);
                Vector3 finderLook = finder.Anim ? finder.Anim.transform.position + Vector3.up * 1.15f : clueWorldPos;
                Vector3 look = Vector3.Lerp(finderLook, clueWorldPos + Vector3.up * 0.18f, Mathf.SmoothStep(0f, 1f, u));
                cam.SetLensTrack(Mathf.Lerp(38f, 46f, e), eye, look, focusRange: Mathf.Lerp(4.0f, 1.8f, e), bokehStrength: 0.20f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f, dutchDeg: Mathf.Lerp(-2.2f, 1.2f, e));
            }, captureAtU: 0.50f);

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
            }
            if (motherBeam)
                motherBeam.FocusWorldTarget = clueWorldPos + new Vector3(-0.5f, 0.15f, 2.2f);

            // The single scary bed stays at 50% through the discovery and Mother's grief.
            ctx.Audio.SetScaryEscalation(0.50f, fadeSpeed: 0.18f);
            var s40CCues = new[]
            {
                new CinematicCue(0.10f, DialogueSpeaker.Mother, "Mother", "Bopha... my sweet child... where did you go...? Please come back to Mom...", "S40_MotherSearch_04"),
            };
            Vector3 fCP0 = fBP2;
            Vector3 fCP1 = clueWorldPos + new Vector3(-2.60f, 4.65f, -5.80f);
            Vector3 fCP2 = clueWorldPos + new Vector3(-5.20f, 9.40f, -8.60f);

            // Keep live overhead canopy view OPEN (fadeOutDur: 0f) so camera continues rising directly into the 70% Black Blood Title!
            yield return ctx.RunDialogueShot("S40C_Forest_MotherClueAndCrane", 8.4f, s40CCues, (u, dt) =>
            {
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
                    Vector3 p = Vector3.Lerp(s.StartPos, s.EndPos, ForestSearchProgress(i, 0.818f));
                    p.y = SiteLayout.HillHeight(p.x, p.z) + 0.01f;
                    Vector3 toClue = clueWorldPos - p; toClue.y = 0f;
                    s.Anim.mode = i % 3 == 1 ? KhmerAnimMode.IdleWarm : KhmerAnimMode.ShockedGasp;
                    s.Anim.lookWorldPos = clueWorldPos;
                    if (toClue.sqrMagnitude > 0.001f)
                        s.Anim.transform.SetPositionAndRotation(p, Quaternion.LookRotation(toClue.normalized));
                }

                float e = CinematicCameraRig.CinemaEase(u, 0.22f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(fCP0, fCP1, fCP2, e);
                Vector3 look = Vector3.Lerp(clueWorldPos + Vector3.up * 0.48f, clueWorldPos + new Vector3(-0.6f, 0.70f, 1.4f), e);
                cam.SetLensTrack(Mathf.Lerp(34f, 26f, e), eye, look, focusRange: Mathf.Lerp(2.6f, 18.0f, e), bokehStrength: Mathf.Lerp(0.32f, 0.06f, e));
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.005f, rollAmp: 0.10f, dutchDeg: Mathf.Lerp(-2.2f, 0f, e));
            }, captureAtU: 0.42f, fadeInDur: 0f, fadeOutDur: 0f);

            // Scene boundary (Midnight Forest Search -> Ending Overhead Blood Title)
            ctx.ConsumeSceneSkip();

            // =====================================================================
            // SHOT 41 — LIVE HIGH-OVERHEAD FOREST RISE + 80% BLACK OVERLAY +
            //           BLOOD-POURING "យប់នេះ / THAT NIGHT" TITLE STAYING LOADED UNTIL SCREEN OFF!
            // Title loads cleanly, blood pours & drips continuously, and text NEVER disappears early;
            // it stays fully visible right up until the screen shuts off to pure black at the end.
            // =====================================================================
            ctx.HideBanner();
            ctx.ClearSubtitle();
            ctx.Director.SetCinematicLetterbox(false);
            // Title appears: the same scary sound rises from 70% to 100% until the screen is fully off.
            ctx.Audio.SetScaryEscalation(0.70f, fadeSpeed: 0.42f);

            Vector3 topP0 = fCP2;
            Vector3 topP1 = clueWorldPos + new Vector3(-6.40f, 13.80f, -10.20f);
            Vector3 topP2 = clueWorldPos + new Vector3(-7.40f, 18.40f, -11.40f);
            Vector3 topLookA = clueWorldPos + new Vector3(-0.6f, 0.70f, 1.4f);
            Vector3 topLookB = clueWorldPos + new Vector3(-0.8f, 0.40f, 2.2f);
            const float titleShotDur = 7.8f;

            yield return ctx.RunShot("S41_Ending_OverheadBloodTitle", titleShotDur, (u, dt) =>
            {
                float titleAnimElapsed = u * titleShotDur;

                // Keep camera smoothly rising high overhead looking down over the dark haunted jungle & flashlights!
                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(topP0, topP1, topP2, e);
                Vector3 look = Vector3.Lerp(topLookA, topLookB, e);
                cam.SetLensTrack(24f, eye, look, focusRange: 26.0f, bokehStrength: 0.04f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.05f);

                // Darken the scene to 80% black and load the bleeding title — keep both 100% solid until the screen turns off!
                float inAlpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.20f));
                float textAlpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.14f) / 0.18f));
                float backdrop80 = 0.80f * inAlpha;

                ctx.Director.SetHorrorBloodTitle(true, backdrop80, textAlpha, titleAnimElapsed);

                // Hold the single sound through the title and stop it only after the screen turns off.
                float titleScaryLvl = Mathf.Lerp(0.70f, 1.00f, u);
                ctx.Audio.SetScaryEscalation(titleScaryLvl, fadeSpeed: 0.45f);
            }, fadeInDur: 0f, fadeOutDur: 0.25f, captureAtU: 0.92f);

            ctx.Director.SetHorrorBloodTitle(false, 0f, 0f, 0f);
            if (finder.Anim) finder.Anim.holdLeftHandWorldPos = null;
            if (cast.Mother) cast.Mother.holdLeftHandWorldPos = null;
            foreach (var p in sectionProps)   if (p) p.SetActive(false);
            foreach (var lt in sectionLights) if (lt) lt.gameObject.SetActive(false);
            ctx.Audio.HardSilenceAll();
            // Scene boundary (Ending Overhead Blood Title -> End)
            ctx.ConsumeSceneSkip();
        }

        /// <summary>
        /// Dynamically locates the real round wedding banquet tables &amp; fabric chairs inside the marquee
        /// ("Left and right guest banquet seating zones") and seats uniquely dressed wedding guests directly on
        /// the chairs facing each table center (zero floating or clipping!).
        /// </summary>
        public static List<KhmerHumanAnimator> SpawnSeatedBanquetTableGuests(CinematicCastManager cast, int maxSeats = 20)
        {
            var seated = new List<KhmerHumanAnimator>(maxSeats);
            if (cast == null || maxSeats <= 0) return seated;

            var zone = GameObject.Find("Left and right guest banquet seating zones");
            if (!zone) return seated;

            var tables = new List<Vector3>(20);
            var chairs = new List<Transform>(120);
            foreach (Transform ch in zone.transform)
            {
                if (!ch || !ch.gameObject.activeInHierarchy) continue;
                string n = ch.name;
                if (n.IndexOf("Round banquet table", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    tables.Add(ch.position);
                else if (n.IndexOf("banquet chair", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    chairs.Add(ch);
            }
            if (tables.Count == 0 || chairs.Count == 0) return seated;

            // Prioritize tables closest to the main walkway & evening dance floor (most visible on camera!)
            tables.Sort((a, b) =>
            {
                float da = Mathf.Abs(a.x - (-5.5f)) + Mathf.Abs(a.z - (-4.0f)) * 0.7f;
                float db = Mathf.Abs(b.x - (-5.5f)) + Mathf.Abs(b.z - (-4.0f)) * 0.7f;
                return da.CompareTo(db);
            });

            KhmerCharacterStyle[] femStyles = {
                KhmerCharacterStyle.GuestFemale1_EmeraldBridesmaid, KhmerCharacterStyle.GuestFemale2_LotusPinkCousin,
                KhmerCharacterStyle.GuestFemale3_PeacockBobFriend, KhmerCharacterStyle.GuestFemale4_MarigoldAuntKrama,
                KhmerCharacterStyle.GuestFemale5_PurpleElderAunt
            };
            KhmerCharacterStyle[] maleStyles = {
                KhmerCharacterStyle.GuestMale2_YoungFriendNavy, KhmerCharacterStyle.GuestMale3_UncleBurgundyKrama,
                KhmerCharacterStyle.GuestMale4_YoungCousinOlive, KhmerCharacterStyle.GuestMale5_SeniorUncleGlasses,
                KhmerCharacterStyle.GuestMale1_ElderAcharWhite
            };
            KhmerAnimMode[] tableModes = {
                KhmerAnimMode.SeatedDining, KhmerAnimMode.SeatedConverse, KhmerAnimMode.SeatedLaugh, KhmerAnimMode.ClapCheerSeated
            };

            var usedChairs = new HashSet<Transform>();
            int spawnedIdx = 0;
            // Seat 3-4 guests per visible table so tables look lively & naturally occupied without uniform robot rows!
            for (int t = 0; t < tables.Count && spawnedIdx < maxSeats; t++)
            {
                Vector3 tbl = tables[t];
                int perTable = 0;
                for (int c = 0; c < chairs.Count && spawnedIdx < maxSeats && perTable < 4; c++)
                {
                    var ch = chairs[c];
                    if (usedChairs.Contains(ch)) continue;
                    float dx = ch.position.x - tbl.x;
                    float dz = ch.position.z - tbl.z;
                    float distSq = dx * dx + dz * dz;
                    if (distSq < 0.65f || distSq > 2.45f) continue;

                    usedChairs.Add(ch);
                    bool male = ((spawnedIdx + t) % 2 == 0);
                    var st = male ? maleStyles[spawnedIdx % maleStyles.Length] : femStyles[spawnedIdx % femStyles.Length];
                    var guest = cast.SpawnProcessionOnlyActor(
                        male, st, $"Banquet Table Guest {spawnedIdx + 1}",
                        phase: spawnedIdx * 0.61f, castShadows: false, uniqueVariantId: 80 + spawnedIdx);
                    if (!guest) continue;

                    Vector3 toTable = tbl - ch.position; toTable.y = 0f;
                    if (toTable.sqrMagnitude < 0.001f) toTable = Vector3.forward;
                    toTable.Normalize();
                    // Seat cleanly right on the chair cushion facing the round banquet table center!
                    Vector3 seatPos = new(ch.position.x + toTable.x * 0.06f, SiteLayout.HillElevation - 0.12f, ch.position.z + toTable.z * 0.06f);
                    guest.enableFootIK = false;
                    guest.mode = tableModes[spawnedIdx % tableModes.Length];
                    guest.emotion = KhmerEmotion.Joyful;
                    guest.transform.SetPositionAndRotation(seatPos, Quaternion.LookRotation(toTable, Vector3.up));
                    guest.lookWorldPos = tbl + Vector3.up * 0.96f;
                    seated.Add(guest);
                    spawnedIdx++;
                    perTable++;
                }

                if (perTable >= 2)
                {
                    var first = seated[seated.Count - perTable];
                    var second = seated[seated.Count - perTable + 1];
                    first.mode = second.mode = KhmerAnimMode.SeatedConverse;
                    first.JoinTableConversation(second.transform.position + Vector3.up * 1.18f, t * 2.31f);
                    second.JoinTableConversation(first.transform.position + Vector3.up * 1.18f, t * 2.31f + 4f);
                    if (perTable >= 3) seated[seated.Count - 1].mode = KhmerAnimMode.SeatedDining;
                }
            }
            return seated;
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
