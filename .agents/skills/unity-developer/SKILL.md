---
name: unity-developer
description: Implement Unity 6 LTS C# runtime systems, code-first Editor scene bootstrappers, mobile-safe UI, EditMode/PlayMode unit tests, and headless Android (.apk/.aab) CLI builds.
---

# Project GF — Unity Developer Skill

Use this skill when writing Unity C# gameplay code, Editor builders, tests, or Android build pipelines under `Games/`.

## Engineering Rules
1. **Code-First Scene & Prefab Generation:** Provide `Assets/Scripts/Editor/` bootstrapper scripts so scenes, UI canvases, prefabs, and PlayerSettings build deterministically from CLI without manual Inspector dragging.
2. **Zero-Allocation Hot Paths:** Never allocate heap objects (`new`, LINQ, string concatenation, `GetComponent`) inside `Update()` or `FixedUpdate()`. Pool projectiles, blocks, and particles.
3. **Android 2026 Compliance:** Target API 36 (Android 16), IL2CPP `arm64-v8a`, 16 KB page alignment (Unity 6 LTS), and `Screen.safeArea` edge-to-edge UI layout.
4. **Decoupled Services:** Always wrap Ads (`IAdService`) and Analytics (`IAnalyticsService`) behind C# interfaces with mock/test-ID implementations for editor and automated testing.
5. **Headless Verification:** Verify compilation and run Unity Test Runner via CLI (`Unity.exe -batchmode -nographics -quit -runTests`) before marking tasks done.
6. **Explain Unity Concepts Clearly:** Briefly explain Unity-specific patterns (`.meta` GUIDs, `ScriptableObject`, `MonoBehaviour` lifecycle, UPM) for the founder.
