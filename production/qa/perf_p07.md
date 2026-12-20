# P0.7 sandbox performance

Unity 6000.7.1f1 Editor PlayMode, batch=True, 20 real seconds, session speed 1, two supply routes, units 100 to 74.

640 × 480, AMD Ryzen 7 7435HS , NVIDIA GeForce RTX 4060 Laptop GPU, Direct3D12.

48357 unscaled frames, mean 0,41 ms (2416,7 FPS), p95 0,55 ms. Stopwatch around Advance on ticking frames, mean 0,416 ms per tick over 400 ticks. Editor and batch rendering costs may differ from the Windows player.

## Reviewer notes (2026-12-20)

- The simulation cost is the meaningful number here: about 0.42 ms per 50 ms tick with 100 units fighting and two routes, so the rules use under 1% of the frame budget.
- Batch-mode frame times do not include presenting to a window, so they say nothing about rendering at 1080p.
- The Windows player (Builds/Windows/AirWarfareRTS.exe) started windowed at 1280×720 and ran for 25 s with no errors in its log. FPS in the player is still to be measured with the in-game view; next step is a Profiler capture in the player.
