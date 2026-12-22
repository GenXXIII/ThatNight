# THAT NIGHT · Chapter 2 · The Missing Cousin
## First-person investigation · 18 December 2026

Use the [current controls and walkthrough](../ChapterTwo-Environment/README.md) and [Khmer recording sheet](../ChapterTwo-Environment/Tools/ChapterTwo/Opening-Recording-Script.md). The earlier shot list below predates this version. The road sequence follows the side of the car, cuts inside and rises overhead. Auntie lives in a separate village area within the same scene. The wedding road follows the interview. Walk behind the house after the diary to reach the playable forest. Hold **B** to start beside the necklace. After a warning and a second reach, the woman approaches from the front and catches Opharn’s wrist.

The active scene remains UnderTheRoots. The runtime director extends the existing IMGUI interface. The following files are under ChapterTwo-Environment/Assets/ChapterTwo/Scripts.

| Area | Files |
| --- | --- |
| First-person story and travel | RootsDirector.cs, RootsDirector.Department.cs, RootsDirector.Home.cs, RootsDirector.Road.cs |
| Clues, controls and reading | RootsDirector.Evidence.cs, RootsDirector.Exploration.cs, Core/ChapterTwoFirstPersonController.cs, Core/ChapterTwoDiaryUI.cs |
| Map, HUD and five local saves | RootsDirector.Notebook.cs |
| Route, equipment and final encounter | RootsDirector.Trail.cs, RootsDirector.Hands.cs, RootsDirector.Gestures.cs, RootsDirector.Finale.cs, RootsDirector.Sound.cs, Characters/ChapterTwoHumanAnimator.cs |
| Acted voice playback | Core/ChapterTwoNarrative.cs |

The Big Tree uses Resources/ChapterTwo/Prefabs/RootBride.prefab. Its anatomy, torn dress, tangled hair and materials are separate Chapter 2 assets. Both cursor PNGs are in Resources/ChapterTwo/Textures. The dialogue manifest in Resources/ChapterTwo/Audio/Voices matches Tools/ChapterTwo/ChapterTwoVoiceDialogue.json. The older synthetic voice generator is outside the playback path.

Run Tools/ChapterTwo/ReviewChapterTwo.ps1 after a Windows build. The accelerated review uses temporary save files. It does not overwrite player slots. In the Editor, check the actual Game view for the IMGUI overlay. The standalone review captures the camera and prepares separate diary text for inspection.

## Archived opening notes · earlier on 18 December 2026

The new opening and character walk are in the Windows build. The next task is a normal-speed review of the actors in the actual shots. Start with the walk on the coffee terrace. Keep the current story order and the new art direction.

[Play Chapter 2](<../Play Chapter 2 - The Investigation.cmd>) · [Watch the 6-second walk test](../ChapterTwo-Environment/Captures/MissingCousin/Walk.mp4) · [Browse the current opening](../ChapterTwo-Environment/Investigation.html) · [Test results](../ChapterTwo-Environment/Playtest.md)

## What to keep

The latest direction overrides older opening storyboards wherever they disagree.

1. Keep the exterior of the Phnom Penh investigation department in 2006. The interior is a complete replacement. Opharn works by the shuttered window, with a laptop, case papers, a family photo and an evidence board. The office opens onto a street-facing coffee terrace.
2. The [family picture](../ChapterTwo-Environment/Captures/MissingCousin/Family.png) is an ordinary photograph from Svay Chrum in 2001. From left to right it shows Bopha, her mother and Opharn. Bopha is the cousin he grew up with like a sister. The wedding is a separate memory.
3. Keep the Chapter 1 character designs, wedding, wooden house and forest visually connected. Opharn overhears two colleagues, steps closer, recognizes the story and calls his aunt. Give people time to listen, turn and react.
4. End the conversation, fade through black, then fade up inside the car looking out of the windshield. The car brakes at the end of the road. Give the player control there. Keep the former supervisor sequence, travel montage and motorbike ride out of this opening.
5. Preserve the later investigation, hold-click doors, diary, childhood knock and forest ending. Keep the ghost's face hidden.

