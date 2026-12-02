using System.Collections;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// ACT II — AFTERNOON WEDDING (12:00 PM – 5:00 PM):
    /// 1. Bridal Bedroom Silk Outfit Preparation (no antique jewelry shown)
    /// 2. Traditional Khmer Silk Outfit Reveal outdoors
    /// 3. Bongvil Popil Candle Circle INSIDE the Stilt House (01 HOUSE, y = 23.70)
    /// 4. Chong Dai Sacred Wrist-Tying AT THE AUTHORED 'Sen Chang Dai' ALTAR IN THE HOUSE (4.50, 23.70, 22.13)
    /// 5. Pka Sla Ceremonial Flower Shower INSIDE the Stilt House (y = 23.70).
    /// (Photo-shooting ceremony removed per direction.)
    /// </summary>
    public sealed class AfternoonWeddingSection
    {
        public IEnumerator Play(WeddingCinematicContext ctx)
        {
            var cast = ctx.Cast;
            var props = ctx.Props;
            var cam = ctx.Cam;

            Vector3 houseCenter = new(-1.40f, 23.70f, 19.53f);
            // Authored wrist-tying ceremony altar inside 01 HOUSE ('Sacred wrist-tying ceremony altar - Sen Chang Dai', rotY = 66 deg)
            Vector3 senChangDaiPos = new(4.50f, 23.70f, 22.13f);
            Vector3 senFwd   = Quaternion.Euler(0f, 66f, 0f) * Vector3.forward; // Points toward east wall & urns (+0.91, 0, +0.41)
            Vector3 senOut   = -senFwd;                                         // Faces open living room (-0.91, 0, -0.41)
            Vector3 senRight = Vector3.Cross(Vector3.up, senOut).normalized;

            GameObject indoorKeyGo = new("AfternoonHouseCeremonyLight");
            props.AllCreated.Add(indoorKeyGo);
            var indoorKey = indoorKeyGo.AddComponent<Light>();
            indoorKey.type = LightType.Point;
            indoorKey.color = new Color(1.0f, 0.90f, 0.74f);
            indoorKey.intensity = 2.15f;
            indoorKey.range = 11.5f;
            indoorKey.shadows = LightShadows.None;
            indoorKeyGo.SetActive(false);

            // =====================================================================
            // SHOT 011 — AFTERNOON PREPARATION IN KHMER BRIDAL SILK (NO ANTIQUE JEWELRY SHOWN)
            // =====================================================================
            yield return ctx.QuickDissolve(() =>
            {
                ctx.Light.ApplyAfternoon();
                ctx.Audio.DuckMusic(0.14f);
                ctx.Audio.DuckAmbience(0.04f);
                ctx.SetBanner("12:15 PM  ·  AFTERNOON PREPARATION", "DRESSING IN KHMER SILK",
                    "Mother helps Bopha prepare in her shimmering golden Sbai and woven silk Sampot for the afternoon blessings.");

                cast.HideAllCoreGuests();
                cast.ClearAllLookTargets();
                if (cast.Groom) cast.Groom.gameObject.SetActive(false);
                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.IdleWarm;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.transform.SetPositionAndRotation(new Vector3(-4.53f, 23.70f, 23.80f), Quaternion.Euler(0f, 118f, 0f));
                }
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.IdleWarm;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    cast.Mother.transform.SetPositionAndRotation(new Vector3(-5.05f, 23.70f, 24.35f), Quaternion.Euler(0f, 142f, 0f));
                }
                cast.ResetAllMotionTrackers();
            });

            var bedroomFill = new GameObject("BedroomPrepKeyLight");
            props.AllCreated.Add(bedroomFill);
            bedroomFill.transform.position = new Vector3(-3.85f, 25.35f, 23.35f);
            var bLight = bedroomFill.AddComponent<Light>();
            bLight.type = LightType.Point; bLight.color = new Color(1.0f, 0.90f, 0.74f); bLight.intensity = 1.65f; bLight.range = 4.5f;

            Vector3 s11A = new(-3.15f, 25.18f, 23.05f);
            Vector3 s11B = new(-3.55f, 25.12f, 23.30f);
            Vector3 s11Look = new(-4.68f, 25.02f, 23.95f);
            yield return ctx.RunShot("S11_Afternoon_BridalPrep", 4.0f, (u, dt) =>
            {
                float s = Mathf.SmoothStep(0f, 1f, u);
                Vector3 eye = Vector3.Lerp(s11A, s11B, s);
                cam.SetLens(55f, focusDist: Vector3.Distance(eye, s11Look), focusRange: 1.8f, bokehStrength: 0.36f);
                cam.ApplyPose(eye, s11Look, Time.time, 0.007f, 0.22f);
            });
            if (bedroomFill) bedroomFill.SetActive(false);

            // =====================================================================
            // SHOT 012 — TRADITIONAL KHMER WEDDING OUTFIT REVEAL (50mm Hero Crane-Up)
            // =====================================================================
            Vector3 bayCenter = new(0.2f, CinematicCameraRig.GroundHeightAt(0.2f, -1.6f, SiteLayout.HillElevation) + 0.02f, -1.6f);
            yield return ctx.QuickDissolve(() =>
            {
                ctx.Audio.PlayPhlengKar(0.36f);
                ctx.Audio.PlayCrowdAmbience(0.14f);
                ctx.SetBanner("12:45 PM  ·  AFTERNOON CEREMONY", "ROYAL KHMER SILK REVEAL",
                    "Dressed in handwoven silk Sampot, golden Sbai, and ceremonial sash, the couple steps forward.");

                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.IdleWarm;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.transform.SetPositionAndRotation(bayCenter + new Vector3(0.48f, 0f, 0f), Quaternion.Euler(0f, 188f, 0f));
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.IdleWarm;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.transform.SetPositionAndRotation(bayCenter + new Vector3(-0.48f, 0f, 0f), Quaternion.Euler(0f, 172f, 0f));
                }
                if (cast.Mother)
                {
                    cast.Mother.mode = KhmerAnimMode.ClapCheer;
                    cast.Mother.transform.SetPositionAndRotation(bayCenter + new Vector3(2.2f, 0f, -0.9f), Quaternion.Euler(0f, -110f, 0f));
                }
                cast.PlaceCoreGuestsInArc(bayCenter, radius: 4.1f, startDeg: -165f, endDeg: -15f, KhmerAnimMode.ClapCheer, maxCount: 10);
                cast.ResetAllMotionTrackers();
            });

            cam.SetLens(50f, focusDist: 3.3f, focusRange: 2.5f, bokehStrength: 0.34f);
            Vector3 s12A = bayCenter + new Vector3(1.6f, 0.85f, -3.35f);
            Vector3 s12B = bayCenter + new Vector3(-1.4f, 1.65f, -3.20f);
            yield return ctx.RunShot("S12_Afternoon_OutfitReveal", 4.6f, (u, dt) =>
            {
                float s = Mathf.SmoothStep(0f, 1f, u);
                Vector3 look = bayCenter + Vector3.up * Mathf.Lerp(0.75f, 1.46f, s);
                cam.ApplyPose(Vector3.Lerp(s12A, s12B, s), look, Time.time, 0.011f, 0.35f);
            });

            // =====================================================================
            // SHOT 013 — BONGVIL POPIL AT THE RIGHT-SIDE WRIST-TYING PLACE ('SEN CHANG DAI')!
            // (All indoor afternoon ceremonies — Bongvil Popil, Chong Dai, Pka Sla — happen together here!)
            // =====================================================================
            GameObject popilFlame = null;
            yield return ctx.QuickDissolve(() =>
            {
                ctx.SetBanner("1:30 PM  ·  RIGHT-SIDE CEREMONY ALTAR (SEN CHANG DAI)", "BONGVIL POPIL — Passing the Sacred Flame",
                    "Seated together at the wrist-tying altar on the right side of the house, elders pass the glowing Popil flame clockwise.");

                indoorKeyGo.SetActive(true);
                indoorKeyGo.transform.position = senChangDaiPos + senOut * 1.15f + Vector3.up * 2.0f;

                Quaternion faceRoom = Quaternion.LookRotation(senOut);
                if (cast.Bride)
                {
                    cast.Bride.mode = KhmerAnimMode.KneelSampeah;
                    cast.Bride.emotion = KhmerEmotion.Reverent;
                    cast.Bride.transform.SetPositionAndRotation(senChangDaiPos + senFwd * 0.30f + senRight * 0.44f, faceRoom);
                }
                if (cast.Groom)
                {
                    cast.Groom.mode = KhmerAnimMode.KneelSampeah;
                    cast.Groom.emotion = KhmerEmotion.Reverent;
                    cast.Groom.transform.SetPositionAndRotation(senChangDaiPos + senFwd * 0.30f - senRight * 0.44f, faceRoom);
                }
                if (cast.Mother)
                {
                    cast.Mother.mode = KhmerAnimMode.PopilPass;
                    Vector3 mp = senChangDaiPos + senOut * 1.25f + senRight * 0.55f; mp.y = 23.70f;
                    Vector3 toC = (senChangDaiPos - mp); toC.y = 0f;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(toC.normalized));
                }
                // Semi-circle of seated elders around the right-side Sen Chang Dai mat passing the Popil flame!
                Vector2[] popilElders =
                {
                    new(-0.55f, 1.30f),
                    new( 1.50f, 0.85f),
                    new(-1.50f, 0.85f),
                    new( 1.85f, -0.15f),
                    new(-1.85f, -0.15f),
                };
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    bool show = i < popilElders.Length;
                    cast.CoreGuests[i].gameObject.SetActive(show);
                    if (!show) continue;
                    cast.CoreGuests[i].mode = KhmerAnimMode.PopilPass;
                    cast.CoreGuests[i].emotion = KhmerEmotion.Reverent;
                    Vector3 ep = senChangDaiPos + senRight * popilElders[i].x + senOut * popilElders[i].y;
                    ep.y = 23.70f;
                    Vector3 toC = (senChangDaiPos + senFwd * 0.25f) - ep; toC.y = 0f;
                    cast.CoreGuests[i].transform.SetPositionAndRotation(ep, Quaternion.LookRotation(toC.normalized));
                }
                popilFlame = props.CreatePopilCandleHolder(senChangDaiPos + Vector3.up * 0.92f);
                cast.ResetAllMotionTrackers();
            });

            if (ctx.Narrative) ctx.Narrative.PlaySequence(ChapterOneNarrative.WeddingCinematic_AfternoonBlessings());
            cam.SetLens(38f, focusDist: 2.9f, focusRange: 3.0f, bokehStrength: 0.26f);
            Vector3 s13A = senChangDaiPos + senOut * 3.15f + senRight * 1.45f + Vector3.up * 1.62f;
            Vector3 s13B = senChangDaiPos + senOut * 3.05f - senRight * 1.35f + Vector3.up * 1.56f;
            yield return ctx.RunShot("S13_Afternoon_BongvilPopil", 5.2f, (u, dt) =>
            {
                float ang = Mathf.Lerp(-80f, 80f, Mathf.PingPong(u * 2f, 1f)) * Mathf.Deg2Rad;
                if (popilFlame)
                {
                    Vector3 arcDir = Quaternion.Euler(0f, ang * Mathf.Rad2Deg, 0f) * senOut;
                    Vector3 fp = senChangDaiPos + arcDir * 1.25f + Vector3.up * (0.94f + Mathf.Sin(u * 10f) * 0.04f);
                    popilFlame.transform.SetPositionAndRotation(fp, Quaternion.LookRotation((senChangDaiPos - fp).normalized));
                }
                float s = Mathf.SmoothStep(0f, 1f, u);
                cam.ApplyPose(Vector3.Lerp(s13A, s13B, s), senChangDaiPos + Vector3.up * 0.88f, Time.time, 0.009f, 0.26f);
            });
            if (popilFlame) popilFlame.SetActive(false);

            // =====================================================================
            // SHOT 014 — CHONG DAI WRIST-TYING AT THE AUTHORED 'SEN CHANG DAI' PLACE IN HOUSE!
            // =====================================================================
            GameObject chongDaiBowl = null;
            yield return ctx.QuickDissolve(() =>
            {
                ctx.SetBanner("2:30 PM  ·  SEN CHANG DAI ALTAR IN THE HOUSE", "CHONG DAI — Sacred Wrist-Tying",
                    "At the sacred wrist-tying altar inside the house, Mother and elders tie crimson blessing threads onto Bopha and Vanna.");

                indoorKeyGo.SetActive(true);
                indoorKeyGo.transform.position = senChangDaiPos + senOut * 1.1f + Vector3.up * 2.0f;

                Quaternion faceRoom  = Quaternion.LookRotation(senOut);
                Quaternion faceAltar = Quaternion.LookRotation(senFwd);

                // Couple kneeling cleanly at the authored Sen Chang Dai altar facing out toward Mother & elders!
                if (cast.Bride)
                {
                    cast.Bride.mode = KhmerAnimMode.KneelSampeah;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.transform.SetPositionAndRotation(senChangDaiPos + senFwd * 0.35f + senRight * 0.44f, faceRoom);
                }
                if (cast.Groom)
                {
                    cast.Groom.mode = KhmerAnimMode.KneelSampeah;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.transform.SetPositionAndRotation(senChangDaiPos + senFwd * 0.35f - senRight * 0.44f, faceRoom);
                }
                // Mother kneeling right across from Bopha tying the red thread!
                if (cast.Mother)
                {
                    cast.Mother.mode = KhmerAnimMode.WristTieBless;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    cast.Mother.transform.SetPositionAndRotation(senChangDaiPos + senOut * 0.95f + senRight * 0.46f, faceAltar);
                }
                chongDaiBowl = props.CreateChongDaiBowl(senChangDaiPos + senOut * 0.32f + senRight * 0.04f + Vector3.up * 0.01f);

                // 3 elders kneeling respectfully beside Mother & flanking the Sen Chang Dai mat (leaving center sightline 100% clear!)
                Vector2[] elderSlots =
                {
                    new(-0.58f, 0.98f), // Elder across from Groom
                    new( 1.55f, 0.65f), // Right flank elder
                    new(-1.55f, 0.65f), // Left flank elder
                };
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    bool show = i < elderSlots.Length;
                    cast.CoreGuests[i].gameObject.SetActive(show);
                    if (!show) continue;
                    cast.CoreGuests[i].mode = i == 0 ? KhmerAnimMode.WristTieBless : KhmerAnimMode.KneelSampeah;
                    cast.CoreGuests[i].emotion = KhmerEmotion.Joyful;
                    Vector3 ep = senChangDaiPos + senRight * elderSlots[i].x + senOut * elderSlots[i].y;
                    ep.y = 23.70f;
                    Vector3 toCouple = (senChangDaiPos + senFwd * 0.35f) - ep; toCouple.y = 0f;
                    cast.CoreGuests[i].transform.SetPositionAndRotation(ep, Quaternion.LookRotation(toCouple.normalized));
                }
                cast.ResetAllMotionTrackers();
            });

            // Smooth unobstructed glide across the authored Sen Chang Dai wrist-tying altar!
            cam.SetLens(45f, focusDist: 2.6f, focusRange: 2.4f, bokehStrength: 0.30f);
            Vector3 s14A = senChangDaiPos + senOut * 2.55f + senRight * 1.10f + Vector3.up * 1.56f;
            Vector3 s14B = senChangDaiPos + senOut * 2.45f - senRight * 0.90f + Vector3.up * 1.50f;
            Vector3 s14Look = senChangDaiPos + senFwd * 0.15f + Vector3.up * 0.85f;
            yield return ctx.RunShot("S14_Afternoon_ChongDaiWristTying", 5.0f, (u, dt) =>
            {
                float s = Mathf.SmoothStep(0f, 1f, u);
                cam.ApplyPose(Vector3.Lerp(s14A, s14B, s), s14Look, Time.time, 0.008f, 0.25f);
            });
            if (chongDaiBowl) chongDaiBowl.SetActive(false);

            // =====================================================================
            // SHOT 015 — PKA SLA FLOWER SHOWER AT SEN CHANG DAI IN THE HOUSE (45mm)
            // =====================================================================
            GameObject petalShower = null;
            yield return ctx.QuickDissolve(() =>
            {
                ctx.SetBanner("3:30 PM  ·  INSIDE THE STILT HOUSE", "PKA SLA — Ceremonial Flower Shower",
                    "Relatives shower golden-white Pka Sla blossoms over Bopha and Vanna as they bow in gratitude.");
                indoorKeyGo.SetActive(true);
                indoorKeyGo.transform.position = senChangDaiPos + senOut * 1.2f + Vector3.up * 2.05f;

                Quaternion faceRoom = Quaternion.LookRotation(senOut);
                if (cast.Bride)
                {
                    cast.Bride.mode = KhmerAnimMode.SampeahBow;
                    cast.Bride.transform.SetPositionAndRotation(senChangDaiPos + senFwd * 0.25f + senRight * 0.44f, faceRoom);
                }
                if (cast.Groom)
                {
                    cast.Groom.mode = KhmerAnimMode.SampeahBow;
                    cast.Groom.transform.SetPositionAndRotation(senChangDaiPos + senFwd * 0.25f - senRight * 0.44f, faceRoom);
                }
                if (cast.Mother)
                {
                    cast.Mother.mode = KhmerAnimMode.BlessingReach;
                    Vector3 mp = senChangDaiPos + senOut * 1.35f + senRight * 1.15f; mp.y = 23.70f;
                    Vector3 toC = (senChangDaiPos - mp); toC.y = 0f;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(toC.normalized));
                }
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    bool show = i < 4;
                    cast.CoreGuests[i].gameObject.SetActive(show);
                    if (!show) continue;
                    cast.CoreGuests[i].mode = KhmerAnimMode.BlessingReach;
                    float ang = Mathf.Lerp(-65f, 65f, i / 3f);
                    Vector3 dirOut = Quaternion.Euler(0f, ang, 0f) * senOut;
                    Vector3 gp = senChangDaiPos + dirOut * 2.05f; gp.y = 23.70f;
                    Vector3 toC = senChangDaiPos - gp; toC.y = 0f;
                    cast.CoreGuests[i].transform.SetPositionAndRotation(gp, Quaternion.LookRotation(toC.normalized));
                }
                petalShower = props.CreatePkaSlaPetalShower(senChangDaiPos + Vector3.up * 2.25f);
                cast.ResetAllMotionTrackers();
            });

            if (ctx.Narrative) ctx.Narrative.PlaySequence(ChapterOneNarrative.WeddingCinematic_FlowerShowerAndEntrance());
            cam.SetLens(45f, focusDist: 2.9f, focusRange: 2.8f, bokehStrength: 0.28f);
            Vector3 s15A = senChangDaiPos + senOut * 2.85f + senRight * 1.35f + Vector3.up * 1.48f;
            Vector3 s15B = senChangDaiPos + senOut * 2.75f - senRight * 1.25f + Vector3.up * 1.56f;
            yield return ctx.RunShot("S15_Afternoon_PkaSlaShower", 4.8f, (u, dt) =>
            {
                float s = Mathf.SmoothStep(0f, 1f, u);
                cam.ApplyPose(Vector3.Lerp(s15A, s15B, s), senChangDaiPos + Vector3.up * 1.28f, Time.time, 0.010f, 0.32f);
            });
            if (petalShower) petalShower.SetActive(false);

            // =====================================================================
            // SHOT 015B — HOLDING THE SBAI HALF-CIRCLE WALK AROUND SEN CHANG DAI!
            // (Groom leads wearing golden Sbai sash, Bopha holds the end walking half a circle around the wrist-tying altar!)
            // =====================================================================
            GameObject groomSbai = null;
            Transform sbaiGrabPoint = null;
            if (cast.Groom)
                groomSbai = props.CreateGroomSbaiSash(cast.Groom.transform, out sbaiGrabPoint);

            ctx.SetBanner("4:00 PM  ·  SEN CHANG DAI CEREMONY", "HOLDING THE GOLDEN SBAI",
                "Following traditional Khmer custom, Bopha gently holds the end of Vanna's golden Sbai as they walk a graceful half-circle around the altar.");

            const float walkRadius = 1.62f;
            void PlaceCoupleOnHalfCircle(float groomAngDeg, float dt)
            {
                // Groom leads along the open living-room half-circle (-74 deg -> +74 deg around senOut!)
                float gRad = groomAngDeg * Mathf.Deg2Rad;
                Vector3 gRadial = (senOut * Mathf.Cos(gRad) + senRight * Mathf.Sin(gRad)).normalized;
                Vector3 gTangent = (-senOut * Mathf.Sin(gRad) + senRight * Mathf.Cos(gRad)).normalized;
                Vector3 gPos = senChangDaiPos + gRadial * walkRadius;
                gPos.y = 23.70f;
                if (cast.Groom)
                {
                    cast.Groom.dignifiedGait = true;
                    cast.Groom.mode = KhmerAnimMode.WalkNatural;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.transform.SetPositionAndRotation(gPos, Quaternion.LookRotation(gTangent));
                }

                // Bopha walks closely behind (~32 deg arc lag = ~0.90m behind Groom) gently holding his golden Sbai sash!
                float bRad = (groomAngDeg - 32f) * Mathf.Deg2Rad;
                Vector3 bRadial = (senOut * Mathf.Cos(bRad) + senRight * Mathf.Sin(bRad)).normalized;
                Vector3 bTangent = (-senOut * Mathf.Sin(bRad) + senRight * Mathf.Cos(bRad)).normalized;
                Vector3 bPos = senChangDaiPos + bRadial * walkRadius;
                bPos.y = 23.70f;
                if (cast.Bride)
                {
                    cast.Bride.dignifiedGait = true;
                    cast.Bride.mode = KhmerAnimMode.WalkNatural;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.holdRightHandTarget = sbaiGrabPoint;
                    cast.Bride.lookWorldPos = gPos + Vector3.up * 1.45f;
                    cast.Bride.transform.SetPositionAndRotation(bPos, Quaternion.LookRotation(bTangent));
                }
            }

            // Place Mother & 2 elders cheering warmly along the flanks (leaving center camera sightline 100% open!)
            if (cast.Mother)
            {
                cast.Mother.mode = KhmerAnimMode.ClapCheer;
                Vector3 mp = senChangDaiPos + senOut * 2.55f - senRight * 1.45f; mp.y = 23.70f;
                Vector3 toC = senChangDaiPos - mp; toC.y = 0f;
                cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(toC.normalized));
            }
            float[] cheerAngs = { -68f, 68f };
            for (int i = 0; i < cast.CoreGuests.Count; i++)
            {
                bool show = i < cheerAngs.Length;
                cast.CoreGuests[i].gameObject.SetActive(show);
                if (!show) continue;
                cast.CoreGuests[i].mode = KhmerAnimMode.ClapCheer;
                Vector3 d = Quaternion.Euler(0f, cheerAngs[i], 0f) * senOut;
                Vector3 gp = senChangDaiPos + d * 2.85f; gp.y = 23.70f;
                Vector3 toC = senChangDaiPos - gp; toC.y = 0f;
                cast.CoreGuests[i].transform.SetPositionAndRotation(gp, Quaternion.LookRotation(toC.normalized));
            }

            PlaceCoupleOnHalfCircle(-74f, 0.016f);
            cast.ResetAllMotionTrackers();

            // Smooth side-front camera gliding across the open living room following the half-circle Sbai walk!
            cam.SetLens(40f, focusDist: 3.1f, focusRange: 3.2f, bokehStrength: 0.24f);
            Vector3 s15bA = senChangDaiPos + senOut * 3.75f - senRight * 1.45f + Vector3.up * 1.62f;
            Vector3 s15bB = senChangDaiPos + senOut * 3.65f + senRight * 1.35f + Vector3.up * 1.65f;
            yield return ctx.RunShot("S15B_Afternoon_TongSbaiHalfCircle", 5.2f, (u, dt) =>
            {
                float s = Mathf.SmoothStep(0f, 1f, u);
                float groomAng = Mathf.Lerp(-74f, 76f, s); // Clean half-circle around Sen Chang Dai, then moves straight to Evening!
                PlaceCoupleOnHalfCircle(groomAng, dt);

                Vector3 mid = (cast.Bride && cast.Groom)
                    ? 0.5f * (cast.Bride.transform.position + cast.Groom.transform.position) + Vector3.up * 1.25f
                    : senChangDaiPos + Vector3.up * 1.25f;
                cam.ApplyPose(Vector3.Lerp(s15bA, s15bB, s), mid, Time.time, 0.010f, 0.28f);
            }, captureAtU: 0.52f);

            if (cast.Bride) cast.Bride.holdRightHandTarget = null;
            if (groomSbai) groomSbai.SetActive(false);
            indoorKeyGo.SetActive(false);
        }
    }
}
