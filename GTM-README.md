# Granny GTM: character select

Drop-in files for the Granny-Decompiled Unity project (2018.2.19f1). Nothing in the
existing project is edited.

## Install

Copy `Assets/GTM` into the project's `Assets` folder and open it in Unity. The first
time it loads, `Editor/GTMInputSetup.cs` adds four axes (GTM LTrigger, GTM RTrigger,
GTM LGrip, GTM RGrip) to the Input Manager.

## What you get

- **Three characters**: Gorilla Tag, Animal Company and Gilla, each split into head,
  body, two arms and two hands (`Resources/GTM/Characters`).
- **Fur shader** `GTM/Fur Character`: matches the detail video. Textured base with fur
  speckle, soft rim light, pale outline and four fur shells. It uses a fixed soft light,
  so hands stay readable in dark rooms.
- **Character stage**: opens when the `Menu` scene loads (press C in the menu to
  reopen it). Point at a pedestal and pull the right trigger, or click with the mouse
  without a headset. Six fur colours, then PLAY closes the stage and shows the old
  menu. The choice is saved in PlayerPrefs.
- **In-game avatar**: when `Scene` or `ForestScene` loads, the chosen character is
  attached to the main camera and the two hands. Arms stretch from the shoulders to
  the hands. The head is hidden for the local player.

## Things to know

- The Gilla body texture inside the supplied GLB is cut off (the PNG stops about 80%
  down). The left arm was rebuilt as a mirror of the right arm and the missing rows were
  filled with fur from the rest of the image. Send a complete texture to get the
  original markings back.
- The project does not have VR switched on. Player Settings > XR Settings > Virtual
  Reality Supported (Oculus for Quest builds) is still to do, and the player is still
  the stock first-person controller, so there is no arm-swing movement yet.
- Never opened in Unity: the shader, scripts and trigger axis numbers (Oculus Touch,
  axes 9 to 12) are untested. The axis numbers are the most likely thing to need a tweak.
- `tools/convert.py` is the converter that made the character files from the GLBs.

## Movement and building (added)

- `GTMLocomotion` takes over the player in VR only: touch a wall or floor with a hand and
  push off, let go and you keep the hand's speed. Gravity applies in the air. Without a
  headset the stock first-person controller still works.
- Tuning is on the component: launchScale, maxSpeed, gravity, bodyDrop, bodyRadius.
- Menu GTM > 1 Set up for Quest, then GTM > 2 Build Quest APK writes Builds/GrannyGTM.apk.
  Needs Unity 2018.2.19f1 with the Android Build Support module (SDK, NDK, JDK).
- Install: `adb install -r Builds/GrannyGTM.apk`, with the Quest in developer mode.
