# CHANGELOG

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - 2026-10-17

### Added
- **AddressableSceneManager**: Persistent bootstrap manager handling additive Addressable scene loads and unloads.
- **Typed Scene Constants Generator**: One-click generation of C# constants (`AddressableSceneKeys`) to prevent typo bugs and enable IDE code-completion.
- **`[AddressableSceneKey]` Attribute & Drawer**: Custom inspector property drawer turning string scene keys into an automatic dropdown of registered scenes.
- **Transition Routing Matrix**: Configurable `From -> To` transition rules supporting individual style overrides (`LoadingScene`, `ScreenFader`, `DirectCut`) with `<Any>` wildcard fallback support.
- **Additive Loading Scene Integration**: Built-in loading scene handler with configurable minimum hold time to prevent screen flicker.
- **Canvas Screen Fader (`SceneFader`)**: High-performance UI overlay supporting configurable fade color, duration, and input blocking.
- **Event Bus & Async Support**: Both fire-and-forget C# static events (`AddressableSceneEvents.LoadScene`) and modern `Task<SceneInstance>` async/await API.
- **UI Trigger Helper (`SceneTransitionTrigger`)**: Zero-code scene transition triggering from UI Buttons or GameObject events.
- **Loading UI Component (`AddressableLoadingUI`)**: Progress bar slider, percentage text, and animated spinner binding for loading screens.
