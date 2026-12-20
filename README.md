# Dam Keeper — Idle Hydro-Tycoon Strategy Game

**Dam Keeper** is a 3D mobile-portrait (`9:16`) idle hydro-tycoon and river-management game built in **Unity 6 (`6000.3.18f1`, URP 17.3)** as the CG223 Semester Project (*Air University Islamabad — Department of Computer Games Development*, by **Haseeb Abid, Roll No. 242023**).

Inspired by *Water Power* (VOODOO) with a strategic hydro-engineering twist, players split live mountain river flow across up to 3 dam sluice gates, keep water wheels inside their optimal sweet spots, store water in an upstream reservoir before droughts, tap away drifting physics debris logs, and survive Great Flood surges across **10 handcrafted stages**.

---

## Key Features

- **10-Stage Campaign (`Stage1_MountainStream` → `Stage10_MegaDamFinale`)**:
  - Data-driven `StageConfigSO` progression introducing multi-gate splits, sweet-spot balancing, flood damage & repair, Reservoir Store/Hold/Release management, Night Shift fast-forward locks, and physics Debris Log hazards.
- **Interactive River DAG & Realistic Custom URP Water**:
  - Real-time flow propagation across all upstream, wheel, and downstream rejoin channels (`RiverGraphManager` & `RiverBranchVisual`) — closing a gate smoothly drains the entire downstream branch down to the sandy-pebble riverbed.
  - Custom HLSL URP shaders:
    - `DamKeeper/RealisticRiverWater` — 4-octave world-space wavelet heightfield, physical Schlick Fresnel sky reflections, underwater sun caustics, crisp specular sparkles, and lacy shoreline/rapids foam.
    - `DamKeeper/TriplanarPBR` — world-space triplanar albedo & normal mapping, slope grass/snow blending, and ground contact AO for all 50 CC0 Kenney 3D models.
    - `DamKeeper/GradientSky` — dynamic alpine gradient sky synced with `WeatherAtmosphereController` (Calm, Rain Surge, Drought, Great Flood, Night Shift).
- **Meta Upgrade Shop & 3-Tier Visible Wheel Evolution**:
  - 4 persistent `UpgradeDataSO` upgrades (`Turbine Power`, `Dam Reinforcement`, `Reservoir Capacity`, `Night Shift Tech`) with visible 3D evolution (**Wooden Watermill → Brass Dam Turbine → Glowing Hydro Power Station**).
- **Complete Mobile UI & Core Systems**:
  - 12-screen `1080×1920` TextMeshPro UI (`Splash`, `Main Menu` with `Exit`, scrollable `Level Select`, `Gameplay HUD`, `Pause`, `Win/Lose Result`, `Shop`, `Settings`, `Daily Challenge`, `Mock Rewarded Ad`, `Offline Earnings`, `Credits`).
  - **Cinemachine 2.10.7** virtual camera + impulse screen shake, **3-state AnimatorController**, **`ObjectPool<T>`** for coins/popups/debris logs, **AudioMixer** + procedural BGM & 10 SFX, **JSON SaveSystem**, and **Open-Meteo REST Daily Challenge** with deterministic offline fallback.
  - **Portrait Window Support**: Automatically launches Windows builds in a crisp `9:16` portrait window (`PortraitWindowEnforcer`).

---

## Screenshots

| Stage 1 — Mountain Stream | Stage 10 — Hydro Finale |
| :---: | :---: |
| ![Stage 1](Assets/Docs/StorePage/shot_1_stage1.png) | ![Stage 10](Assets/Docs/StorePage/shot_4_hydro_finale.png) |

---

## Project Structure

```text
Assets/
├── Animations/        # WheelSlotAnimator.controller (3-state FSM)
├── Audio/             # DamKeeperMixer.mixer (Master, Music, SFX)
├── Data/              # ScriptableObjects (Economy, 10 Stages, 6 Wheels, 4 Meta Upgrades)
├── Docs/              # Final GDD (.docx), Technical Report (.docx), Store Page mock & screenshots
├── Editor/            # Scene builder, PBR texture factory, Kenney integrator, 15-check verifier
├── Materials/         # URP & custom shader materials
├── Models/Kenney/     # 50 CC0 Kenney Nature Kit 2.1 & Fantasy Town Kit .fbx models
├── Scenes/            # DamKeeper.unity
├── Scripts/
│   ├── Core/          # ObjectPool<T>, NumberFormatter, PortraitWindowEnforcer
│   ├── Data/          # StageConfigSO, WheelConfigSO, EconomyConfigSO, UpgradeDataSO
│   ├── Systems/       # GameManager, RiverGraphManager, DamGate, WheelSlot, Reservoir, Debris, Save, Audio, REST
│   └── UI/            # GameHUDController
├── Settings/          # URP PC/Mobile assets & DamKeeperVolumeProfile (ACES + Bloom + Vignette)
├── Shaders/           # DamKeeperWater.shader, DamKeeperTriplanarPBR.shader, DamKeeperGradientSky.shader
└── Textures/          # Procedural 256x256 PBR maps & 128x128 9-sliced UI sprites
```

---

## How to Run

### Play the Standalone Windows Build
- Run `Builds/DamKeeper_Win64/DamKeeper.exe` (launches automatically in a `9:16` portrait window).

### Open in Unity Editor
1. Open the project in **Unity `6000.3.18f1`** (URP).
2. Open `Assets/Scenes/DamKeeper.unity` and press **Play** (set Game view to `1080×1920` portrait).
3. Optional Editor Tools (top menu bar):
   - **`DamKeeper → Build Greybox Scene & Data`** — rebuilds all ScriptableObjects, textures, materials, and `DamKeeper.unity`.
   - **`DamKeeper → Run Verification Suite`** — executes all 15 automated gameplay, math, physics, pooling, and save/load assertions.

---

## Credits & Licenses

- **Developer**: Haseeb Abid (Roll No. 242023) — CG223 Semester Project, Air University Islamabad.
- **3D Models**: [Kenney Nature Kit 2.1 & Fantasy Town Kit](https://kenney.nl) — **CC0 1.0 Public Domain**.
- **Online Weather Seed**: [Open-Meteo Public Weather API](https://open-meteo.com) — **CC-BY 4.0**.
- **Engine & Packages**: Unity 6000.3.18f1, URP 17.3, TextMeshPro (`LiberationSans SDF`), Input System 1.19, Cinemachine 2.10.7.
