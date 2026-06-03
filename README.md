# 🌀 Interactive Chaos & Dynamical Systems Lab

An interactive desktop suite built to model, simulate, and visually explore complex mathematical systems that are impossible to solve analytically. The project demonstrates a split-runtime architecture, leveraging **Python** for high-precision scientific computing and **Unity (C#)** for real-time 3D vector rendering and interactive UI controls.

---

## 🚀 System Architecture

This project splits concerns across two completely independent runtimes to optimize for both computation speed and rendering fluidity:

1. **The Backend (Python):** Handles numerical heavy lifting. Because chaotic systems cannot be solved with simple algebraic equations, the backend steps through time using **SciPy's** adaptive-step ODE solvers (`scipy.integrate.solve_ivp`) and **NumPy** matrices to compute high-precision physical trajectories instantly.
2. **The Frontend & Controller (C# / Unity):** Renders smooth, real-time 3D vector graphics representing the physical system. Users adjust simulation constants (gravity, mass, friction, or initial positions) via UI sliders. Unity packages these parameters, dispatches an IPC request to the Python server, parses the incoming coordinate arrays, and animates the systems.

---

## 🛠️ Supported Simulations

* **Lorenz Attractor:** Exploring atmospheric chaos, sensitive dependence on initial conditions (The Butterfly Effect), and fractal dimensions.
* **Double Pendulum:** Visualizing chaotic mechanical systems using Lagrangian mechanics equations generated dynamically via **SymPy**.
* **N-Body Orbit Simulations:** Simulating gravitational interactions between multiple celestial bodies moving through space.

---

## 📦 Tech Stack

* **Frontend Engine:** Unity 2022+ / C# Scripting
* **Scientific Computing Backend:** Python 3.10+
* **Core Math Libraries:** NumPy, SciPy (Numerical Integration), SymPy (Symbolic Math)
* **API / IPC Layer:** FastAPI / Uvicorn (HTTP REST Endpoints)

---

## 🏃‍♂️ Getting Started & Running Locally

Follow these steps to set up and run both the frontend and backend on your local machine.

### 1. Clone the Repository
```bash
git clone [https://github.com/YOUR_USERNAME/YOUR_REPOSITORY_NAME.git](https://github.com/YOUR_USERNAME/YOUR_REPOSITORY_NAME.git)
cd YOUR_REPOSITORY_NAME