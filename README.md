# 3D-Programming_Exam_Mini_Project
This game is based on the character "Paradox" from Valve's new in-the-works MOBA Hero Shooter, Deadlock. Paradox uses a charge up laser gun to snipe foes from range, but since Deadlock is a fast paced game with lots of verticality many aim trainers fall short due to being focused on horizontal aiming. "A Shot In The Dark" places Paradox in an aim trainer in open space with targets above and below, rewarding trick shots at high speeds with more points.

The main game elements are:
- Player - Paradox, moved with WASD, jump = Space, airdash = LeftControl, airjump = Space, shoot = LeftMouseButton, zoom = RightMouseButton, mute = R
- Gun - Paradox's laser gun that dissolves the drones and can zoom to partially freeze time
- Camera - sits above Paradox's right shoulder and follows her aim
- Drones - the games shooting targets
- Floor - a glass panel floor that gets smaller as Paradox uses the tiles

Game features:
- Adjustable platform size
- Points are calculated based on speed, consecutive hits and "tricks" (zoom, airdash, airjump)
- UI for score, speed, stamina points (for airdash and airjump), gun cooldown

# Video
https://www.youtube.com/watch?v=qFL4ucW-YNg

# Running the game
1. Download Unity => 6000.3.9f1
2. Clone or download the project
3. Start play-mode with a keyboard and mouse

# Project Parts
- DroneTarget/DroneTargetSpawner - Handles properties of the targets and spawning them in
- FallingFloor/FallingTileFloor - Handles properties of the floor and spawning in the playfield
- GameAudio - Handles volume and muting the background music and SFX
- ShoulderCamera - Handles taking the camera logic from "UnitySourceMovement" to an over the shoulder perspective
- StartMenu - Handles the start menu
- TargetShooter - Handles the gun and shooting

# Credits
- [Unity Source Movement — Source-style player movement for Unity](https://github.com/Olezen/UnitySourceMovement)
- [Open3DLab — 3D asset project](https://open3dlab.com/project/86345c54-b106-47e4-9707-2f9d57fb88d6/)
- [Sci-Fi Drones — 3D drone models](https://assetstore.unity.com/packages/3d/characters/robots/sci-fi-drones-90326)
- [Epic Soundtracks for Every Genre — Free music pack](https://assetstore.unity.com/packages/audio/music/epic-soundtracks-for-every-genre-free-342720)
- [Free Laser Weapons — Laser weapon sound effects](https://assetstore.unity.com/packages/audio/sound-fx/weapons/free-laser-weapons-214929)
- [Simple Dissolve Shader — Dissolve visual effect](https://assetstore.unity.com/packages/vfx/shaders/simple-dissolve-shader-123865)
- [Galaxy Skybox Free — Galaxy background for Unity scenes](https://assetstore.unity.com/packages/vfx/shaders/fullscreen-camera-effects/galaxy-skybox-free-334990)
- [Volumetric Lines — Line and beam rendering effects](https://assetstore.unity.com/packages/tools/particles-effects/volumetric-lines-29160)
- [Sci-Fi Guns: Plug and Play — 3D weapon props](https://assetstore.unity.com/packages/3d/props/guns/sci-fi-guns-plug-and-play-314300)
