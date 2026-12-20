# Unity 6.3 LTS — Breaking Changes

**Last verified:** 2026-02-13

This document tracks breaking API changes and behavioral differences between Unity 2022 LTS
(likely in model training) and Unity 6.3 LTS (current version). Organized by risk level.

## HIGH RISK — Will Break Existing Code

### Entities/DOTS API Complete Overhaul
**Versions:** Entities 1.0+ (Unity 6.0+)

```csharp
// ❌ OLD (pre-Unity 6, GameObjectEntity pattern)
public class HealthComponent : ComponentData {
    public float Value;
}

// ✅ NEW (Unity 6+, IComponentData)
public struct HealthComponent : IComponentData {
    public float Value;
}

// ❌ OLD: ComponentSystem
public class DamageSystem : ComponentSystem { }

// ✅ NEW: ISystem (unmanaged, Burst-compatible)
public partial struct DamageSystem : ISystem {
    public void OnCreate(ref SystemState state) { }
    public void OnUpdate(ref SystemState state) { }
}
```

**Migration:** Follow Unity's ECS migration guide. Major architectural changes required.

---

### Input System — Legacy Input Deprecated
**Versions:** Unity 6.0+

```csharp
// ❌ OLD: Input class (deprecated)
if (Input.GetKeyDown(KeyCode.Space)) { }

// ✅ NEW: Input System package
using UnityEngine.InputSystem;
if (Keyboard.current.spaceKey.wasPressedThisFrame) { }
```

**Migration:** Install Input System package, replace all `Input.*` calls with new API.

---

### URP/HDRP Renderer Feature API Changes
**Versions:** Unity 6.0+

```csharp
// ❌ OLD: ScriptableRenderPass.Execute signature
public override void Execute(ScriptableRenderContext context, ref RenderingData data)

// ✅ NEW: Uses RenderGraph API
public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
```

**Migration:** Update custom render passes to use RenderGraph API.

---

## MEDIUM RISK — Behavioral Changes

### Addressables — Asset Loading Returns
**Versions:** Unity 6.2+

Asset loading failures now throw exceptions by default instead of returning null.
Add proper exception handling or use `TryLoad` variants.

```csharp
// ❌ OLD: Silent null on failure
var handle = Addressables.LoadAssetAsync<Sprite>("key");
var sprite = handle.Result; // null if failed

// ✅ NEW: Throws on failure, use try/catch or TryLoad
try {
    var handle = Addressables.LoadAssetAsync<Sprite>("key");
    var sprite = await handle.Task;
} catch (Exception e) {
    Debug.LogError($"Failed to load: {e}");
}
```

---

### Physics — Default Solver Iterations Changed
**Versions:** Unity 6.0+

Default solver iterations increased for better stability.
Check `Physics.defaultSolverIterations` if you rely on old behavior.

---

## LOW RISK — Deprecations (Still Functional)

### UGUI (Legacy UI)
**Status:** Deprecated but supported
**Replacement:** UI Toolkit

UGUI still works but UI Toolkit is recommended for new projects.

---

### Legacy Particle System
**Status:** Deprecated
**Replacement:** Visual Effect Graph (VFX Graph)

---

### Old Animation System
**Status:** Deprecated
**Replacement:** Animator Controller (Mecanim)

---

## Platform-Specific Breaking Changes

### WebGL
- **Unity 6.0+**: WebGPU is now the default (WebGL 2.0 fallback available)
- Update shaders for WebGPU compatibility

### Android
- **Unity 6.0+**: Minimum API level raised to 24 (Android 7.0)

### iOS
- **Unity 6.0+**: Minimum deployment target raised to iOS 13

---

## Migration Checklist

When upgrading from 2022 LTS to Unity 6.3 LTS:

- [ ] Audit all DOTS/ECS code (complete rewrite likely needed)
- [ ] Replace `Input` class with Input System package
- [ ] Update custom render passes to RenderGraph API
- [ ] Add exception handling to Addressables calls
- [ ] Test physics behavior (solver iterations changed)
- [ ] Consider migrating UGUI to UI Toolkit for new UI
- [ ] Update WebGL shaders for WebGPU
- [ ] Verify minimum platform versions (Android/iOS)

---

**Sources:**
- https://docs.unity3d.com/6000.0/Documentation/Manual/upgrade-guides.html
- https://docs.unity3d.com/Packages/com.unity.entities@1.3/manual/upgrade-guide.html

---

## 6.3 → 6.7

*Last verified: 2026-12-19. Source: Unity's per-version upgrade guides, linked
under each heading. Items marked (summary) come from a summarized part of the
page, not verbatim text. Check the guide before relying on them.*

