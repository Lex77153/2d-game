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
