# Stationeers mod "Battery Backup Light" for BepInEx.

By default, the Wall Light Battery will function mostly like a normal wall light, except that if it is currently on and
the power cable loses power, it'll switch to draining from the battery.
I personally expected this device to function instead like an "emergency backup light" where if power is LOST the light
turns on, powered by the battery. This mod changes it so that is how it functions.

If no cable is connected, or if the power network is experiencing a brown/blackout, the light will kick on. Once a cable
with available power is returned, the light will turn off. It will still charge the battery as well.

# Instructions

It requires BepInEx to the installed with the StationeersLaunchPad plugin.
See: https://github.com/StationeersLaunchPad/StationeersLaunchPad

# NOTE

Safe to add/remove from save. Existing Wall Light Batteries should gain the new functionality when added.

Source: https://github.com/aliephante/StationeersEmergencyBatteryLight