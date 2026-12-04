# CS464 Assignment 05 · Muhammad Tayyab · BSSE23018
**Video (90–180 s):** click the image to watch [Ass5.mp4](Ass5.mp4)

[![Assignment 05 video: click to watch Ass5.mp4](Docs/level-1.png)](Ass5.mp4)
<p>
<img src="Docs/level-1.png" width="320" alt="Level 1 in its own light">
<img src="Docs/level-4.png" width="320" alt="Level 4 in its own light">
<img src="Docs/build-framestats.png" width="240" alt="FrameStats on the HUD of a build">
</p>

Unity 6000.3.24f1. This is a polish pass on my Assignment 04 menu game (Tayyab RUSH). The flight game is untouched. The five levels are lit rooms with a door and a row of pickups, opened from **Play → Campaign → LIGHT** on levels 1–5. The goal of each room is to collect all 12 coins; every third coin hangs high, so you have to jump. Clearing a room saves its stars to the campaign (45 s or less is 3 stars, 80 s or less is 2) and moves on to the next level after 3 s; after level 5 it returns to the menu. Controls: WASD to walk, Space to jump, hold the right mouse button to look, Q/R to turn, E for the door, N/P to skip to the next or previous level, Esc for the menu.

## The lights

| Level | Mood | Sun · intensity | Ambient | Fog · density | Lamps · range | Lamp mode | Why |
|---|---|---|---|---|---|---|---|
| Menu (0) | a room with the lights on | #FFFFFF · 0.60 | #4A5568 | none | — | — | The menu is flat UI, so it gets bright, even, shadowless light and nothing reads as dark. |
| 1 | morning | #FFE9C8 · 1.10 | #6E86A8 | #9AA9BE · 0.000 | 1 · 6 m | baked | The brightest level: a low warm sun for long shadows, a cool blue fill, no fog so the yard is crisp. The lamp never moves, so it is baked. |
| 2 | late afternoon | #FFC178 · 0.95 | #5A6B8C | #C0B49E · 0.004 | 2 · 5, 4 m | mixed | Amber sun with a faint dusty haze. Mixed lamps keep baked bounce but the player's shadow still reads. |
| 3 | night fire | #4A5A78 · 0.28 | #232C44 | #0E131C · 0.010 | 1 · 9 m | realtime | The dimmest sun: the campfire is the goal and the only warm light. It flickers, so it must stay realtime. |
| 4 | ice cavern | #BFE6FF · 0.55 | #3E5C78 | #16324A · 0.020 | 1 · 7 m | baked | A closed ceiling and cold fill make a cave; the ice crystals glow. Fixed lamp, so baked, with probes for the door. |
| 5 | the storm | #C8CFDC · 0.50 | #55606E | #3A4048 · 0.030 | 1 · 12 m | realtime | The densest fog: 90% fogged by about 51 m, so the yard disappears. A wide realtime lamp is the one bright thing. |

Brightest sun ÷ dimmest sun = 1.10 ÷ 0.28 = 3.9. Every level is lit by one Directional sun (Realtime), and at most two lights per level cast realtime shadows. Each level is its own scene, so each keeps its own Environment settings; `LevelLighting` writes the row for its level in `Awake` (ambient mode Flat first, then ambient, fog, sun), and the menu applies row 0 the same way.

## The door

| | Value | Why |
|---|---|---|
| Clips · swing | Door_Open, Door_Close (its keys reversed) · 0.6 s (36 frames) · 92° | Both clips are one curve on the Hinge child's Y rotation; the swing and its feel live in the clips, not in C#. |
| The curve | an ease with a small overshoot: 68.7° at 0.15 s, 94.3° at 0.30 s, peak 96.9° at 0.38 s, settling at 92° | Front-loaded motion so the door does not arrive at full speed like a robot; the overshoot is a quarter-turn of ease. |
| Close delay · range | 1.5 s · 3 m | Long enough to walk through before it swings shut, and only counted once the player has been within range. |
| Blend · exit time | 0.08 s · at a clip's end only | Closed → Opening and Open → Closing react at once; only Opening → Open and Closing → Closed wait for the clip to finish. |
| Animation Events | Door_Open 0.02 s door-open · Door_Close 0.58 s door-shut | The latch lets go on frame 1 of the open clip and the thud lands on frame 35 of the close, so the sound belongs to the clip. |

## The pickup

