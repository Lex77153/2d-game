DECISIONS.md — AI and decision log

Game: 2D platformer (Unity 6, mobile). Assignment 10 — Three Enemy Types.
Agent used: Claude. I lead, the agent helps; 

Week 11 (9–15 Nov) — log

2026-11-10  I had problems with my enemy scripts and solved them one by one, asking Claude how to fix each step. 
Problem 1: the old Enemy.cs hit the player 0.2 s after the attack animation started (no visible wind-up) and also hurt on plain touch — unfair. Fix: states Patrol - Chase - WindUp - Strike - Recover. Wind-up windUpTime 0.5 s = red blinking + red "!" above the head + warn sound, then cooldown attackCooldown 1.3 s. Touch damage is off by default contactDamage.

2026-11-10  Problem 2: how to get three different enemies without copy-paste. Decision: Enemy became the base class (health, drops, death, vision, wind-up telegraph, "no attacks from off-screen"), and EnemyShooter / EnemyCharger only override Think() with their own state machine. Because they are still Enemy, the player's attack, the portal lock and the HUD counter work without changes. I asked Claude to create new script files only when really necessary: only 2 new scripts, the shuriken reuses BossFireball.

2026-11-10  Problem 3: the enemy "saw" me through walls because it only compared distance. Fix: CanSeePlayer() checks distance, view angle (viewAngle) and a Raycast (Physics2D.RaycastAll + IsSolid filter), so walls and the pillar block the view. My player's pivot is at the feet, so the ray and the aim go to the centre of the player's collider, not to transform.position.

2026-11-10  Shinobi (shooter): Patrol - Reload - Aim - Fire - Reload, Retreat when I come closer than keepDistance. Aim = wind-up 0.6 s with a red aim line; the line freezes for the last 0.2 s aimLockTime so I can dodge. If I hide behind the pillar the shot is cancelled.

2026-11-11 My own enemy — Charger (boar): Patrol - WindUp - Charge - Stunned / Recover. Wind-up 0.7 s: scraping the ground, red blink, "!" and a red lane that shows where it will run. It only hurts during the charge, never charges from off-screen, never runs off a cliff. Agent mistakes I fixed: the tusk on the first boar looked like a bandage on the snout; the death animation frames were cropped; a charge that ended at a cliff edge had no consequence, so now the boar skids and is stunned (shorter than after a wall hit).

2026-11-11  Bug found while thinking about Level 3: an enemy knocked into a pit would stay "alive" and the portal would never open. Added a check in Enemy.Update (below y = -12 counts as defeated). Also the hard-coded "Level1" checks in Enemy, PortalTransition, HudController were replaced by Enemy.IsEnemyLevel() so Level 3 works the same way.

2026-11-11  Level 3 added (all three types, 6 enemies). Order: Level 1 - Level 2 - Level 3 - Boss.Absolutely all assets (for Shinobi, Charger, and all other enemies) were found by me online on various asset websites.(not hand-drawn by me).

2026-11-11 DECISION and AI log was written by Claude

Week 12 (16–22 Nov) — log

2026-11-16 — Centralized data assets in Resources/Data loaded via GameData to avoid modifying scenes, featuring a fallback that creates defaults and logs a warning.
2026-11-16 — Implemented robust local saving via JsonUtility with atomic file writes and automatic sanitization (Sanitize()) triggered on app pause and focus loss.
2026-11-16 — Enabled "Live Balance" by having scripts continuously copy stats via SyncStats while moving inspector fields to [HideInInspector] with the asset as the single source of truth.
2026-11-16 — Established level progression rules where level N+1 unlocks upon beating level $N$, tracking current level score separately from total run score.
2026-11-17 — Implemented a shared EnemyStats profile for all enemy types with prefab-synced values and common base behavior.
2026-11-17 — Built a unified LevelRunner that populates scenes dynamically from LevelData, disabling gravity/colliders on collectibles and setting a permanent flag for items.
2026-11-17 — Replaced traditional sliders with simpler touch-friendly + / – volume buttons governed by GameConfig.volumeStep

2026-11-18 DECISION and AI log was written by GeminiAI

Week 12 — Sound Pass

