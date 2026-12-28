# Kitay-Gorod Simulator

![Unity](https://img.shields.io/badge/Unity-000000?style=flat&logo=unity&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?style=flat&logo=csharp&logoColor=white)
![Python](https://img.shields.io/badge/Python-3776AB?style=flat&logo=python&logoColor=white)
![Flask](https://img.shields.io/badge/Flask-000000?style=flat&logo=flask&logoColor=white)
![Windows](https://img.shields.io/badge/Windows%2010%2F11-0078D6?style=flat&logo=windows&logoColor=white)
![Linux](https://img.shields.io/badge/Linux-333333?style=flat&logo=linux&logoColor=white)
![v2.1.0](https://img.shields.io/badge/v2.1.0-brightgreen?style=flat)

**Проект полностью готов.** Версия 2.1 доступна для Windows 10/11 и Linux x86_64. Unity и Python отдельно устанавливать не нужно.

**Project complete.** Ride a scooter through Moscow’s Kitay-Gorod district. Pick up a parcel at SPAR, follow the route through the side streets and reach the customer before the deadline. Deliveries pay for upgrades that carry over to the next shift.

## Linux x86_64 · v2.1.0

[Скачать для Linux / Download tar.gz](https://github.com/teri-farti/Kitay-Gorod/releases/download/v2.1.0/KitayGorod-2.1.0-Linux-x86_64.tar.gz)

В каталоге со скачанным файлом выполните команды ниже. Игра распакуется в домашнюю папку. Для запуска не нужны `sudo`, Python или отдельный сервер. Нужен графический рабочий стол Linux x86_64 с драйвером видеокарты.

```sh
tar -xzf KitayGorod-2.1.0-Linux-x86_64.tar.gz -C "$HOME"
cd "$HOME/Linux-2.1.0"
./KitayGorod.x86_64
```

Extract the archive into your home directory and run the player as a regular user. Keep the data folder and shared libraries together with the executable. Linux selects one of 128 bundled route and traffic layouts at launch. Orders remain random and both dialogue modes work offline.

## Download v2.1.0 · Windows x64

[Self-extracting EXE](https://github.com/teri-farti/Kitay-Gorod/releases/download/v2.1.0/KitayGorod-2.1.0.exe) · [7z archive](https://github.com/teri-farti/Kitay-Gorod/releases/download/v2.1.0/KitayGorod-2.1.0.7z) · [Release notes](https://github.com/teri-farti/Kitay-Gorod/releases/tag/v2.1.0)

Choose either file. Extract it to a new folder and run `Windows-2.1.0/The kitay-gorod.exe`. Keep the extracted files together. The game starts its own local Python server. You can play without installing Unity or Python.

**Как запустить** — скачайте EXE или 7z, распакуйте в новую папку и откройте `Windows-2.1.0/The kitay-gorod.exe`. При первом входе выберите язык и режим диалогов. «Да» включает оригинальные реплики с грубыми выражениями, «Нет» — школьную версию. Изменить выбор можно в главном меню или на паузе через **Esc**.

## What's new in v2.1.0

| SPAR storefront | Kitay-Gorod metro | Gorka Park |
| --- | --- | --- |
| ![SPAR windows and entrance](docs/v2.1/shop.png) | ![Metro entrance and stairs](docs/v2.1/station.png) | ![Trees, paths and benches around the courtyard](docs/v2.1/park.png) |

- **A city ready at launch.** MainStreet now stores the roads, pavements, lamps, SPAR, metro, parks, grass, shrubs, trees, benches and Ziga courtyard. All are visible in Unity before you press Play.
- **Different routes each shift.** The game selects sections of 14 saved streets, moves their end blocks and updates address plaques to match the delivery data.
- **Traffic and collisions.** Cars slow down earlier at crossings. Pedestrians react to scooter impacts and buildings limit how far they can be pushed.
- **Street details.** SPAR has transparent windows and tiled walls. The metro entrance, kerbs, junctions and lamp placement have been updated.

## Changes in v2.0.0

| Kitay-Gorod station | Gorka Park |
| --- | --- |
| ![The metro entrance and its red M](docs/v2/station.png) | ![Gorka Park with paved paths, oak benches and planted terraces](docs/v2/gorka.png) |
| ![Granite kerbs, paving and the new road markings](docs/v2/street.png) | ![Glass exit doors on the platform](docs/v2/exit.png) |

- **Navigation.** The bottom-right minimap shows the route and remaining distance to a customer. Between orders it guides you back to SPAR.
- **Metro.** Look for the red M. Press **E** at the entrance to visit the platform and see the stationary Nomernoy train. The station has marble columns, a tiled floor and brass-framed glass doors. Press **E** at the exit to return to the street.
- **Roads and camera.** Level road surfaces, fresh asphalt, lane markings and granite kerbs make the route easier to follow. The camera holds its distance during acceleration, smooths out bumps and adjusts its angle near walls.
- **Streets and parks.** Walkways have paving, benches have oak slats and iron frames, and trees and shrubs fill open ground. Repeated facade sections keep windows in proportion on long buildings. Collision shapes follow individual walls and angled corners.
- **Riding.** The rider rests both feet on the scooter deck, twists the throttle and squeezes the brake levers. The scooter has a low beam, and vehicle wheels rotate as they travel.
- **Dialogue.** Choose original or school-friendly lines on first launch. Switch in the main menu or pause menu without restarting the shift. Both packs support Russian and English.
- **Performance.** Distant buildings use simpler meshes. The game limits the drawing distance of lamps, plaques and grass, and loads nearby traffic in smaller groups.

### Controls

| Input | Action |
| --- | --- |
| W / ↑ | Accelerate |
| S / ↓ | Brake, then reverse |
| A / D or ← / → | Steer |
| Left Shift | Boost while riding |
| Space | Jump |
| Right mouse drag | Orbit the camera |
| E | Interact with a character or use the metro entrance and exit |
| Esc | Pause, change language or dialogue mode, adjust sound |
| F11 | Switch between windowed and fullscreen |

## Changes in v1.0.3

- Traffic cars keep their warm headlights without the purple spheres.
- Pedestrians alternate their steps and swing their arms in time with their speed.
- The delivery box rests on a rear rack attached to the scooter.
- The center stand folds up when you ride and lowers after you stop.

## Changes in v1.0.2

### Display and controls

- Press **F11** or use the button in the main menu or pause menu to switch between borderless fullscreen and a resizable window.
- Drag the window edges to change the aspect ratio. Menus, the HUD and dialogues scale to fit. F11 restores the previous window size when it fits the display.

### Graphics and addresses

- Enabled 4× MSAA, VSync and improved road texture filtering on Windows. Adjusted shadows, sunset lighting and distant streetlights to reduce flicker.
- Fixed overlapping buildings at dead ends and moved misplaced plaques onto their facades. Realigned the SPAR store so the pavement stays outside.
- Removed the old address boards and placeholder text from both street prefabs. The current bilingual enamel plaques remain.
- New installations start in English. Existing language preferences are preserved. Quitting from the title screen no longer overwrites an unloaded save.

### Changes in v1.0.1

- A taped cardboard package appears on the scooter rack during deliveries.
- Cars and pedestrians follow connected lanes around corners and turn around at dead ends. The pool loads moving traffic beyond the visible part of the city fog. Collision penalties use distance checks, with the imported skeleton colliders disabled.
- The base district adds 50 buildings, Ilyinsky Square, an expanded Gorka Park, a boulevard and three gardens. The wall map uses the same park geometry. Lawns and paths share edges, and neighbouring house footprints have clearance.

## Vision

The goal of this project is to explore and implement:

- Decoupled client-server architecture for single-player games (Unity + local Python backend)
- Variable delivery routes and addresses on 14 saved streets inspired by Kitay-Gorod
- Dynamic object-pooled obstacle, pedestrian, and vehicle traffic systems around the player
- Server-driven bilingual dialogue packs and live randomized dialogue lines over local HTTP
- Packaging a Python backend into a standalone executable integrated with a Unity build

This project is developed as a **pet project / portfolio project** by **tf_game**.

---

## Core Features

### Gameplay & Progression
- **Scooter Courier Movement (`PlayerController` & `HumanoidProceduralAnim`):** Responsive third-person scooter riding with smooth acceleration/braking, sprint stamina management, jumping, procedural rider leaning/animations, and a free-flight debug camera (`F`)
- **Full Shift Loop (09:00 – 01:00):** Work through a full courier day with real-time clock progression (1 in-game minute = 2 real seconds), dynamic sun/sky transitions (`AtmosphericSky`), and escalating shift tempo
- **Server-Driven NPC Hub & Economy (`DialogDatabase`):**
  - *Shift Curator / Dispatcher (`CuratorNPC`):* Assigns timed parcel deliveries to real street addresses across the district with dynamic dialogue lines fetched from the backend
  - *Bartender / Cafe Host (`BartenderNPC`):* Spend earned rubles on permanent drink buffs (`+25 Max Stamina`, `+5 Stamina Regen/sec`, `+2.5 Riding Speed`, `-20% Stamina Drain & +1.2 Speed`) or chat about the district
  - *Delivery Clients (`DeliveryPoint`):* Timed handovers at generated building entrances; late deliveries reduce payout to 40%
  - *Dual Dialogue Modes (`dialogs.py` & `dialogs_school.py`):* Backend supports switching between the gritty original dialogue pack (`?mode=orig`) and a clean school-friendly edition (`?mode=school`)
  - *End-of-Day Upgrades & Save System (`GameManager`):* Persistent progression via `PlayerPrefs` saving days, cash, completed deliveries, drink buffs, pay rate upgrades (`+75 RUB/order`), crash armor (`-15%` time penalty per level, up to Lv. 5), and audio/language settings (`Continue` / `New Game`)
- **Collision Risk:** Hitting cars or pedestrians costs shift time. Trash bins and planters block movement without a time penalty.

### World, UI & Audio
- **Authored district (`BaseDistrict`):** The existing scene roads, sidewalks and building footprints appear on the wall map alongside generated streets. The map uses the scene layout rather than invented radial shortcuts, and marks SPAR, Gorka Park, the player and deliveries.
- **Base-street deliveries and traffic:** Existing houses and new buildings have delivery anchors on the sidewalk. At least 35% of order selections prefer the base district (the remaining selections include all addresses). Base streets have one car per segment longer than 65 metres and pedestrians on both sidewalks; generated car density is reduced from 45% to 15% per spawn slot. Traffic follows actual authored road segments rather than rays from the world origin.
- **SPAR and Gorka Park:** A stylized walk-in SPAR with an open entrance, grocery shelves, lighting, a coffee counter for the bartender and a dispatch counter for the curator. Both NPCs move into the store. A landscaped Gorka Park adds paths, raised gardens, steps, benches and trees; four additional house styles fill available roadside lots without overlapping captured building bounds.
- **Reusable district prefabs:** `Assets/_Project/Resources/District` includes full building models, facade styles, SPAR, Gorka Park, a park bench, a linden tree and a raised blue-and-white enamel address plaque with a metal frame and mounting bolts. Plaques support RU/EN text on both base houses and generated street blocks.
- **Interactive 3D Wall Map (`MapTable3D`):** Architectural wall-mounted 3D district plan at the base hub displaying radial streets, miniature buildings, live player pin, and a pulsing target beacon for the active delivery
- **Dynamic Day-to-Night Atmosphere (`AtmosphericSky`):** Procedural skybox transitioning from warm morning light through sunset to deep night, paired with city fog and vehicle headlights/taillights
- **Pooled Obstacles & Traffic (`ObstaclePoolManager`):**
  - *Static:* Curbside trash bins and sidewalk bushes snapped accurately to street surfaces via raycasting
  - *Dynamic:* Continuous two-way vehicle traffic with working spotlights/taillights and 3D engine hum, plus procedurally animated pedestrians along sidewalks and hub approaches
- **Procedural Audio & Bilingual UI (RU / EN):** Built-in procedural audio synthesizer (`SoundFX` — dynamic scooter motor RPM, suspension jump, crashes, bottle clinks, shift bells, ambient night music) and a historic brass-and-brick themed UI (`UITheme`) with instant **Russian / English** localization across menus, dialogues, street signs (`StreetBlock`), and the 3D map

---

## System Architecture (Unity + Python)

The project separates visual presentation and physics from procedural world generation and dialogue data:

- **Unity 6.3 (Client):** Handles 3D rendering, atmospheric lighting, physics, procedural humanoid animations (`HumanoidProceduralAnim`), distance-based object pooling (`ObstaclePoolManager`), 3D wall map rendering (`MapTable3D`), procedural audio (`SoundFX`), save data, and bilingual UI (`UITheme`).
- **Python 3.12 + Flask 3.1 (Backend):** Acts as a local HTTP server (`app.py`, `generator.py`, `obstacles.py`, `dialogs.py`, `dialogs_school.py`) responsible for generating 14 radial street routes, real Kitay-Gorod street names and house numbers, delivery targets, spatial/trajectory data for static and moving obstacles, and bilingual NPC dialogue packs.
- **Communication & Endpoints:**
  - `GET /generate` (optional `?mode=school|orig`): Queried by `RouteLoader` at startup to receive the complete **JSON** payload containing the initial order, 14 radial routes, obstacle/traffic slots, and full NPC dialogue packs.
  - `GET /dialogs?mode=school|orig` returns the selected pack without generating new streets or changing orders.
  - `GET /dialog?mode=school|orig&npc=<curator|bartender|client>&kind=<ask|busy|greet|talk>`: Queried dynamically during NPC interactions (`DialogDatabase.FetchRandomLine`) with automatic local fallback if offline.
  - `GET /new_order`: Generates a fresh randomized delivery address from the active district layout.
- **Deployment:** For release builds, the Python backend is compiled into a single standalone executable via **PyInstaller** and runs automatically in the background upon launching the game.

---

## Project Structure

```text
├── Backend (Python / Flask)
│   ├── app.py              # Flask server & REST endpoints (/generate, /dialogs, /dialog, /new_order)
│   ├── generator.py        # 14 radial spawn vectors & real Kitay-Gorod street/house generator
│   ├── obstacles.py        # Generated street traffic lanes, pedestrian paths & static prop slots
│   ├── dialogs.py          # Original bilingual NPC dialogue & bar menu pack
│   └── dialogs_school.py   # School-friendly bilingual NPC dialogue & cafe menu pack
│
└── Client (Unity 6.3 / C#)
    ├── RouteLoader.cs              # Fetches /generate JSON, selects saved street sections & initializes managers
    ├── BaseDistrict.cs             # Captures authored roads/houses, places landmarks, registers base deliveries/traffic
    ├── GameManager.cs              # Shift clock, economy, upgrades, PlayerPrefs save/load & HUD/menus
    ├── PlayerController.cs         # Scooter movement, stamina, jumping, collisions & debug fly mode
    ├── DistrictNavigator.cs        # Minimap, directions and remaining distance
    ├── MetroStation.cs             # Street entrance, platform and Nomernoy train
    ├── ParkVegetation.cs           # Trees, shrubs and grass
    ├── ScooterControls.cs          # Headlamp, levers and glove animation
    ├── CameraFollow.cs             # Third-person orbit camera (RMB drag) with sphere-cast collision
    ├── ObstaclePoolManager.cs      # Distance-based object pooling, traffic simulation & 3D ambient audio
    ├── MapTable3D.cs               # Procedural 3D wall map with live player pin & delivery beacon
    ├── AtmosphericSky.cs           # Time-of-day procedural skybox, sun arc & city fog
    ├── HumanoidProceduralAnim.cs   # Bone-level procedural animations for rider, walkers & NPCs
    ├── StreetBlock.cs              # Dynamic RU/EN street & house number signage
    ├── CuratorNPC.cs               # Shift dispatcher interaction & order assignment
    ├── BartenderNPC.cs             # Bartender dialogue & permanent drink upgrade shop
    ├── DeliveryPoint.cs            # Client handover trigger, orientation & dialogue
    ├── DialogDatabase.cs           # HTTP dialogue fetcher (/dialog) with local pack fallback
    ├── SoundFX.cs                  # Procedural PCM audio synthesizer (SFX, motor loop & night ambient)
    └── UITheme.cs                  # Custom IMGUI brass-and-brick theme & RU/EN localization helpers
```

---

## Getting Started (Windows)

### Requirements
- Windows 10 / 11

### Development Setup
1. **Backend (Python):**
   - Navigate to the backend directory and install dependencies (`pip install flask`)
   - Select a dialogue pack in the game. The client sends `mode=school` or `mode=orig` with its dialogue requests.
   - Run the local server (`python app.py`) on `http://127.0.0.1:5000`
2. **Client (Unity):**
   - Open the project folder in **Unity Hub** using **Unity 6.3**
   - Load the main scene and press **Play** to fetch routes, dialogues and traffic from the local server

### Release build (Linux x86_64, 2.1.0)

Build MainStreet with Unity Linux Standalone Support (Mono, x86_64) to `The_kitay-gorod/Build/Release/Linux-2.1.0/KitayGorod.x86_64`. From the repository root run `python The_kitay-gorod_Python/package_linux.py`. This step is required to populate StreamingAssets with route data and preserve executable permissions in the tarball.

### Release build (Windows, 2.1.0)

The release includes a 7z archive and a self-extracting version of the same files at `The_kitay-gorod/Build/Release/KitayGorod-2.1.0.exe`. Run it to choose an extraction folder, then open `Windows-2.1.0/The kitay-gorod.exe` in that folder. The game starts the bundled Python backend automatically.

To rebuild it on Windows:

1. **Build the Python backend** in PowerShell:

   ```powershell
   Set-Location .\The_kitay-gorod_Python
   py -3.12 -m venv venv
   .\venv\Scripts\python.exe -m pip install -r requirements.txt
   .\venv\Scripts\python.exe -m pip install pyinstaller
   .\venv\Scripts\python.exe -m PyInstaller --noconfirm KitayGorodBackend.spec
   Copy-Item .\dist\KitayGorodBackend.exe ..\The_kitay-gorod\Assets\StreamingAssets\KitayGorodBackend.exe -Force
   Set-Location ..
   ```

   The Unity player starts this backend automatically. The `StreamingAssets` copy is included in the player build.

2. **Build the Unity player** with Unity `6000.3.8f1`:
   - Open `The_kitay-gorod` in Unity Hub and select **File → Build Profiles**.
   - Choose **Windows**, **Intel 64-bit**, ensure `Assets/_Project/Scenes/MainStreet.unity` is enabled, and set **Project Settings → Player → Version** to `2.1.0`.
   - In **Project Settings → Player → Icon**, use `Assets/_Project/UI/Icons/KitayGorodMetroIcon.png` for the Standalone icon.
   - Build to `The_kitay-gorod/Windows-2.1.0` (or use another folder and update `package_release.ps1` accordingly).

3. **Create the single-file release package:** install 7-Zip for Windows, then run:

   ```powershell
   .\The_kitay-gorod\package_release.ps1
   ```

   The script creates `The_kitay-gorod/Build/Release/KitayGorod-2.1.0.exe` and checks that its archive can be read. Share that `.exe`; the Python backend and Unity player are inside it.

### Editing the base district

Open `Assets/_Project/Scenes/MainStreet.unity` to play or inspect the finished district. **Tools → Kitay-Gorod → Verify saved MainStreet** checks the saved scenery, street sections and visibility references. The local server supplies route lengths, addresses, traffic and dialogue data.

For a full rebuild, open `Assets/_Project/Editor/DistrictSource.unity` alone. Run **Tools → Kitay-Gorod → Bake district** with the backend running if you changed the source geometry. After returning to Edit Mode, run **Tools → Kitay-Gorod → Rebuild MainStreet from DistrictSource**. This replaces MainStreet and its saved street data. Keep source changes in DistrictSource so they survive a rebuild.

The separate validation command loads DistrictSource in memory, checks six UI sizes, both street prefabs in both languages, the parcel, housing, parks, SPAR and map, and simulates 1,200 metres of travel for each base traffic slot. Run it with the editor closed.

```powershell
& 'C:/Program Files/Unity/Hub/Editor/6000.3.8f1/Editor/Unity.exe' -batchmode -nographics -quit -projectPath "$PWD/The_kitay-gorod" -executeMethod DistrictPrefabBuilder.Validate -logFile "$PWD/district-validation.log"
```

The new buildings, park and shop are stylized game assets. Base house numbers are gameplay addresses, not a cadastral reconstruction of Moscow.

Backend regression checks (from `The_kitay-gorod_Python`): `./venv/Scripts/python.exe -m unittest discover -s tests -v`. These check both dialogue modes, offline pack consistency, reduced car density, pedestrian retention, removal of radial shortcuts and the Unity JSON payload from `/generate`.

---

## Technology Stack

![Unity 6.3](https://img.shields.io/badge/Unity%206.3-000000?style=flat&logo=unity&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?style=flat&logo=csharp&logoColor=white)
![Python 3.12](https://img.shields.io/badge/Python%203.12-3776AB?style=flat&logo=python&logoColor=white)
![Flask 3.1](https://img.shields.io/badge/Flask%203.1-000000?style=flat&logo=flask&logoColor=white)
![JSON](https://img.shields.io/badge/JSON-292929?style=flat&logo=json&logoColor=white)
![PyInstaller](https://img.shields.io/badge/PyInstaller-3776AB?style=flat&logo=python&logoColor=white)
![Windows](https://img.shields.io/badge/Windows-0078D6?style=flat&logo=windows&logoColor=white)
![Git](https://img.shields.io/badge/Git-F05032?style=flat&logo=git&logoColor=white)
![GitHub](https://img.shields.io/badge/GitHub-181717?style=flat&logo=github&logoColor=white)

- **Game Engine:** Unity 6.3
- **Client Logic:** C#
- **Backend Language:** Python 3.12
- **Local Web Server:** Flask 3.1
- **Data Format:** JSON
- **Bundling:** PyInstaller
- **Platform:** Windows
- **Version Control:** Git + GitHub

---

## Release history

### Release 2.1.0
- [x] Save the district and all 14 delivery streets in the playable scene
- [x] Update traffic, collisions, SPAR, metro entrances and street details

### Release 2.0.0
- [x] Add route guidance and an accessible metro platform
- [x] Update parks, facade geometry, address signs and collision shapes
- [x] Animate the scooter controls and vehicle wheels
- [x] Save the player’s choice of dialogue pack independently of shift progress

### Core systems
- [x] Client-server communication architecture (Unity `UnityWebRequest` + Flask JSON API)
- [x] Procedural generation of 14 Kitay-Gorod radial routes, streets, and house addresses (`generator.py`)
- [x] Dynamic bilingual NPC dialogue API (`/dialog`) with dual dialogue packs (`dialogs.py` & `dialogs_school.py`) and offline fallback
- [x] Third-person scooter courier controller with stamina, jumping, and procedural animations (`PlayerController`, `HumanoidProceduralAnim`)
- [x] Object-pooled static obstacles and moving vehicle/pedestrian traffic (`obstacles.py` + `ObstaclePoolManager`)
- [x] Interactive 3D architectural wall map with live player tracking and delivery beacon (`MapTable3D`)
- [x] Full shift timer (09:00 – 01:00), dynamic day/night skybox, and vehicle headlights (`AtmosphericSky`)
- [x] Hub NPCs (Curator, Bartender shop, Delivery Clients), economy, upgrades, and persistent save system (`GameManager`)
- [x] Procedural sound synthesizer (`SoundFX`), pause/settings menu (`Esc`), and full Russian / English localization (`UITheme`)

### Release 1.0.2
- [x] Complete the Kitay-Gorod district, building set, and NPC/pedestrian models
- [x] Complete Python backend packaging instructions for a standalone Windows executable
- [x] Prepare the Unity Windows player release configuration

---

## Project Status

![Project Completed](https://img.shields.io/badge/Project%20Completed-Release%202.1.0-brightgreen?style=flat)

The project is fully complete as of release 2.1.0. The project includes the playable Unity client, bundled Python backend, bilingual dialogue, localization, save progression, and audio systems. Rebuild the single-file Windows release using the steps in **Getting Started**.

---

## Support my projects

If you want to support the development, here are my crypto addresses:

![EVM](https://img.shields.io/badge/EVM%20(ETH%20%7C%20USDT%20%7C%20BNB%20%7C%20MATIC)-627EEA?style=flat&logo=ethereum&logoColor=white)  
`0x7a6D3A943fb0b83aeF9adfA01899a175daecbBBF`

![Solana](https://img.shields.io/badge/Solana%20(SOL)-9945FF?style=flat&logo=solana&logoColor=white)  
`3CAUvQYbE4kKQvaVErHvxBMPCxvvRYsYt4FpvdUZsYTq`

![TON](https://img.shields.io/badge/TON-0098EA?style=flat&logo=ton&logoColor=white)  
`UQDogqc3a9oA5nD5PUSBtkTqkOVMgHwLx5zGIYFQosZ68SBQ`

![TRON](https://img.shields.io/badge/TRON%20(TRC20)-EF0027?style=flat&logo=tron&logoColor=white)  
`TM8YHpAs9HUFF6MAPvukdUxqax233nRBQZ`

![Stellar](https://img.shields.io/badge/Stellar%20(XLM)-000000?style=flat&logo=stellar&logoColor=white)  
`GAQJG6576Q6OR3HPB6JDFN4K7VF4QH5YBLM6MXKZEEWKLNO6LJ72BQAZ`

![Bitcoin](https://img.shields.io/badge/Bitcoin%20(BTC)-F7931A?style=flat&logo=bitcoin&logoColor=white)  
`bc1qvu9vu6s9snfs5n7cytf2hqhkasg9qamwcyumpq`

---

## Model credits

- The [Nashchokin House on Pokrovka](https://immersivemap.dev/ru/models/19810/10242/ulica-pokrovka-37-s1g/) and the [estate on Zabelina Street](https://immersivemap.dev/ru/models/19809/10243/ulica-zabelina-3-s2/) use adapted CC0 models from ImmersiveMap. Building outlines © OpenStreetMap contributors, ODbL.
- The other district facades use original game meshes with recessed windows, modeled cornices and railings, and separate brick, stone, and plaster surfaces.
- The SPAR prefab uses original stocked shelves and Mint's CC0 [Retail Cash Register](https://mint.gg/free-3d-models/retail-cash-register). The project-built storefront has a walkable interior and uses the [SPAR International logo](https://spar-international.com/pressroom/presskit/).
- The curator uses [Man in Blazer and Chinos](https://vinish.dev/free-3d-models/business-people), the player uses [Man with Backpack](https://vinish.dev/free-3d-models/casual-people), and the bartender uses [Waiter](https://vinish.dev/free-3d-models/workers-and-jobs). All three models are by vinish.dev, licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), and adapted for Unity with new poses and selected handheld accessories removed.

## Developer

**teri-farti — tf_game**

[![Website](https://img.shields.io/badge/Website-000000?style=flat&logo=googlechrome&logoColor=white)](https://teri-farti.github.io/tf_game_page/)
[![GitHub](https://img.shields.io/badge/GitHub-181717?style=flat&logo=github&logoColor=white)](https://github.com/teri-farti)