| Spin · bob | Phase across a row | Pooled | Why |
|---|---|---|---|
| 90° a second · 0.12 m at 1.5 bobs a second | bobPhase 0, 1.1, 2.2 … (radians) | pooled, 12 prewarmed | Degrees per second, not per frame, so one turn takes 4.0 s at 30 or 120 fps. The phase keeps a row out of step. A collected coin goes back on the stack and returns 5 s later. |

## The frame, in a development build

Measured with `Bench.exe -bench <scene>` (a Windows Development Build, 1280×720, vsync off): 120 frames of warm-up, then 600 recorded. Before is the baseline commit; after is the fix commit. The target is 60 fps, 16.7 ms. Values are the median of three runs.

| Reading | Before | After | Cause |
|---|---|---|---|
| Average frame | 12.7 ms | 12.2 ms | Barely moved: the frame is mostly waiting on the GPU, not on the CPU work I removed. |
| Worst frame | 21.1 ms (14.0 to 21.8) | 13.5 ms (13.2 to 13.7) | Not GC: no collection ran and that frame allocated 96 B. Main thread ~5 ms and render thread ~4 ms of a 14–22 ms frame, so the rest was waiting on the GPU. I did not profile the GPU. |
| Batches | 650 | 181 | 140 props made static (Batching Static) and sharing one material per family, instead of a material per prop. |
| GC Allocated In Frame | 131 B average (208 B max) | 0 B | The coin-counter string rebuilt every frame, plus Instantiate/Destroy pickups, replaced by a prewarmed pool. |

The benchmark scene is a busy level: 140 props, six prop families and a pickup coming and going 25 times a second. `BenchBefore` is the baseline scene (non-static props, a material each, Instantiate and Destroy); `BenchAfter` is the fixed one (`PickupStress` only uses its Instantiate path in that baseline scene, not in the five levels). The three before runs were 11.70/12.73/12.95 ms average; the three after runs were 12.42/12.23/11.99 ms. FrameStats reads the Profiler's `Batches Count` and `GC Allocated In Frame` with `ProfilerRecorder`, four times a second.

## Answers

1. **Which mode my sun and one lamp use, and what that costs me:** The sun is a Directional light in Realtime mode in every level, because scripts change it (the intro raises it from zero) and a baked sun cannot move. My level 3 lamp is also Realtime: it flickers with Perlin noise, so it costs a shadow-casting light every frame but nothing to bake. The level 1 and 4 lamps are Baked: free at runtime, but fixed, and the door needs light probes.
2. **What my Animator Controller's parameter does, and why the swing is not in the script:** `Open` is one bool, and `SetOpen(bool)` is the only method that writes it, so the E key, the level intro and a lever all go through one place. The controller turns it into Closed, Opening, Open and Closing. The 92° swing, ease and overshoot live in the clips, so changing the feel means editing a curve in the Animation window, not code.
3. **What allocated in my Update, and what the fix was:** The coin counter set `label.text = "COINS " + n + " / " + total` every frame, a new string each time, about 96 B a frame (GC Allocated In Frame read 96 to 208 B). The fix rebuilds the text only when the count changes and uses TextMeshPro `SetText` with format arguments, which does not allocate. Pickups also moved from Instantiate and Destroy to a pool prewarmed at Awake.
4. **My worst frame before the fix: what it was, what caused it, what it became:** The worst frame was 21.1 ms in a 12.7 ms average, across runs from 14.0 to 21.8 ms. It was not GC: no collection ran and the frame allocated 96 B. The main thread took about 5 ms and the render thread about 4, so most of it was waiting on the GPU with 650 batches. After batching, the worst was 13.2 to 13.7 ms.
5. **What I cut, and why (Part D):** Footstep sounds and head-bob. The player glides silently. Both need surface detection and per-surface clips to feel right, and a half-done version is worse than none. That time went to the lighting, door and measurements, which carry the marks. Touch controls were cut for the same reason: the lit rooms are keyboard and mouse.

## Credits

- Door latch and thud, menu music, pickup and UI cues · generated by [tools/make_audio.py](tools/make_audio.py) (the Lab 08 files under `Assets/Resources/Lab08Audio`) · in this repository · [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)
- Liberation Sans typeface · distributed with TextMesh Pro · [Assets/TextMesh Pro/Fonts](Assets/TextMesh%20Pro/Fonts/LiberationSans%20-%20OFL.txt) · SIL Open Font License 1.1
- Every light, door, pickup and level in the five rooms is built from Unity primitives by `Assets/Lab07/Scripts/Editor/LevelBuilder.cs`; no third-party art is used.