2026-11-25 The old `GameAudio` multiplied `AudioSource.volume` by a linear slider and had no mixer (50 % linear is only −6 dB, so the slider barely changes what you hear). The agent moved all sound to an AudioMixer (Master / Music / Tracks / SFX / UI) and converted the slider with `Log10 × 20`, minimum 0.0001.
2026-11-25 Lowpass Simple defaults to 5000 Hz, so the `Normal` snapshot would have sounded muffled. I set `Normal` to 22000 Hz and `Paused` to 800 Hz and 6 dB lower, and set the mixer to Unscaled Time so the pause transition works at `timeScale = 0`.
2026-11-25 Repeated hits would sound robotic, so I used 3 hit clips (never the same twice) and pitch 0.92–1.08. `AudioSource.pitch` is shared by everything playing on that source, so varied sounds go through a pool of 4 sources. Music was converted MP3 -> OGG because MP3 adds ~50 ms of silence at the loop point.
2026-11-25 The boss fireball attack never reached me: fireballs died on any solid collider, and the ledges from LevelData sit exactly at shooting height. I changed boss fireballs to fly through ledges and disappear only at the arena floor and edges.

Week 13 — Juice Pass
2026-11-30 The left stick bug was a pivot problem: `MoveStick` has its pivot in the bottom-left corner and `ScreenPointToLocalPointInRectangle` measures from the pivot, so the "zero" was the corner of the square and going left only worked by dragging past its edge. I rewrote `TouchStick` as a floating stick (zero = where the finger lands, touch zone = left half of the screen), with a hysteresis dead zone and a check for lost touch releases.
2026-11-30 The jerky movement had a second cause: the player's Rigidbody2D had interpolation off (physics 50 Hz, screen 60 FPS). I switched it to Interpolate and made the camera smoothing frame-rate independent.
2026-11-30 Hit stop freezes `Time.timeScale`, so it must always come back: it uses real time, restores on scene load / disable / effects off, and never unpauses a paused game. Bloom starts at threshold 0.95 / intensity 0.35 so it does not wash out enemies and attacks; I will tune these on the phone, and the EFFECTS switch gives the before / after video.


# Week 14-15 Adds and PRIVACY POLICY

## Who wrote what

**All new code for this assignment was written by an AI agent (Claude, Anthropic) at my request on 2026-12-06.**
The agent wrote only code, scripts and text: C# scripts, editor build tools, the store graphics script, the privacy policy page, store texts, README and SCRIPT_MAP.
It did not open Unity, compile, build, test on a phone, record proofs or make commits — that is my part, and my own lines are below.

## Log

2026-12-06  Asked the agent (Claude) to write the code for Assignment 14-15 on my game: AdMob test ads, signed AAB + pooling, kz/ru/en + store page. It had no Unity, so I am the one who compiles, tests and fixes.
2026-12-06  I asked for a settings menu inside the game, not only in the main menu. Agent added SETTINGS to the pause window (same window as the main menu: volume, language, effects, pooling).
2026-12-06  I checked that language switching (ҚАЗАҚША / РУССКИЙ / ENGLISH) must also work mid-level. Agent made HUD, boss HP bar and hint signs re-translate at once.
2026-12-07  I found a bug on Level 2: after a few explosions bombs fell INVISIBLE and the level could not be won. Cause (agent's pooling code): bomb returned to the pool on the last smoke frame, Animator re-bound it as default sprite. Fix: restore sprite on disable, Rebind in OnEnable.
2026-12-07  Ads were only SIMULATED. I asked for real Google ads: Google Mobile Ads 11.7.0 added via Packages/manifest.json (OpenUPM), callbacks moved to MobileAdsEventExecutor, min API 24. Test banner "320x50 test ad" now shows in my menu.
2026-12-09  Privacy button showed "SET THE PRIVACY POLICY URL". I filled my name/e-mail in the policy, created a public repo and turned on GitHub Pages.
2026-12-09  Pages showed only the README, not my HTML: no index.html. I renamed main.html → index.html, fixed the 404 (Pages source / rebuild) and put the URL into ReleaseConfig.PrivacyPolicyUrl.
