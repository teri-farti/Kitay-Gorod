# Kitay-Gorod Simulator

![Unity](https://img.shields.io/badge/Unity-000000?style=flat&logo=unity&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?style=flat&logo=csharp&logoColor=white)
![Python](https://img.shields.io/badge/Python-3776AB?style=flat&logo=python&logoColor=white)
![Flask](https://img.shields.io/badge/Flask-000000?style=flat&logo=flask&logoColor=white)
![Windows](https://img.shields.io/badge/Windows%2010%2F11-0078D6?style=flat&logo=windows&logoColor=white)
![MVP](https://img.shields.io/badge/MVP%20Stage-orange?style=flat)

**Kitay-Gorod Simulator** is a fast-paced 3D third-person courier delivery game set in a stylized version of Moscow's historic Kitay-Gorod district, developed using **Unity 6.3** and **Python 3.12**.  
The project targets the Windows platform and is built around a hybrid client-server architecture that decouples 3D rendering and real-time gameplay from procedural district generation and traffic layout calculation.

---

## Vision

The goal of this project is to explore and implement:

- Decoupled client-server architecture for single-player games (Unity + local Python backend)
- Procedural radial street, address, and district generation inspired by real Kitay-Gorod streets
- Dynamic object-pooled obstacle, pedestrian, and vehicle traffic systems around the player
- Real-time JSON data exchange over local HTTP
- Packaging a Python backend into a standalone executable integrated with a Unity build

This project is developed as a **pet project / portfolio project** by **tf_game**.

---

## Core Features

### Gameplay & Progression
- **Scooter Courier Movement:** Responsive third-person scooter riding with smooth acceleration, sprint stamina management, jumping, and procedural rider leaning/animations
- **Full Shift Loop (09:00 – 01:00):** Work through a full courier day with real-time clock progression (1 in-game minute = 2 real seconds), dynamic sun/sky transitions, and escalating shift tempo
- **NPC Hub & Economy:**
  - *Shift Curator:* Assigns timed parcel deliveries to real street addresses across the district
  - *Bartender & Bar Shop:* Spend earned rubles on permanent drink buffs (max stamina, stamina regen, riding speed, reduced stamina drain)
  - *End-of-Day Upgrades & Save System:* Persistent progression saving days, cash, completed deliveries, drink buffs, pay rate upgrades, and crash armor (`Continue` / `New Game`)
- **Collision Risk:** Hitting cars, pedestrians, trash bins, or bushes costs valuable in-game shift minutes (mitigated by armor upgrades); late deliveries reduce payout

### World, UI & Audio
- **Interactive 3D Wall Map:** Architectural wall-mounted 3D district plan at the base hub displaying streets, buildings, live player pin, and a pulsing target beacon for the active delivery
- **Dynamic Day-to-Night Atmosphere:** Procedural skybox transitioning from warm morning light to sunset and deep night, paired with city fog and vehicle headlights/taillights
- **Pooled Obstacles & Traffic:**
  - *Static:* Curbside trash bins and sidewalk bushes snapped accurately to street surfaces
  - *Dynamic:* Continuous two-way vehicle traffic with working lights and 3D engine hum, plus walking pedestrians along sidewalks
- **Procedural Audio & Bilingual UI (RU / EN):** Built-in procedural audio synthesizer (scooter motor RPM, suspension jump, crashes, bar clinks, ambient night music) and a historic brass-and-brick themed UI with instant **Russian / English** localization across all menus, dialogues, street signs, and the 3D map

---

## System Architecture (Unity + Python)

The project separates visual presentation and physics from procedural world generation:

- **Unity 6.3 (Client):** Handles 3D rendering, atmospheric lighting, physics, procedural humanoid animations, distance-based object pooling (`ObstaclePoolManager`), 3D wall map rendering, procedural audio (`SoundFX`), save data, and bilingual UI.
- **Python 3.12 + Flask 3.1 (Backend):** Acts as a local HTTP server (`app.py`, `generator.py`, `obstacles.py`) responsible for generating 14 radial street routes, real Kitay-Gorod street names and house numbers, delivery targets, and spatial/trajectory data for static and moving obstacles.
- **Communication:** At startup, Unity queries `http://127.0.0.1:5000` and receives a complete **JSON** payload containing routes, address blocks, initial order data, and obstacle slots.
- **Deployment:** For release builds, the Python backend is compiled into a single standalone executable via **PyInstaller** and runs automatically in the background upon launching the game.

---

## Getting Started (Windows)

### Requirements
- Windows 10 / 11

### Development Setup
1. **Backend (Python):**
  - Navigate to the backend directory and install dependencies (`pip install flask`)
  - Run the local server (`python app.py`) on `http://127.0.0.1:5000`
2. **Client (Unity):**
  - Open the project folder in **Unity Hub** using **Unity 6.3**
  - Load the main scene and press **Play** to fetch the generated district and traffic from the local server

*(Standalone Windows build with bundled backend executable coming soon)*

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

## Roadmap

### Completed Core Systems
- [x] Client-server communication architecture (Unity `UnityWebRequest` + Flask JSON API)
- [x] Procedural generation of 14 Kitay-Gorod radial routes, streets, and house addresses
- [x] Third-person scooter courier controller with stamina, jumping, and procedural animations
- [x] Object-pooled static obstacles and moving vehicle/pedestrian traffic (`obstacles.py` + `ObstaclePoolManager`)
- [x] Interactive 3D architectural wall map with live player tracking and delivery beacon
- [x] Full shift timer (09:00 – 01:00), dynamic day/night skybox, and vehicle headlights
- [x] Hub NPCs (Curator, Bartender shop, Delivery Clients), economy, upgrades, and persistent save system
- [x] Procedural sound synthesizer, pause/settings menu (`Esc`), and full Russian / English localization

### Remaining Before Release
- [ ] Replace placeholder building blocks with final detailed 3D Kitay-Gorod house models
- [ ] Integrate final 3D character models for NPCs and pedestrians
- [ ] Bundle Python server via PyInstaller with automatic background startup in the final Windows `.exe` build

---

## Project Status

![Active Development](https://img.shields.io/badge/Active%20Development%20(MVP)-orange?style=flat)

All core gameplay mechanics, procedural backend generation, UI/UX, localization, save progression, and audio systems are complete and playable. Current work is focused on replacing prototype meshes with final 3D models for buildings and NPCs ahead of release packaging.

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

## Developer

**teri-farti — tf_game**

[![Website](https://img.shields.io/badge/Website-000000?style=flat&logo=googlechrome&logoColor=white)](https://teri-farti.github.io/tf_game_page/)
[![GitHub](https://img.shields.io/badge/GitHub-181717?style=flat&logo=github&logoColor=white)](https://github.com/teri-farti)