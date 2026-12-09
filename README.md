# Samurai vs Demon — Sound Pass (Assignment 12)

Unity 6 (6000.6.0f1), 2D, touch controls. All sound goes through one AudioMixer.
Music and SFX volume are set with sliders in SETTINGS and are saved in `save.json`.

## 1. Sound events

| # | Event | Clip | Mixer group | Where in code |
|---|---|---|---|---|
| 1 | Jump | `jump.mp3` (pitch 0.92–1.08) | SFX | `PlayerController.TryJump` |
| 2 | Land | `land.wav` | SFX | `PlayerController.Update` (only after a real fall) |
| 3 | Player attack (sword) | `slicing-sword-strike.mp3` (pitch 0.92–1.08) | SFX | `PlayerController.Attack` |
| 4 | **Hit** on enemy / boss | `hit_1/2/3.wav` — random, never the same twice in a row, pitch 0.92–1.08 | SFX | `Enemy.TakeDamage`, `Boss.TakeDamage` |
| 5 | **Pickup** coin | `stack-of-coins.mp3` (pitch 0.92–1.08) | SFX | `Coin` |
| 5 | **Pickup** heart | `freesound_community-healpop-46004.mp3` | SFX | `Heart` |
| 6 | **Enemy wind-up** (patrol enemy, Shinobi, Charger) | `warn.mp3`, plays at the *start* of the wind-up | SFX | `Enemy.BeginTelegraph` |
| 6 | Enemy attack itself | `swing.wav` (patrol, Shinobi throw) / `dash.wav` + `thud.mp3` (Charger) | SFX | `Enemy`, `EnemyShooter`, `EnemyCharger` |
| 6 | Boss attack 1 (sword): wind-up -> hit | `warn.mp3` -> `thud.mp3` | SFX | `Boss.Cleave` |
| 6 | Boss attack 2 (fireball fan): wind-up -> shot | `warn.mp3` -> `fire.mp3` | SFX | `Boss.Fan`, `SpawnFan` |
| 6 | Boss attack 3 (fire rain): roar -> warning -> blasts | `roar.mp3` -> `warn.mp3` -> `explosion-of-a-failed-experiment.mp3` | SFX | `Boss.Rain`, `RainColumn` |
| 7 | **Death** of an enemy | `enemy_die.wav` | SFX | `Enemy.Die` |
| 8 | **UI click** (every button) | `click.mp3` | UI | `GameFlow.Click` |
| 9 | **Win** (boss defeated) | `win.mp3` | SFX | `Boss.DieRoutine` |
| 9 | Level goal done (portal opens) | `portal.mp3` | SFX | `Enemy.Die` (last enemy), `SurvivalTimer.WinGame`, `PortalTransition` |
| 10 | **Lose** (player dies) | `lose.wav` (falling A–F–D melody, 1.8 s) | SFX | `PlayerController.Die` |
| 11 | Player hurt | `hurt.mp3` | SFX | `PlayerController.TakeDamage` |
| 12 | Bomb explosion | `explosion-of-a-failed-experiment.mp3` | SFX | `Bomb` |
| 13 | Boss roar (intro, phase 2, death) | `roar.mp3` | SFX | `Boss` |
| M1 | Music: menu | `music_menu.ogg` | Music / Tracks | `GameBootstrap` |
| M2 | Music: levels 1–3 | `music_level.ogg` | Music / Tracks | `GameBootstrap` (`LevelData.musicTrack`) |
| M3 | Music: boss | `music_boss.ogg` | Music / Tracks | `GameBootstrap` |

Every enemy attack is audible **before** it lands: the wind-up sound starts together with the wind-up (the "!" mark and red flash),
and the strike itself has its own sound.

## 2. Mixer — `Assets/Resources/Audio/GameMix.mixer`

```
Master
 |- Music
 |   `- Tracks   (two music AudioSources; effects: Attenuation + Lowpass Simple)
 |- SFX
 `- UI           (follows only Master: buttons stay audible even if SFX is turned down)
```

