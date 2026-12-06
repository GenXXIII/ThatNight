using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// កម្មវិធីពេលរសៀល (AFTERNOON PROGRAM — ALL 4 TRADITIONAL KHMER AFTERNOON CEREMONIES):
    /// Couple wears Hero Royal Deep Maroon-Burgundy &amp; Heavy Embossed Gold Brocade Attire (Photos 3, 4, 6, 8):
    ///   6. ពិធីបុកល័ក្ដ និងបាចផ្កាស្លា — Pounding Red Lac &amp; Opening the Ivory Phka Sla Sheaf (Photo 4)
    ///   7. ពិធីសំពះផ្ទឹម និងចងដៃ — Krab Phtim Prostration Bow &amp; Sacred Red-Thread Wrist-Tying
    ///   8. ពិធីបង្វិលពពិល — Passing 3 Lit Brass Popil Candles &amp; Waving Sacred Smoke Inward (Photo 3)
    ///   9. ពិធីបាចផ្កា (បញ្ចប់កិច្ចពិធី) — Joyful Flower Shower -> Authentic Tong Sbai Walk (Photo 6)
    ///      physically crossing the timber hall and entering the Bridal Chamber (បន្ទប់មង្គល)!
    /// </summary>
    public sealed class AfternoonWeddingSection
    {
        public const string HeaderAfternoonKhmer = "កម្មវិធីពេលរសៀល";

        public IEnumerator Play(WeddingCinematicContext ctx)
        {
            var cast = ctx.Cast;
            var props = ctx.Props;
            var cam = ctx.Cam;

            Vector3 senChangDaiPos = new(4.50f, 23.70f, 22.13f);
            Vector3 senFwd   = Quaternion.Euler(0f, 66f, 0f) * Vector3.forward;
            Vector3 senOut   = -senFwd; // Points WSW into the wide-open stilt-house hall!
            Vector3 senRight = Vector3.Cross(Vector3.up, senOut).normalized;
            Quaternion faceRoom = Quaternion.LookRotation(senOut);

            KhmerHumanAnimator achar = cast.CoreGuests.Count > 1 ? cast.CoreGuests[1] : null;
            KhmerHumanAnimator elderAunt = cast.CoreGuests.Count > 6 ? cast.CoreGuests[6] : (cast.CoreGuests.Count > 0 ? cast.CoreGuests[0] : null);

            var indoorKeyGo = new GameObject("AfternoonHouseCeremonyLight");
            props.AllCreated.Add(indoorKeyGo);
            var indoorKey = indoorKeyGo.AddComponent<Light>();
            indoorKey.type = LightType.Point;
            indoorKey.color = new Color(1.0f, 0.88f, 0.68f);
            indoorKey.intensity = 1.10f;
            indoorKey.range = 11.5f;
            indoorKey.shadows = LightShadows.None;
            indoorKeyGo.SetActive(false);

            // =====================================================================
            // EVENT 6 — ពិធីបុកល័ក្ដ និងបាចផ្កាស្លា (PHOTO 4 MAROON/GOLD SILK + IVORY PHKA SLA SHEAF!)
            // តំណាងឱ្យភាពរឹងមាំ ភាពផ្អែមល្ហែម និងការមានកូនចៅពូនជាចៅតទៅអនាគត។
            // =====================================================================
            GameObject bokLakSetGo = null;

            yield return ctx.BlackBeat(0.28f, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                cast.HideAllCoreGuests();
                cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.AfternoonRoyal_BurgundyGold);
                cast.SetHeroNecklaceVisible(true);

                ctx.Light.ApplyAfternoon();
                ctx.Audio.PlayPhlengKar(0.32f);
                ctx.Audio.PlaySacredBellChime(0.32f);
                ctx.SetBanner(
                    HeaderAfternoonKhmer,
                    "ពិធីបុកល័ក្ដ និងបាចផ្កាស្លា",
                    "តំណាងឱ្យភាពរឹងមាំ ភាពផ្អែមល្ហែម និងការមានកូនចៅពូនជាចៅតទៅអនាគត។");

                indoorKeyGo.SetActive(true);
                indoorKey.intensity = 1.12f;
                indoorKeyGo.transform.position = senChangDaiPos + senOut * 1.45f + Vector3.up * 2.15f;

                // Couple seated side-by-side in deep maroon & heavy gold brocade behind the fan-spread ivory Phka Sla sheaf (Photo 4!)
                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.KneelSampeah;
                    cast.Bride.emotion = KhmerEmotion.Reverent;
                    cast.Bride.transform.SetPositionAndRotation(senChangDaiPos + senFwd * 0.24f + senRight * 0.44f, faceRoom);
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.KneelSampeah;
                    cast.Groom.emotion = KhmerEmotion.Reverent;
                    cast.Groom.transform.SetPositionAndRotation(senChangDaiPos + senFwd * 0.24f - senRight * 0.44f, faceRoom);
                }

                // Elder Auntie kneeling beside the wooden lac mortar rhythmically pounding auspicious red lac!
                if (elderAunt)
                {
                    elderAunt.gameObject.SetActive(true);
                    elderAunt.mode = KhmerAnimMode.KneelPestlePoundLak;
                    elderAunt.emotion = KhmerEmotion.Joyful;
                    Vector3 pPos = senChangDaiPos + senOut * 0.72f - senRight * 0.92f; pPos.y = 23.70f;
                    Vector3 toMortar = (senChangDaiPos + senOut * 0.46f - senRight * 0.42f) - pPos; toMortar.y = 0f;
                    elderAunt.transform.SetPositionAndRotation(pPos, Quaternion.LookRotation(toMortar.normalized));
                }

                bokLakSetGo = props.CreateBokLakAndPkaSlaSet(senChangDaiPos + senOut * 0.08f, faceRoom, elderAunt ? elderAunt.transform : null);

                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.SeatedFloorNormal;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    Vector3 mp = senChangDaiPos + (Quaternion.Euler(0f, 52f, 0f) * senOut) * 2.45f; mp.y = 23.70f;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation((senChangDaiPos - mp).normalized));
                }
                if (achar)
                {
                    achar.gameObject.SetActive(true);
                    achar.mode = KhmerAnimMode.ElderInspectCountTrays;
                    achar.emotion = KhmerEmotion.Joyful;
                    Vector3 ap = senChangDaiPos + (Quaternion.Euler(0f, -48f, 0f) * senOut) * 2.35f; ap.y = 23.70f;
                    achar.transform.SetPositionAndRotation(ap, Quaternion.LookRotation((senChangDaiPos - ap).normalized));
                }
                float[] bgAngs = { -78f, 78f, -102f, 102f };
                int slot = 0;
                for (int i = 0; i < cast.CoreGuests.Count && slot < bgAngs.Length; i++)
                {
                    var g = cast.CoreGuests[i];
                    if (!g || g == achar || g == elderAunt) continue;
                    g.gameObject.SetActive(true);
                    g.mode = KhmerAnimMode.SeatedFloorNormal;
                    g.emotion = KhmerEmotion.Joyful;
                    Vector3 gp = senChangDaiPos + (Quaternion.Euler(0f, bgAngs[slot++], 0f) * senOut) * 2.65f; gp.y = 23.70f;
                    g.transform.SetPositionAndRotation(gp, Quaternion.LookRotation((senChangDaiPos - gp).normalized));
                }
            });

            var c06BokLakCues = new[]
            {
                new CinematicCue(0.06f, DialogueSpeaker.Guest, "Achar Om Seng", "We pound the sacred red lac and open the golden areca blossoms—symbolizing enduring strength, sweetness, and generations to come!", "C06_Achar_01"),
            };
            Vector3 s12P0 = senChangDaiPos + senOut * 2.55f - senRight * 0.72f + Vector3.up * 1.24f;
            Vector3 s12P1 = senChangDaiPos + senOut * 2.62f + Vector3.up * 1.26f;
            Vector3 s12P2 = senChangDaiPos + senOut * 2.48f + senRight * 0.58f + Vector3.up * 1.22f;
            Vector3 s12Look = senChangDaiPos + senOut * 0.12f + Vector3.up * 0.68f;
            yield return ctx.RunDialogueShot("S12_Afternoon_BokLak_PkaSla", 7.0f, c06BokLakCues, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s12P0, s12P1, s12P2, e);
                cam.SetLensTrack(Mathf.Lerp(38f, 43f, e), eye, s12Look, focusRange: 2.6f, bokehStrength: 0.32f);
                cam.SetCinemaPose(eye, s12Look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
            }, captureAtU: 0.52f, fadeInDur: 0.24f, fadeOutDur: 0.20f);

            if (bokLakSetGo) bokLakSetGo.SetActive(false);

            // =====================================================================
            // EVENT 7 — ពិធីសំពះផ្ទឹម និងចងដៃ (KRAB PHTIM BOW & RED-THREAD WRIST-TYING!)
            // មាតាបិតា និងចាស់ទុំចងអំបោះក្រហមលើកដៃកូនកំលោះកូនក្រមុំ ព្រមទាំងជូនពរជ័យសិរីមង្គលក្នុងជីវិតគូ។
            // =====================================================================
            GameObject chongDaiBowl = null;
            GameObject chongDaiPillows = null;
            Vector3 cdBrideSeatPos   = senChangDaiPos + senFwd * 0.24f + senRight * 0.48f; cdBrideSeatPos.y = 23.70f;
            Vector3 cdGroomSeatPos   = senChangDaiPos + senFwd * 0.24f - senRight * 0.48f; cdGroomSeatPos.y = 23.70f;
            Vector3 cdBridePillowPos = cdBrideSeatPos + senOut * 0.27f;
            Vector3 cdGroomPillowPos = cdGroomSeatPos + senOut * 0.27f;
            Vector3 brideLeftPillowWrist  = cdBridePillowPos + Vector3.up * 0.440f - senRight * 0.062f;
            Vector3 brideRightPillowWrist = cdBridePillowPos + Vector3.up * 0.440f + senRight * 0.062f;
            Vector3 groomLeftPillowWrist  = cdGroomPillowPos + Vector3.up * 0.440f - senRight * 0.064f;
            Vector3 groomRightPillowWrist = cdGroomPillowPos + Vector3.up * 0.440f + senRight * 0.064f;

            yield return ctx.BlackBeat(0.20f, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                cast.HideAllCoreGuests();

                ctx.Light.ApplyAfternoon();
                ctx.Audio.PlayPhlengKar(0.28f);
                ctx.SetBanner(
                    HeaderAfternoonKhmer,
                    "ពិធីសំពះផ្ទឹម និងចងដៃ",
                    "មាតាបិតា និងចាស់ទុំចងអំបោះក្រហមលើកដៃកូនកំលោះកូនក្រមុំ ព្រមទាំងជូនពរជ័យសិរីមង្គលក្នុងជីវិតគូ។");

                indoorKeyGo.SetActive(true);
                indoorKey.intensity = 1.06f;
                indoorKeyGo.transform.position = senChangDaiPos + senOut * 1.35f + Vector3.up * 2.15f;

                chongDaiPillows = props.CreateChongDaiWristPillowsAndThreads(cdBridePillowPos, cdGroomPillowPos, faceRoom);
                chongDaiBowl    = props.CreateChongDaiBowl(senChangDaiPos + senOut * 0.56f + Vector3.up * 0.01f);

                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.SampeahPhtimKrab;
                    cast.Bride.emotion = KhmerEmotion.Reverent;
                    cast.Bride.transform.SetPositionAndRotation(cdBrideSeatPos, faceRoom);
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.SampeahPhtimKrab;
                    cast.Groom.emotion = KhmerEmotion.Reverent;
                    cast.Groom.transform.SetPositionAndRotation(cdGroomSeatPos, faceRoom);
                }
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.KneelSampeah;
                    cast.Mother.emotion = KhmerEmotion.Reverent;
                    Vector3 mp = cdBridePillowPos + senRight * 0.52f + senOut * 0.16f; mp.y = 23.70f;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation((cdBridePillowPos - mp).normalized));
                }
                if (achar)
                {
                    achar.gameObject.SetActive(true);
                    achar.mode = KhmerAnimMode.KneelSampeah;
                    achar.emotion = KhmerEmotion.Reverent;
                    Vector3 ep = cdGroomPillowPos - senRight * 0.52f + senOut * 0.16f; ep.y = 23.70f;
                    achar.transform.SetPositionAndRotation(ep, Quaternion.LookRotation((cdGroomPillowPos - ep).normalized));
                }
                float[] outerAngs = { -76f, -46f, 46f, 76f, -102f };
                int cSlot = 0;
                for (int i = 0; i < cast.CoreGuests.Count && cSlot < outerAngs.Length; i++)
                {
                    var g = cast.CoreGuests[i];
                    if (!g || g == achar) continue;
                    g.gameObject.SetActive(true);
                    g.mode = KhmerAnimMode.SeatedFloorNormal;
                    g.emotion = KhmerEmotion.Reverent;
                    Vector3 gp = senChangDaiPos + (Quaternion.Euler(0f, outerAngs[cSlot++], 0f) * senOut) * 2.65f; gp.y = 23.70f;
                    g.transform.SetPositionAndRotation(gp, Quaternion.LookRotation((senChangDaiPos - gp).normalized));
                }
            });

            // S13 — Authentic Cambodian Krab Phtim Bow onto the Twin Crimson Bolster Pillows
            var c07KrabCues = new[]
            {
                new CinematicCue(0.06f, DialogueSpeaker.Guest, "Achar Om Seng", "Side by side, bow together in Sampeah Phtim before your parents and elders to honor their lifelong care.", "C07_Achar_01"),
            };
            Vector3 s13P0 = senChangDaiPos + senOut * 2.68f + senRight * 0.54f + Vector3.up * 1.38f;
            Vector3 s13P1 = senChangDaiPos + senOut * 2.52f - senRight * 0.24f + Vector3.up * 1.32f;
            Vector3 s13Look = senChangDaiPos + senOut * 0.20f + Vector3.up * 0.62f;
            yield return ctx.RunDialogueShot("S13_Afternoon_SampeahPhtim", 5.6f, c07KrabCues, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 eye = Vector3.Lerp(s13P0, s13P1, e);
                cam.SetLensTrack(Mathf.Lerp(38f, 44f, e), eye, s13Look, focusRange: 2.6f, bokehStrength: 0.30f);
                cam.SetCinemaPose(eye, s13Look, Time.time, swayAmp: 0.0035f, rollAmp: 0.07f);
            }, captureAtU: 0.48f, fadeInDur: 0.20f);

            // S14 — Emotional Red-Thread Wrist-Tying (ចងដៃ): Mother Tying Bopha's Wrist & Achar Tying Vanna's Wrist!
            if (cast.Bride)
            {
                cast.Bride.mode = KhmerAnimMode.ChongDaiReceive;
                cast.Bride.emotion = KhmerEmotion.Joyful;
                cast.Bride.lookWorldPos = cdBridePillowPos + Vector3.up * 0.44f;
                cast.Bride.holdLeftHandWorldPos  = brideLeftPillowWrist;
                cast.Bride.holdRightHandWorldPos = brideRightPillowWrist;
            }
            if (cast.Groom)
            {
                cast.Groom.mode = KhmerAnimMode.ChongDaiReceive;
                cast.Groom.emotion = KhmerEmotion.Joyful;
                cast.Groom.lookWorldPos = cdGroomPillowPos + Vector3.up * 0.44f;
                cast.Groom.holdLeftHandWorldPos  = groomLeftPillowWrist;
                cast.Groom.holdRightHandWorldPos = groomRightPillowWrist;
            }
            if (cast.Mother)
            {
                cast.Mother.mode = KhmerAnimMode.WristTieBless;
                cast.Mother.emotion = KhmerEmotion.Joyful;
                cast.Mother.lookWorldPos = brideRightPillowWrist;
            }
            if (achar)
            {
                achar.mode = KhmerAnimMode.WristTieBless;
                achar.emotion = KhmerEmotion.Joyful;
                achar.lookWorldPos = groomLeftPillowWrist;
            }
            cast.SnapAllPosesImmediate();

            var c07TieCues = new[]
            {
                new CinematicCue(0.05f, DialogueSpeaker.Mother, "Mother", "This crimson thread binds your souls together, my children... May love and safety hold you through every night.", "C07_Mother_02"),
                new CinematicCue(0.64f, DialogueSpeaker.Bride,  "Bopha",  "Thank you, Mom... I'll keep your blessing on my wrist always.", "C07_Bride_03"),
            };
            Vector3 s14P0 = senChangDaiPos + senOut * 2.15f + senRight * 0.48f + Vector3.up * 1.22f;
            Vector3 s14P1 = senChangDaiPos + senOut * 1.92f + senRight * 0.22f + Vector3.up * 1.18f;
            Vector3 s14P2 = senChangDaiPos + senOut * 1.78f - senRight * 0.08f + Vector3.up * 1.16f;
            Vector3 s14Look = senChangDaiPos + senOut * 0.24f + Vector3.up * 0.58f;

            yield return ctx.RunDialogueShot("S14_Afternoon_ChongDai", 8.2f, c07TieCues, (u, dt) =>
            {
                float knot = Mathf.Sin(Time.time * 3.0f);
                float knotCos = Mathf.Cos(Time.time * 3.0f);
                if (cast.Mother)
                {
                    cast.Mother.holdLeftHandWorldPos  = brideRightPillowWrist + Vector3.up * (0.036f + knot * 0.008f) - senOut * (0.026f + knotCos * 0.010f);
                    cast.Mother.holdRightHandWorldPos = brideRightPillowWrist + Vector3.up * (0.042f - knot * 0.008f) + senOut * (0.026f + knotCos * 0.012f);
                }
                if (achar)
                {
                    achar.holdLeftHandWorldPos  = groomLeftPillowWrist + Vector3.up * (0.036f - knot * 0.008f) + senOut * (0.026f + knotCos * 0.010f);
                    achar.holdRightHandWorldPos = groomLeftPillowWrist + Vector3.up * (0.042f + knot * 0.008f) - senOut * (0.026f + knotCos * 0.012f);
                }
                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s14P0, s14P1, s14P2, e);
                cam.SetLensTrack(Mathf.Lerp(48f, 56f, e), eye, s14Look, focusRange: 2.0f, bokehStrength: 0.38f);
                cam.SetCinemaPose(eye, s14Look, Time.time, swayAmp: 0.003f, rollAmp: 0.07f);
            }, captureAtU: 0.45f, fadeOutDur: 0.22f);

            cast.ClearAllHandHolds();
            if (chongDaiBowl) chongDaiBowl.SetActive(false);
            if (chongDaiPillows) chongDaiPillows.SetActive(false);

            // =====================================================================
            // EVENT 8 — ពិធីបង្វិលពពិល (SACRED POPIL CANDLE CIRCLE & WAVING SMOKE INWARD — PHOTO 3!)
            // ចាស់ទុំ និងភ្ញៀវកិត្តិយសហុចពពិលអុជទៀនបន្តគ្នាជុំវិញគូស្វាមីភរិយា និងបក់ផ្សែងចូល ដើម្បីប្រសិទ្ធពរឱ្យមានសុខភាពល្អ និងសុភមង្គល។
            // =====================================================================
            GameObject popilCenterGo = null;
            var popilCandles = new List<GameObject>(3);

            yield return ctx.BlackBeat(0.22f, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                cast.HideAllCoreGuests();

                ctx.Light.ApplyGoldenHour();
                ctx.Audio.PlayPhlengKar(0.30f);
                ctx.Audio.PlaySacredBellChime(0.36f);
                ctx.SetBanner(
                    HeaderAfternoonKhmer,
                    "ពិធីបង្វិលពពិល",
                    "ចាស់ទុំ និងភ្ញៀវកិត្តិយសហុចពពិលអុជទៀនបន្តគ្នាជុំវិញគូស្វាមីភរិយា និងបក់ផ្សែងចូល ដើម្បីប្រសិទ្ធពរឱ្យមានសុខភាពល្អ និងសុភមង្គល។");

                indoorKeyGo.SetActive(true);
                indoorKey.intensity = 0.56f; // Warm intimate Popil candlelight glow!
                indoorKeyGo.transform.position = senChangDaiPos + senOut * 1.15f + Vector3.up * 2.0f;

                popilCenterGo = props.CreatePopilFloralCenterpieceAndSmoke(senChangDaiPos + senOut * 0.78f);

                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.KneelSampeah;
                    cast.Bride.emotion = KhmerEmotion.Reverent;
                    cast.Bride.transform.SetPositionAndRotation(senChangDaiPos + senFwd * 0.26f + senRight * 0.44f, faceRoom);
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.KneelSampeah;
                    cast.Groom.emotion = KhmerEmotion.Reverent;
                    cast.Groom.transform.SetPositionAndRotation(senChangDaiPos + senFwd * 0.26f - senRight * 0.44f, faceRoom);
                }
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.PopilWaveSmoke;
                    cast.Mother.emotion = KhmerEmotion.Reverent;
                    Vector3 mDir = Quaternion.Euler(0f, 34f, 0f) * senOut;
                    Vector3 mp = senChangDaiPos + mDir * 2.25f; mp.y = 23.70f;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(((senChangDaiPos + senFwd * 0.2f) - mp).normalized));
                }

                float[] popilCircleAngs = { -34f, 0f, -68f, 68f, -96f, 96f };
                for (int i = 0; i < popilCircleAngs.Length && i < cast.CoreGuests.Count; i++)
                {
                    var g = cast.CoreGuests[i];
                    if (!g) continue;
                    g.gameObject.SetActive(true);
                    g.mode = (i < 2) ? KhmerAnimMode.PopilWaveSmoke : KhmerAnimMode.PopilPass;
                    g.emotion = KhmerEmotion.Reverent;
                    Vector3 dir = Quaternion.Euler(0f, popilCircleAngs[i], 0f) * senOut;
                    Vector3 ep = senChangDaiPos + dir * 2.30f; ep.y = 23.70f;
                    g.transform.SetPositionAndRotation(ep, Quaternion.LookRotation(((senChangDaiPos + senFwd * 0.2f) - ep).normalized));
                }

                for (int c = 0; c < 3; c++)
                    popilCandles.Add(props.CreatePopilCandleHolder(senChangDaiPos + Vector3.up * 0.90f));
            });

            var c08PopilCues = new[]
            {
                new CinematicCue(0.06f, DialogueSpeaker.Guest, "Achar Om Seng", "Pass the sacred Popil flame clockwise around the couple and wave the blessed smoke inward for health, warmth, and lifelong harmony!", "C08_Achar_01"),
            };
            float senOutYaw = Mathf.Atan2(senOut.z, senOut.x) * Mathf.Rad2Deg;
            yield return ctx.RunDialogueShot("S15_Afternoon_BongvilPopil", 7.2f, c08PopilCues, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                // 3 brass Popil leaf-candles rotating smoothly clockwise around the couple & floral centerpiece!
                for (int c = 0; c < popilCandles.Count; c++)
                {
                    if (!popilCandles[c]) continue;
                    float ang = Mathf.Lerp(-55f, 55f, e) + (c - 1) * 44f;
                    Vector3 arcDir = Quaternion.Euler(0f, ang, 0f) * senOut;
                    Vector3 fp = senChangDaiPos + arcDir * 1.48f + Vector3.up * (0.84f + Mathf.Sin(u * 6f + c) * 0.018f);
                    popilCandles[c].transform.SetPositionAndRotation(fp, Quaternion.LookRotation((senChangDaiPos - fp).normalized));
                }
                Vector3 eye = CinematicCameraRig.EvaluateOrbit(senChangDaiPos, 3.20f, 3.05f, senOutYaw - 22f, senOutYaw + 22f, 1.54f, 1.62f, e);
                Vector3 look = senChangDaiPos + senOut * 0.20f + Vector3.up * 0.78f;
                cam.SetLensTrack(Mathf.Lerp(35f, 38f, e), eye, look, focusRange: 3.2f, bokehStrength: 0.28f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
            }, captureAtU: 0.50f, fadeInDur: 0.22f, fadeOutDur: 0.22f);

            foreach (var pc in popilCandles) if (pc) pc.SetActive(false);
            if (popilCenterGo) popilCenterGo.SetActive(false);

            // =====================================================================
            // EVENT 9 — ពិធីបាចផ្កា (បញ្ចប់កិច្ចពិធី) -> តោងស្បៃកូនក្រមុំចូលបន្ទប់មង្គល (PHOTO 6!)
            // ភ្ញៀវកិត្តិយសបាចផ្កាជូនពរគូស្វាមីភរិយាថ្មី មុនពេលកូនកំលោះតោងស្បៃកូនក្រមុំចូលបន្ទប់មង្គល ជាកិច្ចបញ្ចប់ពិធីពេលថ្ងៃ។
            // =====================================================================
            GameObject petalShower = null;
            GameObject bachPkaThrowBurst = null;
            var pkaThrowerRoots = new List<Transform>(7);

            yield return ctx.BlackBeat(0.20f, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                cast.HideAllCoreGuests();

                ctx.Light.ApplyGoldenHour();
                ctx.Audio.PlayPhlengKar(0.36f);
                ctx.SetBanner(
                    HeaderAfternoonKhmer,
                    "ពិធីបាចផ្កា (បញ្ចប់កិច្ចពិធី)",
                    "ភ្ញៀវកិត្តិយសបាចផ្កាជូនពរគូស្វាមីភរិយាថ្មី មុនពេលកូនកំលោះតោងស្បៃកូនក្រមុំចូលបន្ទប់មង្គល ជាកិច្ចបញ្ចប់ពិធីពេលថ្ងៃ។");

                indoorKeyGo.SetActive(true);
                indoorKey.intensity = 1.05f;
                indoorKeyGo.transform.position = senChangDaiPos + senOut * 1.35f + Vector3.up * 2.15f;

                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.KneelSampeah;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.transform.SetPositionAndRotation(senChangDaiPos + senFwd * 0.25f + senRight * 0.46f, faceRoom);
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.KneelSampeah;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.transform.SetPositionAndRotation(senChangDaiPos + senFwd * 0.25f - senRight * 0.46f, faceRoom);
                }
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.BachPkaThrowSeated;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    Vector3 mp = senChangDaiPos + (Quaternion.Euler(0f, 44f, 0f) * senOut) * 2.50f; mp.y = 23.70f;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(((senChangDaiPos + senFwd * 0.25f) - mp).normalized));
                    pkaThrowerRoots.Add(cast.Mother.transform);
                }
                float[] pkaAngs = { -44f, -72f, 72f, -98f, 98f };
                for (int i = 0; i < pkaAngs.Length && i < cast.CoreGuests.Count; i++)
                {
                    var g = cast.CoreGuests[i];
                    if (!g) continue;
                    g.gameObject.SetActive(true);
                    g.mode = KhmerAnimMode.BachPkaThrowSeated;
                    g.emotion = KhmerEmotion.Joyful;
                    Vector3 gp = senChangDaiPos + (Quaternion.Euler(0f, pkaAngs[i], 0f) * senOut) * 2.55f; gp.y = 23.70f;
                    g.transform.SetPositionAndRotation(gp, Quaternion.LookRotation(((senChangDaiPos + senFwd * 0.25f) - gp).normalized));
                    pkaThrowerRoots.Add(g.transform);
                }

                bachPkaThrowBurst = props.CreateBachPkaThrownPetals(pkaThrowerRoots.ToArray(), senChangDaiPos + senFwd * 0.25f + Vector3.up * 0.65f);
                petalShower = props.CreatePkaSlaPetalShower(senChangDaiPos + Vector3.up * 1.75f);
            });

            // S16 — Joyful Golden-White Pka Sla Blossom Shower (ពិធីបាចផ្កា)
            var c09ShowerCues = new[]
            {
                new CinematicCue(0.06f, DialogueSpeaker.Guest, "Achar Om Seng", "Shower the newlyweds with golden areca blossoms! Now let the groom hold his bride's golden Sbai and enter the bridal chamber!", "C09_Achar_01"),
            };
            Vector3 s16P0 = senChangDaiPos + senOut * 3.12f + senRight * 0.64f + Vector3.up * 1.54f;
            Vector3 s16P1 = senChangDaiPos + senOut * 3.20f + Vector3.up * 1.58f;
            Vector3 s16P2 = senChangDaiPos + senOut * 3.08f - senRight * 0.64f + Vector3.up * 1.54f;
            Vector3 s16Look = senChangDaiPos + Vector3.up * 0.88f;
            yield return ctx.RunDialogueShot("S16_Afternoon_BachPka", 6.2f, c09ShowerCues, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s16P0, s16P1, s16P2, e);
                cam.SetLensTrack(34f, eye, s16Look, focusRange: 3.4f, bokehStrength: 0.26f);
                cam.SetCinemaPose(eye, s16Look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
            }, captureAtU: 0.50f, fadeInDur: 0.20f, fadeOutDur: 0.18f);

            if (petalShower) petalShower.SetActive(false);
            if (bachPkaThrowBurst) bachPkaThrowBurst.SetActive(false);

            // S17 — AUTHENTIC PHOTO-6 TONG SBAI WALK DIRECTLY INTO THE BRIDAL CHAMBER (តោងស្បៃចូលបន្ទប់មង្គល)!
            // Bride walks ahead carrying the golden Phan Phka Sla in both hands; Groom walks behind holding the
            // golden Dav sword in his right hand and the crimson-lined tail of Bride's golden Sbai in his left hand,
            // walking across the timber hall and physically crossing the decorated doorway into Bedroom 1!
            GameObject bridePhan = null;
            GameObject brideSbai = null;
            GameObject groomDav = null;
            HingedOpening bridalDoor = FindBridalDoor();

            Vector3[] tongSbaiToRoomPath =
            {
                new(-1.85f, 23.70f, 20.05f), // Central timber hall
                new(-3.65f, 23.70f, 20.28f), // Approaching west hallway
                new(-5.35f, 23.70f, 20.68f), // Before decorated Bridal Chamber silk curtain arch
                new(-6.62f, 23.70f, 21.25f), // Crossing open Bridal Chamber doorway threshold!
                new(-7.32f, 23.70f, 22.75f), // Inside Bridal Chamber beside flower-strewn Canopy Bed!
            };
            float roomPathLen = CinematicCameraRig.MeasureSplineLength(tongSbaiToRoomPath);

            void UpdateTongSbaiWalk(float brideArcS)
            {
                Vector3 bPos = CinematicCameraRig.SampleSplineAtDistance(tongSbaiToRoomPath, brideArcS, out Vector3 bFwd);
                bPos.y = 23.70f; bFwd.y = 0f; if (bFwd.sqrMagnitude < 1e-4f) bFwd = Vector3.left; else bFwd.Normalize();

                float gArcS = Mathf.Max(0.02f, brideArcS - 0.66f);
                Vector3 gPos = CinematicCameraRig.SampleSplineAtDistance(tongSbaiToRoomPath, gArcS, out Vector3 gFwd);
                gPos.y = 23.70f; gFwd.y = 0f; if (gFwd.sqrMagnitude < 1e-4f) gFwd = bFwd; else gFwd.Normalize();
                Vector3 gRight = Vector3.Cross(Vector3.up, gFwd).normalized;

                if (cast.Bride)
                {
                    cast.Bride.mode = KhmerAnimMode.BrideCarryPhanWalk;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.transform.SetPositionAndRotation(bPos, Quaternion.LookRotation(bFwd));
                }
                if (cast.Groom)
                {
                    cast.Groom.mode = KhmerAnimMode.WalkNatural;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    float walkBreath = Mathf.Sin(Time.time * 2.2f) * 0.010f;
                    cast.Groom.holdRightHandWorldPos = gPos + gFwd * 0.28f + gRight * 0.24f + Vector3.up * (1.02f + walkBreath);
                    cast.Groom.holdLeftHandWorldPos  = gPos + gFwd * 0.36f - gRight * 0.16f + Vector3.up * (1.05f - walkBreath);
                    cast.Groom.lookWorldPos = bPos + Vector3.up * 1.44f;
                    cast.Groom.transform.SetPositionAndRotation(gPos, Quaternion.LookRotation(gFwd));
                }
            }

            yield return ctx.BlackBeat(0.18f, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                cast.HideAllCoreGuests();

                if (bridalDoor && !bridalDoor.isOpen)
                    bridalDoor.Open();

                indoorKeyGo.SetActive(true);
                indoorKey.intensity = 1.15f;
                indoorKeyGo.transform.position = new Vector3(-5.10f, 25.65f, 20.90f);

                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.dignifiedGait = true;
                    bridePhan = props.CreateBrideHandheldGoldenPhan(cast.Bride.transform);
                    CinematicPropFactory.BindPropGrips(cast.Bride, bridePhan);
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.dignifiedGait = true;
                    groomDav = props.CreateRoyalKhmerDav(cast.Groom.transform);
                }
                if (cast.Bride && cast.Groom)
                    brideSbai = props.CreateBrideSbaiSash(cast.Bride.transform, cast.Groom.transform);

                // Smiling Mother & family clapping along the south side of the hall cheering them into the Bridal Room!
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.ClapCheerSeated;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    Vector3 mp = new(-2.85f, 23.70f, 18.25f);
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.Euler(0f, -15f, 0f));
                }
                float[] hallCheerX = { -1.55f, -4.05f, -0.45f };
                for (int i = 0; i < hallCheerX.Length && i < cast.CoreGuests.Count; i++)
                {
                    var g = cast.CoreGuests[i];
                    if (!g) continue;
                    g.gameObject.SetActive(true);
                    g.mode = KhmerAnimMode.ClapCheerSeated;
                    g.emotion = KhmerEmotion.Joyful;
                    g.transform.SetPositionAndRotation(new Vector3(hallCheerX[i], 23.70f, 18.30f), Quaternion.Euler(0f, -12f, 0f));
                }

                UpdateTongSbaiWalk(0.72f);
            });

            var c09TongSbaiCues = new[]
            {
                new CinematicCue(0.08f, DialogueSpeaker.Groom, "Vanna", "Hold your golden Phan steady, my bride... I'm holding your Sbai right behind you.", "C09_Groom_02"),
                new CinematicCue(0.56f, DialogueSpeaker.Bride, "Bopha", "Step into our bridal chamber together, Vanna... Our new life begins today.", "C09_Bride_03"),
            };
            bool s17WhisperFired = false;
            yield return ctx.RunDialogueShot("S17_Afternoon_TongSbai_ToBridalRoom", 7.8f, c09TongSbaiCues, (u, dt) =>
            {
                float brideS = Mathf.Lerp(0.72f, roomPathLen - 0.05f, u);
                UpdateTongSbaiWalk(brideS);

                // Subtle Resident Evil twilight foreshadowing as they cross the threshold into the Bridal Chamber!
                if (!s17WhisperFired && u > 0.78f && ctx.Config.horrorForeshadowing > 0.05f)
                {
                    s17WhisperFired = true;
                    ctx.Audio.PlayWhisper(0.20f * ctx.Config.horrorForeshadowing);
                }

                // Side-to-following cinema Steadicam: starts in Photo-6 side profile showing Sbai, Dav sword & Phan,
                // then arcs smoothly behind Groom's shoulder tracking them right through the Bridal Chamber doorway!
                float e = CinematicCameraRig.CinemaEase(u, 0.22f);
                Vector3 bPos = cast.Bride ? cast.Bride.transform.position : tongSbaiToRoomPath[2];
                Vector3 gPos = cast.Groom ? cast.Groom.transform.position : tongSbaiToRoomPath[1];
                Vector3 mid = 0.5f * (bPos + gPos);

                Vector3 sideEye = mid + new Vector3(0.15f, 1.32f, -2.05f);
                Vector3 followEye = new(-5.45f, 25.04f, 19.65f);
                Vector3 eye = Vector3.Lerp(sideEye, followEye, Mathf.SmoothStep(0.32f, 0.88f, e));
                Vector3 look = mid + Vector3.up * 1.18f;

                cam.SetLensTrack(Mathf.Lerp(38f, 44f, e), eye, look, focusRange: 2.8f, bokehStrength: 0.30f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.0045f, rollAmp: 0.09f);
            }, captureAtU: 0.36f, fadeInDur: 0.18f, fadeOutDur: 0.45f);

            cast.ClearAllHandHolds();
            if (bridePhan) bridePhan.SetActive(false);
            if (brideSbai) brideSbai.SetActive(false);
            if (groomDav) groomDav.SetActive(false);
            indoorKeyGo.SetActive(false);
        }

        static HingedOpening FindBridalDoor()
        {
            foreach (var d in Object.FindObjectsByType<HingedOpening>(FindObjectsSortMode.None))
                if (d && d.triggerDirectorOnOpen) return d;
            return null;
        }
    }
}
