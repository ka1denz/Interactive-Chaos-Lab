from fastapi import FastAPI, HTTPException
from pydantic import BaseModel
import numpy as np
from scipy.integrate import solve_ivp
import uuid

from physics_models import lorenz_system, double_dynamic_pendulum, n_body_orbits

app = FastAPI(title="Interactive Chaos Backend")

# --- INPUT SCHEMAS ---

class LorenzRequest(BaseModel):
    initial_state: list[float]
    time_duration: float
    num_points: int
    sigma: float
    rho: float
    beta: float

class DoublePendulumRequest(BaseModel):
    initial_state: list[float]
    time_duration: float
    num_points: int
    m: float
    l: float
    g: float

class NBodyRequest(BaseModel):
    initial_state: list[float]
    masses: list[float]
    g_constant: float
    time_duration: float
    num_points: int

# --- API ROUTES ---

# Global storage for the last run simulation
current_job = {
    "simulation_type": "none",
    "payload": None
}

@app.get("/current_job")
def get_current_job():
    """Unity will continuously poll this endpoint to look for updates."""
    return current_job

@app.post("/simulate/lorenz")
def run_lorenz_simulation(req: LorenzRequest):
    time_span = (0.0, req.time_duration)
    t_eval = np.linspace(0.0, req.time_duration, req.num_points)
    
    sol = solve_ivp(lorenz_system, time_span, req.initial_state, args=(req.sigma, req.rho, req.beta), t_eval=t_eval)
    if not sol.success:
        raise HTTPException(status_code=400, detail="Lorenz simulation diverged.")
        
    # Update global job data instead of just returning it blindly
    global current_job
    current_job = {
        "simulation_type": "lorenz",
        "job_id": str(uuid.uuid4()),
        "payload": {
            "status": "success",
            "t": sol.t.tolist(),
            "coordinates": sol.y.tolist()
        }
    }
    return {"message": "Lorenz job dispatched successfully!"}

@app.post("/simulate/double_pendulum")
def run_double_pendulum_simulation(req: DoublePendulumRequest):
    time_span = (0.0, req.time_duration)
    t_eval = np.linspace(0.0, req.time_duration, req.num_points)
    
    sol = solve_ivp(double_dynamic_pendulum, time_span, req.initial_state, args=(req.m, req.l, req.g), t_eval=t_eval)
    if not sol.success:
        raise HTTPException(status_code=400, detail="Pendulum solver failed.")
        
    global current_job
    current_job = {
        "simulation_type": "double_pendulum",
        "job_id": str(uuid.uuid4()),
        "payload": {
            "status": "success",
            "t": sol.t.tolist(),
            "state_vectors": sol.y.tolist()
        }
    }
    return {"message": "Double Pendulum job dispatched successfully!"}

@app.post("/simulate/n_body")
def run_n_body_simulation(req: NBodyRequest):
    time_span = (0.0, req.time_duration)
    t_eval = np.linspace(0.0, req.time_duration, req.num_points)
    
    sol = solve_ivp(n_body_orbits, time_span, req.initial_state, args=(req.g_constant, np.array(req.masses)), t_eval=t_eval)
    if not sol.success:
        raise HTTPException(status_code=400, detail="N-body system collided.")
        
    global current_job
    current_job = {
        "simulation_type": "n_body",
        "job_id": str(uuid.uuid4()),
        "payload": {
            "status": "success",
            "t": sol.t.tolist(),
            "trajectory_vectors": sol.y.tolist()
        }
    }
    return {"message": "N-Body job dispatched successfully!"}