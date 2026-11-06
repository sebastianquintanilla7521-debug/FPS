ROBOT CRT - LABELED TEXTURE PACK

14 individual PNG textures, all 2048 x 2048. No baked-in labels.
Files were copied without pixel changes; file hashes verified against source files.

Startup/CRT_Startup_01_Dot.png <- original_0.png
Startup/CRT_Startup_02_Line.png <- original_1.png
Idle/CRT_Idle_01_Neutral.png <- original_2.png
Idle/CRT_Idle_02_NeutralWideMouth.png <- original_3.png
Idle/CRT_Idle_03_LookDownLeft.png <- original_4.png
Idle/CRT_Idle_04_LookDownRight.png <- original_5.png
Idle/CRT_Idle_05_LookUpLeft.png <- original_6.png
Idle/CRT_Idle_06_Blink.png <- original_7.png
Angry/CRT_Angry_01_Tense.png <- Robot_CRT_Frames/ANGRY_01.png
Angry/CRT_Angry_02_Glare.png <- Robot_CRT_Frames/ANGRY_02.png
Angry/CRT_Angry_03_Glitch.png <- Robot_CRT_Frames/ANGRY_03.png
Talking/CRT_Talking_01_Closed.png <- Robot_CRT_Frames/TALK_01.png
Talking/CRT_Talking_02_HalfOpen.png <- Robot_CRT_Frames/TALK_02.png
Talking/CRT_Talking_03_Open.png <- Robot_CRT_Frames/TALK_03.png

Start with Idle/CRT_Idle_01_Neutral.png to check your material placement.
Startup contains two unique frames; the full-face reveal uses Idle_01.
Idle_02_NeutralWideMouth is an optional alternate pose, not needed in the default loop.
Look directions are screen/viewer-relative, not the robot's anatomical left/right.
Frame numbers identify poses, not a requirement to play every pose in numeric order.

animation_sequences.json contains suggested playback order and hold durations in seconds.
It is a data reference for the upcoming controller; Unity does not automatically import
this JSON as animations. The controller will expose Texture2D slots for these PNG files.
No VideoPlayer or MP4 is needed for this frame-swapping workflow.
Use whole textures with your original UV tiling and offset; do not slice or crop.

All original startup/idle art is unchanged, including any existing pose offsets,
brightness differences, and scanlines. The Angry/Talking frames use the original
thin-mouth neutral texture as their source. The controller has not been included
or connected to gameplay conditions in this labeling pack.

