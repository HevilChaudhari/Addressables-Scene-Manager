# Unity Addressables Scene Management System

[![Unity 2022.3+](https://img.shields.io/badge/Unity-2022.3%2B-blue.svg)](https://unity.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![PRs Welcome](https://img.shields.io/badge/PRs-welcome-brightgreen.svg)](https://github.com/your-username/addressables-scene-manager/pulls)

A modular, robust, additive scene transition framework for **Unity** built upon the **Unity Addressables** system. Designed to deliver clean architecture, zero hard scene couplings, automated code generation, and flexible transition pipelines across multi-scene projects.

---

## 📑 Table of Contents
- [Key Features](#-key-features)
- [Architecture Overview](#-architecture-overview)
- [Requirements](#-requirements)
- [Installation](#-installation)
  - [Option 1: Unity Package Manager via Git URL (Recommended)](#option-1-unity-package-manager-via-git-url-recommended)
  - [Option 2: Embedded / Local Package](#option-2-embedded--local-package)
  - [Option 3: UnityPackage Import](#option-3-unitypackage-import)
- [Getting Started](#-getting-started)
  - [1. Bootstrap Setup](#1-bootstrap-setup)
  - [2. Register Addressable Scenes](#2-register-addressable-scenes)
  - [3. Generate Strongly-Typed Constants](#3-generate-strongly-typed-constants)
- [Usage Guide](#-usage-guide)
  - [Loading Scenes via Code (C#)](#loading-scenes-via-code-c)
  - [Monitoring Events](#monitoring-events)
  - [Triggering Transitions from UI Buttons](#triggering-transitions-from-ui-buttons)
  - [Inspector Dropdown Attribute: `[AddressableSceneKey]`](#inspector-dropdown-attribute-addressablescenekey)
- [Transition Routing Matrix (From ➔ To)](#-transition-routing-matrix-from--to)
  - [Supported Transition Styles](#supported-transition-styles)
- [Loading Screen & Progress Tracking](#-loading-screen--progress-tracking)
- [Project Structure](#-project-structure)
- [Creating a Release & Publishing](#-creating-a-release--publishing)
- [License](#-license)

---

## ✨ Key Features

- **Decoupled Event-Driven Flow**: Trigger scene loads from UI buttons, scripts, or network handlers without injecting direct manager dependencies.
- **Strongly-Typed Scene Constants**: Generate clean C# scene key constants (`AddressableSceneKeys.SceneA`) at the click of a button to eliminate typos and enable IDE autocomplete.
- **Smart Inspector Integration (`[AddressableSceneKey]`)**: Custom property drawer turns any string field into an interactive dropdown populated from registered scenes.
- **Custom Transition Routing Rules (`From ➔ To`)**:
  - Configure per-route transition behaviors (e.g., `Lobby ➔ Gameplay` shows an interactive loading screen with a minimum hold timer; `Gameplay ➔ PauseMenu` performs an instantaneous cut or smooth alpha fade).
  - Wildcard (`<Any>`) support for fallback and generic transitions.
- **Multiple Transition Blinders**:
  - **Additive Loading Scene**: Automatically mounts an animated/progress-driven loading scene with a configurable minimum display duration to prevent micro-stutter/flashing.
  - **Screen Fader Canvas**: Built-in full-screen alpha fade overlay (`SceneFader`) with customizable duration and color tint.
  - **Instant Cut**: Direct synchronous activation once downloaded/loaded in memory.
- **Modern Async/Await & Event Bus**: First-class support for `Task<SceneInstance>` awaitable transitions alongside standard C# events.
- **Safe Memory Management**: Automatically tracks Addressable `SceneInstance` and `AsyncOperationHandle` to unload assets cleanly without resource leaks.

---

## 🏛️ Architecture Overview

The system operates using an **Additive Bootstrap Pattern**:

```
[Persistent Bootstrap Scene]
       │
       ├── AddressableSceneManager (DontDestroyOnLoad)
       ├── SceneFader (CanvasGroup Overlay)
       │
       ▼ (Additive Scene Swapping)
┌───────────────────────┐             ┌───────────────────────┐
│ Active Content Scene  │  ────────>  │   Next Target Scene   │
│   (e.g., Main Menu)   │             │   (e.g., Gameplay)    │
└───────────────────────┘             └───────────────────────┘
           ▲                                      ▲
           └────────── [Loading Scene / Fader] ───┘
```

1. **Bootstrap Scene** loads once at game startup.
2. The initial scene is loaded additively.
3. When changing scenes, the current scene handle is released/unloaded additively while the new Addressable scene is fetched and activated.

---

## 📋 Requirements

- **Unity**: `2022.3 LTS` or higher
- **Packages**:
  - `com.unity.addressables` (`2.9.1` or later)
  - `com.unity.ugui` (`2.0.0` or later)
  - `TextMeshPro` (optional, for default loading UI sample)

---

## 📦 Installation

### Option 1: Unity Package Manager via Git URL (Recommended)

1. In Unity, open **Window** > **Package Manager**.
2. Click the **`+`** button in the top-left corner.
3. Select **Add package from git URL...**
4. Enter the repository URL (point to the package directory or root if hosting the package as a dedicated repo):
   ```text
   https://github.com/your-username/addressables-scene-manager.git?path=/Assets/_AddresablesSceneHandling
   ```

### Option 2: Embedded / Local Package

Add the path to your project's `Packages/manifest.json`:
```json
{
  "dependencies": {
    "com.hevul.addressablescenehandling": "file:../Assets/_AddresablesSceneHandling"
  }
}
```

### Option 3: UnityPackage Import

Download the pre-built release package `Addressables Scene Manager.unitypackage` from the GitHub Releases tab and drag it into your Unity Project window.

---

## 🚀 Getting Started

### 1. Bootstrap Setup
1. Create or open your initialization scene (e.g., `AddressableBootstrapScene`).
2. Create an empty GameObject and attach `AddressableSceneManager`.
3. Ensure this GameObject is preserved across scene switches (the script automatically marks itself `DontDestroyOnLoad`).

### 2. Register Addressable Scenes
1. In the **AddressableSceneManager** Inspector, expand **Scene Registry**.
2. Add entries:
   - **Key**: A unique identifier string (e.g., `MainMenu`, `Gameplay`, `Level01`).
   - **Scene Asset Reference**: The Addressable `AssetReference` pointing to your `.unity` scene.
   - **Notes / Description**: Optional notes.
3. Designate an **Initial Scene Key** and verify **Load Initial Scene On Start** is enabled.

### 3. Generate Strongly-Typed Constants
Click the **`⚡ Generate C# Scene Keys Constants`** button located at the top of the manager Inspector.  
This automatically generates `AddressableSceneKeys.cs`:

```csharp
namespace AddresablesSceneHandling
{
    public static class AddressableSceneKeys
    {
        public const string MainMenu = "MainMenu";
        public const string Gameplay = "Gameplay";
        public const string Level01 = "Level01";
    }
}
```

---

## 💻 Usage Guide

### Loading Scenes via Code (C#)

```csharp
using AddresablesSceneHandling;
using UnityEngine;

public class GameFlowController : MonoBehaviour
{
    public void GoToMainMenu()
    {
        // 1. Fire and forget using generated constants:
        AddressableSceneEvents.LoadScene(AddressableSceneKeys.MainMenu);
    }

    public async void StartGameplay()
    {
        // 2. Awaitable transition:
        var sceneInstance = await AddressableSceneEvents.LoadSceneAsync(AddressableSceneKeys.Gameplay);
        Debug.Log($"Loaded and activated scene: {sceneInstance.Scene.name}");
    }

    public void LoadWithCustomStyle()
    {
        // 3. Override style directly (LoadingScene, ScreenFader, or DirectCut):
        AddressableSceneEvents.LoadScene(AddressableSceneKeys.Level01, SceneTransitionStyle.ScreenFader);
    }
}
```

### Monitoring Events

Listen to transition lifecycles from analytics, audio managers, or UI handlers:

```csharp
using AddresablesSceneHandling;
using UnityEngine;

public class SceneTransitionListener : MonoBehaviour
{
    private void OnEnable()
    {
        AddressableSceneEvents.OnSceneLoadStarted += OnStart;
        AddressableSceneEvents.OnSceneLoadProgress += OnProgress;
        AddressableSceneEvents.OnSceneLoaded += OnComplete;
        AddressableSceneEvents.OnSceneLoadFailed += OnFail;
    }

    private void OnDisable()
    {
        AddressableSceneEvents.OnSceneLoadStarted -= OnStart;
        AddressableSceneEvents.OnSceneLoadProgress -= OnProgress;
        AddressableSceneEvents.OnSceneLoaded -= OnComplete;
        AddressableSceneEvents.OnSceneLoadFailed -= OnFail;
    }

    private void OnStart(string key) => Debug.Log($"Starting transition to {key}");
    private void OnProgress(float p) => Debug.Log($"Loading progress: {p * 100f:F0}%");
    private void OnComplete(string key, var instance) => Debug.Log($"Finished loading {key}");
    private void OnFail(string key, string err) => Debug.LogError($"Failed loading {key}: {err}");
}
```

### Triggering Transitions from UI Buttons

1. Attach the `SceneTransitionTrigger` component to any UI `Button` or interactable GameObject.
2. Select your destination scene key using the inspector dropdown.
3. Optionally check **Override Transition Style** to force a specific visual transition for that button.

### Inspector Dropdown Attribute: `[AddressableSceneKey]`

Decorate any string field with `[AddressableSceneKey]` to automatically convert it into a dropdown displaying all registered scenes:

```csharp
public class PortalTrigger : MonoBehaviour
{
    [AddressableSceneKey]
    [SerializeField] private string targetDestinationKey;
}
```

---

## 🔀 Transition Routing Matrix (From ➔ To)

Customize transition behaviors between specific scenes under **Transition Routing Rules** in the Inspector:

| From Scene | To Scene | Transition Style | Description |
| :--- | :--- | :--- | :--- |
| `MainMenu` | `Gameplay` | `LoadingScene` | Mounts the loading screen with progress feedback |
| `Gameplay` | `Victory` | `ScreenFader` | Smooth black screen crossfade |
| `<Any>` | `Lobby` | `DirectCut` | Instant activation without blinder |
| `<Any>` | `<Any>` | *Default fallback* | Uses default style configured on manager |

### Supported Transition Styles
- **`LoadingScene`**: Mounts an additive loading scene, waits for content download/instantiation, holds for a configurable minimum duration, then cleanly unloads the loading scene.
- **`ScreenFader`**: Fades the screen overlay to black (or custom color), swaps scenes additively behind the mask, and fades back in.
- **`DirectCut`**: Unloads the current scene and activates the new scene immediately.

---

## ⏳ Loading Screen & Progress Tracking

The package includes `AddressableLoadingUI.cs` to bind UI elements to ongoing loads:
- **`Slider`**: Bound to `AddressableSceneEvents.OnSceneLoadProgress`.
- **`TextMeshProUGUI`**: Displays formatted percentage or status feedback.
- **`Transform`**: Animated spinner icon with configurable rotation speed.

---

## 📁 Project Structure

```
_AddresablesSceneHandling/
├── package.json               # UPM Package Definition
├── README.md                  # Package Documentation
├── Scenes/
│   ├── AddressableBootstrapScene.unity
│   ├── AddressableLoadingScene.unity
│   ├── DemoAdditiveScene_1.unity
│   └── DemoAdditiveScene_2.unity
└── Scripts/
    ├── AddressableLoadingUI.cs        # Progress bar & spinner binder
    ├── AddressableSceneEntry.cs       # Scene registry data model
    ├── AddressableSceneEvents.cs      # Global static event bus & async API
    ├── AddressableSceneKeyAttribute.cs# Dropdown property attribute
    ├── AddressableSceneKeys.cs        # Generated typed constants
    ├── AddressableSceneManager.cs     # Core persistent orchestrator
    ├── SceneFader.cs                  # Canvas overlay fader
    ├── SceneTransitionRule.cs         # Matrix routing rule definition
    ├── SceneTransitionStyle.cs        # Transition enum
    ├── SceneTransitionTrigger.cs     # UI button trigger helper
    └── Editor/
        ├── AddressableSceneKeyDrawer.cs       # Custom property drawer for dropdown
        └── AddressableSceneManagerEditor.cs   # Custom manager inspector & generator
```

---

## 🏷️ Creating a Release & Publishing

When pushing to your Git remote and publishing a new release:

1. **Verify `package.json`**:
   Ensure `version` is updated (e.g., `1.0.0`).
2. **Commit and Push**:
   ```bash
   git add .
   git commit -m "feat: initial release v1.0.0"
   git tag v1.0.0
   git push origin main --tags
   ```
3. **GitHub Release**:
   - Go to **Releases** > **Draft a new release**.
   - Select tag `v1.0.0`.
   - Title: `v1.0.0 - Modular Addressables Scene Management System`.
   - Attach `Addressables Scene Manager.unitypackage` as a binary asset download.

---

## 📄 License

This project is licensed under the [MIT License](LICENSE).
