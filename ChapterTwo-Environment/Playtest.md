# Chapter Two · First-person investigation review

18 December 2026 · Unity 6000.3.28f1 · Windows x64 · UnderTheRoots

[View the capture gallery](Investigation.html) · [Controls](README.md) · [Recording sheet](Tools/ChapterTwo/Opening-Recording-Script.md)

## Results

- Build `build_953d7ee10219` succeeded. The final Editor check found no compilation failures or console errors.
- The accelerated Windows player review reached Longvek. The final log at `Logs/review-chapter2.log` contains the 39-line dialogue check and the completion marker. The script reported 65 recent PNGs, including one concurrent Editor capture.
- The review moved the CharacterController through the coffee terrace, shelter, Aunt’s house approach, gate, front and bedroom doors, diary route, return downstairs and forest. An earlier route hit a log. The final route follows the west bank. The player can move freely in the forest and use the return sign.
- The review wrote, replaced and read five temporary saves. A separate Editor test wrote and loaded a temporary JSON save after the first necklace interaction. It restored the warning, conversation and diary state at the shelter. No player saves were overwritten.
- Game view inspection used the existing IMGUI framework. The first pass showed the held objects, map, slot menu and bilingual text. The second pass confirmed removal of stray geometry around the wrists and a visible dotted map route. The final pass confirmed that the interaction ray no longer hits the player’s capsule while looking down at the necklace. After the warning, control returned to the player.
- Inspected the phone call, highway, hands, village, diary, forest and ghost at selected frames in `Captures/MissingCousin`. The ghost reaches into Opharn’s view with her face concealed by Chapter One’s hair veil.
- The 39 dialogue IDs match the director, runtime JSON, tools JSON and recording sheet. No acted Chapter Two WAVs were present. Synthetic fallback playback is disabled.

## Scope

The automated review runs faster than normal and drives interactions directly. It does not verify every keyboard or mouse gesture, acting at normal playback speed, audio quality, or performance on another computer. The pistol is held equipment only. Forest entry and return use a sign and a short fade between the existing distant sets.

The runtime edits are listed in [the handoff](../Docs/ChapterTwo-Handoff.md). The scene is `Assets/ChapterTwo/Scenes/UnderTheRoots.unity`. No package was added. Unity workflow references consulted include the Unity CLI guide, build-run-test.md, common-workflows.md, playmode-verification-loop.md, create-ui.md and imgui-skill.md.
