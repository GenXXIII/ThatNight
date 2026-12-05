using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// ACT VI — EVENING PARTY, HORROR DISAPPEARANCE &amp; MIDDLE-OF-FOREST VILLAGER SEARCH:
    /// 1. Mother chats warmly with her close friend (Auntie Sreymom) about the wedding, Bride, and Groom.
    /// 2. Dancing guests call both Mother &amp; her friend over; both laugh and walk to join the dance floor.
    /// 3. ~30 seconds of joyous Cambodian evening Romvong dancing (3 lush cinema camera angles).
    /// 4. Mother's friend spots Bride first and urgently tells Mother: "What happened to your daughter — look!"
    /// 5. Mother glances to the stilt house and sees Bride run out of the house with Groom chasing right behind her;
    ///    the moment both reach the soil, Mother screams "What are you doing, both of you?!"
    /// 6. Mother sprints to the house at the EXACT same full sprint speed as Bride and Groom.
    /// 7. Reaching the house, Mother glances west-northwest and sees both of them running into the dark forest.
    /// 8. Villagers + Mother with glowing sweeping flashlights search the middle of the dark forest -> THAT NIGHT title card.
    /// </summary>
    public sealed class NightPartyAndForestSection
    {
        // Open marquee dance floor (verified 100% obstacle-free with direct unobstructed sightline to the house front stairs!)
        static readonly Vector3 DanceCenter = new(7.80f, 20.90f, 8.05f);
        static readonly Vector3 MotherChatSpot = new(4.50f, 20.90f, 4.30f);
        static readonly Vector3 FriendChatSpot = new(5.32f, 20.90f, 4.65f);
        static readonly Vector3 MotherDanceSpot = new(6.25f, 20.90f, 7.20f);
        static readonly Vector3 FriendDanceSpot = new(7.15f, 20.90f, 6.70f);

        // Mother's full-speed sprint path from the dance floor across the yard to the side of the stilt house (~21.5m)
        static readonly Vector3[] MotherSprintToHousePath =
        {
            new(  6.25f, 20.90f,  7.20f),
            new(  1.20f, 20.90f,  9.70f),
            new( -4.60f, 20.90f, 13.00f),
            new(-10.35f, 20.90f, 18.00f),
        };

        // Bride & Groom running from the foot of the wooden stairs west-northwest into the dark forest!
        static readonly Vector3[] YardToForestSprintPath =
        {
            new( -0.35f, 20.90f,  8.85f), // Foot of wooden house stairs on the soil!
            new( -5.20f, 20.90f, 11.40f), // Racing past front yard corner
            new(-11.80f, 20.90f, 17.50f), // Passing west side of stilt house
            new(-19.50f, 20.90f, 24.00f), // Heading straight toward dark tree line
            new(-29.00f, 20.90f, 31.50f), // Crossing forest edge
            new(-42.00f, 20.90f, 41.00f), // Vanishing deep into dark woods!
        };

        // Verified deep Cambodian jungle clearing surrounded by towering 100m Deep Forest Jungle Trees!
        static readonly Vector3 MiddleForestCenter = new(-104.0f, 20.88f, 62.0f);

        struct ForestSearcher
        {
            public KhmerHumanAnimator Anim;
            public Vector3 StartPos;
            public Vector3 EndPos;
            public float Speed;
            public bool Calling;
        }

        public IEnumerator Play(WeddingCinematicContext ctx, bool startAtHorrorAlertOnly = false)
        {
            var cast = ctx.Cast;
            var props = ctx.Props;
            var cam = ctx.Cam;

            var sectionLights = new List<GameObject>(8);
            var sectionProps  = new List<GameObject>(16);
            var dancers       = new List<KhmerHumanAnimator>(8);
            KhmerHumanAnimator motherFriend = null;

            void SpawnLight(string name, Vector3 pos, float intensity, float range, Color color)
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
                sectionLights.Add(go);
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

                Color warmGold = new(1.0f, 0.78f, 0.44f);
                Color housePorchWarm = new(1.0f, 0.74f, 0.40f);
                SpawnLight("PartyChatKey",    new Vector3(4.90f, 23.65f, 4.45f), 1.45f, 9.5f, warmGold);
                SpawnLight("DanceFloorKeyL",  new Vector3(6.20f, 24.10f, 7.80f), 1.65f, 12.0f, warmGold);
                SpawnLight("DanceFloorKeyR",  new Vector3(9.40f, 24.10f, 8.30f), 1.65f, 12.0f, warmGold);
                SpawnLight("HousePorchGlow",  new Vector3(0.15f, 25.40f, 13.80f), 1.40f, 12.0f, housePorchWarm);
                SpawnLight("HouseYardPath",   new Vector3(-1.50f, 23.60f, 9.50f), 1.05f, 11.5f, warmGold);

                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                cast.CleanupProcessionOnlyCast();

                // Hide Bride & Groom inside the house until Auntie Sreymom spots them rushing out!
                if (cast.Bride) cast.Bride.gameObject.SetActive(false);
                if (cast.Groom) cast.Groom.gameObject.SetActive(false);

                foreach (var d in entranceDoors)
                    if (d && d.isOpen) d.Close();

                // Mother & her close friend Auntie Sreymom chatting warmly with live expressive hand gestures!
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
                    motherFriend.enableFootIK = true;
                    motherFriend.dignifiedGait = true;
                    motherFriend.mode = KhmerAnimMode.StandingConverse;
                    motherFriend.emotion = KhmerEmotion.Joyful;
                    Vector3 toM = MotherChatSpot - FriendChatSpot; toM.y = 0f;
                    motherFriend.transform.SetPositionAndRotation(FriendChatSpot, Quaternion.LookRotation(toM.normalized));
                    motherFriend.lookWorldPos = MotherChatSpot + Vector3.up * 1.48f;
                }

                // 8 uniquely dressed evening wedding guests already dancing joyfully on the open dance floor!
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
                        placed++;
                    }
                    else
                    {
                        g.gameObject.SetActive(false);
                    }
                }
            });

            Vector3 houseFrontLook = new(-0.20f, 23.40f, 12.60f);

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
                        // Face smoothly along circular Romvong flow angled inward!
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
            // SHOT 33 — MOTHER TALKS WITH HER FRIEND ABOUT WEDDING, BRIDE & GROOM [10.5s]
            // =====================================================================
            var s33Cues = new[]
            {
                new CinematicCue(0.05f, DialogueSpeaker.Guest,  "Auntie Sreymom", "What a grand wedding, Sister! Every elder in the village said Bopha looked like an Apsara princess today.", "S33_Friend_01"),
                new CinematicCue(0.38f, DialogueSpeaker.Mother, "Mother",         "My heart feels so full... Vanna is such a kind, respectful boy. Seeing the two of them smile together makes every tired hour worth it.", "S33_Mother_02"),
                new CinematicCue(0.72f, DialogueSpeaker.Guest,  "Auntie Sreymom", "Truly a blessing! They are changing clothes upstairs right now, aren't they?", "S33_Friend_03"),
            };
            Vector3 s33P0 = new(5.45f, 22.42f, 2.35f);
            Vector3 s33P1 = new(4.95f, 22.42f, 2.28f);
            Vector3 s33P2 = new(4.45f, 22.42f, 2.40f);
            Vector3 s33Look = new(4.92f, 22.28f, 4.48f);

            yield return ctx.RunDialogueShot("S33_Party_MotherTalksFriend", 10.5f, s33Cues, (u, dt) =>
            {
                UpdateDancingCircle(dt, orbitSlowly: true, includeMotherAndFriend: false);
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s33P0, s33P1, s33P2, e);
                cam.SetLensTrack(Mathf.Lerp(40f, 44f, e), eye, s33Look, focusRange: 2.6f, bokehStrength: 0.34f);
                cam.SetCinemaPose(eye, s33Look, Time.time, swayAmp: 0.003f, rollAmp: 0.07f);
            }, captureAtU: 0.48f, fadeInDur: 0.50f, fadeOutDur: 0f);

            // =====================================================================
            // SHOT 34 — DANCING GUESTS CALL BOTH MOTHER & HER FRIEND -> BOTH WALK OVER [7.5s]
            // =====================================================================
            var s34Cues = new[]
            {
                new CinematicCue(0.05f, DialogueSpeaker.Guest,  "Dancing Guest",  "Sister! Auntie Sreymom! Don't just stand over there — come dance Romvong with us!", "S34_Guest_01"),
                new CinematicCue(0.42f, DialogueSpeaker.Guest,  "Auntie Sreymom", "Haha! Listen to them calling us! Come on, Sister — let's dance!", "S34_Friend_02"),
                new CinematicCue(0.68f, DialogueSpeaker.Mother, "Mother",         "Alright, alright, we're coming! Save a spot for us!", "S34_Mother_03"),
            };
            Vector3 s34P0 = new(2.35f, 22.85f, 2.95f);
            Vector3 s34P1 = new(3.15f, 22.82f, 3.85f);
            Vector3 s34P2 = new(4.05f, 22.78f, 4.95f);

            yield return ctx.RunDialogueShot("S34_Party_GuestsCallWalk", 7.5f, s34Cues, (u, dt) =>
            {
                // First 2 dancers wave & clap cheerfully calling Mother & Friend over during first 45%!
                for (int k = 0; k < 2 && k < dancers.Count; k++)
                {
                    if (!dancers[k]) continue;
                    if (u < 0.45f)
                    {
                        dancers[k].mode = KhmerAnimMode.ClapCheer;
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

                if (u < 0.36f)
                {
                    if (cast.Mother) cast.Mother.lookWorldPos = DanceCenter + Vector3.up * 1.42f;
                    if (motherFriend) motherFriend.lookWorldPos = DanceCenter + Vector3.up * 1.42f;
                }
                else
                {
                    float wU = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.36f) / 0.56f));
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
                Vector3 look = Vector3.Lerp(new Vector3(5.6f, 22.25f, 5.6f), DanceCenter + Vector3.up * 1.32f, e);
                cam.SetLensTrack(Mathf.Lerp(32f, 35f, e), eye, look, focusRange: 5.5f, bokehStrength: 0.18f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
            });

            // =====================================================================
            // SHOTS 35A / 35B / 35C — ~30 SECONDS OF JOYFUL EVENING DANCING TOGETHER!
            // =====================================================================
            ctx.Audio.PlayHappyDanceSong(0.42f);
            if (cast.Mother) { cast.Mother.mode = KhmerAnimMode.RomvongDance; cast.Mother.lookWorldPos = DanceCenter + Vector3.up * 1.38f; }
            if (motherFriend) { motherFriend.mode = KhmerAnimMode.RomvongDance; motherFriend.lookWorldPos = DanceCenter + Vector3.up * 1.38f; }

            // 35A (10.0s): Smooth orbit around the lively 10-person dance circle!
            yield return ctx.RunShot("S35A_Party_DanceCircleOrbit", 10.0f, (u, dt) =>
            {
                UpdateDancingCircle(dt, orbitSlowly: true, includeMotherAndFriend: true);
                float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                Vector3 eye = CinematicCameraRig.EvaluateOrbit(DanceCenter, 5.10f, 4.75f, 200f, 255f, 2.05f, 1.88f, e);
                Vector3 look = DanceCenter + Vector3.up * 1.32f;
                cam.SetLensTrack(32f, eye, look, focusRange: 6.0f, bokehStrength: 0.18f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.005f, rollAmp: 0.10f);
            });

            // 35B (10.0s): Warm medium close-up on Mother & Auntie Sreymom dancing & smiling side by side!
            Vector3 m35P0 = new(8.75f, 22.45f, 9.15f);
            Vector3 m35P1 = new(8.40f, 22.42f, 9.55f);
            Vector3 m35P2 = new(7.85f, 22.40f, 9.65f);
            yield return ctx.RunShot("S35B_Party_MotherFriendDance", 10.0f, (u, dt) =>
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
                cam.SetLensTrack(Mathf.Lerp(44f, 48f, e), eye, look, focusRange: 2.8f, bokehStrength: 0.34f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
            });

            // 35C (10.0s): Wide festive night marquee showing dancing crowd + dark stilt house quietly behind!
            Vector3 w35P0 = new(11.40f, 23.15f, 4.10f);
            Vector3 w35P1 = new(10.60f, 23.00f, 5.20f);
            Vector3 w35P2 = new( 9.50f, 22.85f, 6.20f);
            bool doorsOpenedEarly = false;

            yield return ctx.RunShot("S35C_Party_WideFestiveNight", 10.0f, (u, dt) =>
            {
                UpdateDancingCircle(dt, orbitSlowly: true, includeMotherAndFriend: true);
                if (!doorsOpenedEarly && u > 0.72f)
                {
                    doorsOpenedEarly = true;
                    ctx.Audio.SetHorrorDrone(0.22f);
                    foreach (var d in entranceDoors)
                        if (d && !d.isOpen) d.Open();
                }
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(w35P0, w35P1, w35P2, e);
                float dreadRack = Mathf.Clamp01((u - 0.70f) / 0.28f);
                Vector3 look = Vector3.Lerp(DanceCenter + Vector3.up * 1.35f, new Vector3(2.8f, 22.9f, 10.6f), e);
                // Chilling AAA Rack Focus pull from the smiling dancers straight back onto the opening stilt house doors!
                cam.SetRackFocus(Mathf.Lerp(28f, 32f, dreadRack), eye, DanceCenter + Vector3.up * 1.35f, houseFrontLook, dreadRack, focusRange: 6.5f, bokehStrength: 0.26f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f, dutchDeg: dreadRack * 1.2f);
            });
            }
            else
            {
                // Direct jump to Act 6 Horror Alert: stage Mother & Auntie Sreymom cleanly on dance floor & open house doors!
                foreach (var d in entranceDoors)
                    if (d && !d.isOpen) d.Open();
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

            // Gently step any background dancers positioned directly behind Mother/Friend slightly outward so S36 silhouettes are 100% crisp!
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
            // SHOT 36 — MOTHER'S FRIEND SPOTS BRIDE FIRST, POINTS STRAIGHT AT HOUSE & ALERTS MOTHER! [4.6s]
            // Independent pointWorldPos (stilt house) vs lookWorldPos (glancing urgently at Mother)!
            // =====================================================================
            ctx.Audio.DuckMusic(0.14f);
            ctx.Audio.SetHorrorDrone(0.36f);
            cam.TriggerImpulse(0.030f, 1.9f, 3.8f);
            var s36Cues = new[]
            {
                new CinematicCue(0.05f, DialogueSpeaker.Guest, "Auntie Sreymom", "Wait — Sister!! What happened to your daughter?! Look over at the house!!", "S36_FriendAlert_01"),
            };
            // Positioned strictly INSIDE the wide-open dance circle center so ZERO guest arms block Mother & Auntie Sreymom!
            Vector3 s36P0 = new(7.75f, 22.42f, 8.20f);
            Vector3 s36P1 = new(7.55f, 22.43f, 8.05f);
            Vector3 s36P2 = new(7.35f, 22.44f, 7.90f);

            yield return ctx.RunDialogueShot("S36_Horror_FriendAlertsMother", 4.6f, s36Cues, (u, dt) =>
            {
                UpdateDancingCircle(dt, orbitSlowly: false, includeMotherAndFriend: false);
                if (motherFriend)
                {
                    // Auntie Sreymom physically extends her right arm pointing STRAIGHT AT THE HOUSE while glancing urgently at Mother!
                    motherFriend.mode = KhmerAnimMode.UrgentPointAlert;
                    motherFriend.emotion = KhmerEmotion.Worried;
                    motherFriend.pointWorldPos = houseFrontLook;
                    Vector3 fLook = (u > 0.18f && u < 0.62f)
                        ? MotherDanceSpot + Vector3.up * 1.50f
                        : houseFrontLook;
                    Vector3 toHouse = houseFrontLook - motherFriend.transform.position; toHouse.y = 0f;
                    motherFriend.transform.rotation = Quaternion.Slerp(motherFriend.transform.rotation, Quaternion.LookRotation(toHouse.normalized), dt * 7f);
                    motherFriend.lookWorldPos = fLook;
                }
                if (cast.Mother)
                {
                    // Mother freezes mid-dance in real ShockedGasp whipping her head toward the stilt house!
                    cast.Mother.mode = u < 0.25f ? KhmerAnimMode.StandingConverse : KhmerAnimMode.ShockedGasp;
                    cast.Mother.emotion = KhmerEmotion.Worried;
                    Vector3 mLook = u < 0.34f
                        ? FriendDanceSpot + Vector3.up * 1.50f
                        : houseFrontLook;
                    if (u >= 0.34f)
                    {
                        Vector3 toHouse = houseFrontLook - cast.Mother.transform.position; toHouse.y = 0f;
                        cast.Mother.transform.rotation = Quaternion.Slerp(cast.Mother.transform.rotation, Quaternion.LookRotation(toHouse.normalized), dt * 9f);
                    }
                    cast.Mother.lookWorldPos = mLook;
                }

                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s36P0, s36P1, s36P2, e);
                Vector3 look = 0.5f * (MotherDanceSpot + FriendDanceSpot) + Vector3.up * 1.44f;
                cam.SetLensTrack(Mathf.Lerp(44f, 54f, e), eye, look, focusRange: 2.4f, bokehStrength: 0.38f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.008f, rollAmp: 0.18f, dutchDeg: Mathf.Lerp(1.2f, 2.5f, e));
            }, captureAtU: 0.52f);

            // =====================================================================
            // SHOT 37 — MOTHER GLANCES TO HOUSE: SEES BRIDE RUN OUT & GROOM CHASE HER ->
            //           WHEN BOTH REACH THE SOIL, MOTHER SCREAMS "WHAT ARE YOU DOING?!" [7.4s]
            // =====================================================================
            float yardSprintLen = CinematicCameraRig.MeasureSplineLength(YardToForestSprintPath);
            if (cast.Bride)
            {
                cast.Bride.gameObject.SetActive(true);
                cast.Bride.enableFootIK = true;
                cast.Bride.mode = KhmerAnimMode.RunStairsDown;
                cast.Bride.emotion = KhmerEmotion.Entranced;
                cast.Bride.transform.SetPositionAndRotation(MorningWeddingSection.HouseStairPath[0], Quaternion.Euler(0f, 180f, 0f));
                cast.Bride.ResetMotionTracking();
            }
            if (cast.Groom)
            {
                cast.Groom.gameObject.SetActive(true);
                cast.Groom.enableFootIK = true;
                cast.Groom.mode = KhmerAnimMode.RunStairsDown;
                cast.Groom.emotion = KhmerEmotion.Worried;
                cast.Groom.transform.SetPositionAndRotation(MorningWeddingSection.HouseStairPath[0], Quaternion.Euler(0f, 180f, 0f));
                cast.Groom.ResetMotionTracking();
            }

            bool motherScreamTriggered = false;
            var s37Cues = new[]
            {
                new CinematicCue(0.18f, DialogueSpeaker.Groom,  "Vanna",  "Bopha!! Wait — stop!! Where are you going?!", "S37_GroomChase_01"),
                new CinematicCue(0.64f, DialogueSpeaker.Mother, "Mother", "WHAT ARE YOU DOING, BOTH OF YOU?! BOPHA!! VANNA!!", "S37_MotherScream_02"),
            };

            void PlaceCoupleRunningFromHouse(float uNorm)
            {
                // uNorm [0..0.58]: Bride & Groom run rapidly down the wooden stairs onto the soil!
                // uNorm [0.58..1.0]: Both hit the soil and sprint full speed (~4.3 m/s) west past the house!
                if (cast.Bride)
                {
                    if (uNorm < 0.52f)
                    {
                        float bu = Mathf.Clamp01(uNorm / 0.52f);
                        Vector3 p = CinematicCameraRig.SampleSmoothSpline(MorningWeddingSection.HouseStairPath, bu, out Vector3 d);
                        p.y = SampleStairTopY(p.x, p.z, p.y);
                        cast.Bride.mode = KhmerAnimMode.RunStairsDown;
                        cast.Bride.transform.SetPositionAndRotation(p, Quaternion.LookRotation(new Vector3(d.x, 0f, d.z).normalized));
                    }
                    else
                    {
                        float dist = (uNorm - 0.52f) * 26.0f;
                        Vector3 p = CinematicCameraRig.SampleSplineAtDistance(YardToForestSprintPath, Mathf.Min(dist, yardSprintLen), out Vector3 d);
                        p.y = SiteLayout.HillHeight(p.x, p.z) + 0.01f;
                        cast.Bride.mode = KhmerAnimMode.SprintRun;
                        cast.Bride.transform.SetPositionAndRotation(p, Quaternion.LookRotation(d));
                    }
                }
                if (cast.Groom)
                {
                    float gU = Mathf.Clamp01(uNorm - 0.08f);
                    if (gU < 0.52f)
                    {
                        float gu = Mathf.Clamp01(gU / 0.52f);
                        Vector3 p = CinematicCameraRig.SampleSmoothSpline(MorningWeddingSection.HouseStairPath, gu, out Vector3 d);
                        p.y = SampleStairTopY(p.x, p.z, p.y);
                        cast.Groom.mode = KhmerAnimMode.RunStairsDown;
                        cast.Groom.transform.SetPositionAndRotation(p, Quaternion.LookRotation(new Vector3(d.x, 0f, d.z).normalized));
                    }
                    else
                    {
                        float dist = (gU - 0.52f) * 26.0f;
                        Vector3 p = CinematicCameraRig.SampleSplineAtDistance(YardToForestSprintPath, Mathf.Min(dist, yardSprintLen), out Vector3 d);
                        p.y = SiteLayout.HillHeight(p.x, p.z) + 0.01f;
                        cast.Groom.mode = KhmerAnimMode.SprintRun;
                        cast.Groom.transform.SetPositionAndRotation(p, Quaternion.LookRotation(d));
                    }
                    if (cast.Bride) cast.Groom.lookWorldPos = cast.Bride.transform.position + Vector3.up * 1.40f;
                }
            }

            yield return ctx.RunDialogueShot("S37_Horror_BrideGroomRunFromHouse", 7.4f, s37Cues, (u, dt) =>
            {
                PlaceCoupleRunningFromHouse(u);

                if (u < 0.64f)
                {
                    // Motivated AAA Whip-Pan from Mother's glance snapping onto Bride & Groom rushing down the stilt house stairs!
                    Vector3 povEye = MotherDanceSpot + new Vector3(-0.75f, 1.62f, 0.35f);
                    Vector3 target = (cast.Bride && cast.Groom)
                        ? 0.5f * (cast.Bride.transform.position + cast.Groom.transform.position) + Vector3.up * 1.15f
                        : houseFrontLook;
                    Vector3 whipStart = FriendDanceSpot + new Vector3(-2.5f, 1.55f, 1.8f);
                    Vector3 lookPt = u < 0.22f
                        ? CinematicCameraRig.EvaluateWhipPan(whipStart, target, u / 0.22f, sharpness: 5.2f)
                        : target;
                    float zoomU = u / 0.64f;
                    cam.SetLensTrack(Mathf.Lerp(30f, 54f, zoomU), povEye, target, focusRange: 7.5f, bokehStrength: 0.18f);
                    cam.SetCinemaPose(povEye, lookPt, Time.time, swayAmp: 0.010f, rollAmp: 0.22f, dutchDeg: Mathf.Lerp(1.6f, -2.2f, zoomU));
                }
                else
                {
                    // THE EXACT MOMENT BOTH REACH THE SOIL -> VISCERAL CAMERA IMPULSE + DUTCH HORROR WHIP ON MOTHER SCREAMING!
                    if (!motherScreamTriggered)
                    {
                        motherScreamTriggered = true;
                        ctx.Audio.DuckMusic(0.04f);
                        ctx.Audio.SetHorrorDrone(0.54f);
                        ctx.Audio.PlayTensionClimb(0.38f);
                        cam.TriggerImpulse(0.060f, -3.8f, 8.0f);
                    }
                    if (cast.Mother)
                    {
                        cast.Mother.mode = KhmerAnimMode.DesperateCall;
                        cast.Mother.emotion = KhmerEmotion.Worried;
                        if (cast.Bride) cast.Mother.lookWorldPos = cast.Bride.transform.position + Vector3.up * 1.40f;
                    }
                    // Nearby wedding guests recoil in genuine ShockedGasp turning toward the house!
                    for (int i = 0; i < dancers.Count; i++)
                    {
                        if (!dancers[i]) continue;
                        dancers[i].mode = KhmerAnimMode.ShockedGasp;
                        dancers[i].emotion = KhmerEmotion.Worried;
                        dancers[i].lookWorldPos = houseFrontLook;
                    }
                    if (motherFriend)
                    {
                        motherFriend.mode = KhmerAnimMode.ShockedGasp;
                        motherFriend.emotion = KhmerEmotion.Worried;
                        motherFriend.pointWorldPos = null;
                        motherFriend.lookWorldPos = houseFrontLook;
                    }
                    Vector3 momHead = (cast.Mother && cast.Mother.HeadBone) ? cast.Mother.HeadBone.position : MotherDanceSpot + Vector3.up * 1.48f;
                    Vector3 eye = MotherDanceSpot + new Vector3(-1.35f, 1.50f, 0.95f);
                    cam.SetLensTrack(58f, eye, momHead, focusRange: 1.4f, bokehStrength: 0.46f);
                    cam.SetCinemaPose(eye, momHead, Time.time, swayAmp: 0.014f, rollAmp: 0.34f, dutchDeg: -3.6f);
                }
            }, captureAtU: 0.42f);

            // =====================================================================
            // SHOT 38 — MOTHER SPRINTS TO HOUSE AT EXACT SAME FULL SPEED AS BRIDE & GROOM! [5.6s]
            // Shoulder-mounted AAA chase handheld camera with footstep bounce & turn banking!
            // =====================================================================
            float motherSprintLen = CinematicCameraRig.MeasureSplineLength(MotherSprintToHousePath);
            if (cast.Mother)
            {
                cast.Mother.mode = KhmerAnimMode.SprintRun;
                cast.Mother.emotion = KhmerEmotion.Worried;
                cast.Mother.ResetMotionTracking();
            }
            ctx.Audio.PlayFootsteps(0.52f);
            var s38Cues = new[]
            {
                new CinematicCue(0.15f, DialogueSpeaker.Mother, "Mother", "BOPHA!! VANNA!! WAIT FOR ME!! STOP RUNNING!!", "S38_MotherRun_01"),
            };

            yield return ctx.RunDialogueShot("S38_Horror_MotherRunsSameSpeed", 5.6f, s38Cues, (u, dt) =>
            {
                float mDist = motherSprintLen * Mathf.Clamp01(u);
                Vector3 mp = CinematicCameraRig.SampleSplineAtDistance(MotherSprintToHousePath, mDist, out Vector3 mFwd);
                mp.y = SiteLayout.HillHeight(mp.x, mp.z) + 0.01f;
                if (cast.Mother)
                {
                    cast.Mother.mode = KhmerAnimMode.SprintRun;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(mFwd));
                }

                // Simultaneously keep Bride & Groom sprinting ahead at the exact same speed toward the forest edge!
                float coupleBaseDist = 12.5f + u * motherSprintLen * 0.92f;
                if (cast.Bride)
                {
                    Vector3 bp = CinematicCameraRig.SampleSplineAtDistance(YardToForestSprintPath, Mathf.Min(coupleBaseDist, yardSprintLen), out Vector3 bFwd);
                    bp.y = SiteLayout.HillHeight(bp.x, bp.z) + 0.01f;
                    cast.Bride.mode = KhmerAnimMode.SprintRun;
                    cast.Bride.transform.SetPositionAndRotation(bp, Quaternion.LookRotation(bFwd));
                }
                if (cast.Groom)
                {
                    Vector3 gp = CinematicCameraRig.SampleSplineAtDistance(YardToForestSprintPath, Mathf.Min(Mathf.Max(0f, coupleBaseDist - 2.4f), yardSprintLen), out Vector3 gFwd);
                    gp.y = SiteLayout.HillHeight(gp.x, gp.z) + 0.01f;
                    cast.Groom.mode = KhmerAnimMode.SprintRun;
                    cast.Groom.transform.SetPositionAndRotation(gp, Quaternion.LookRotation(gFwd));
                }

                // True shoulder-mounted Resident-Evil sprint handheld rig racing right behind Mother's shoulder
                // along her open yard corridor (ZERO stilt-house pillar obstruction, framing BOTH Mother & fleeing couple ahead!)
                Vector3 mRight = Vector3.Cross(Vector3.up, mFwd).normalized;
                Vector3 eye = mp - mFwd * 1.95f + mRight * 0.68f + Vector3.up * 1.48f;
                Vector3 look = mp + mFwd * 2.85f + Vector3.up * 1.24f;
                cam.SetLensTrack(32f, eye, mp + Vector3.up * 1.32f, focusRange: 5.5f, bokehStrength: 0.20f);
                cam.SetChaseHandheldPose(eye, look, Time.time, strideSpeed: 4.3f, bankDeg: 1.6f, dutchDeg: -2.2f, panicAmp: 1.05f);
            }, captureAtU: 0.48f);

            // =====================================================================
            // SHOT 39 — MOTHER REACHES HOUSE & WATCHES BOTH VANISH INTO THE DARK FOREST! [5.8s]
            // Classic Hitchcock Vertigo Dolly-Zoom + Rack Focus past pointing Mother onto dark woods!
            // =====================================================================
            Vector3 motherStopPos = MotherSprintToHousePath[MotherSprintToHousePath.Length - 1];
            cam.TriggerImpulse(0.034f, -2.4f, 4.2f);
            var s39Cues = new[]
            {
                new CinematicCue(0.10f, DialogueSpeaker.Mother, "Mother", "NO!! DON'T GO INTO THE FOREST!!", "S39_MotherForest_01"),
                new CinematicCue(0.55f, DialogueSpeaker.Mother, "Mother", "SOMEBODY HELP ME!! THEY RAN STRAIGHT INTO THE FOREST!!", "S39_MotherForest_02"),
            };

            yield return ctx.RunDialogueShot("S39_Horror_MotherGlancesForest", 5.8f, s39Cues, (u, dt) =>
            {
                ctx.Light.BlendSupernaturalShift(Mathf.SmoothStep(0f, 1f, u));

                float startDist = Mathf.Min(yardSprintLen - 14.0f, 22.0f);
                float endDist   = yardSprintLen;
                float bDist = Mathf.Lerp(startDist, endDist, u);
                float gDist = Mathf.Lerp(Mathf.Max(0f, startDist - 2.6f), Mathf.Max(0f, endDist - 2.6f), u);

                Vector3 bp = CinematicCameraRig.SampleSplineAtDistance(YardToForestSprintPath, bDist, out Vector3 bFwd);
                bp.y = SiteLayout.HillHeight(bp.x, bp.z) + 0.01f;
                Vector3 gp = CinematicCameraRig.SampleSplineAtDistance(YardToForestSprintPath, gDist, out Vector3 gFwd);
                gp.y = SiteLayout.HillHeight(gp.x, gp.z) + 0.01f;

                if (cast.Bride)
                {
                    cast.Bride.mode = KhmerAnimMode.SprintRun;
                    cast.Bride.transform.SetPositionAndRotation(bp, Quaternion.LookRotation(bFwd));
                }
                if (cast.Groom)
                {
                    cast.Groom.mode = KhmerAnimMode.SprintRun;
                    cast.Groom.transform.SetPositionAndRotation(gp, Quaternion.LookRotation(gFwd));
                }
                Vector3 pairMid = 0.5f * (bp + gp) + Vector3.up * 1.18f;
                if (cast.Mother)
                {
                    cast.Mother.mode = u < 0.55f ? KhmerAnimMode.UrgentPointAlert : KhmerAnimMode.DesperateCall;
                    cast.Mother.emotion = KhmerEmotion.Worried;
                    Vector3 toPair = pairMid - motherStopPos; toPair.y = 0f;
                    cast.Mother.transform.SetPositionAndRotation(motherStopPos, Quaternion.LookRotation(toPair.normalized));
                    cast.Mother.pointWorldPos = pairMid;
                    cast.Mother.lookWorldPos = pairMid;
                }

                Vector3 toForest = pairMid - motherStopPos; toForest.y = 0f;
                if (toForest.sqrMagnitude < 1e-4f) toForest = new Vector3(-1f, 0f, 0.7f);
                toForest.Normalize();
                // Hitchcock Vertigo Dolly-Zoom pulling back while zooming in so the dark forest looms behind Mother!
                cam.SetDollyZoomPose(
                    subjectAnchor: motherStopPos + Vector3.up * 1.44f,
                    lookTarget: pairMid,
                    cameraForwardFromSubject: -toForest,
                    startDist: 1.45f,
                    endDist: 2.35f,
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
            }, captureAtU: 0.50f, fadeInDur: 0f, fadeOutDur: 0.28f);

            // =====================================================================
            // SHOTS 40A & 40B — VILLAGERS SEARCHING MIDDLE OF THE DARK FOREST WITH FLASHLIGHTS!
            // =====================================================================
            var searchers = new List<ForestSearcher>(11);
            yield return ctx.BlackBeat(0.32f, () =>
            {
                foreach (var lt in sectionLights)
                    if (lt) lt.SetActive(false);

                ctx.Light.ApplyMoonlitHorrorForest();
                ctx.Audio.DuckMusic(0f);
                ctx.Audio.PlayForestWind(0.34f);
                ctx.Audio.SetHorrorDrone(0.58f);
                ctx.Audio.PlayFlashbackPulse(0.30f);

                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                cast.CleanupProcessionOnlyCast();

                // Bride & Groom have vanished into the deep dark forest!
                if (cast.Bride) cast.Bride.gameObject.SetActive(false);
                if (cast.Groom) cast.Groom.gameObject.SetActive(false);

                // Subtle eerie moonlit canopy rim so towering trunks stay dark & atmospheric while real SpotLight beams cut the gloom!
                SpawnLight("ForestMoonMistKey", MiddleForestCenter + new Vector3(0f, 10.0f, 0f), 0.58f, 36.0f, new Color(0.38f, 0.56f, 0.82f));

                // Mother leading the desperate search in the middle of the forest with a bright sweeping flashlight!
                if (cast.Mother)
                {
                    Vector3 mStart = MiddleForestCenter + new Vector3(3.2f, 0f, -5.2f);
                    Vector3 mEnd   = MiddleForestCenter + new Vector3(-2.4f, 0f, 2.8f);
                    mStart.y = SiteLayout.HillHeight(mStart.x, mStart.z) + 0.01f;
                    mEnd.y   = SiteLayout.HillHeight(mEnd.x, mEnd.z) + 0.01f;
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.enableFootIK = true;
                    cast.Mother.mode = KhmerAnimMode.SearchFlashlight;
                    cast.Mother.emotion = KhmerEmotion.Worried;
                    cast.Mother.transform.SetPositionAndRotation(mStart, Quaternion.LookRotation((mEnd - mStart).normalized));
                    cast.Mother.ResetMotionTracking();
                    sectionProps.Add(props.AttachVillagerFlashlight(cast.Mother.transform, addSpotLight: true));
                    searchers.Add(new ForestSearcher { Anim = cast.Mother, StartPos = mStart, EndPos = mEnd, Speed = 1.65f, Calling = true });
                }

                // 10 Villagers fanned out through the middle of the dark forest sweeping bright flashlights!
                Vector2[] startOffsets =
                {
                    new(-6.8f, -6.5f), new( 7.6f, -4.8f), new(-10.5f,  1.2f), new( 9.5f,  2.8f), new(-3.2f,  4.2f),
                    new( 4.8f,  6.5f), new(-8.2f,  8.4f), new(  1.2f, -8.5f), new(-12.5f,-2.5f), new(12.0f, -1.5f),
                };
                Vector2[] marchDirs =
                {
                    new(-0.35f, 0.94f), new(-0.55f, 0.83f), new( 0.25f, 0.96f), new(-0.40f, 0.92f), new(-0.20f, 0.98f),
                    new(-0.48f, 0.88f), new( 0.10f, 0.99f), new(-0.15f, 0.98f), new( 0.30f, 0.95f), new(-0.62f, 0.78f),
                };

                KhmerCharacterStyle[] fStyles = { KhmerCharacterStyle.GuestFemale1_EmeraldBridesmaid, KhmerCharacterStyle.GuestFemale2_LotusPinkCousin, KhmerCharacterStyle.GuestFemale4_MarigoldAuntKrama, KhmerCharacterStyle.GuestFemale5_PurpleElderAunt };
                KhmerCharacterStyle[] mStyles = { KhmerCharacterStyle.GuestMale1_ElderAcharWhite, KhmerCharacterStyle.GuestMale2_YoungFriendNavy, KhmerCharacterStyle.GuestMale3_UncleBurgundyKrama, KhmerCharacterStyle.GuestMale4_YoungCousinOlive, KhmerCharacterStyle.GuestMale5_SeniorUncleGlasses };

                for (int i = 0; i < 10; i++)
                {
                    KhmerHumanAnimator v = null;
                    if (i < cast.CoreGuests.Count && cast.CoreGuests[i])
                    {
                        v = cast.CoreGuests[i];
                        v.gameObject.SetActive(true);
                    }
                    else
                    {
                        bool male = i % 2 == 0;
                        v = cast.SpawnProcessionOnlyActor(male, male ? mStyles[i % mStyles.Length] : fStyles[i % fStyles.Length],
                            $"Forest Search Villager {i + 1}", phase: i * 0.57f, castShadows: false, uniqueVariantId: 40 + i);
                    }
                    if (!v) continue;

                    Vector3 sp = MiddleForestCenter + new Vector3(startOffsets[i].x, 0f, startOffsets[i].y);
                    Vector3 ep = sp + new Vector3(marchDirs[i].x, 0f, marchDirs[i].y) * (9.5f + (i % 3) * 2.2f);
                    sp.y = SiteLayout.HillHeight(sp.x, sp.z) + 0.01f;
                    ep.y = SiteLayout.HillHeight(ep.x, ep.z) + 0.01f;

                    v.enableFootIK = false;
                    v.mode = KhmerAnimMode.SearchFlashlight;
                    v.emotion = KhmerEmotion.Worried;
                    v.transform.SetPositionAndRotation(sp, Quaternion.LookRotation((ep - sp).normalized));
                    v.ResetMotionTracking();
                    // Real SpotLights on front 7 villagers + glowing flashlight lenses on all 10!
                    sectionProps.Add(props.AttachVillagerFlashlight(v.transform, addSpotLight: i < 7));
                    searchers.Add(new ForestSearcher { Anim = v, StartPos = sp, EndPos = ep, Speed = 1.45f + (i % 3) * 0.28f });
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

            // 40A (6.5s): Ground-level eerie Steadicam gliding through the wide-open center-west clearing (100% trunk-free!)
            var s40ACues = new[]
            {
                new CinematicCue(0.06f, DialogueSpeaker.Mother, "Mother",   "BOPHA!! VANNA!! CAN YOU HEAR US?!", "S40_MotherSearch_01"),
                new CinematicCue(0.48f, DialogueSpeaker.Guest,  "Villager", "Spread out through the middle of the woods — check every tree!!", "S40_VillagerSearch_02"),
            };
            Vector3 fAP0 = MiddleForestCenter + new Vector3(-6.2f, 1.88f, -2.4f);
            Vector3 fAP1 = MiddleForestCenter + new Vector3(-5.0f, 1.94f, -0.6f);
            Vector3 fAP2 = MiddleForestCenter + new Vector3(-3.8f, 2.00f,  1.2f);

            yield return ctx.RunDialogueShot("S40A_Forest_VillagersSearchGround", 6.5f, s40ACues, (u, dt) =>
            {
                UpdateForestSearchers(u * 0.52f);
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(fAP0, fAP1, fAP2, e);
                Vector3 look = MiddleForestCenter + new Vector3(-1.2f, 1.32f, 3.8f);
                cam.SetLensTrack(28f, eye, look, focusRange: 10.0f, bokehStrength: 0.16f);
                cam.SetChaseHandheldPose(eye, look, Time.time, strideSpeed: 2.1f, bankDeg: 0f, dutchDeg: -2.8f, panicAmp: 0.70f);
            }, captureAtU: 0.52f, fadeInDur: 0.35f, fadeOutDur: 0f);

            // 40B (6.8s): Chilling crane rising cleanly out of the wide-open western clearing BELOW the dark canopy (+3.2m -> +7.8m)!
            var s40BCues = new[]
            {
                new CinematicCue(0.14f, DialogueSpeaker.Mother, "Mother", "Bopha... my daughter... please answer me...!", "S40_MotherSearch_03"),
            };
            Vector3 fBP0 = MiddleForestCenter + new Vector3(-5.8f, 3.2f, -5.0f);
            Vector3 fBP1 = MiddleForestCenter + new Vector3(-8.0f, 5.4f, -7.8f);
            Vector3 fBP2 = MiddleForestCenter + new Vector3(-10.4f, 7.8f, -10.8f);
            bool forestWhisperFired = false;

            yield return ctx.RunDialogueShot("S40B_Forest_MiddleOfForestCrane", 6.8f, s40BCues, (u, dt) =>
            {
                if (!forestWhisperFired && u > 0.58f)
                {
                    forestWhisperFired = true;
                    ctx.Audio.PlayWhisper(0.38f);
                }
                UpdateForestSearchers(0.52f + u * 0.48f);
                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(fBP0, fBP1, fBP2, e);
                Vector3 look = MiddleForestCenter + new Vector3(-2.6f, 1.05f, 3.2f);
                cam.SetLensTrack(26f, eye, look, focusRange: 18.0f, bokehStrength: 0.08f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.005f, rollAmp: 0.10f, dutchDeg: Mathf.Lerp(-2.4f, 0f, e));
            }, captureAtU: 0.55f, fadeInDur: 0f, fadeOutDur: 0.85f);

            // Cleanup temporary props & lights before final title card
            foreach (var p in sectionProps)  if (p) p.SetActive(false);
            foreach (var lt in sectionLights) if (lt) lt.SetActive(false);

            // =====================================================================
            // FINAL CLIMAX TITLE CARD — "THAT NIGHT"
            // =====================================================================
            ctx.SetHardBlack();
            ctx.HideBanner();
            ctx.ClearSubtitle();
            ctx.Audio.DuckMusic(0f);
            ctx.Audio.DuckAmbience(0f);
            ctx.Audio.SetHorrorDrone(0.28f);
            ctx.Director.SetCinematicLetterbox(false);
            yield return new WaitForSeconds(1.0f * ctx.DurationScale);

            ctx.Director.SetTitleCard(true);
            yield return new WaitForSeconds(4.4f * ctx.DurationScale);
            ctx.Director.SetTitleCard(false);
            ctx.Audio.SetHorrorDrone(0f);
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
