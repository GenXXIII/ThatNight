using System.Collections.Generic;
using UnityEngine;
using ThatNight.ChapterOne;
using S = ThatNight.ChapterOne.SiteLayout;
using V = UnityEngine.Vector3;
using static ThatNight.ChapterTwo.VillageMotorbike;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        enum Focus { None, Letter, Entrance, Case, Bedroom, Mirror, Journal, Save, TreePot, Necklace, Opening }
        Focus focus, dragging;
        bool foundLetter, openedCase, readDiary, investigatedTree;
        string lastObjectiveTask;
        float objectiveFlash;
        Transform leftDoor, rightDoor, roomDoor, lid, envelope, box;
        float entrance, bedroom, lidAngle, lineEnd;

        sealed class HingeOpening
        {
            public string label;
            public Focus key;
            public Transform panelA, panelB;
            public float openAngleA, openAngleB;
            public V anchorLocalOffset;
            public float fraction;        // 0 = closed, 1 = fully open
            public float dragStart;
            public bool dragOpening;
            public bool isOpen;
            public bool gliding;
            public float glideTarget;
            public float glideSpeed;
            public float openTimer;
            public bool isWindow;

            public void Apply()
            {
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fraction));
                if (panelA) panelA.localRotation = Quaternion.Euler(0f, openAngleA * e, 0f);
                if (panelB) panelB.localRotation = Quaternion.Euler(0f, openAngleB * e, 0f);
            }

            public V WorldCenter()
            {
                if (panelA && panelB)
                    return (panelA.TransformPoint(anchorLocalOffset) + panelB.TransformPoint(new V(-anchorLocalOffset.x, anchorLocalOffset.y, anchorLocalOffset.z))) * 0.5f;
                if (panelA)
                    return panelA.TransformPoint(anchorLocalOffset);
                return V.zero;
            }

            public bool OwnsTransform(Transform t)
            {
                if (!t) return false;
                if (panelA && (t == panelA || t.IsChildOf(panelA))) return true;
                if (panelB && (t == panelB || t.IsChildOf(panelB))) return true;
                return false;
            }
        }

        readonly List<HingeOpening> openings = new();
        HingeOpening entranceOpening, bedroomOpening, hoveredOpening, activeOpening;

        // Auto-move into ideal hand reach when player clicks an out-of-range interactable
        Focus pendingApproachFocus = Focus.None;
        HingeOpening pendingApproachOpening;
        float pendingApproachTimer;
        const float PanelReach=.54f;
        static float ApproachDistance(Focus item)=>item switch
        {
            Focus.Letter=>.49f,
            Focus.Case=>.66f,
            Focus.TreePot=>1.20f,
            Focus.Necklace=>1.25f,
            _=>.79f
        };

        const float OpeningHoldThreshold = 0.40f;  // >= 40% completes full open/close; < 40% fails & swings back
        const float OpeningDragSpeed     = 0.22f;  // Slow, heavy aged Cambodian hardwood manual push/pull (~1.8s to hit 40%)
        const float OpeningGlideSpeed    = 0.24f;  // Slow weighty swing to finish opening/closing (~2.5s)
        const float OpeningFailSpeed     = 0.28f;  // Heavy fall-back swing when released under 40%
        const float OpeningAutoCloseSec  = 60.0f;  // Automatically closes itself after 1 minute left open
        const float OpeningAutoCloseSpd  = 0.18f;  // Very slow, eerie self-closing timber glide (~5.5s)

        V Aim(Focus item) => item switch
        {
            Focus.Save => ledger ? ledger.position : V.zero,
            Focus.TreePot => treePot ? treePot.position + V.up * .14f : V.zero,
            Focus.Necklace => jewel ? jewel.position : V.zero,
            Focus.Letter => envelope ? envelope.position : V.zero,
            Focus.Entrance => entranceOpening != null ? entranceOpening.WorldCenter() : S.HousePoint(new V(0, 3.55f, -6.25f)),
            Focus.Bedroom => bedroomOpening != null ? bedroomOpening.WorldCenter() : S.HousePoint(new V(-3.75f, 3.52f, 1)),
            Focus.Opening => (activeOpening ?? hoveredOpening)?.WorldCenter() ?? V.zero,
            Focus.Case => box ? box.position + V.up * .08f : V.zero,
            Focus.Mirror => S.HousePoint(new V(-.42f, 3.8f, 2.2f)),
            _ => diary ? diary.position + V.up * .04f : V.zero
        };

        void EnsurePanelCollider(Transform panel, V fallbackCenter, V fallbackSize)
        {
            if (!panel) return;
            foreach (var col in panel.GetComponentsInChildren<Collider>(true)) col.enabled = true;
            if (!panel.GetComponentInChildren<Collider>(true))
            {
                var bc = panel.gameObject.AddComponent<BoxCollider>();
                bc.center = fallbackCenter;
                bc.size = fallbackSize;
            }
        }

        void SetEvidence()
        {
            openings.Clear();
            entranceOpening = bedroomOpening = hoveredOpening = activeOpening = null;

            foreach (string old in new[] { "Muddy footprints to forest", "Forest footprints to tree" })
            {
                var trail = yard.Find(old);
                if (trail) Destroy(trail.gameObject);
            }

            Transform familyDoor = null;
            Transform winL1 = null, winL2 = null, winR1 = null, winR2 = null;
            Transform ward1 = null, ward2 = null;

            foreach (var tr in yard.GetComponentsInChildren<Transform>(true))
            {
                switch (tr.name)
                {
                    case "Wedding fruit procession offering display - Chhoeng Phle Chheu":
                    case "Staircase Landing Lantern":
                    case "Veranda Porch Eaves Lantern":
                        tr.gameObject.SetActive(false); continue;
                    case "Entrance door left": leftDoor = tr; break;
                    case "Entrance door right": rightDoor = tr; break;
                    case "Bedroom door bridal": roomDoor = tr; break;
                    case "Bedroom door family": familyDoor = tr; break;
                    case "Window -1 shutter -1": winL1 = tr; break;
                    case "Window -1 shutter 1": winL2 = tr; break;
                    case "Window 1 shutter -1": winR1 = tr; break;
                    case "Window 1 shutter 1": winR2 = tr; break;
                    case "Wardrobe door -1": ward1 = tr; break;
                    case "Wardrobe door 1": ward2 = tr; break;
                    default: continue;
                }
                tr.localRotation = Quaternion.identity;
            }

            // Register all interactive heavy doors & wooden window shutters (all support open + close + 30% hold + 1-min auto-close!)
            if (leftDoor || rightDoor)
            {
                EnsurePanelCollider(leftDoor, new V(.54f, 0f, 0f), new V(1.08f, 2.25f, .09f));
                EnsurePanelCollider(rightDoor, new V(-.54f, 0f, 0f), new V(1.08f, 2.25f, .09f));
                entranceOpening = new HingeOpening
                {
                    label = "Front doors", key = Focus.Entrance,
                    panelA = leftDoor, panelB = rightDoor,
                    openAngleA = -94f, openAngleB = 94f,
                    anchorLocalOffset = new V(.46f, 0f, 0f)
                };
                openings.Add(entranceOpening);
            }
            if (roomDoor)
            {
                EnsurePanelCollider(roomDoor, new V(.59f, 1.12f, 0f), new V(1.17f, 2.23f, .08f));
                bedroomOpening = new HingeOpening
                {
                    label = "Bridal bedroom door", key = Focus.Bedroom,
                    panelA = roomDoor, openAngleA = -93f,
                    anchorLocalOffset = new V(.56f, 1.05f, 0f)
                };
                openings.Add(bedroomOpening);
            }
            if (familyDoor)
            {
                EnsurePanelCollider(familyDoor, new V(-.59f, 1.12f, 0f), new V(1.17f, 2.23f, .08f));
                openings.Add(new HingeOpening
                {
                    label = "Family bedroom door", key = Focus.Opening,
                    panelA = familyDoor, openAngleA = 93f,
                    anchorLocalOffset = new V(-.56f, 1.05f, 0f)
                });
            }
            if (winL1 || winL2)
            {
                EnsurePanelCollider(winL1, new V(.36f, 0f, 0f), new V(.72f, 1.25f, .08f));
                EnsurePanelCollider(winL2, new V(-.36f, 0f, 0f), new V(.72f, 1.25f, .08f));
                openings.Add(new HingeOpening
                {
                    label = "Wooden window", key = Focus.Opening, isWindow = true,
                    panelA = winL1, panelB = winL2,
                    openAngleA = 112f, openAngleB = -112f,
                    anchorLocalOffset = new V(.32f, 0f, 0f)
                });
            }
            if (winR1 || winR2)
            {
                EnsurePanelCollider(winR1, new V(.36f, 0f, 0f), new V(.72f, 1.25f, .08f));
                EnsurePanelCollider(winR2, new V(-.36f, 0f, 0f), new V(.72f, 1.25f, .08f));
                openings.Add(new HingeOpening
                {
                    label = "Wooden window", key = Focus.Opening, isWindow = true,
                    panelA = winR1, panelB = winR2,
                    openAngleA = 112f, openAngleB = -112f,
                    anchorLocalOffset = new V(.32f, 0f, 0f)
                });
            }
            if (ward1 || ward2)
            {
                EnsurePanelCollider(ward1, new V(.46f, 0f, 0f), new V(.92f, 1.95f, .07f));
                EnsurePanelCollider(ward2, new V(-.46f, 0f, 0f), new V(.92f, 1.95f, .07f));
                openings.Add(new HingeOpening
                {
                    label = "Teak wardrobe", key = Focus.Opening, isWindow = true,
                    panelA = ward1, panelB = ward2,
                    openAngleA = 104f, openAngleB = -104f,
                    anchorLocalOffset = new V(.38f, 0f, 0f)
                });
            }

            // Ribbon tied to a tent pole, with a sealed envelope tucked underneath.
            var pole = Node(yard, "Reception post", new V(-1.42f, 20.89f, -10.75f));
            Box(pole, V.up * .66f, new V(.067f, 1.32f, .067f), velvet);
            Box(pole, V.up * .027f, new V(.36f, .054f, .36f), velvet);
            var stop = pole.gameObject.AddComponent<BoxCollider>();
            stop.size = new V(.14f, 1.32f, .14f); stop.center = V.up * .66f;
            envelope = Node(pole, "For my brother", new V(0, 1.12f, -.052f));
            envelope.localEulerAngles = new V(-8, 15, -7);
            Box(envelope, V.zero, new V(.31f, .174f, .012f), paper);
            Box(envelope, V.back * .008f, new V(.023f, .18f, .005f), velvet);
            Box(envelope, V.back * .009f, new V(.315f, .022f, .005f), velvet);
            Box(envelope, V.back * .014f, V.one * .036f, velvet).localEulerAngles = V.forward * 45;

            box = Node(yard, "Bopha's necklace case", S.HousePoint(new V(-.6f, 3.19f, .45f)));
            box.rotation = S.HouseRotation * Quaternion.Euler(0, 12, 0);
            Box(box, V.up * .034f, new V(.346f, .068f, .244f), velvet);
            Box(box, V.up * .07f, new V(.314f, .008f, .209f), paper);
            Box(box, V.up * .075f, new V(.279f, .006f, .181f), velvet);
            lid = Node(box, "Hinge", new V(0, .08f, .12f));
            Box(lid, new V(0, .02f, -.12f), new V(.35f, .04f, .244f), velvet);
            Box(lid, new V(0, -.001f, -.12f), new V(.25f, .004f, .14f), paper);
            Box(lid, new V(0, .012f, -.248f), new V(.052f, .042f, .01f), paper);

            foreach (var lamp in yard.GetComponentsInChildren<Light>(true))
            {
                V p = lamp.transform.position;
                if (HouseCircuit(p)) lamp.enabled = false;
            }
            Show(festoons, false);
            Physics.SyncTransforms();
        }

        static readonly Focus[] propItems={Focus.Letter,Focus.Case,Focus.Mirror,Focus.Journal,Focus.Save,Focus.TreePot,Focus.Necklace};

        Focus FindFocus()
        {
            Focus best = Focus.None;
            hoveredOpening = null;
            float score = 0f;
            V eye = view.transform.position;
            V fwd = view.transform.forward;

            // 1. Check story/clue props first (extended 4.2m detect range; clicking out-of-reach smoothly walks closer!)
            foreach (var item in propItems)
            {
                if (item == Focus.TreePot && (!inForest || !treePot)) continue;
                if (item == Focus.Necklace && !inForest) continue;
                V d = Aim(item) - eye;
                float range = d.magnitude;
                if (range > 4.20f || range < .001f) continue;
                float dot = V.Dot(fwd, d / range);
                float minDot = range > 2.5f ? .93f : .87f;
                if (dot < minDot || dot <= score) continue;
                if (Physics.Raycast(eye, d / range, out var hit, range - .17f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    Transform h = hit.transform;
                    if (!(item == Focus.Journal && h.name.Contains("bridal canopy bed") ||
                          item == Focus.Case && h.name.Contains("gift reception") ||
                          item == Focus.Mirror && h.name.Contains("dressing table"))) continue;
                }
                best = item; score = dot;
            }

            // 2. Check ALL interactive doors & wooden windows (open OR close, extended 4.1m detect range!)
            for (int i = 0; i < openings.Count; i++)
            {
                var op = openings[i];
                if (op.gliding) continue;
                // Keep main entrance & bridal doors gated until previous story clue is found when closed
                if (op.key == Focus.Entrance && !foundLetter && !op.isOpen) continue;
                if (op.key == Focus.Bedroom && !openedCase && !op.isOpen) continue;

                V targetPos = op.WorldCenter();
                V d = targetPos - eye;
                float range = d.magnitude;
                if (range > 4.10f || range < 0.25f) continue;
                float dot = V.Dot(fwd, d / range);
                float minDot = range > 2.6f ? .90f : .80f;
                if (dot < minDot || dot <= score) continue;

                if (Physics.Raycast(eye, d / range, out var hit, range - .12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    if (!op.OwnsTransform(hit.transform)) continue;
                }
                best = op.key;
                hoveredOpening = op;
                score = dot;
            }
            return best;
        }

        void Say(string id)
        {
            var line = lines[id];
            story.SetCinematicSubtitle(ChapterTwoSpeaker.Protagonist, "Opharn", line.english, id);
            lineEnd = Time.time + Mathf.Max(story.GetVoiceDuration(id) + .24f, story.GetReadableDuration(line.english, id));
        }

        void SyncOpeningFloats()
        {
            if (entranceOpening != null) entrance = entranceOpening.fraction;
            if (bedroomOpening != null) bedroom = bedroomOpening.fraction;
        }

        // Kept compatible with ReviewClues() and Save/Load RestoreRecord()
        void Push(Focus item, float seconds)
        {
            var op = item == Focus.Entrance ? entranceOpening : item == Focus.Bedroom ? bedroomOpening : activeOpening;
            if (op == null) return;
            op.gliding = false;
            op.fraction = Mathf.Clamp01(op.fraction + seconds / .60f);
            op.isOpen = op.fraction >= 0.99f;
            op.openTimer = 0f;
            op.Apply();
            SyncOpeningFloats();
        }

        void BeginOpeningDrag(HingeOpening op)
        {
            if (op == null || op.gliding) return;
            activeOpening = op;
            panelReleased=false;
            player.LockAction(true);
            dragging = op.key;
            op.dragStart = op.fraction;
            op.dragOpening = !op.isOpen;
            op.openTimer = 0f;
            StartDoor(op);
        }

        void FinishOpeningDrag(bool autoTriggered)
        {
            var op = activeOpening;
            if (op == null)
            {
                dragging = Focus.None;
                return;
            }

            float target = op.dragOpening ? 1f : 0f;
            float moved = Mathf.Abs(op.fraction - op.dragStart);
            bool succeeded = autoTriggered || moved >= OpeningHoldThreshold;

            op.gliding = true;
            if (succeeded)
            {
                op.glideTarget = target;
                op.glideSpeed = OpeningGlideSpeed;
                // Keep heavy creak playing softly while gliding to full open/close
            }
            else
            {
                // Below 30% -> failed! Swing heavily back to original state
                op.glideTarget = op.dragStart >= 0.5f ? 1f : 0f;
                op.glideSpeed = OpeningFailSpeed;
                if (hingeAudio) hingeAudio.Stop();
                if (effects && doorStop) effects.PlayOneShot(doorStop, .28f);
            }

            activeOpening = null;
            dragging = Focus.None;
        }

        void TickOpenings(float dt)
        {
            for (int i = 0; i < openings.Count; i++)
            {
                var op = openings[i];
                if (op == activeOpening) continue;

                if (op.gliding)
                {
                    op.fraction = Mathf.MoveTowards(op.fraction, op.glideTarget, op.glideSpeed * dt);
                    op.Apply();
                    if (Mathf.Abs(op.fraction - op.glideTarget) <= 0.001f)
                    {
                        op.fraction = op.glideTarget;
                        op.isOpen = op.fraction >= 0.5f;
                        op.gliding = false;
                        op.openTimer = 0f;
                        op.Apply();
                        if (hingeAudio && hingeAudio.isPlaying) hingeAudio.Stop();
                        if (effects && doorStop)
                        {
                            effects.pitch = op.isOpen ? 0.85f : 0.72f;
                            effects.PlayOneShot(doorStop, op.isOpen ? .28f : .42f);
                            effects.pitch = 1f;
                        }
                    }
                }
                else if (op.isOpen && !review)
                {
                    // Auto-close after 1 minute (60s) of being left open with slow heavy eerie creak
                    op.openTimer += dt;
                    if (op.openTimer >= OpeningAutoCloseSec)
                    {
                        op.openTimer = 0f;
                        op.gliding = true;
                        op.glideTarget = 0f;
                        op.glideSpeed = OpeningAutoCloseSpd;
                        if (hingeAudio && doorCreak && !hingeAudio.isPlaying)
                        {
                            hingeAudio.clip = doorCreak;
                            hingeAudio.volume = 0.34f;
                            hingeAudio.pitch = op.isWindow ? 0.82f : 0.60f;
                            hingeAudio.time = 0.05f;
                            hingeAudio.Play();
                        }
                    }
                }
            }
            SyncOpeningFloats();
        }

        void Examine(Focus item)
        {
            switch (item)
            {
                case Focus.Save: OpenPanel(Panel.Save); break;
                case Focus.TreePot:
                    investigatedTree = true;
                    sawTree = true;
                    Fx("BedsheetRustle", .28f);
                    sound.SetDreadDrone(.26f);
                    Say("Clue_TreePot");
                    break;
                case Focus.Necklace:
                    discovered = true;
                    break;
                case Focus.Letter:
                    foundLetter = true; Fx("BedsheetRustle", .26f); Say("Clue_Tent");
                    {
                        player.SetReading(true);
                        diaryUI.Letter("បងអូផាន់ សូមមើលក្នុងប្រអប់លើតុទទួលភ្ញៀវក្នុងផ្ទះ។ បុប្ផា",
                            "Brother Opharn, look inside the box on the gift table in the house.\n\nBopha");
                    }
                    break;
                case Focus.Case:
                    openedCase = true; effects.PlayOneShot(doorStop, .25f); Say("Clue_Case"); break;
                case Focus.Mirror:
                    Say("Clue_Mirror"); break;
                case Focus.Journal:
                    player.SetReading(true); steps.Stop(); story.ClearCinematicSubtitle();
                    diaryUI.Open(); Fx("BedsheetRustle", .25f); break;
            }
        }

        void Interact()
        {
            float dt = Time.deltaTime;
            TickOpenings(dt);

            if (Time.time >= lineEnd && story.IsPlaying) story.ClearCinematicSubtitle();
            if (openedCase)
            {
                lidAngle = Mathf.MoveTowards(lidAngle, 1, dt * 3.3f);
                lid.localEulerAngles = V.right * (108 * Ease(lidAngle));
            }
            if (handling != Focus.None) { TickHandling(); return; }

            // Handle smooth auto-walk into exact hand range when player clicked an out-of-range interactable!
            if (pendingApproachFocus != Focus.None || pendingApproachOpening != null)
            {
                bool userMoved = Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.1f || Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.1f;
                pendingApproachTimer += dt;
                if (userMoved || pendingApproachTimer > 4f || Cursor.lockState != CursorLockMode.Locked
                    || (pendingApproachOpening!=null&&!Input.GetMouseButton(0)))
                {
                    pendingApproachFocus = Focus.None;
                    pendingApproachOpening = null;
                    player.LockAction(false);
                }
                else
                {
                    V targetWorld = pendingApproachOpening != null ? pendingApproachOpening.WorldCenter() : Aim(pendingApproachFocus);
                    float stopDist=pendingApproachOpening!=null?PanelReach:ApproachDistance(pendingApproachFocus);
                    player.LockAction(true);
                    bool arrived = player.StepTowardPoint(targetWorld, stopDist, dt);
                    // A counter or bed can stop the capsule short of the ideal wrist position.
                    V gap=targetWorld-view.transform.position;
                    gap.y=0;
                    if(!arrived&&pendingApproachTimer>.35f&&player.Pace<.08f)
                        arrived=gap.magnitude<=(pendingApproachOpening!=null?.86f:1.35f);
                    if (arrived && switchT>=1)
                    {
                        var opToUse = pendingApproachOpening;
                        var focusToUse = pendingApproachFocus;
                        pendingApproachFocus = Focus.None;
                        pendingApproachOpening = null;
                        player.LockAction(false);
                        if (opToUse != null)
                        {
                            if (Input.GetMouseButton(0)) BeginOpeningDrag(opToUse);
                        }
                        else if (focusToUse == Focus.Necklace) Examine(focusToUse);
                        else if (focusToUse != Focus.None) BeginHandling(focusToUse);
                    }
                    return;
                }
            }

            focus = FindFocus();
            bool held = Input.GetMouseButton(0);

            if (!held && activeOpening != null)
                FinishOpeningDrag(autoTriggered: false);

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (activeOpening != null) FinishOpeningDrag(autoTriggered: false);
                player.LockAction(false);
                return;
            }

            // Start dragging any hovered door or window on Left-Click hold (auto-step closer first if out of hand reach!)
            if (held && activeOpening == null && hoveredOpening != null && switchT>=1)
            {
                V d = hoveredOpening.WorldCenter() - view.transform.position;
                d.y = 0f;
                if (d.magnitude > PanelReach+.045f)
                {
                    pendingApproachOpening = hoveredOpening;
                    pendingApproachFocus = Focus.None;
                    pendingApproachTimer = 0f;
                    return;
                }
                BeginOpeningDrag(hoveredOpening);
            }

            if (activeOpening != null)
            {
                if (V.Distance(view.transform.position, activeOpening.WorldCenter()) > 3.05f)
                {
                    FinishOpeningDrag(autoTriggered: false);
                }
                else
                {
                    float goal = activeOpening.dragOpening ? 1f : 0f;
                    if(handTravel>=.92f||panelReleased)
                        activeOpening.fraction = Mathf.MoveTowards(activeOpening.fraction, goal, OpeningDragSpeed * dt);
                    activeOpening.Apply();
                    SyncOpeningFloats();

                    // Hit >= 40% drag threshold -> auto-complete full slow heavy open/close swing!
                    float moved = Mathf.Abs(activeOpening.fraction - activeOpening.dragStart);
                    if (moved >= OpeningHoldThreshold)
                    {
                        FinishOpeningDrag(autoTriggered: true);
                    }
                }
            }
            else if (Input.GetMouseButtonDown(0) && focus != Focus.None && hoveredOpening == null)
            {
                V d = Aim(focus) - view.transform.position;
                d.y = 0f;
                if (d.magnitude > ApproachDistance(focus)+.05f || switchT<1)
                {
                    // Auto-walk smoothly into natural hand interaction range before reaching out!
                    pendingApproachFocus = focus;
                    pendingApproachOpening = null;
                    pendingApproachTimer = 0f;
                    return;
                }
                if (focus == Focus.Necklace) Examine(focus);
                else BeginHandling(focus);
            }

            if (activeOpening != null) focus = activeOpening.key;
            player.LockAction(activeOpening != null || handling != Focus.None || interviewing || discovered);
        }

        // Renewed 5-stage Chapter 2 wedding-to-forest progression (single source of truth for HUD, Map, and Save Slots):
        // 1. Road first -> Go to the wedding place
        // 2. Investigate the wedding place (tent letter -> front doors -> necklace box -> bedroom -> diary)
        // 3. Find the giant tree (leave house into forest -> search forest trail)
        // 4. Investigate the giant tree (search around the massive roots / inspect half-buried clay pot)
        // 5. Pick up Bopha's necklace beside the root
        (V point, string kh, string task) Objective()
        {
            V eye = view ? view.transform.position : Trailhead;

            V RoadGuidePoint()
            {
                float u = S.ClosestRoadProgress(new Vector2(eye.x, eye.z), out _);
                Vector2 next = S.RoadCenter(u + .075f);
                return RoadPoint(next.x, next.y);
            }

            // Stage 5: Pick up the necklace once spotted beside the giant tree root
            if (inForest && sawJewel)
                return (jewel.position,
                    "រើសខ្សែកមាសរបស់បុប្ផានៅក្បែរគល់ដើមឈើធំ",
                    "Pick up Bopha’s necklace beside the giant tree root");

            // Stage 4: Investigate around the giant tree roots after finding the giant tree
            if (inForest && sawTree)
            {
                if (investigatedTree)
                    return (jewel.position,
                        "ស៊ើបអង្កេតដើមឈើធំ — ក្អមដីទទេ រកមើលខ្សែកបុប្ផានៅក្បែរឫសឈើ",
                        "Investigate the giant tree — the clay pot is empty; search the roots for the necklace");
                V rootGoal = treePot ? treePot.position : jewel.position;
                return (rootGoal,
                    "ស៊ើបអង្កេតដើមឈើធំ — ពិនិត្យជុំវិញគល់ និងឫសឈើធំរកតម្រុយ",
                    "Investigate the giant tree — search around its massive roots for clues");
            }

            // Stage 3: Find the giant tree (leave behind the house -> follow the dark forest trail)
            if (readDiary)
            {
                if (inForest)
                    return (worldTree ? worldTree.position : jewel.position,
                        "ដើរតាមផ្លូវព្រៃងងឹត ស្វែងរកដើមឈើធំក្នុងសុបិនបុប្ផា",
                        "Follow the dark forest trail to find the giant tree");
                V behindHouse = eye.z < -22f ? RoadGuidePoint() : WoodLine;
                return (behindHouse,
                    "ចេញក្រោយផ្ទះ ចូលព្រៃដើម្បីស្វែងរកដើមឈើធំ",
                    "Go behind the house into the forest to find the giant tree");
            }

            // Stage 1: Road first — Walk up the hill road past the Spirit House & police barricade to the wedding place
            if (!visitedGate && !foundLetter && !inForest)
            {
                V roadGoal = RoadGuidePoint();
                if (eye.z < -96f)
                    return (roadGoal,
                        "ដើរឡើងតាមផ្លូវដីក្រហម កាត់រានព្រះភូមិ ទៅកន្លែងរោងការ",
                        "Follow the road past the spirit house to the wedding place");
                return (roadGoal,
                    "បន្តដើរតាមផ្លូវ ឆ្លងខ្សែប៉ូលិស ចូលទៅកន្លែងរោងការ",
                    "Continue up the road past the police barricade to the wedding place");
            }

            // Stage 2: Investigating the wedding place (tent letter -> wooden house -> necklace box -> bridal diary)
            V GuideTo(V target) => (!inForest && eye.z < -22f) ? RoadGuidePoint() : target;

            if (!foundLetter)
                return (GuideTo(Aim(Focus.Letter)),
                    "ស៊ើបអង្កេតកន្លែងរោងការ — ពិនិត្យសំបុត្របុប្ផានៅសសររោងការ",
                    "Investigate the wedding place — check Bopha’s letter on the tent post");

            if (!openedCase)
            {
                var h = S.HouseLocal(eye);
                if (entrance < 0.5f && h.z < -6f)
                {
                    V stairs = h.y < 1.88f ? S.HousePoint(new V(-3.25f, .1f, -10.82f)) :
                         h.y < 2.57f ? S.HousePoint(new V(0, 1.28f, -10.82f)) : Aim(Focus.Entrance);
                    return (GuideTo(stairs),
                        "ស៊ើបអង្កេតផ្ទះរោងការ — ឡើងជណ្ដើរ ហើយរុញបើកទ្វារផ្ទះ",
                        "Investigate the wedding house — climb the stairs and open the front doors");
                }
                return (GuideTo(Aim(Focus.Case)),
                    "ស៊ើបអង្កេតក្នុងផ្ទះ — ពិនិត្យប្រអប់ខ្សែកក្រហមលើតុទទួលភ្ញៀវ",
                    "Investigate inside the house — inspect the red necklace box on the table");
            }

            if (bedroom < 0.5f)
                return (GuideTo(Aim(Focus.Bedroom)),
                    "ស៊ើបអង្កេតក្នុងផ្ទះ — រុញបើកទ្វារបន្ទប់មង្គលរបស់បុប្ផា",
                    "Investigate inside the house — open Bopha’s bridal bedroom door");

            return (GuideTo(Aim(Focus.Journal)),
                "ស៊ើបអង្កេតបន្ទប់មង្គល — អានកំណត់ហេតុបុប្ផានៅក្បាលគ្រែ",
                "Investigate the bridal room — read Bopha’s diary beside her pillow");
        }

        Texture2D dotCursor;
        Texture2D EnsureDotCursor()
        {
            if (dotCursor) return dotCursor;
            const int s = 16;
            dotCursor = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[s * s];
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                if (d <= 3.2f)
                {
                    float a = Mathf.Clamp01((3.2f - d) * 1.4f);
                    px[y * s + x] = new Color32(252, 250, 245, (byte)(235 * a));
                }
                else if (d <= 4.6f)
                {
                    float a = Mathf.Clamp01((4.6f - d) * 0.8f);
                    px[y * s + x] = new Color32(10, 12, 16, (byte)(155 * a));
                }
                else px[y * s + x] = new Color32(0, 0, 0, 0);
            }
            dotCursor.SetPixels32(px);
            dotCursor.Apply(false, false);
            return dotCursor;
        }

        void DrawInvestigation(Color gold)
        {
            if (!visiting) DrawVitals();
            if (interviewing || showingLead || prayingAtShrine) return;
            V eye = view.transform.position;
            var (goal, kh, task) = Objective();
            if (task != lastObjectiveTask)
            {
                lastObjectiveTask = task;
                objectiveFlash = 1f;
            }
            if (objectiveFlash > 0f && Event.current.type == EventType.Repaint)
                objectiveFlash = Mathf.MoveTowards(objectiveFlash, 0f, Time.deltaTime * 1.25f);
            Color taskTint = Color.Lerp(gold, Color.white, objectiveFlash * .65f);
            KhmerShapedTextRenderer.DrawPlate(new Vector2(Screen.width * .5f, Screen.height * .027f),
                kh, KhmerFontRole.BodyAndSubtitle, 16, 820, taskTint, Color.white, 1, true);
            Text(task, .076f, 16, taskTint);
            V rel = view.transform.InverseTransformDirection(goal - eye);
            float angle = Mathf.Atan2(rel.x, rel.z) * Mathf.Rad2Deg;
            if (rel.magnitude > 1.75f && Mathf.Abs(angle) > 19)
                Text(angle < 0 ? "<   LEFT" : "RIGHT   >", .11f, 13, gold);

            float w = Screen.width, hgt = Screen.height;
            var target = activeOpening != null ? activeOpening.key : focus;
            if (target != Focus.None)
            {
                // Compact, crisp Unity-style hand/grab cursor (small & clean)
                var icon = Input.GetMouseButton(0) ? grabIcon : openIcon;
                float size = Mathf.Clamp(hgt * .026f, 18f, 26f);
                if (icon) GUI.DrawTexture(new Rect((w - size) * .5f, (hgt - size) * .5f, size, size), icon);
            }
            else
            {
                // Crisp circular gameplay dot cursor
                var dot = EnsureDotCursor();
                const float ds = 10f;
                GUI.DrawTexture(new Rect((w - ds) * .5f, (hgt - ds) * .5f, ds, ds), dot);
            }

            if (elapsed < 8 && target == Focus.None && !visiting && !story.IsPlaying)
                Text("SHIFT   Run      F   Light      G   Pistol      RMB   Aim      M   Map", .86f, 14, new Color(.95f, .92f, .86f, .85f));
        }
    }
}
