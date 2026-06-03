import numpy as np
import sympy as sp
from sympy.physics.mechanics import LagrangesMethod, dynamicsymbols

def lorenz_system(t, state, sigma, rho, beta):

    x, y, z = state

    dxdt = sigma * (y - x)
    dydt = x * (rho - z) - y
    dzdt = x * y - beta * z

    return [dxdt, dydt, dzdt]


time = sp.symbols('t')
m, l, g = sp.symbols('m l g')
theta1, theta2 = sp.symbols('theta1 theta2', cls=sp.Function)
theta1 = theta1(time)
theta2 = theta2(time)

# Velocity
omega1 = sp.diff(theta1, time)
omega2 = sp.diff(theta2, time)

# Center of mass for the uniform rods
x1 = (l / 2) * sp.sin(theta1)
y1 = -(l / 2) * sp.cos(theta1)
x2 = l * sp.sin(theta1) + (l / 2) * sp.sin(theta2)
y2 = -l * sp.cos(theta1) - (l / 2) * sp.cos(theta2)

# Kinetic energy
I = (1/12) * m * l**2  # Moment of inertia for a uniform rod about its center
T = (1/2) * m * (sp.diff(x1, time)**2 + sp.diff(y1, time)**2) + (1/2) * I * omega1**2 + (1/2) * m * (sp.diff(x2, time)**2 + sp.diff(y2, time)**2) + (1/2) * I * omega2**2
V = m * g * y1 + m * g * y2

# Lagrangian
L = T - V

from sympy.physics.vector import dynamicsymbols
from sympy.physics.mechanics import LagrangesMethod

LM = LagrangesMethod(L, [theta1, theta2])
equations_of_motion = LM.form_lagranges_equations()

# Solve for the highest order derivatives
q_ddot = [sp.diff(theta1, (time, 2)), sp.diff(theta2, (time, 2))]
M = equations_of_motion.jacobian(q_ddot)
F = -equations_of_motion.subs({q_ddot[0]: 0, q_ddot[1]: 0})

accelerations_vector = M.LUsolve(F)

# Create symbol for speed
w1, w2, a1, a2 = sp.symbols('omega1 omega2 alpha1 alpha2')
alpha1_expr = accelerations_vector[0].subs({omega1: w1, omega2: w2})
alpha2_expr = accelerations_vector[1].subs({omega1: w1, omega2: w2})

# "Lambdify" turns SymPy math into blistering fast NumPy functions
_get_alpha1 = sp.lambdify((theta1, theta2, w1, w2, m, l, g), alpha1_expr, 'numpy')
_get_alpha2 = sp.lambdify((theta1, theta2, w1, w2, m, l, g), alpha2_expr, 'numpy')

def double_dynamic_pendulum(t, state, m_val, l_val, g_val):

   t1, t2, dt1dt, dt2dt = state

    # Dynamics
   dw1dt = _get_alpha1(t1, t2, dt1dt, dt2dt, m_val, l_val, g_val)
   dw2dt = _get_alpha2(t1, t2, dt1dt, dt2dt, m_val, l_val, g_val)
   
   return [dt1dt, dt2dt, dw1dt, dw2dt]

def n_body_orbits(t, state, G, masses):

    n = len(masses)
    mass = np.array(masses)

    positions = state[:3*n].reshape((n, 3))
    velocities = state[3*n:].reshape((n, 3))

    dpos_dt = velocities

    accelerations = np.zeros((n, 3))
    
    for i in range(n):
        disp = positions - positions[i]
        dist_sq = np.sum(disp**2, axis=1)
        dist_sq[i] = np.inf
        dist_cubed = np.sqrt(dist_sq)**3
        pull = G * masses[:, np.newaxis] * disp / dist_cubed[:, np.newaxis]
        accelerations[i] = np.sum(pull, axis=0)

    dvel_dt = accelerations

    return np.concatenate([dpos_dt.flatten(), dvel_dt.flatten()])