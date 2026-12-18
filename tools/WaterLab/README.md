# Last Light water lab

Open `index.html` directly in a browser. Use Golden Hour and Moonlight to compare the
same scene. The default **Potato** preset caps internal resolution at 736 pixels wide and
targets 30 draws per second; **Detail** caps width at 1120 and targets 60. These are draw
limits, not FPS claims. Pause freezes ripples. The static fallback doesn't require WebGL.

One fullscreen triangle uses analytic sky, waves and reflections, with zero texture
downloads or render-target passes. The game port should use the same low-frequency
water layers while leaving native camera, depth, geometry and physics alone. First measure
with stock water and then with the mod water on the same hardware and sail route. Keep
contact and wave readability ahead of reflection quality when cutting GPU cost.

This is independently drawn procedural art. It does not ship the official game's assets,
replace DREDGE's water or establish a ThinkPad performance number. No network requests,
saved credentials or player motion are used by the lab.

To reproduce the software proof from the repo root, with Mesa EGL/GLES, Pillow
and DejaVu fonts installed: `python3 tools/WaterLab/render_probe.py /tmp/last-light.png`.
The probe compiles the actual fragment source and asserts four distinct nonblank
frames across time, lighting and quality. It renders two of them side by side.
