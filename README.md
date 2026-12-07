# Kitay-Gorod Simulator

![Unity](https://img.shields.io/badge/Unity-6.3-000000?style=flat&logo=unity&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?style=flat&logo=csharp&logoColor=white)
![Python](https://img.shields.io/badge/Python-3.12-3776AB?style=flat&logo=python&logoColor=white)
![Flask](https://img.shields.io/badge/Flask-3.1-000000?style=flat&logo=flask&logoColor=white)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D6?style=flat&logo=windows&logoColor=white)
![Status](https://img.shields.io/badge/Status-MVP%20Stage-orange?style=flat)

**Kitay-Gorod Simulator** is a fast-paced 3D third-person arcade runner set in a stylized version of Moscow's historic Kitay-Gorod district, developed using **Unity 6.3** and **Python 3.12**.  
The project is focused on the Windows platform and is engineered around a hybrid client-server architecture that separates 3D rendering from procedural world generation and game economy logic.

---

## Vision

The goal of this project is to explore and implement:

- Decoupled client-server architecture for single-player games (Unity + local Python backend)
- Procedural modular street and district generation
- Dynamic obstacle and crowd spawning systems
- Real-time JSON data exchange over local HTTP
- Packaging a Python backend into a standalone executable integrated with a Unity build

This project is developed as an **engineering-focused pet project / portfolio project** by **tf_game**.

---

## Core Features

### Gameplay & Mechanics
- **Courier Movement:** Forward momentum, left/right lane dodging, jumping/rolling over low obstacles, and a cooldown-based dash ability
- **Delivery Loop:** Timed runs from point A to point B where successful deliveries grant score multipliers and bonus time
- **Dynamic Risk:** Collisions with obstacles reduce remaining time or knock the courier down; running out of time fails the order

### World & Environment
- **Stylized Kitay-Gorod Setting:** Narrow alleys, historic architecture, courtyards (dvor-kolodets), arches, summer cafe verandas, and crowded metro exits
- **Modular Level Assembly:** Levels are constructed dynamically from pre-built 3D street prefabs (straight alleys, turns, intersections, archways, metro squares)
- **Obstacles & Traffic:**
  - *Static:* Parked cars, building walls, street barriers, cafe verandas
  - *Dynamic:* Dense pedestrian crowds moving across or against the player, and active vehicle traffic at intersections

---

## System Architecture (Unity + Python)

The project separates visual presentation and physics from procedural generation logic:

- **Unity 6.3 (Client):** Handles 3D rendering, lighting, physics, courier animations, collisions, camera control, UI, and instantiation of 3D prefabs based on server coordinates.
- **Python 3.12 + Flask 3.1 (Backend):** Acts as a local HTTP server responsible for procedural block sequencing, difficulty scaling (crowd and traffic density), route calculation, and game economy.
- **Communication:** Before a run starts, Unity sends an HTTP (`GET`/`POST`) request to `localhost` with current difficulty parameters. Python generates the level layout and returns it as a **JSON** payload.
- **Deployment:** For release builds, the Python backend is compiled into a single standalone executable via **PyInstaller** and runs automatically in the background upon launching the game.

---

## Getting Started (Windows)

### Requirements
- Windows 10 / 11

### Development Setup
1. **Backend (Python):**
   - Navigate to the backend directory and install dependencies (`Flask`)
   - Run the local server (`python app.py`) on `http://127.0.0.1:5000`
2. **Client (Unity):**
   - Open the project folder in **Unity Hub** using **Unity 6.3**
   - Load the main scene and press **Play** to fetch the generated level from the local server

*(Standalone Windows build with bundled backend executable coming soon)*

---

## Technology Stack

![Unity](https://img.shields.io/badge/Unity-6.3-000000?style=flat&logo=unity&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?style=flat&logo=csharp&logoColor=white)
![Python](https://img.shields.io/badge/Python-3.12-3776AB?style=flat&logo=python&logoColor=white)
![Flask](https://img.shields.io/badge/Flask-3.1-000000?style=flat&logo=flask&logoColor=white)
![JSON](https://img.shields.io/badge/JSON-000000?style=flat&logo=json&logoColor=white)
![PyInstaller](https://img.shields.io/badge/PyInstaller-Standalone%20EXE-3776AB?style=flat&logo=python&logoColor=white)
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

### Current MVP Goals
- [x] Client-server communication architecture design
- [x] Basic 3D modular street prefabs using primitives (3–4 block types)
- [x] Basic third-person courier controller and camera setup
- [ ] Static obstacles and simple moving pedestrian prototypes
- [ ] Local Flask server generating a 10-block JSON route for initial scene assembly

### Planned Improvements
- Detailed 3D environment models and stylized Kitay-Gorod architecture
- Electric bicycle (e-bike) movement mode
- Expanded procedural generation rules and difficulty curves
- Background process management for the compiled `.exe` backend
- Sound design, UI polish, and performance optimization

---

## Project Status

![Status](https://img.shields.io/badge/Status-Active%20Development%20(MVP)-orange?style=flat)

The project is currently in early active development, focusing on core movement mechanics and the Unity-to-Python JSON pipeline.

---

## Support my projects

If you want to support the development, here are my crypto addresses:

![EVM](https://img.shields.io/badge/EVM-ETH%20%7C%20USDT%20%7C%20BNB%20%7C%20MATIC-627EEA?style=flat&logo=ethereum&logoColor=white)  
`0x7a6D3A943fb0b83aeF9adfA01899a175daecbBBF`

![Solana](https://img.shields.io/badge/Solana-SOL-9945FF?style=flat&logo=solana&logoColor=white)  
`3CAUvQYbE4kKQvaVErHvxBMPCxvvRYsYt4FpvdUZsYTq`

![TON](https://img.shields.io/badge/TON-The%20Open%20Network-0098EA?style=flat&logo=ton&logoColor=white)  
`UQDogqc3a9oA5nD5PUSBtkTqkOVMgHwLx5zGIYFQosZ68SBQ`

![TRON](https://img.shields.io/badge/TRON-TRC20-EF0027?style=flat&logo=tron&logoColor=white)  
`TM8YHpAs9HUFF6MAPvukdUxqax233nRBQZ`

![Stellar](https://img.shields.io/badge/Stellar-XLM-000000?style=flat&logo=stellar&logoColor=white)  
`GAQJG6576Q6OR3HPB6JDFN4K7VF4QH5YBLM6MXKZEEWKLNO6LJ72BQAZ`

![Bitcoin](https://img.shields.io/badge/Bitcoin-BTC-F7931A?style=flat&logo=bitcoin&logoColor=white)  
`bc1qvu9vu6s9snfs5n7cytf2hqhkasg9qamwcyumpq`

---

## Developer

**teri-farti — tf_game**

[![Website](https://img.shields.io/badge/Website-tf__game-000000?style=flat&logo=googlechrome&logoColor=white)](https://teri-farti.github.io/tf_game_page/)
[![GitHub](https://img.shields.io/badge/GitHub-teri--farti-181717?style=flat&logo=github&logoColor=white)](https://github.com/teri-farti)
