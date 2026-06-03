import numpy as np
from scipy.integrate import solve_ivp
# Import your functions
from physics_models import lorenz_system, double_dynamic_pendulum, n_body_orbits

def test_lorenz():
    print("--- Testing Lorenz System ---")
    initial_state = [1.0, 1.0, 1.0]
    time_span = (0, 10)
    t_eval = np.linspace(0, 10, 100) # Sample 100 points
    sigma, rho, beta = 10.0, 28.0, 8.0/3.0
    
    sol = solve_ivp(lorenz_system, time_span, initial_state, args=(sigma, rho, beta), t_eval=t_eval)
    
    print(f"Solver Success: {sol.success}")
    print(f"Shape of coordinates: {sol.y.shape} (Expected: 3, 100)")
    print(f"Final coordinates (last sample): {sol.y[:, -1]}\n")

def test_double_pendulum():
    print("--- Testing Double Pendulum (Lagrangian) ---")
    # Initial state: [theta1, theta2, omega1, omega2]
    initial_state = [0.1, 0.2, 0.0, 0.0] 
    time_span = (0, 5)
    t_eval = np.linspace(0, 5, 50)
    m_val, l_val, g_val = 1.0, 1.0, 9.81
    
    sol = solve_ivp(double_dynamic_pendulum, time_span, initial_state, args=(m_val, l_val, g_val), t_eval=t_eval)
    
    print(f"Solver Success: {sol.success}")
    print(f"Shape of coordinates: {sol.y.shape} (Expected: 4, 50)")
    print(f"Final angles in radians (last sample): {sol.y[:2, -1]}\n")

def test_n_body():
    print("--- Testing N-Body Orbits ---")
    # Two bodies in a 3D coordinate array [x1,y1,z1, x2,y2,z2, vx1,vy1,vz1, vx2,vy2,vz2]
    initial_state = [0.0, 0.0, 0.0,   2.0, 0.0, 0.0,   0.0, 0.0, 0.0,   0.0, 1.5, 0.0]
    masses = np.array([1000.0, 1.0])
    G = 0.01
    time_span = (0, 5)
    t_eval = np.linspace(0, 5, 50)
    
    sol = solve_ivp(n_body_orbits, time_span, initial_state, args=(G, masses), t_eval=t_eval)
    
    print(f"Solver Success: {sol.success}")
    print(f"Shape of coordinates: {sol.y.shape} (Expected: 12, 50)")
    print(f"Final position of Body 2 (last sample): {sol.y[3:6, -1]}\n")

if __name__ == "__main__":
    test_lorenz()
    test_double_pendulum()
    test_n_body()