* **Exposed parameters:** `MasterVol`, `MusicVol`, `SFXVol`.
* **Snapshots:**

| Snapshot | Tracks volume | Lowpass Simple, Cutoff freq |
|---|---|---|
| `Normal` (start snapshot) | −10 dB | 22000 Hz (filter fully open) |
| `Paused` | −16 dB | 800 Hz (muffled) |

  Pause = `Time.timeScale = 0` + `GameAudio.SetPaused(true)` -> `Paused.TransitionTo(0.3)`; resume goes back to `Normal`.
  Mixer `Update Mode = Unscaled Time`, so the transition runs while the game is paused.
  The cutoff in `Normal` is set explicitly: Lowpass Simple defaults to 5000 Hz and the music would always sound muffled.
* **Default mix:** Master 0 dB, Music slider 80 % (−1.9 dB) on top of Tracks −10 dB, SFX slider 100 % (0 dB):
  the music sits about 12 dB under the effects.
* **Every AudioSource is routed:** `GameAudio` sources (SFX, UI, pool of 4 for pitch variation) and the two `MusicManager`
  sources (Tracks) are routed in code; the spare AudioSource on the Player prefab is routed to SFX in the Inspector.
  Spatial Blend = 0 (2D game), Play On Awake off.

## 3. Volume settings

* SETTINGS: three sliders **MASTER / MUSIC / SOUND** (touch-friendly: round 60 px handle, 90 px tall hit area).
* Slider range 0.0001 … 1 -> decibels with `Log10(v) × 20` (`GameAudio.ToDb`): 0.5 = −6 dB, 0.0001 = −80 dB.
  The value is sent to the mixer while the slider moves.
* Saved with the week-11 save system: `save.json` fields `masterVol`, `musicVol`, `sfxVol` (written when the finger is released,
  when the settings window is closed, and by `SaveRunner` on pause / focus loss / quit). An old save without `masterVol` still loads.
* On start, `GameAudio` applies the saved values in `Awake`, in `Start` and one frame later
  (`AudioMixer.SetFloat` can be ignored in the very first frame).

## 4. Music

* One `MusicManager` for the whole game (`DontDestroyOnLoad`, `Instance`, a duplicate destroys itself) with two looping
  AudioSources A/B. A new track starts on the free source while the other fades out: **1 s crossfade** (unscaled time, no click).
  Playing the track that is already playing does nothing, so a level reload does not restart the music.
* Tracks: menu 24.0 s, levels 35.56 s, boss 12.8 s; the first sound starts at 0 ms.
* Converted from MP3 to **OGG** (`ffmpeg`, Vorbis q5): MP3 adds ~50 ms of silence at the start, which is a gap at every loop.
  OGG length equals the decoded MP3 length to the sample (529200 / 784000 / 282240 samples).

## 5. Import settings

| | Music (`*.ogg`) | Effects (`*.mp3`, `*.wav`) |
|---|---|---|
| Force To Mono | off | **on** |
| Load Type | **Streaming** | **Decompress On Load** |
| Compression Format | Vorbis, quality 50 % | **ADPCM** |
| Preload Audio Data | off | on |

## 6. Sources and licenses

| File(s) | Source | License |
|---|---|---|
| `land.wav`, `hit_1.wav`, `hit_2.wav`, `hit_3.wav`, `enemy_die.wav`, `swing.wav`, `dash.wav`, `lose.wav`, `MusicManager.cs`, `GameAudio.cs`, `GameMix.mixer`, `music_menu.ogg`, `music_level.ogg`, `music_boss.ogg`, `jump.mp3`, `hurt.mp3`, `click.mp3`, `fire.mp3`, `thud.mp3`, `warn.mp3`, `win.mp3`, `roar.mp3`, `portal.mp3` | generated by Claude|
| `explosion-of-a-failed-experiment.mp3` | from site: https://zvukogram.com/category/zvuki-vzryivov/ |
| `slicing-sword-strike.mp3` | from site: https://zvukogram.com/category/zvuki-mecha/ |
| `stack-of-coins.mp3` | from site: https://zvukogram.com/category/zvuki-dlya-sozdaniya-igr/ |
| `freesound_community-healpop-46004.mp3` | from site https://zvukogram.com/category/zvuki-bolnitsyi/ |


