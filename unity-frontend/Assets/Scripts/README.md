# ChaosViewer — Unity Frontend Scripts

Frontend-only Unity scripts for the Interactive Chaos Simulator.
The Python/FastAPI backend is already written; these scripts handle
everything from the canvas UI to the 3D renderers.

---

## File Map

```
Scripts/
├── API/
│   └── ChaosApiClient.cs         HTTP client + all request/response DTOs
├── UI/
│   ├── SimulationUIController.cs Master UI orchestrator (singleton)
│   ├── NBodyEntryUI.cs           Per-body data row component
│   └── ExportManager.cs          CSV + screenshot export (singleton)
└── Renderers/
    ├── LorenzRenderer.cs          Lorenz attractor LineRenderer
    ├── DoublePendulumRenderer.cs  Animated rods + chaotic tip trail
    ├── NBodyRenderer.cs           N coloured trails + moving sphere bobs
    └── GraphGridRenderer.cs       3D XZ grid + axis arrows
```

Plus `GraphCameraController.cs` (already provided by you) handles
right-click look, scroll zoom, and middle-click pan.

---

## Scene Setup

### 1. Managers GameObject

Create an empty GameObject named **Managers**.  Add these components:
- `SimulationUIController`
- `ChaosApiClient`
- `ExportManager`

Set **Base Url** in `ChaosApiClient` to `http://127.0.0.1:8000`
(or whatever host/port you run FastAPI on).

---

### 2. Canvas Hierarchy (UI)

```
Canvas (Screen Space – Overlay)
├── TopBar
│   ├── Button_Lorenz           → wire to btnLorenz
│   ├── Button_DoublePendulum   → wire to btnDoublePendulum
│   └── Button_NBody            → wire to btnNBody
├── Panel_Lorenz
│   ├── InputField_X0 / Y0 / Z0
│   └── Slider_Sigma / Rho / Beta  (+ TMP labels)
├── Panel_DoublePendulum
│   └── Slider_Theta1 / Theta2 / Mass / Length / Gravity
├── Panel_NBody
│   ├── Slider_GConstant
│   ├── ScrollView > BodyListContainer   (assign bodyListContainer)
│   ├── Button_AddBody
│   └── Button_RemoveBody
├── SharedControls
│   ├── Button_Simulate
│   ├── Button_Export
│   ├── Slider_Duration + Label
│   └── Slider_Points + Label
├── Popup_Error
│   ├── Text_ErrorMessage
│   └── Button_Dismiss
└── LoadingSpinner
```

Wire each field in the **SimulationUIController** inspector panel.

---

### 3. N-Body Body Prefab

Create a prefab with component `NBodyEntryUI` containing:
- `InputField_Mass`
- `InputField_PosX / PosY / PosZ`
- `InputField_VelX / VelY / VelZ`

Assign it to `SimulationUIController → bodyEntryPrefab`.

The **Figure-8 preset** button on each row can call
`NBodyEntryUI.ApplyFigureEightPreset(index)` for a ready-made
choreographic orbit.

---

### 4. 3D Graph Objects

Create three empty GameObjects in the scene:

| GameObject        | Component                | Notes                                  |
|-------------------|--------------------------|----------------------------------------|
| `LorenzGraph`     | `LorenzRenderer`         | Assign a `Sprites/Default` material    |
| `PendulumGraph`   | `DoublePendulumRenderer` | Add 3 child LineRenderer objects, wire rod1, rod2, trail |
| `NBodyGraph`      | `NBodyRenderer`          | Trails are spawned at runtime          |
| `GraphGrid`       | `GraphGridRenderer`      | Place at world origin                  |
| `MainCamera`      | `GraphCameraController`  | Position at (0, 2, -8) to start        |

Wire `lorenzRenderer`, `pendulumRenderer`, and `nBodyRenderer`
in the **SimulationUIController** inspector panel.

---

### 5. Required Packages

| Package                     | Why                           |
|-----------------------------|-------------------------------|
| TextMeshPro                 | TMP_Text / TMP_InputField     |
| Input System (com.unity.inputsystem) | GraphCameraController |

Enable **both** old and new Input Systems in Project Settings →
Player → Active Input Handling → **Both** (needed because
`GraphCameraController` uses the new system while uGUI uses the old one).

---

## Backend Quick-Start

```bash
cd /your/python/project
pip install fastapi uvicorn scipy sympy numpy
uvicorn main:app --reload --port 8000
```

Then hit **Play** in Unity and click **Simulate**.

---

## Export Output

Files are written to `Application.persistentDataPath`:
- `Lorenz_20260530_120000.csv`
- `Lorenz_20260530_120000.png`

On Windows this is typically:
`%APPDATA%\..\LocalLow\<CompanyName>\<ProductName>\`
