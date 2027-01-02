# Sand Tilt

A 3D puzzle game for Android about pouring coloured sand into toy buckets, made with **Unity 2022.3** and **URP**.
A picture made of sand sits in a frame. Pick a bucket and it jumps onto the belt, passes under the frame and collects its own colour. Fill every bucket and the picture comes back to life.

[![Sand pours in, collapses into buckets and swirls back into a living picture](Docs/unity/trailer.gif)](https://github.com/Kuro1726/sand-tilt/releases/download/v1.0/sand-tilt-trailer.mp4)

**[Watch the trailer with sound (34 s)](https://github.com/Kuro1726/sand-tilt/releases/download/v1.0/sand-tilt-trailer.mp4)** · **[Download the APK](https://github.com/Kuro1726/sand-tilt/releases/download/v1.0/SandTilt-1.0.apk)** (29 MB, Android 7.0 or newer)

![Two levels at the start, the third in play, and its picture after a win](Docs/unity/screens.png)

Three levels, each with its own picture. The first forgives almost any tap, the second gets tense, and the third is lost by anyone who does not plan ahead.

## How it plays

- The buckets wait in a 5 x 5 tray. Only a bucket with a free way to the top row can be picked.
- The belt has five places. A bucket stays on it until it is full, so sending the wrong colour blocks a place.
- Walls stand in the way, ice melts as buckets are filled, and a lock opens when the bucket with the key is full.
- Five waiting buckets and no matching sand on the floor of the frame: the round is lost, and the blocking colours light up.
- A bucket that misses only its last four grains calls them out of the picture, so nobody waits for one lost grain.

## What is inside

- **4,800 grains, simulated one by one** at a fixed 60 steps a second, in plain C# with no Unity code (`unity/Assets/_Project/Rules`).
- **Checked against a prototype.** The rules were tried out first as a web page (`Docs/man-choi.html`). A test replays whole rounds and compares a fingerprint of the sand with that page every 100 steps.
- **Bots measure and tune difficulty.** `tools/man-choi` compiles the same rules without Unity. Five bots play each level hundreds of times, and a tuner moves buckets around until they win as often as the design asks:

  | Level | Taps at random | Taps a matching colour | Also keeps a place free | Plans ahead |
  |---|---:|---:|---:|---:|
  | 1 Coral Reef | 99% | 99% | 100% | 100% |
  | 2 Setting Sail | 58% | 75% | 70% | 100% |
  | 3 Sand Castle | 1% | 1% | 0% | 100% |

- **Pictures are code.** Each one is a function from a point to a paint. The same function gives the sand, the finished picture, its movement after a win and the thumbnail in the menu.
- **Game feel.** Springs, squash and stretch, short freezes, directional camera kicks, slow motion on the last grain, haptics of different strengths, and a win in which the sand swirls back into a moving picture.
- **Learns by playing.** A hand taps a good bucket on the first level, and one short line explains ice and locks the first time they appear.
- **Motion runs on one clock.** Everything moves through `Tick(dt)`, so an editor tool can play a round without Play Mode and photograph any frame at any screen size. The trailer was filmed the same way, 60 frames a second, with a log of every sound to mix in exact time (`Editor/Film.cs`).
- **Two languages.** English and Vietnamese through Unity Localization, switched in the pause menu. All words live in one table, `Languages/words.csv`, which a menu command and every build can pull from a shared Google Sheet, without any key. Tests check that no word, language or letter of the font is missing.
- **Real assets.** 52 meshes and 11 toy prefabs built by an editor script, custom shaders for plastic, ice, sand and the swirl, and 55 sound files.

## Run it

1. Open the `unity` folder with Unity 2022.3.62f3.
2. Open `Assets/_Project/Scenes/Loading.unity` and press Play.
3. Tests: close Unity, then run `unity/tools/test.ps1`, or add `-Mode PlayMode` to let the computer play a round.

A map of the code, in Vietnamese: [unity/README.md](unity/README.md).

## Credits

- Game by Pham Anh Tu, built with help from AI coding tools. The puzzle idea is inspired by the mobile game Sand Loop; all code, models and sounds here were made for this project.
- The logo was lettered with ChatGPT and its sand painted with Gemini, then joined by hand-written code.
- The loading painting, the mascot and the icon were painted with Nano Banana from written prompts (`tools/ve-giao-dien/goc`).
- Font: Nunito, SIL Open Font License.