## 7. Script map

```
GameBootstrap (after every scene load)
  |- GameFlow.OnSceneLoaded() -> GameAudio.SetPaused(false)          reset pause, snapshot Normal
  `- GameAudio.PlayMusic(track) -> MusicManager.Play(clip, 1 s)      crossfade on 2 sources -> group Tracks

Gameplay: PlayerController, Enemy / EnemyCharger / EnemyShooter, Boss, Coin, Heart, Bomb, PortalTransition, SurvivalTimer
  `- GameAudio.Play / PlayPitched / PlayVaried -> AudioSources in group SFX
     (game scripts never touch the mixer: one place owns sound, so the mix is changed in one file)

Buttons: UIAction, MenuScreens.MakeButton -> GameFlow.Click() -> GameAudio.PlayUI("click") -> group UI

Pause button -> GameFlow.Pause(): Time.timeScale = 0  +  GameAudio.SetPaused(true) -> snapshot Paused (0.3 s)

Settings sliders (MenuScreens)
  `- SaveSystem.SetVolumes -> SaveData (masterVol / musicVol / sfxVol) + GameAudio.ApplyVolumes()
        `- AudioMixer.SetFloat("MasterVol" | "MusicVol" | "SFXVol", Log10(v) × 20)
  on release: SaveSystem.Save() -> save.json;   on app start: SaveRunner loads save.json -> GameAudio applies it
```

## 8. Other changes in this commit
* **Camera:** orthographic size 5 -> 2.8 in Level1, Level2, Level3, LevelBoss .
  All Canvases are Screen Space Overlay, so the UI does not change. The menu scene is untouched.


# Samurai vs Demon

# Week 13 — Juice Pass (Assignment 13)

## 1. What is implemented

| Assignment item | Implementation |
|---|---|
| **Particles on 5+ events** (short bursts, fade out) | **Hit** (sparks + sword streak + impact star), **Pickup** (coin sparkle + gold stars; heart = green heal aura that follows the player), **Death** (smoke + sparks; boss = chain of explosions), **Landing dust** (+ small jump dust), **Win** (confetti + gold stars). Extra: bomb / fire-rain explosion, boss fireball (animated sprite + ember trail + impact), player hurt, enemy wind-up ring, portal opening. `Juice/Fx.cs` |
| **One Shader Graph shader that the game really uses** | `Resources/Juice/HitFlashGraph.shadergraph` — **hit flash** (sprite colour -> flash colour by `FlashAmount`). Used for enemies, boss and player (`HitFlash.cs`). If URP is not active or the graph does not compile, `SpriteHitFlash.shader` (same properties) is used automatically |
| **Post-processing, URP Volume** | `Assets/Settings/JuiceVolumeProfile`: **Bloom** (threshold 0.95, intensity 0.35, scatter 0.55, quarter-res), **Color Adjustments** (contrast +12, saturation +14), **Vignette** (intensity 0.28, smoothness 0.45). UI is Screen Space Overlay, so post-processing never touches buttons or the stick |
| **Screen shake + hit stop** | `CameraShake.cs` (trauma model, applied in `CameraFollow`) and `HitStop.cs` (~0.04-0.12 s, time always restored) — see the table below |
| **Readability first** | effects are small and short (0.15-2 s); dust sits behind the character; telegraph marks of enemy attacks stay on top; Bloom threshold is high so enemies and attacks are not washed out; shake is capped; hit stop is skipped while paused |
| **30+ FPS on the phone** | pooled particle systems (nothing is created during play), 1-26 particles per burst (confetti 70), no HDR / MSAA in the URP Asset, quarter-res Bloom, one shared flash material with `MaterialPropertyBlock`. **Settings > SHOW FPS** draws a counter at the bottom centre — take the screenshot there |
| **Before / after** | **Settings > EFFECTS: ON/OFF** switches particles, shake, hit stop, flash and post-processing in one tap (saved in `save.json`) |

