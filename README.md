Build Pipeline Unity Package
===

## Description
This package contains a build window and per-store build configs for Android, iOS and web. Keys, keystores and game values stay in your project, never in this package.

## How to use
1. Add this package. It creates `BuildTypesConfig` in `Assets/Settings/BuildPipeline`. When `BuildTypesConfig` has no build types yet, it also creates one config per store and adds them to it: `InGame`, `CafeBazaarApk`, `CafeBazaarAAB`, `CafeBazaarDevelop`, `MyKetApk`, `MyKetDevelop`, `GooglePlayApk`, `GooglePlayAAB`, `GooglePlayDevelop`, `ZarinPalApk`, `ZarinPalDevelop`, `AppStore`, `AppStoreDevelop`, `BaleWeb`, `BaleDevelop`.
2. Fill your game's values in each config: project, company, product and package name, and, when the game needs them, manifest, market files, Firebase, keystore and Google Play Games. Store values are already set: build type, apk/aab/Xcode, Develop flag, store defines (`CAFE_BAZAAR`, `MY_KET`, `GOOGLE_PLAY`, `ZARIN_PAL`, `IN_GAME`, `APP_STORE`, plus `DEVELOP`), SDK, IL2CPP, ARMv7 + ARM64, iOS 12, and the bundle signer for Cafe Bazaar AAB. Scenes come from the enabled scenes in Build Settings when a config is created.
3. Open `OneUp/Build/Build Setting` and build.

`OneUp/Build/Create Store Build Configs` adds any store config that is missing, and its row in `BuildTypesConfig`. Configs and rows you already have are never changed. `Create Android Build Config` and `Create iOS Build Config` make an empty config for anything else.

## Files for one build
`Assets/Settings/BuildPipeline/Market~` is created empty by the package. Put there the files that differ per store build, such as the store `AndroidManifest.xml`. The `~` at the end makes Unity ignore the folder, so nothing in it ships by itself or compiles into the game; a build config copies a file into the project only for that build, and the project is restored afterwards. A global Git ignore rule such as `*~` would also skip this folder, so the package writes `Assets/Settings/BuildPipeline/.gitignore` (with `!/Market~/` and `!/Market~/**`) when it is missing; commit that file and the folder is tracked on every computer without touching your root `.gitignore`.

A file only enters a build when a build config attaches it: `manifestPath`, `resPath`, `marketFilesPath`, or a row in `replaceExtraFile` or `replaceExtraDirectory` with where it comes from and where it goes. A missing file stops the build before it starts.

Files that come from another package, such as the `Stores~` folder of `noname-oneup-marketplace` (store jars and manifests Unity must not import), are written as `Packages/<package name>/...`. The build pipeline resolves that to the folder where the package is installed on the computer. Never store a `Library/PackageCache/<name>@<hash>` path: for a tarball package the hash differs on every computer, so the build breaks anywhere else.

## Bundle signer
Turn on `bundleSignerState` to create the signature file for Cafe Bazaar AAB builds. When the package is imported, every config with `bundleSignerState` on and an empty `bundleSignerJarFile` (or an old `Library/PackageCache/...` path) gets `Packages/noname-oneup-build-pipeline/Tools~/BundleSigner/bundlesigner-0.1.13.jar`, the jar in the package, written in the portable `Packages/...` form that works on every computer. Any other path you set is kept.

## Build from the Terminal
On import the package copies `Tools~/CommandLine/build.sh` to `Tools/Build/build.sh` in the project (never over an existing file; `OneUp/Build/Copy Command Line Build Script` does it by hand). Close this project in Unity (other projects can stay open), then run from the project folder:

```
./Tools/Build/build.sh [BuildType] [ExportTaker]
```

Defaults: `Dev_MyKet`, `CLI`. The script uses the Unity version of `ProjectSettings/ProjectVersion.txt` (installed by Unity Hub) and reads the build type's config in `BuildTypesConfig`: the config's build target (Android, iOS or web) is the target of the build, and the keystore and key alias passwords are asked, hidden, only when the config has a custom keystore. The passwords are passed to Unity through environment variables and never saved. Unity runs in batch mode with `CommandLineBuild.Build`, which builds like the Build window (current version, build number + 1, no profiling, no personal Addressables). The build stays in `Build/`; the Unity log is `Build/unity-build.log`. The script stops only when this project is open in Unity (a process holds its `Temp/UnityLockfile`). `ONEUP_BUILD_DRY_RUN=1` prints the config, target, password need, Unity path and whether the project is open, without building.