## What changed in the walk

The request concerns **Opharn and NPC animation**. The first-person movement settings were left alone. Both rigs use distance-based steps, alternating arm swing, body weight shifts and a two-bone leg solver. The heel now lands ahead of the hips, stays planted during support and rises into toe-off. The old motion took the next landing from a foot that was still behind the body. Opharn finishes his short approach before asking a question.

The [side-view video](../ChapterTwo-Environment/Captures/MissingCousin/Walk.mp4) shows the actual rigs on a test floor. It is a separate animation check. Compare it with [Opharn approaching the coworkers](../ChapterTwo-Environment/Captures/MissingCousin/07B_TwoSteps.png) in the game.

## Next work, in order

- [ ] **Play at normal speed.** Check the employee outside, Opharn's two steps on the terrace, both coworkers turning to him and the flashlight walk near the clearing. Watch the shoes against a fixed point on the floor. Check for knee snaps, feet sliding on turns, hands brushing clothing and sudden pose changes when dialogue starts. If an issue is confined to one shot, inspect its movement path and timing before changing the shared rig.
- [ ] **Test the controls manually.** Hold E to finish typing. Use WASD to walk to the terrace and E at the coffee. Let the entire call finish. Confirm the fade, braking, stationary view and mouse look. Leave the car with E, then repeat with WASD. Check Space during the prologue skips to the road on foot. Walk past the parked car and inspect the first clue.
- [ ] **Review acting and sound.** Check the Khmer and English subtitles, gaze, reaction pauses, phone placement, footsteps, engine stop and door sound at regular playback speed. The automated review cannot judge these. The 17 new lines still need matching acted Khmer recordings. Use the [recording script](../ChapterTwo-Environment/Tools/ChapterTwo/Opening-Recording-Script.md) and place each matching WAV in `Assets/ChapterTwo/Resources/ChapterTwo/Audio/Voices/HumanOverrides`. Keep the existing 12 investigation lines. Recheck timing and lip movement once the recordings are available.
- [ ] **After any changes**, save the scene, build the Windows player, run the full review and check that the captures come from that build. Keep the opening gallery current. Do not rely on old screenshots in `Captures/RootsReview`.

## Where to edit

Work in `D:\Coding\Games\ThatNight\ChapterTwo-Environment` using Unity 6000.3.28f1. The playable scene is `Assets/ChapterTwo/Scenes/UnderTheRoots.unity`. The older alternate scene and legacy cinematic scripts are outside this playback path. Leave unrelated Chapter 1 changes intact.

| Area | Files under Assets/ChapterTwo |
| --- | --- |
| Cast and motion | `Scripts/Characters/ChapterTwoCastManager.cs`, `ChapterTwoHumanAnimator.cs` and `ChapterTwoHumanAnimator.Footwork.cs` in the same directory |
| Opening shots and performances | `Scripts/RootsDirector.Department.cs`, `RootsDirector.Family.cs`, `RootsDirector.Home.cs` |
| Car and control handoff | `Scripts/RootsDirector.Road.cs`, `RootsDirector.cs`, `Editor/InvestigationSet.Sedan.cs` |
| Bureau, office and terrace | `Editor/InvestigationSet.PhnomPenh.cs`, `InvestigationSet.Office.cs`, `InvestigationSet.Terrace.cs` |
| Investigation and finale | `Scripts/RootsDirector.Exploration.cs`, `RootsDirector.Evidence.cs`, `RootsDirector.Finale.cs` |

Use **THAT NIGHT → Chapter 2 → Rebuild Missing Cousin opening** only when regenerating the opening sets from code. It replaces those sets, so preserve manual edits first. Animation-only changes need a compile and build. Save the active scene before **Build Chapter 2 Preview**. Run `Tools/ChapterTwo/ReviewChapterTwo.ps1` from the Chapter 2 project. The launcher retains its original filename.

A temporary backup of pre-redesign files and superseded review shots is under `%TEMP%\ThatNight-BeforeOpening-20261218180703`. The project and build are in the workspace. No Git commit or push was made.