### Shake and hit stop values

| Event | Shake (trauma 0-1) | Hit stop |
|---|---|---|
| Player hits an enemy | 0.12 | 0.04 s (not on the killing blow) |
| Enemy killed | 0.30 | 0.07 s |
| Boss hit | 0.20 | 0.05 s |
| Boss sword hit on the player | 0.35 | — |
| Boss dies | 0.60 + 7 x 0.25 (explosions) | 0.12 s |
| Player damaged | 0.50 | 0.07 s |
| Player dies | +0.40 | — |
| Bomb / boss fire-rain blast | 0.45 / 0.25 | — |

Hit stop sets `Time.timeScale = 0` for real (unscaled) time and **always** restores it: after the timer, on scene load, when the runner is disabled,
when effects are switched off; if the player pauses during a stop, the game stays paused.

### If `HitFlashGraph` shows errors: rebuild it by hand (5 minutes)

The `.shadergraph` file was written without the Unity editor, so open it once in Unity. The game does not depend on it (it falls back to `SpriteHitFlash.shader`),
but the assignment wants the Shader Graph to be the one in use. To rebuild: delete the file, then **Create > Shader Graph > URP > Sprite Unlit Shader Graph**
named `HitFlashGraph` in `Assets/Resources/Juice`, and in the Blackboard add:
`MainTex` (Texture2D, Reference `_MainTex`), `FlashColor` (Color, Reference `_FlashColor`), `FlashAmount` (Float, Slider 0-1, Reference `_FlashAmount`).
Nodes: **Sample Texture 2D** (MainTex) -> **Multiply** with **Vertex Color** -> **Lerp** (A = that colour, B = FlashColor, T = FlashAmount) -> **Base Color**;
the same Multiply -> **Split** -> **A** -> **Alpha**. The reference names must match exactly: `HitFlash.cs` finds the shader by `_FlashColor` and `_FlashAmount`.
The console line `HitFlash: используется шейдер Shader Graphs/HitFlashGraph` tells you which of the two shaders the game picked.

## 2. Effect assets: sources, licenses, what was improved

All effect sprites were downloaded from **itch.io**.

| File(s) in `Resources/FX` | Source | License |
|---|---|---|
| `fx_heal_sheet.png` (from `heal_loop`, 12 frames 48x48) | from site: itch.io |
| `fx_fireball_sheet.png` (from `fireball`, 6 frames 32x32) | from site: itch.io | 
| `fx_pickup_sheet.png` (from `pickup_coin`, 8 frames 32x32) | from site: itch.io |
| `fx_hit_burst.png`, `fx_hit_streak.png`, `fx_hit_spark.png``soft_glow.png`, `soft_smoke.png`, `soft_ring.png`, `fx_star.png`, `fx_pixel.png` |GemeniAI|


## 3. Joystick fix (left side sometimes ignored, jerky movement)

Causes found in `TouchStick` / physics:
1. **Zero point in the wrong place.** `ScreenPointToLocalPointInRectangle` measures from the rect's pivot, and `MoveStick` had its pivot in the bottom-left
   corner. The neutral position was the corner of the 360x360 square, not the knob: any touch inside read as "right", and to go left the finger had to be
   dragged past the left edge of the square (that is why left only worked "sometimes").
2. **Tiny touch area.** A finger that landed slightly outside the square was ignored.
3. **Physics 50 Hz vs screen 60 FPS, Rigidbody2D interpolation = None** -> the character moved in uneven steps even with perfect input.

