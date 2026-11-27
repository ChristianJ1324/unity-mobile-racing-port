# Unity Mobile Racing Port (Android & Desktop)

A **Unity (URP)** 3D racing game ported to Android mobile with multi-touch controls, accelerometer tilt steering, responsive safe-area UI, and mobile rendering optimizations.

## Key Engineering Highlights
- **Multi-Touch Enhanced Input (`MobileInputManager`):** Tracks independent fingers so players can steer with one thumb while holding gas or brake with the other.
- **Three Selectable Steering Modes:**
  - **Fixed Analog Stick:** Clamped virtual stick anchored to a fixed screen circle.
  - **Relative Touch Steering:** Spawns the steering origin wherever the player first touches (ignoring pedals and UI buttons).
  - **Tilt Steering:** Accelerometer-based steering with manual **Recenter** calibration, deadzone filtering, and a custom response curve.
- **Notch & Orientation Safe-Area UI:** Dynamically reads `Screen.safeArea` to anchor HUD and controls away from camera notches and rounded corners, adapting layout across portrait and landscape.
- **Mobile URP Performance Optimization:** Tuned URP mobile quality profile and render scale for smooth 60 FPS on modern Android devices.
- **Pause & Settings Persistence:** Live switching of steering mode and left/right control handedness saved via `PlayerPrefs`.

For a detailed breakdown of the port architecture, see [Technical_Document_Mobile_Port.md](Technical_Document_Mobile_Port.md).
