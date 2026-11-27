CONC Android Mobile Port

Input implementation

I used enhanced touch input so the game can track each finger separately, so the player can steer with one finger while holding gas or brake without causing any issues. The MobileInputManager handles the mobile controls and sends steering and throttle numbers to CarControl.

Fixed analog stick:
- The fixed analog stick only accepts a touch that starts inside its outer circle. The finger position is converted into a value between minus one and one which I use for steering. The position is also locked to the size of the circle so the handle cant move outside of it, input still works if your finger is outside of the circle and still touching though. The orange circle uses the same position as the touch input, so its movement matches the actual steering value.

Relative touch steering:
- Relative touch steering places the analog stick wherever the player first touches on the screen. Moving left or right from that starting point controls the steering. We then check if the touch started over a pedal or menu button and ignore it if it did. This stops us from pressing a button and steering the car at the same time.

Tilt steering:
- Tilt steering uses the phone's accelerometer. For calibration, ive just added a button that recenters the phones current angle as the middle position, so its a more manual calibration for the user, the device will zero out to whatever angle your phone is when you click recenter. Also added a small deadzone so that microscopic movements dont send us flying off the track. I also used a response curve and sensitivity value because small inputs originally caused the car to turn too sharply, making it nearly undrivable.

Performance:
- Im not sure if I was just setting up my virtual test environment wrong, but I instantly got met with some heavy performance issues when building the first apk, after a bit of tinkering and disabling things like HDR, depth textures, extra lights and lowering the render scale to 0.75, I still noticed no change in performance which was extremely confusing. So I did a bit of research and actually found out that there is a specific mobile quality profile and specific URP mobile settings for mobile games, after that it was an instant 60 fps on my virtual environment and on my own device. Although, I did test on my daughters much older tablet, and averaged a solid 30fps, although that device is archaic and nearly 8 years old, so I am not too concerned with it performing poorly on that specific device.

Integration with the original project:
- The original car control script already read horizontal and vertical values, so I just made the mobile input manager provide the same two types of values. CarControl checks if the mobile manager exists and uses its steering and throttle when touch input is active. Analog and tilt steering are applied directly because they already provide super smooth values, and the original steering smoothing is still used for keyboard input.

- RaceManager is the main source for laps, checkpoints, timing and respawning. The mobile respawn button just calls the existing respawn function, while restart reloads the current scene. The HUD reads the same race manager values that the original text display used, but sends them to my new text and image slots instead.

- For the menus, I added new buttons to the canvas and connected them to public functions in the menu and game managers. Input mode and control changes are saved using player prefs, so the menu and gameplay scenes can both read the same thing.

- Implemented a safe area script which reads the usable part of the phone screen and turns it into canvas anchors. It also adds a small amount of extra spacing around the edges to compensate for any wide phone edges. This keeps buttons and text away from notches and rounded corners which I specifically have on my phone (its a pretty extreme example with a massive top notch as well, so its the perfect device to use as a bottom line). It only updates when the screen size or safe area changes instead of doing the same calculation every frame.

- The canvas scales based on orientation. The level select list is also scaled to 90 percent in portrait so it stays on screen. Landscape uses the normal full scale because the layout already fits properly and looked quite nice off the bat.

- The touch controls are anchored to the bottom corners. The player can swap which side the steering and pedals use through the settings. The analog stick keeps its pivot in the centre so the circle and touch position line up properly.

- The pause menu stops time and pauses the in game audio. Restart reloads the current level, and back to menu loads the menu scene. The steering mode and control sides can also be changed from pause so the player does not need to leave the race.