Fix:
* `TouchStick.cs` is now a **floating stick**: the invisible touch zone is the whole left half of the screen (bottom 3/4); the neutral point is where the finger
  lands; the visible base and knob follow the finger and rest at the old place when released. Finger position is polled every frame, the dead zone has
  hysteresis (on at 0.2, off at ~0.12) with light smoothing, a lost release is detected (`TouchControl.isInProgress`) and the stick releases itself on pause.
  Public fields (`knob`, `radius`, `deadZone`) are unchanged, so the baked scenes keep working.
* `PlayerController`: `Rigidbody2D.interpolation = Interpolate` (also set in the prefab).
* `CameraFollow`: smoothing no longer depends on frame rate (`1 - exp(-k*dt)` instead of `dt*k`).

## 4. Script map (Week 13)


Gameplay scripts (PlayerController, Enemy, Boss, Coin, Heart, Bomb, SurvivalTimer, BossFireball)
  |- Fx.Hit / Kill / Pickup / Heal / Dust / Win / Explosion / FireImpact / Hurt / Warn / Portal  -> pooled ParticleSystems (Juice/Fx.cs)
  |- HitFlash.Play(spriteRenderer)  -> shared material (HitFlashGraph or SpriteHitFlash) + MaterialPropertyBlock
  |- CameraShake.Add(trauma)        -> CameraFollow.LateUpdate adds CameraShake.Offset() to the camera position
  `- HitStop.Do(seconds)            -> Time.timeScale = 0 for real time, then restored

Juice.Enabled (SaveData.juiceOn)  <- Settings > EFFECTS      every effect checks it first
Juice.Apply()  (after every scene load, from GameFlow.OnSceneLoaded)
  |- switches the scene object "JuiceVolume" (post-processing)   |- Fx.Prewarm()  |- FpsCounter.SetVisible
JuiceRunner (one hidden object) -> HitFlash.Tick, Fx.Tick (heal aura follows the player), hit stop coroutine

Touch: TouchStick (polls the finger each frame) -> TouchInput.Move -> PlayerController
Editor: JuiceSetup (menu Juice) -> Package Manager installs URP -> creates URP assets, Volume Profile, JuiceVolume + camera flags in the scenes

# Samurai Demon Gate — Assignment 14–15 "Release Sprint"

## What was added — mapped to the assignment

### Part A · Ads + privacy policy

| Requirement | Where |
|---|---|
| AdMob with Google's **test** IDs | `Assets/Scripting/Release/ReleaseConfig.cs` (test ad unit IDs), `GoogleAdsBackend.cs` |
| Rewarded ad gives a real bonus **only after the reward callback** | Pause menu → "+1 HEART (AD)" (`ReleaseUI.cs`). The heart is given inside the `RewardedAd.Show(reward => …)` callback, never on "closed" → `PlayerController.GrantBonusHearts` (+1 max heart and full heal for this level, once per level) |
| Interstitials only between levels, ≥ 3 min apart | `PortalTransition.cs` → `Ads.ShowInterstitialBetweenLevels` (also no interstitial in the first 3 min after app start) |
| Banner only in menus | `Ads.OnSceneLoaded`: shown in `MainMenu`, hidden on every level (also hidden before a level starts loading) |
| Privacy policy with a public URL | `docs/privacy-policy.html` (EN/RU/KZ, for GitHub Pages) + "PRIVACY POLICY" button in Settings (`ReleaseConfig.PrivacyPolicyUrl`) |
| Plugin installed | `Packages/manifest.json`: scoped registry OpenUPM + `com.google.ads.mobile` 11.7.0; minimum Android API 24 (set by menu 1) |
| Works without the plugin in the editor | `SimulatedAdsBackend.cs` (clearly marked SIMULATED); `Editor/AdsDefine/AdsDefineSetter.cs` switches to real AdMob when the plugin is imported |

### Part B · Signed build + performance

| Requirement | Where |
|---|---|
| Signed Android App Bundle, IL2CPP, ARM64, version code | Menu **Samurai ▸ Release** (`Assets/Editor/ReleaseBuild.cs`): 1. Apply settings · 2. Build Signed AAB (version code +1) · 3. Test APK · 4. Development APK (Profiler) |
| Keystore safe, not in a public repo | `.gitignore` ignores `*.keystore`, `*.jks`, `keystore.properties`; passwords come from `keystore.properties` (see `keystore.properties.example`); readiness check warns if the keystore is inside the project |
| ObjectPool for bullets / particles / enemies | `Release/Pools.cs` (`UnityEngine.Pool.ObjectPool`): boss fireballs, Shinobi shurikens, bombs, coins dropped by enemies. Particles (`Fx.cs`) already used ring pools |
| Profiler GC Alloc before/after | Settings → **POOLING ON/OFF** switch (falls back to Instantiate/Destroy) + **SHOW FPS** overlay prints FPS, GC KB/frame and pool counters |
| 30+ FPS on 2 phones | SHOW FPS overlay (existing), test APK |
| Checklist | **Samurai ▸ Release ▸ Check Release Readiness** |

### Part C · Store page + kz/ru/en

| Requirement | Where |
|---|---|
| Name ≤ 30, short description ≤ 80, full description | `StoreAssets/store-listing.md` (EN/RU/KZ, lengths counted) |
| Icon 512×512, feature graphic 1024×500 | `StoreAssets/icon-512.png`, `StoreAssets/feature-graphic-1024x500.png` — generated by `Tools/store_graphics.py` from the game's own sprites |
| 4+ screenshots of the game | **my part** — menu **Samurai ▸ Release ▸ Capture Store Screenshot** (Ctrl+Alt+S in Play Mode) or phone screenshots → `StoreAssets/screenshots/1.png…4.png` |
| Store page draft (PDF) | `StoreAssets/store-page-draft.html` → open in Chrome → Print → Save as PDF |
| Whole UI in Kazakh, Russian, English | `Release/Loc.cs` (all phrases), `LocalizedText.cs`; language buttons ҚАЗАҚША / РУССКИЙ / ENGLISH in Settings — in the main menu **and** in the game (pause ▸ SETTINGS); the HUD, boss bar and hint signs switch at once; saved in `save.json` |
| Font with ә ғ қ ң ө ұ ү һ і | Liberation Sans (TMP default + dynamic fallback) contains all of them; `Release/LocFont.cs` pre-adds every translated character to the atlas and logs an error if a letter is missing |

In-game menu: the pause button (top right) opens PAUSED → RESUME · SETTINGS · RESTART · MAIN MENU · +1 HEART (AD); Esc / Android Back closes Settings first, then the pause (`ReleaseUI.InstallPauseMenu`, `MenuScreens.ShowSettings`).

How everything connects: **`SCRIPT_MAP.md`**.

---

## New / changed files

New: `Assets/Scripting/Release/*` (Ads, AdsRunner, GoogleAdsBackend, SimulatedAdsBackend, Pools, PooledObject, Loc, LocalizedText, LocFont, ReleaseUI, ReleaseConfig), `Assets/Editor/ReleaseBuild.cs`, `Assets/Editor/AdsDefine/*`, `docs/privacy-policy.html`, `StoreAssets/*`, `Tools/store_graphics.py`, `.gitignore`, `keystore.properties.example`, `README.md`, `DECISIONS.md`, `SCRIPT_MAP.md`.

Changed: `GameBootstrap`, `GameFlow`, `MenuScreens` (settings: language, pooling, privacy), `HudController`, `WinScreen`, `PortalTransition`, `SurvivalTimer`, `LevelRunner`, `PlayerController`, `Boss`, `BossFireball`, `Bomb`, `BombSpawner`, `Coin`, `Enemy`, `Save/SaveData`, `Save/SaveSystem`, `Juice/FpsCounter`.