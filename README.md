# 🎮 ColorEscape — 3D Isometric Action/Escape Game

[![Unity](https://img.shields.io/badge/Unity-6000.3.14f1-blue.svg?style=flat-square&logo=unity)](https://unity.com/)
[![Render Pipeline](https://img.shields.io/badge/URP-Universal%20Render%20Pipeline-lightgrey.svg?style=flat-square)](https://unity.com/features/universal-render-pipeline)
[![Target Platform](https://img.shields.io/badge/Platform-Android%20%7C%20iOS-green.svg?style=flat-square&logo=android)](https://www.android.com/)

**ColorEscape** is a 3D isometric action-escape game, developed in **Unity 6** using **URP (Universal Render Pipeline)**. 

<p align="center">
  <img src="media/ce1.jpg" width="45%" alt="Gameplay Screenshot 1"/>
  <img src="media/ce2.jpg" width="45%" alt="Gameplay Screenshot 2"/>
</p>

This repository represents a private **Technical Showcase** containing the main architecture, core gameplay modules, and programming patterns adopted to ensure a smooth experience.


## 🕹️ Overview and Gameplay Loop

The player must navigate a dynamic maze filled with treacherous enemies, trying to find the escape route. 

The distinctive mechanic (**Core Mechanic**) revolves around using a **variable-color torch**:
*   Enemies have different colors associated with their materials.
*   The player can change the torch's light cone color by pressing a virtual button.
*   **Stunning**: By projecting the torch light on an enemy, the enemy is temporarily stunned and frozen **only if** the light beam color exactly matches the enemy's color.
*   **Level Progression**: With each completed level (successful escape), the game applies an incremental system that increases the number of enemies and their movement speed, continuously intensifying the challenge in an event-driven manner.

<p align="center">
  <img src="media/TorchGif.gif" width="70%" alt="Color Torch Mechanic"/>
</p>



## 🏗️ System Architecture

<!-- TODO: consider a real class/flow diagram -->
The project architecture is based on strong separation of concerns and minimization of coupling between MonoBehaviour components. Communication occurs primarily through **C# Events** and the **Singleton** pattern for global managers.

| Component | Type | Responsibility | Communicates With |
|-----------|------|----------------|-------------------|
| **GameManager** | Singleton | Game loop orchestration, state management, UI control, ads integration, data persistence | TurnManager (events), MapManager, OrtoMovement, AdsManager, SettingsData |
| **MapManager** | Spawner | Dynamic enemy/obstacle placement, safe-distance spawning algorithm, exit/decoy wall generation | EnemyController (instantiation) |
| **OrtoMovement** | Player Controller | Camera-relative input mapping, isometric rotation (45° steps), animation blending, movement physics | TorchRaycasting, FootstepHandler, PlayerCaught |
| **TorchRaycasting** | Core Mechanic | SphereCast detection, FOV cone validation, color matching logic, enemy stunning | EnemyController (OnHitByTorch/OnNotHitByTorch) |
| **EnemyController** | AI Agent | NavMesh pathfinding, pursuit/wander state machine, stun state management, speed scaling | PlayerCaught (collision), FootstepHandler, MapManager |
| **FootstepHandler** | Audio Service | 3D spatial audio, dynamic ducking system (40% volume reduction), priority management via shared timestamp | OrtoMovement, EnemyController (shared instance) |
| **PlayerCaught** | Collision Detector | Enemy collision detection, death animation trigger, game over flow | GameManager (GameLost), EnemyController |


## 💡 Visual Engineering & Light Design

Lighting in **ColorEscape** is not merely an aesthetic element, but constitutes the fundamental pillar of usability (*player guidance*) and game design:

*   **No Global Directional Light**: To maximize emotional tension and the sense of disorientation typical of *stealth escape* games, the level has no global ambient light. The maze's darkness is almost total.
*   **Focused Player Lighting (Spot + Sun Light)**: To keep the protagonist always readable under any condition without compromising the surrounding darkness, the player is followed by a dedicated real-time lighting setup. The combination of a **spot light** and a **soft sun light** creates a constant visual safety halo around the character, without changing his natural look.
*   **Directional Torch (Dynamic Light and Gameplay)**: The light cone projected forward by the player's torch is the only means to scrutinize the dark corridors. Being variable-color, this light serves as an active interaction mechanic (chromatic enemy stun), tightly binding visibility to survival.
*   **Functional and Decorative Lights (Guidance)**: Throughout the map, at key points (e.g., exits, obstacles, or passages), dedicated light sources are positioned. These decorative lights act as **visual landmarks** to unconsciously guide the user during escape and enhance the scene's 3D depth.

<p align="center">
  <img src="media/ce3.jpg" width="45%" alt="Gameplay Screenshot 3"/>
  <img src="media/ce4.jpg" width="45%" alt="Gameplay Screenshot 4"/>
</p>


## 🚀 Key Technical Features

### 1. Adaptive Isometric Movement System (`OrtoMovement.cs`)
To provide visual and structural variety to gameplay while saving asset memory, the isometric camera dynamically rotates and orients in 45-degree steps at each level.
*   **Camera-Relative Inputs**: The script dynamically maps virtual joystick and camera input vectors based on the current orientation (`GameManager.CameraFacing`), rotating UI components and physics calculations accordingly.
*   **Smooth Animations**: The movement interface uses linear interpolations (`Mathf.MoveTowards`) to smooth animation transitions (avoiding abrupt visual interruptions when releasing the joystick).

### 2. Torch Raycasting and Color Matching (`TorchRaycasting.cs`)
The torch performs volumetric calculations to determine if enemies are within the visual cone and directly exposed to light.
*   **Two-Level Raycast**: Uses an optimized `Physics.SphereCastAll` on the `Enemy` layer, followed by a `Physics.Raycast` obstacle verification (Wall Line-of-Sight) to prevent detection of enemies behind walls.
*   **Conical Check (FOV check)**: Calculates the enemy's directional angle relative to the player's front using `Vector3.Angle`, verifying it's within the torch cone.
*   **Color Matching**: If the enemy is in the visual cone and his material is matching the torch's active color, it's stunned via callback; otherwise, or if light is interrupted, the AI resumes normal pursuit.

### 3. Intelligent Footstep Audio Ducking (`FootstepHandler.cs`)
To increase suspense and gameplay accessibility (allowing the player to spatially locate enemies by sound), a global audio priority has been integrated in the 3D audio system:
*   **Audio Ducking**: If an enemy walks nearby, a shared global timestamp triggers a player volume reduction effect (down to 40% of base volume) for the duration of the enemy step.
*   **Spatialization**: Automatically assigns a 2D mix for the player and a spatialized 3D mix (with logarithmic attenuation) for enemies.

### 4. Safe Spawning and Dynamic Generation (`MapManager.cs`)
*   **Safe Margin Spawning**: Before placing an enemy on the grid, calculates the Euclidean distance from the spawn point to the player (`Vector3.Distance`), excluding points too close (below a minimum safety threshold) to avoid frustrating spawn-kills.
*   **Dynamic Map Layout**: At level start, randomly instantiates exits (`exitPrefab`) and places dummy walls (`wallPrefab`) at other possible escape points to confuse the player and diversify the path; creating a dynamic experience.


## 🛠️ Implemented Mobile Optimizations

At the moment the game is developed with the idea of publishing it on mobile, but I'm planning to adapt the controls so that it can be played also on PC.

| Technique | Implementation Details | Benefit |
| :--- | :--- | :--- |
| **Zero Allocations in Update** | Removal of `new`, LINQ, and string concatenations in cyclic frames. | Reduction of garbage collection spikes and frame rate micro-stutters. |
| **Object Caching** | References to `Transform`, `Animator`, `CharacterController`, and `AudioSource` are cached in `Awake`/`Start` to avoid Unity's internal getter overhead. | Increased CPU performance on low-end devices. |
| **Optimized Coroutines** | Long-term logic (e.g., enemy return to spawn or physics activation delay) managed via Coroutines instead of `Update` loops. | Lower load on main thread. |
| **GPU Instancing & Texture Atlases** | All repetitive modular assets (wall blocks, floor tiles) use materials with GPU Instancing enabled. The GPU batches hundreds of geometrically identical objects into a single Draw Call. | Drastically reduced rendering overhead and draw call count. |
| **Baked Lighting** | Almost all scene lights are baked into lightmaps, except for player lights and exit lights. Static geometry receives pre-calculated lighting. | Eliminates real-time lighting calculations for static objects, freeing GPU resources for dynamic elements. |


## 📂 Repository Structure

```
├── Assets/
│   └── Scripts/                      
│       ├── GameManager.cs            # Gameplay loop and state management
│       ├── MapManager.cs             # Dynamic spawning of obstacles and enemies
│       ├── OrtoMovement.cs           # Isometric movement and joystick rotation
│       ├── TorchRaycasting.cs        # Torch raycast and color logic
│       ├── PlayerCaught.cs           # Triggers GameLost logic
│       ├── EnemyController.cs        # Enemy NavMesh AI and stun events
│       └── FootstepHandler.cs        # Audio decoupling and priority (ducking)
├── Media/                            # Images and gifs directly from the game
└── ecc                        
```


## 🎯 Project Motivation & Technical Choices

This project was developed to demonstrate my ability to architect scalable, performance-focused mobile games while exploring advanced Unity features.

**Why Universal Render Pipeline?**  
URP offers superior optimization for both mobile and WebGL platforms compared to the Built-in Render Pipeline. Its lightweight rendering architecture, combined with features like GPU Instancing and efficient lightmapping, makes it ideal for targeting mid-to-low-end mobile devices while maintaining visual quality.

**Why Isometric Perspective?**  
The isometric camera angle provides the best visual clarity for a 3D maze-escape concept. It allows players to see both their immediate surroundings and approaching enemies, while maintaining spatial awareness without the complexity of a fully rotatable camera. This perspective also simplifies UI design for mobile touch controls.

<!-- TODO: add something about engagement: run from enemies, into the unknown, player UI arrow to simplify the gameplay>

<!-- TODO: explain progression choices after implemented -->


## 📚 What I Learned

This project significantly expanded my technical skillset across multiple domains:

**Gameplay Systems & Event-Driven Architecture**
- Understanding of the Unity Editor and URP's rendering pipeline
- Designing scalable event-driven systems using C# delegates and events
- Implementing dynamic difficulty progression that scales smoothly across levels
- Creating modular, decoupled components that communicate without tight dependencies
- Singleton pattern usage for global managers while avoiding common pitfalls

**Lighting as Game Design**
- Using lighting not just for aesthetics, but as a core gameplay mechanic and player guidance tool
- Balancing real-time and baked lighting for performance without sacrificing visual quality
- Creating atmospheric tension through strategic absence of light
- Implementing dynamic colored lighting that interacts with gameplay systems

**Audio Engineering for Gameplay**
- Spatial audio implementation with 3D attenuation for enemy localization
- Audio ducking systems to create dynamic priority hierarchies
- Integrating audio feedback as a core gameplay information channel

**Mobile Game Development**
- Memory management and garbage collection optimization
- Touch control design and camera-relative input systems
- Performance profiling and bottleneck identification
- Platform-specific optimization techniques (draw calls, batching, coroutines)

<!-- TODO: maybe make a practical example of problem I solved -->


## 🚧 Current Status & Future Roadmap

**Current Status:** Beta  
The game is currently in beta testing phase, with core mechanics fully implemented and optimized. A public demo release is planned for the near future (late spring 2026).

**Planned Features & Improvements:**

- **Procedural Map Generation**  
  Complete rework of the map system to implement procedural generation algorithms, creating infinite level variety and replayability.

- **Progression System**  
  Introduction of unlockable power-ups and permanent upgrades that persist across runs, adding meta-progression depth.

- **Collectibles & Challenges**  
  Hidden collectibles scattered throughout levels and optional challenges to encourage exploration and mastery.

- **WebGL Build**  
  Adaptation for browser-based play to increase accessibility and reach.


<!--
## 🔗 Links & Demo
*(If available, you can insert links to your release platforms here)*
*   🎮 **Play the Demo on Itch.io**: [Link to your demo](https://itch.io)
*   🤖 **Google Play Store**: [Link to Store page](https://play.google.com)
-->

## ✉️ Professional Contacts & Info

*   **Developer**: Gabriele Polizzotto
*   **Email**: polizzotto.gabriele7@gmail.com
*   **LinkedIn**: [LinkedIn Profile](https://www.linkedin.com/in/gabriele-polizzotto-25376526a/)

