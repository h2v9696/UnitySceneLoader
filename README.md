# Scene Loader

Addressables scene loading driven by ScriptableObject event channels: a persistent SceneManager scene loads and unloads scenes, each described by a `SceneSO`.

## Setup

1. Add the package and its dependencies (Addressables, UniTask, H2V Extensions Core).
2. The SceneManager scene (`Runtime/Scenes/SceneManager.unity`) must be an Addressables entry. `SceneManagerSO` adds it to the `SceneManager_Scenes` group when the asset is validated (e.g. reimported); check the group exists after installing.
3. Create a `SceneSO` (Create > H2V > Scene Manager > Scene SO) per scene and mark each scene addressable.
4. Start the game either from `StartupScene` (`StartupLoader`: set the first `SceneSO` reference; `SceneManagerSO` and `LinearLoadSceneEvent` must be addressable) or put the `ColdBoot` prefab in every scene, so pressing Play in any scene boots the SceneManager first (editor only).

## Loading scenes

Raise one of the channels in `Runtime/ScriptableObjects/Events` with the target `SceneSO`:

| Channel | Effect |
|---|---|
| `LinearLoadSceneEvent` | Unloads the scenes loaded before, then loads the target and its dependent scenes |
| `AdditiveLoadSceneEvent` / `LoadAllScenesEvent` | Loads the target and its dependent scenes, keeps the others |
| `UnloadPreviousScenesEvent` | Unloads every loaded scene except the target |
| `UnloadSceneEvent` | Unloads one scene (`SceneUnloader`) |

`SceneSO.DependentScenes` load before the scene itself; a dependent scene shared with the next scene stays loaded on a linear load.

## Load signals

The SceneLoader in the SceneManager scene raises:

| Channel | When |
|---|---|
| `SceneLoadStartedEvent` (`SceneSO`) | A load request starts, before the loading scene loads and before previous scenes unload. Use it to show a cover or open a loading gate. |
| `SceneLoadProgressEvent` (`float`) | 0..1 while the target and its dependent scenes load; only rising values, ending with 1. |
| `SceneLoadedEvent` | The target scene is loaded and active. |
| `SceneUnloadedEvent` | `SceneUnloader` finished unloading a scene. |

## Loading screen

Set `SceneSO.LoadingScene` to the `SceneSO` of a loading scene. When that scene is requested, the loading scene loads first, then the previous scenes unload and the target loads, so the screen is never empty.

The loading scene needs a `LoadingSceneBehaviour` (or the `LoadingSceneBehaviour` prefab) with its own `SceneSO`: it unloads the loading scene when `SceneLoadedEvent` fires. Override `UnloadThisScene` to keep it longer, e.g. for a minimum display time or until the new scene's assets are ready.

Older setup, still supported: list the loading scene in the target's `DependentScenes`. It then loads after the previous scenes unloaded.

## Samples

**Loading Screen**: Home and Stage scenes switching through a loading scene with a progress bar.

1. Import it from Package Manager > Scene Loader > Samples (uses uGUI).
2. Run **Tools > H2V > Scene Loader > Set Up Loading Screen Sample** to add the sample scenes to Addressables.
3. Open `SampleHome` and press Play. The EventSystem uses `StandaloneInputModule`; on an Input System-only project, let Unity replace it.

## Tests

PlayMode tests (`H2V.SceneLoader.Tests.PlayMode`) need:

- the package listed in `testables` of the project manifest;
- Addressables settings with the play mode script **Use Asset Database**.

They create their `SceneSO` assets under `Assets/H2VSceneLoaderTestTemp` and an Addressables group `TestGroup`, and delete both afterwards.
