# Chapter One completion and cleanup - 2026-12-11

The authored `ChapterOneEnvironment.unity` scene loaded in Unity 6000.3.28f1 with zero console errors. A full Play Mode wedding cinematic preview advanced through the complete sequence and returned to an idle director state (`SequenceBusy = false`, cinematic letterbox off, no spawned procedural animators). The Editor console remained at zero errors and warnings. The Windows player build succeeded with zero build errors and warnings; Unity reported 341.5 MB of player files. `unity projects verify --strict --expect-editor 6000.3.28f1` reported zero findings across 6,816 scanned files.

Obsolete tracked review captures were removed from the project; the latest final capture set remains local under `Captures/WeddingCinematicReview_Final` and is ignored by Git. Large animation, garment, and UI classes were split into smaller partial files without changing their method bodies. Unity's regenerable `Library` and `Logs` folders were cleaned after closing the Editor, reclaiming about 746 MB; they will be rebuilt on the next open.

The short profiler recording was made in a headless Editor and was dominated by Editor update work. It does not establish standalone frame rate, rendering smoothness, or visual quality. The built player was not visually played or benchmarked on target hardware in this check.

---

# Dialogue, voice and action sync check - 2026-12-06

All 74 Khmer voice IDs in the manifest are referenced by the current scripts, and all
74 WAVs exist. The sampled cinematic cue labels, roles and English text match their
manifest entries. The Khmer strings are valid Unicode. The subtitle now shows the
same speaker name on the Khmer and English lines. Named guest actors alone receive
their own lines: Auntie Sreymom, the male dancing guest, and the male lead forest
searcher. A voice clip ending stops that actor's lip sync and speaking gestures even
if the subtitle remains visible. Seated and standing speech gestures now follow a
smoothed voice envelope and return to listening poses through pauses.

The current game clips came from basic neural TTS. That engine uses two base voices
and does not apply the manifest's emotion directions; pitch, speed and EQ cannot
turn those recordings into human acting. The VoxCPM2 CPU runtime was installed,
but its Khmer model weights are not cached. A test download proved too slow for
a sample render in this check; the partial model downloads were removed.
The Editor now exposes expressive generation explicitly, and the command checks
the required model runtime before touching the 74 existing clips. The basic neural
CLI path warns that its emotional directions are ignored. The existing WAVs were
preserved. A Khmer voice actor recording
or a working expressive model, followed by native-speaker review of each line, is
still required for natural emotional delivery. No subjective voice-quality
acceptance is claimed.

Unity recompiled with zero errors/warnings. A Play Mode probe confirmed that an
Auntie Sreymom line activates that named guest, leaves another guest inactive, and
ends speaking state when the voice source stops. The Editor console had zero active
errors after the probe. This does not verify final facial appearance, every shot,
the full animation set, or subjective Khmer pronunciation and emotion.

---

# Character motion and cleanup check - 2026-12-06

The cinematic animator now caches bones after actor sex and phase are set. Walk,
run, trance and stair gait phase follows measured root travel; the chase shots no
longer impose fixed animation speeds. Running down stairs uses the stair foot
grounding path, and shot progress uses real elapsed time so dialogue and motion
stay aligned during a slow frame. The unused legacy `EnvironmentBuild.Generate`
entry point was removed after a source reference search found no callers.

Unity 6000.3.28f1 recompilation finished with zero errors and warnings. Three
short Play Mode previews covered the ceremony, evening party and horror alert /
stair chase. The Editor advanced frames and reported no new console errors. A
male/female rig check found 12 active cinematic animators, including five male
rigs, each with a head bone. The authored scene and shared sky material hashes
matched before and after Play Mode. No Windows player build, full playthrough,
motion capture review, foot sliding measurement or FPS benchmark was performed.

The two character FBXs contain no imported motion clips, and there are no
standalone `.anim` or Animator Controller files in Chapter One. The present
motions are procedural. The rendered previews still need authored animation,
character art and shot-by-shot review to reach the requested human realism.
An attempted visible first-person body exposed the source mesh's open neck and
torso cutout in the camera view, so that change was reverted. Gameplay reaches
and pickups still need a suitable first-person hand/body asset and animation.
Unused reach/hold state was removed from `FirstPersonBody`. The scene's missing
pickup grip is created at runtime, and its opt-in review checks that grip instead
of claiming hidden hands are visible. A Play Mode pickup and return probe
confirmed an item attaches to that grip and returns to its original parent.
The existing uncommitted render-batch assets and review captures were kept
because they belong to the current authored scene/work in progress.
The byte-identical root `Docs/Story-Bible-ChapterOne.md` copy was removed;
the project copy in this Docs folder remains the story reference.
The root first-person design contained a newer Scene 06 wedding sequence; that
sequence was copied into the project design document and the root copy removed.

The check used the Unity guidance in `craft-game-floors.md`, `unity-cli.md`,
`unity-pipeline.md`, `build-run-test.md`, `diagnostics-maintenance.md`,
`playmode-verification-loop.md`, and the installed Pipeline `commands/capture.md`
and `commands/wait.md`.

---

# Project cleanup validation - 2026-11-23

The authored Chapter 1 scene is now the source of truth. The obsolete generator,
25 unused editor generator files and standalone guest setup were removed. Source
was organized by feature, with the existing MonoBehaviour GUIDs preserved. The
1,231-line chapter controller was split into control, sequences and UI partials.
C# source decreased from 15,351 to 8,020 lines (73 to 53 files).

Verified on Unity 6000.3.28f1:

