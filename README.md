Star-Delta Motor Control System | S7-1500 + C# WPF HMI
 
Star-Delta starter for a 3-phase induction motor, programmed in **Siemens TIA Portal** (LAD, **S7-1500**) with a **C# WPF desktop app** for real-time control and monitoring. Tested using **S7-PLCSIM Advanced**.
 
---
 
## 📌 Overview
 
Starting a large motor directly on-line draws 5–7× its rated current. Star-Delta starting reduces this by connecting the windings in **Star** during startup, then switching to **Delta** for normal running.
 
This project has two parts:
 
1. **PLC program:** the Star-Delta logic running on the S7-1500.
2. **C# WPF app:** a mini HMI to start/stop the motor and monitor the output status live.
 
**Features:**
 
- Automatic Star → Delta changeover using an on-delay timer (TON)
- Interlocking between the Star and Delta contactors
- Start/Stop control from physical push buttons or from the WPF app
- Live status of `K_Main`, `K_Star` and `K_Delta`
- PLC connection status indicator
 
---
 
## 🛠 Tools & Technologies
 
| Item          | Details                   |
| ------------- | ------------------------- |
| PLC Software  | Siemens TIA Portal V16    |
| PLC           | S7-1500 CPU 1513-1 PN     |
| PLC Language  | Ladder Diagram (LAD)      |
| Simulation    | S7-PLCSIM Advanced        |
| Desktop App   | C# / WPF (.NET 10)        |
| Communication | S7.NET Plus over Ethernet |
| IDE           | JetBrains Rider           |
 
---
 
## 🏗 System Architecture
 
```mermaid
flowchart LR
    A["C# WPF App<br/>(Control + Monitor)"] <-->|"Ethernet<br/>S7.NET Plus"| B["S7-1500 / PLCSIM<br/>Star-Delta Logic"]
    B --> C["K_Main"]
    B --> D["K_Star"]
    B --> E["K_Delta"]
    C --> M(("Motor"))
    D --> M
    E --> M
```
 
---
 
## 🔌 I/O List
 
### Inputs
 
| Address | Tag      | Description            |
| ------- | -------- | ---------------------- |
| %I0.0   | Start_PB | Start push button (NO) |
| %I0.1   | Stop_PB  | Stop push button (NC)  |
 
### Outputs
 
| Address | Tag     | Description     |
| ------- | ------- | --------------- |
| %Q0.0   | K_Main  | Main contactor  |
| %Q0.1   | K_Star  | Star contactor  |
| %Q0.2   | K_Delta | Delta contactor |
 
### App ↔ PLC Data Block
 
| Tag          | Type | Direction | Description            |
| ------------ | ---- | --------- | ---------------------- |
| App_Start    | Bool | App → PLC | Start command          |
| App_Stop     | Bool | App → PLC | Stop command           |
| Status_Main  | Bool | PLC → App | Main contactor status  |
| Status_Star  | Bool | PLC → App | Star contactor status  |
| Status_Delta | Bool | PLC → App | Delta contactor status |
 
---
 
## ⚙️ How It Works
 
1. **Start** (physical button or app): `K_Main` and `K_Star` turn ON. The motor starts in **Star**.
2. **Timer:** a TON timer (`T_StarDelta` = 10 s) starts counting.
3. **Changeover:** when the timer finishes, `K_Star` turns OFF, then `K_Delta` turns ON. The motor runs in **Delta**.
4. **Interlock:** `K_Star` and `K_Delta` can never be ON together.
5. **Stop:** turns all outputs OFF.
 
### State Diagram
 
```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Star: Start (Button / App)
    Star --> Delta: Timer done (10 s)
    Star --> Idle: Stop
    Delta --> Idle: Stop
 
    Idle : All outputs OFF
    Star : K_Main + K_Star ON
    Delta : K_Main + K_Delta ON
```
 
---
 
## 💻 C# WPF Control & Monitoring App
 
Windows desktop application (WPF) that communicates with the PLC to **control the motor and monitor the output status in real time**.
 
**Features:**
 
- Start / Stop the motor from the app
- Live status of `K_Main`, `K_Star` and `K_Delta`
- Connection status with the PLC
 
### Communication Flow
 
```mermaid
sequenceDiagram
    participant U as User
    participant A as WPF App
    participant P as S7-1500 PLC
    participant M as Motor
 
    U->>A: Press Start
    A->>P: Write App_Start = 1
    P->>M: K_Main + K_Star ON
    P-->>A: Status_Star = 1
    Note over P: Timer 10 s
    P->>M: K_Star OFF, K_Delta ON
    P-->>A: Status_Delta = 1
    A-->>U: Show "Running in Delta"
    U->>A: Press Stop
    A->>P: Write App_Stop = 1
    P->>M: All OFF
    P-->>A: Status = 0
```

---

## 🖼 Screenshots

### Ladder Logic
![Ladder](Screenshots/ladder_main.png)

### Tag Table
![Tags](Screenshots/tag_table.png)

### C# WPF App
![App](Screenshots/wpf_app.png)

### Demo
![Demo](Screenshots/demo.gif)

---

## ▶️ How to Run
 
### 1. PLC Project
 
1. Open TIA Portal → **Project → Retrieve** and select the `.zap` file in `PLC/`.
2. Compile (**Ctrl + B**).
3. Start **S7-PLCSIM Advanced** and download the program.
4. Switch the PLC to **RUN**.
 
### 2. Required PLC Settings (S7-1500)
 
For the C# app to communicate with the PLC:
 
- **CPU Properties → Protection & Security → Connection mechanisms:** enable **"Permit access with PUT/GET communication from remote partner"**.
- **Protection:** set to **Full access (no protection)**.
- For the DBs read/written by the app: disable **"Optimized block access"** in the DB properties.
- In PLCSIM Advanced, use the **Virtual Ethernet adapter**.
 
### 3. C# App
 
1. Open the `.sln` file inside `CSharpApp/` with JetBrains Rider or Visual Studio.
2. Restore the NuGet packages.
3. Set the PLC IP address (default: `192.168.0.20`).
4. Run the app and press **Connect**.
 
---
 
## 📂 Repository Structure
 
```
├── PLC/            # TIA Portal archived project (.zap)
├── CSharpApp/      # WPF application source (.sln)
├── Screenshots/    # Ladder, tags, app screenshots, demo GIF
├── LICENSE
└── README.md
```
 
---
 
## 📄 License
 
This project is licensed under the [MIT License](LICENSE).