### 6.4 (https://docs.unity.com/en-us/engine/6000.7/manual/upgrade-guides/upgrade-guide-unity64)
- URP Compatibility Mode for custom render passes is **removed**; `URP_COMPATIBILITY_MODE` is gone. Custom passes must use the render graph API.
- SRP Core: `IVolume` removed. Use `VolumeGizmoDrawer`.
- `LightShadowCasterMode.NonLightmappedOnly` → `ShadowMask`; `Everything` → `DistanceShadowMask`.
- Importer artifact dependencies need `AssetImportContext.DependsOnSourceAsset` / `AssetImportContext.DependsOnArtifact`.
- `OnDisable` is now called for descendants on `Object.Destroy`.
- HoloLens 2 deprecated (use the OpenXR plug-in).

### 6.5 (https://docs.unity.com/en-us/engine/6000.7/manual/upgrade-guides/upgrade-guide-unity65)
- **Built-In Render Pipeline deprecated.** It "will be made obsolete in a future release" and stays supported through the 6.7 LTS lifecycle. New projects use URP.
- **`InstanceID` replaced by `EntityId`.** `go.GetInstanceID()` → `go.GetEntityId()`. `EntityId` is 8 bytes. Never downcast it to `int`.
- `LowLevelPhysics2D` → `PhysicsCore2D`; namespace `UnityEngine.LowLevelPhysics2D` → `Unity.U2D.Physics`.
- Entities: `Entities.ForEach`, `Job.WithCode` and `IAspect` **removed**. Use `IJobEntity` / `SystemAPI.Query`, `IJob`, and components plus `EntityQuery`.
- Old GameObject shortcuts removed (`GameObject.rigidbody`, `.renderer`, `AddComponent(string)`, etc.). Use `GetComponent<T>()` / `AddComponent<T>()`.
- Legacy Render Graph compiler removed. The Rendering Debugger uses UI Toolkit.
- `ModelImporter` renames now error (`isFileScaleUsed` → `useFileScale`, `normalImportMode` → `importNormals`, `resampleRotations` → `resampleCurves`, `splitTangentsAcrossSeams` → `tangentImportMode`, `tangentImportMode` → `importTangents`).
- Android min API 26; x86-64 removed. VR Module and Magic Leap removed.

### 6.6 (https://docs.unity.com/en-us/engine/6000.7/manual/upgrade-guides/upgrade-guide-unity66)
- Cinemachine 3 and the Performance Testing API are core packages.
- Dynamic batching obsolete. Progressive CPU Lightmapper deprecated (use Unity Compute Light Baker or Progressive GPU Lightmapper).
- `UNITY_64` and `DEVELOPMENT_BUILD` defines deprecated (removal planned for 6.8). Use `UNITY_ENABLE_CHECKS`, `UNITY_INCLUDE_INSTRUMENTATION`, or `Debug.isDebugBuild` at runtime.
- `BuildOptions.ForceEnableAssertions` obsolete. Use `PlayerSettings.SetManagedCodeVariant`.
- UI Toolkit: UXML Factory/Traits removed in favour of `[UxmlElement]` / `[UxmlAttribute]`. `DefaultEventSystem.LegacyInputProcessor` removed.

### 6.7 (https://docs.unity.com/en-us/engine/6000.7/manual/upgrade-guides/upgrade-guide-unity67)
- Playables Delay removed: `PlayableExtensions.SetDelay/GetDelay/IsDelayed`, `PlayableBehaviour.OnBehaviourDelay`, `PlayState.Delayed` now give compile errors.
- Obsolete audio APIs now error: `AudioClip.isReadyToPlay` → `AudioClip.loadState`; `AudioSettings.SetDSPBufferSize` → `AudioSettings.GetConfiguration` / `Reset`; array-returning `GetOutputData` / `GetSpectrumData` overloads → the `float[]` overloads.
- Hierarchy APIs: `HierarchyExtensions.GetEntityId` → `Hierarchy.GetEntityIdFromNode`; `HierarchyWindow.InitializingView` → `BindView`.
- Entities: managed component APIs obsolete; `PlaybackPolicy` removed; write groups deprecated (use tag components with `WithNone<T>`).
- `PlayerSettings.gpuSkinning` deprecated → `PlayerSettings.meshDeformation`. Baked occlusion culling and Enlighten Realtime GI deprecated.
- Netcode for GameObjects 3.0.0 requires 6.7+.
- (summary) `UnityEngine.Experimental.AI` obsolete → `Unity.AI.Navigation.LowLevel`; `NavMeshQuery` → `NavWorld` / `NavQueryBuffer`.
- (summary) Windows CRT dynamically linked; iOS minimum 16.0; UI Toolkit theme selector precedence changed.
- **NOT SOURCEABLE — Enter Play Mode / domain reload defaults, C# language version and CoreCLR status**: not stated in the 6.4–6.7 upgrade guides.