## Optional packages
| Package | What it adds | Without it |
|---|---|---|
| `com.unity.addressables` | `OneUp/Build/Addressable Build Setting`, and Addressable profiles in builds | A config with `addressableUpdateBuildState` on stops with an error |
| `com.google.play.games` | Sets up Google Play Games for configs with `hasGooglePlayGames` on | Those configs stop with an error |

Install Google Play Games with `OneUp/Build/Install Google Play Games`. Its version is in `BuildTypesConfig`.

## Options in BuildTypesConfig
- `cleanBeeCache`: deletes `Library/Bee` before each build. Turn it off for faster builds.
- `restoreFilesAfterBuild`: puts back the files, folders and Player Settings a build changes. The version and build number stay.
- `restorePaths`: extra paths to restore, such as files an SDK rewrites during a build.

## 1.3.1 Unity 6000.7 compatibility

`iOSBuildType` and `EditorUserBuildSettings.iOSBuildConfigType` are errors on Unity 6000.7. The iOS config uses `XcodeBuildConfig` and `EditorUserBuildSettings.iOSXcodeBuildConfig`, which also exist on older versions, so one package version works on both. Debug and Release keep their serialized values.

## 1.4.0 Web builds for Bale

New build types `Web_Bale` and `Dev_Bale` with a `WebBuildConfig`: page template, compression, decompression fallback, texture format, code stripping and size optimization. The player settings they change are put back after the build. They use the web page of [noname-oneup-bale](https://github.com/sajadimn/noname-oneup-bale) and the `BALE` define; a project that already has build configs gets them with `OneUp/Build/Create Store Build Configs`. The build is a folder in `Build/`, and its number follows the Android build number without changing it.

`decompressionFallback` is on, so the build runs on any web hosting. When your host sends `Content-Encoding: br` for the `.br` files, turn it off: the game then starts faster.

## 1.5.0 Smaller web builds and a start scene

Before a web build, every texture in `Assets` that has no web settings of its own gets them: at most `maxTextureSize` (1024), compressed (ASTC 6x6 with `textures` on ASTC). Android and iOS settings stay as they are. The web settings are saved in the texture's `.meta`, so only the first build and new textures take time. A texture you set up for the web yourself is never changed; readable textures, HDR files, `Editor` folders and `Assets/Plugins` are left alone. Turn off `shrinkTextures` to skip this.

`startScene` is opened first in web builds when the file exists, without adding it to other builds. It fits the web start scene of [noname-oneup-localization](https://github.com/sajadimn/noname-oneup-localization) 1.1.0.

## 1.6.0 Web builds: check, clean and upload

**Check.** The web build config has a **Check** button, and every web build runs the same check first. It stops on what can't work (no scenes, a scene that does not exist) and warns about the rest: a missing web start scene, and game code that does not work on the web (`Task.Delay`, `Task.Run`, threads, `WaitForCompletion`). Only code that really goes into the web build is read, so code inside `#if !UNITY_WEBGL` is not reported. Another package or your own editor script adds checks with `BuildChecks.Add(config => problems)`.

**Private files.** Files in `removeFromBuild` (Firebase and Unity service settings, keystores, certificates) are deleted from the finished web build, never from the project. A game that starts Unity Gaming Services on the web needs `UnityServicesProjectConfiguration.json`: take it out of the list.

**Never an old build.** Every file the page loads gets the build's own mark, so a browser that kept the last build loads the new one. `StreamingAssets` gets the mark in its folder name; the page passes it to Unity, so `Application.streamingAssetsPath` stays right. A page of your own gets this when it has `streamingAssetsUrl: "StreamingAssets"`.

**Upload.** Enter `uploadTo` and `webAddress` in the config, then press **Build And Upload** or **Upload The Last Build**, or with the project closed:

```
./Tools/Build/upload.sh [BuildType] [ExportTaker]
```

| `uploadTo` | How |
|---|---|
| a git repository, such as `https://github.com/me/my-page.git` (GitHub Pages) | Commits and pushes the build. Use an empty repository only for this: one that holds something else is refused. Every upload stays in its history, so start a new repository when it gets big |
| `user@host:/folder`, or a folder on this computer | `rsync` over SSH (macOS and Linux). The page is sent last, so players never get half a build. Older builds stay on the host until you delete them |

It uses the git or SSH sign-in this computer already has, and never asks for a password. Afterwards it waits up to 5 minutes for the new page at `webAddress`, compares every file with the build, and fails when something is missing or the host forbids opening the page inside another one (`X-Frame-Options`).