- Scripts compiled with no errors.
- `Tools/Build.ps1` used the open Editor and completed the final Windows build:
  `Builds/ChapterOne/THAT NIGHT.exe`, 911,990,808 reported bytes, zero errors/warnings.
- The active scene remained `Assets/ChapterOne/Scenes/ChapterOneEnvironment.unity`.
- Legacy full generation, forest replacement, story reinstallation and ambiguous
  additive-scene builds were rejected. Normal build preparation chose the active scene.
- All 9,929 transforms in 11 roots remained unchanged during those checks;
  zero missing MonoBehaviour scripts were found.
- Play mode advanced from frame 175 to 418 with the Chapter 1 director active.
  Build preparation correctly rejected Play mode. Runtime sky material was a
  separate instance, not a project asset. No runtime console errors were observed.
- After exiting Play and rebuilding, SHA-256 hashes matched the starting snapshot
  for all 7,505 checked scene/model/material/prefab/forest/settings files.
- Moved scripts retained every original .meta GUID. The Editor ended outside Play
  with a clean, saved scene.

These checks cover compilation, build routing, reset protection, serialized asset
preservation and a short startup smoke check. They do not establish a new FPS
result, full story playthrough, or visual acceptance. Cold batch-mode builds and
manual click-through of every launcher were not separately exercised.

The workflow used Unity's `integration-advanced.md`, `playmode-verification-loop.md`
and the installed Pipeline `commands/scripts.md`, `commands/build-and-compilation.md`
and `commands/editor-lifecycle-and-observability.md` references.

See [architecture](Architecture.md) for the current build/edit workflow.
The November 16 report below is historical evidence for the earlier environment stage.

---

# Environment validation — 2026-11-16

This review covers the separate Chapter One environment project. Gameplay is outside this stage.

## Current build and layout

- Unity 6000.3.28f1 rebuilt the Windows preview successfully after removing the right-side ceremony table and wooden bench, and rotating the couple's floor cushions toward the fruit display. The completed captures from November 15 were visually reviewed on November 16.
- The saved editor scene reports `dirty=False playing=False`.
- The latest native batch review completed 40 day/night captures at 1280×720 on Intel UHD Graphics 630, with 1,213 scene renderers. The capture run completed without reported runtime errors.
- Rendered [entrance](../Review/day-Entrance.png) and [overview](../Review/day-Site-overview.png) checks show three main roof sections. The left and right roof fronts align with the recessed fabric frontage at z=-10.5. The middle roof extends forward to z=-14.
- The two tied pink inner entrance curtains, their rosettes, crossbar and overhead doorway swags are removed. The remaining inner ivory panels, return curtains and their posts are also removed, along with the middle roof's front valance. The opening is six meters wide; the outer porch side covers and carpet remain.
- The frontage spans x=-22 to 22. Its side runs end at z=10.5 and the rear remains open toward the house.
- Twenty guest tables occupy the left section in four columns and five rows. A saved-scene hierarchy audit confirms 120 chair groups in that seating zone. A clear dance floor and low ceremonial platform occupy the right. The entrance photo corner has two chairs and flowers. The rear-right cooks' area uses matching pink-and-ivory canvas, with preparation, washing, storage and banquet cooking props. These areas were inspected in native rendered views during this revision.
- Plant generation excludes the covered area with additional branch clearance. The old small internal canopy is removed. No trees are visible inside the inspected seating, dance and cooking spaces.

- The loose bench, jar and basket beside the left guest tables are removed from the landscape builder. The marked inner doorway decorations remain absent from the saved scene and rendered entrance.
- The new [under-house sitting platform](../Review/day-Under-house-sitting-platform.png) was inspected in daylight and at night. Its slatted timber frame, reed-style mat and cushion sit under the front-left house bay. The B shortcut opens this inspection view.

- Both side frontages have pleated ivory fabric gable covers closing the gap between the horizontal curtains and pitched roof edges. The covers share the lower curtains' woven material and texture scale. The new [front fabric inspection view](../Review/day-Front-fabric-covers.png) was checked in daylight and at night; visible vertical folds and billowing replace the previous flat appearance. Press G to inspect.
- The [processional fruit trays](../Review/day-Processional-fruit-trays.png) are now on a floor mat beside the left seating (F). The [wrist-tying ceremony area](../Review/day-Wrist-tying-ceremony.png) occupies the right side (J), with two named floor cushions facing the fruit to the left. The right-side table and wooden bench are removed. Two cotton-thread bowls, candles and flowers rest directly on the floor mat. The rendered ceremony view confirms the open space between the couple's cushions and the fruit display. A saved-scene hierarchy audit confirms five trays under the left group, zero fruit trays under the right group, two thread bowls and two couple seats. The central walkway and bedroom approaches remain open.

## Existing layout and navigation

The road, house structure, household kitchen and cattle shelter were not redesigned in this revision. The approach remains approximately 110 meters long and 4.6 meters wide. The clearing elevation remains 21 meters; the cattle shelter is 3.6 by 12 meters.

Earlier navigation verification passed wheel zoom, middle-button pan and close-range zoom. That check was not repeated for these geometry-only changes. See the [beginner controls](../README.md#easier-dragging-and-zooming-in-the-scene-view) for manual inspection.

## Limits

The latest `Review/result.json` records `visualReviewComplete: true` and `timingComplete: false`. The first flag means capture completion, not user acceptance. This was a batch capture run without interactive frame timing; zero timing values are placeholders, not measured frame rates.

This is an environment study. Geometry, foliage, cloth, household detail and lighting still need production art refinement to approach photorealism. Build and rendered checks do not establish final art quality or gameplay performance.
