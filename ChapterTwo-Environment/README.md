# THAT NIGHT / Chapter 2 / The Missing Cousin

Double-click **Play Chapter 2 - The Investigation.cmd**. The launcher still uses its original filename.

## Big Tree shortcut

Run **Play Chapter 2 - Big Tree.cmd** or start the Windows player with `-bigTree`. Hold **B** for 1.15 seconds to jump from the opening or investigation. Before the forest this restarts the scene with the earlier clues filled in for this run, replacing unsaved progress. Save slots stay untouched. In the forest, hold **Space** or **B** to move to the necklace. Press **Enter** at the ending to replay the full chapter.

The bride uses the dedicated `RootBride.prefab` and the wedding-house flashlight. The **THAT NIGHT > Chapter 2 > Rebuild Big Tree ghost** menu regenerates the sculpt, dress, hair and materials from the shared human skeleton. Only run it when rebuilding those assets.

## Opening

Opharn works in Phnom Penh in 2006. The photograph on his writing desk shows Bopha, her mother and Opharn in Svay Chrum in 2001, five years before the wedding.

1. Hold **E** or the left mouse button to finish the case report. Release to pause.
2. The camera stays at Opharn's eyes. Move the mouse to glance around during guided movement. Opharn walks to coffee, overhears the case and questions Dara and Srey Mom. He phones Auntie on the way back to his desk, asks the director for the case and drives to the village.
3. Hold **Space** for 1.15 seconds during a cinematic to skip that sequence. Release before skipping another. Hold **B** to jump to the Big Tree.
4. At the village, Opharn walks to Auntie and accepts the incense automatically. At the wedding road, left-click or use **WASD** once the car stops to get out. Use **F9** in the village or during exploration to load a save.

The opening uses the saved headquarters. At runtime `RootsDirector.Headquarters.cs` opens the office doors, fits the entry steps and corridor, and sets the light around the desk and coffee counter. The guided walk follows the doorways in this layout.

## Investigation

- Use **WASD** to walk, **Shift** to run, **F** for the flashlight and **G** to draw or holster the pistol. Hold the right mouse button to aim with the pistol drawn. There is no combat in this chapter.
- Press **M** to see your position, facing direction and current objective. Health appears at bottom left. A full sprint lasts five seconds. The central stamina bar disappears when you recover.
- Look for the open hand and **left-click** to interact. **Hold left-click** to open doors. Release to stop partway. During conversations and interactions, Opharn stays in place and can glance slightly to either side. You can walk while he thinks aloud.
- Press **R** to return to a checkpoint. Press **Enter** on the ending card to replay.

### Saving

Look for the candle-lit Cambodian Spirit House on the right as you climb the red dirt road. Click the altar to open the save page immediately. Choose one of five slots with the mouse or number keys. Select an occupied slot twice to overwrite it. After a successful save, Opharn raises three incense sticks, makes a sampeah and places them in the bowl. The shrine can only be used once, including after loading that save. Cancelling leaves it available. **F9** loads a slot while exploring. **Esc** or right-click closes a menu. Games resume on the road beside the Spirit House with the saved evidence, door positions, equipment and vitals. Saves are local to this Windows account.

### Finding Bopha (5-Stage Investigation Flow)

1. **Road first — Go to the wedding place:** Follow the hill road past the Spirit House and police barricade into the unlit wedding yard.
2. **Investigate the wedding place:** Read the letter Bopha tied to the reception post inside the tent, climb the wooden stairs, open the front doors, inspect the empty red necklace box on the gift table, open the left bridal bedroom door, and read Bopha’s diary beside her pillow.
3. **Find the giant tree:** After the forest cry, go downstairs, walk around the house behind the yard into the dark woods, and follow the forest trail toward the giant Sacred World Tree from Bopha’s nightmare.
4. **Investigate the giant tree:** Once you reach the giant tree clearing, search around the eastern root fork for the glint of gold.
5. **Pick up the necklace:** Spot Bopha’s golden antique necklace glinting beside the root and click once to pick it up and trigger the ending.

## Khmer performances

The [recording sheet](Tools/ChapterTwo/Opening-Recording-Script.md) lists the dialogue lines, speakers, translations, filenames and acting directions. Recordings in HumanOverrides take precedence over the bundled Khmer clips. Lines with no clip use subtitles and timed facial animation. Rebuild after importing recordings.

## Door sound

The door hinges use an edited [door creak 1.wav by soundofsong](https://freesound.org/people/soundofsong/sounds/647646/) (CC0).

## Unity

Open `Assets/ChapterTwo/Scenes/UnderTheRoots.unity` in Unity 6000.3.28f1. The director creates the separate village area, journey, interactions and equipment at runtime. To regenerate just the opening from code, choose **THAT NIGHT > Chapter 2 > Rebuild Missing Cousin opening**. This replaces the opening sets and preserves the investigation. Save manual changes before choosing **Build Chapter 2 Preview**.

To export the office opening, start the Windows build with `-batchmode -openingFilm -logFile "<absolute path to Logs/opening-film.log>"`. This mode automatically types the report, captures the camera at 24 fps and quits after the highway drive. Run `python Tools/ChapterTwo/ExportOpening.py` with FFmpeg on PATH or the Python `imageio_ffmpeg` package installed. It combines the frames with the Khmer dialogue cues and a preview mix of music and effects. Output goes to `Review/ChapterTwo/The-Missing-Cousin-Opening.mp4`.

Run `Tools/ChapterTwo/ReviewChapterTwo.ps1` for the accelerated review. See [the gallery](Investigation.html).
