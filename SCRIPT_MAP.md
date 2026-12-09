# Script map — Samurai Demon Gate (Assignment 14–15)

How ads, saves, languages and pooling connect. Use this for the "script map" part of the video —
but explain it in your own words and be ready to open any of these files at the defense.

```mermaid
flowchart LR
    subgraph Boot["Start of the game / every scene"]
        GB[GameBootstrap<br/>OnSceneLoaded]
    end

    subgraph Save["Saves"]
        SS[SaveSystem<br/>save.json]
        SD[SaveData<br/>progress · volume · language · poolingOn]
        SR[SaveRunner<br/>save on pause / quit]
    end

    subgraph AdsBox["Part A — Ads"]
        ADS[Ads<br/>rules: banner in menu,<br/>interstitial ≥ 3 min, rewarded]
        GAB[GoogleAdsBackend<br/>AdMob TEST IDs]
        SIM[SimulatedAdsBackend<br/>editor without plugin]
        CFG[ReleaseConfig<br/>test IDs · privacy URL]
        RUI[ReleaseUI<br/>pause: +1 HEART AD<br/>privacy button]
    end

    subgraph PoolBox["Part B — Pooling"]
        POOL[Pools<br/>UnityEngine.Pool.ObjectPool]
        BF[BossFireball<br/>fireballs · shurikens]
        BOMB[Bomb / BombSpawner]
        COIN[Coin / Enemy drops]
        FPS[FpsCounter<br/>FPS · GC KB/frame · pool stats]
    end

    subgraph LocBox["Part C — Languages"]
        LOC[Loc<br/>kk / ru / en phrases]
        LT[LocalizedText<br/>remembers key]
        LF[LocFont<br/>Kazakh letters check]
    end

    GB --> ADS
    GB --> POOL
    GB --> LOC
    GB --> RUI
    GB --> LF

    ADS --> GAB
    ADS --> SIM
    GAB --> CFG
    PT[PortalTransition] -->|level finished| ADS
    RUI -->|ShowRewarded| ADS
    ADS -->|reward callback ONLY| PC[PlayerController<br/>GrantBonusHearts]
    MS[MenuScreens<br/>Settings] -->|PRIVACY POLICY| RUI

    MS -->|language buttons| LOC
    LOC --> LT
    LOC --> SS
    MS -->|POOLING ON/OFF| POOL
    POOL --> SS

    BF --> POOL
    BOMB --> POOL
    COIN --> POOL
    FPS --> POOL

    SS --> SD
    SR --> SS
    LR[LevelRunner] -->|level complete| SS
```

## The four flows in one sentence each

1. **Ads.** `GameBootstrap` tells `Ads` which scene is loaded → banner only in `MainMenu`; `PortalTransition` asks `Ads.ShowInterstitialBetweenLevels` (shown only if 3+ minutes passed, then the next level loads in the "closed" callback); the pause button in `ReleaseUI` calls `Ads.ShowRewarded`, and the +1 heart is given **only** inside the SDK's user-earned-reward callback → `PlayerController.GrantBonusHearts`.
2. **Saves.** `SaveSystem` keeps one `SaveData` in memory and writes `save.json` atomically (tmp file + replace); `LevelRunner.CompleteCurrent` saves records and unlocks, `SaveRunner` saves when the app goes to background. Language and the pooling switch live in the same file.
3. **Languages.** Every UI phrase has an English key in `Loc`; after a scene is built `Loc.ApplyAll` translates every TextMeshPro text it recognises (also texts baked into scenes) and adds `LocalizedText` with the key; the language buttons in Settings call `Loc.Set` → save + re-translate. `LocFont` checks that Liberation Sans can draw ә ғ қ ң ө ұ ү һ і.
4. **Pooling.** `Pools.Spawn` takes a sleeping object from an `ObjectPool` (or builds one under an inactive holder), places it and activates it — `OnEnable` resets it (`Bomb`, `BossFireball.Spawn`); `Pools.Despawn` puts it back instead of `Destroy`. With POOLING OFF the same calls fall back to `Instantiate/Destroy`, so the Profiler shows the GC Alloc difference on the same build; `FpsCounter` prints GC KB/frame and created/reused counts.

## Editor side (Part B build)

`Samurai ▸ Release` menu → `ReleaseBuild`: applies IL2CPP + ARM64 + package name, reads the keystore from `keystore.properties` (ignored by git), bumps the version code and builds the signed AAB / test APK / development APK for the Profiler. `AdsDefineSetter` (own editor assembly) turns the `GOOGLE_MOBILE_ADS` define on when the AdMob plugin is imported.
