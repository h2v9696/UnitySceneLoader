using System.Collections.Generic;
using System.Linq;
using H2V.ExtensionsCore.Events.ScriptableObjects;
using H2V.SceneLoader.ScriptableObjects;
using H2V.SceneLoader.ScriptableObjects.Events;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace H2V.SceneLoader
{
    public class SceneLoader : MonoBehaviour
    {
        [SerializeField] private SceneUnloader _sceneUnloader;

        [Header("Listen to")]
        [SerializeField] private SceneEventChannelSO _additiveLoadSceneEvent;
        [SerializeField] private SceneEventChannelSO _linearLoadSceneEvent;
        [SerializeField] private SceneEventChannelSO _loadAllScenesEvent;
        [SerializeField] private SceneEventChannelSO _unloadPreviousScenesEvent;

        [Header("Raise")]
        [SerializeField] private VoidEventChannelSO _sceneLoadedEventChannel;

        [Tooltip("Optional. Raised with the requested scene as soon as a load request starts, " +
                 "before the loading scene loads and before previous scenes unload.")]
        [SerializeField] private SceneEventChannelSO _sceneLoadStartedEventChannel;

        [Tooltip("Optional. Raised with 0..1 while the requested scene and its dependent scenes load; " +
                 "ends with 1 right before the scene loaded event.")]
        [SerializeField] private FloatEventChannelSO _sceneLoadProgressEventChannel;

        private readonly List<SceneSO> _loadedScenes = new();
        private int _progressTotal;
        private int _progressDone;
        private float _lastProgress;

        private void OnEnable()
        {
            _linearLoadSceneEvent.EventRaised += LinearLoadSceneRequested;
            _loadAllScenesEvent.EventRaised += LoadAllScenesRequested;
            _additiveLoadSceneEvent.EventRaised += AdditiveLoadSceneRequested;
            _unloadPreviousScenesEvent.EventRaised += UnloadPreviousScenesRequested;
        }

        private void OnDisable()
        {
            _linearLoadSceneEvent.EventRaised -= LinearLoadSceneRequested;
            _loadAllScenesEvent.EventRaised -= LoadAllScenesRequested;
            _additiveLoadSceneEvent.EventRaised -= AdditiveLoadSceneRequested;
            _unloadPreviousScenesEvent.EventRaised -= UnloadPreviousScenesRequested;
        }

        private void LoadAllScenesRequested(SceneSO sceneSO)
        {
            LoadWithLoadingScene(sceneSO, false).Forget();
        }

        private void UnloadPreviousScenesRequested(SceneSO sceneSO)
        {
            UnloadPreviousScenes(sceneSO).Forget();
        }

        private void LinearLoadSceneRequested(SceneSO sceneSO)
        {
            LoadWithLoadingScene(sceneSO, true).Forget();
        }

        private void AdditiveLoadSceneRequested(SceneSO sceneSO)
        {
            LoadWithLoadingScene(sceneSO, false).Forget();
        }

        private async UniTask LoadWithLoadingScene(SceneSO mainScene, bool unloadPrevious)
        {
            if (_sceneLoadStartedEventChannel != null) _sceneLoadStartedEventChannel.RaiseEvent(mainScene);

            // Shown before the previous scenes unload so the screen is never empty. It is not tracked in
            // _loadedScenes: its LoadingSceneBehaviour unloads it once the scene loaded event fires.
            if (mainScene.LoadingScene != null)
            {
                await LoadScene(mainScene.LoadingScene, false);
            }

            if (unloadPrevious)
            {
                await UnloadPreviousScenes(mainScene);
            }

            await LoadAllScenes(mainScene);
        }

        private async UniTask LoadAllScenes(SceneSO mainScene)
        {
            BeginProgress(mainScene);
            var scene = await LoadScene(mainScene, true);
            OnSceneLoaded(mainScene, scene);
        }

        private async UniTask<Scene> LoadScene(SceneSO sceneSO, bool isReportingProgress)
        {
            foreach (var dependentSceneSO in sceneSO.DependentScenes)
            {
                await LoadScene(dependentSceneSO, isReportingProgress);
            }

            var load = sceneSO.SceneReference.TryLoadScene(LoadSceneMode.Additive);
            if (isReportingProgress)
            {
                while (load.Status == UniTaskStatus.Pending)
                {
                    ReportProgress(sceneSO.SceneReference.OperationHandle);
                    await UniTask.Yield();
                }
            }

            var scene = await load;
            if (isReportingProgress)
            {
                _progressDone++;
                RaiseProgress((float) _progressDone / _progressTotal);
            }

            return scene;
        }

        private void OnSceneLoaded(SceneSO sceneSO, Scene scene)
        {
            _loadedScenes.Add(sceneSO);
            SceneManager.SetActiveScene(scene);
            RaiseProgress(1f);
            _sceneLoadedEventChannel.RaiseEvent();
        }

        private async UniTask UnloadPreviousScenes(SceneSO nextScene)
        {
            var markRemoveScenes = new List<SceneSO>();
            foreach (var scene in _loadedScenes)
            {
                if (scene == nextScene) continue;
                foreach (var dependentScene in scene.DependentScenes)
                {
                    if (nextScene.DependentScenes.Contains(dependentScene)) continue;
                    await _sceneUnloader.UnloadScene(dependentScene, false);
                    markRemoveScenes.Add(dependentScene);
                }

                await _sceneUnloader.UnloadScene(scene, false);
                markRemoveScenes.Add(scene);
            }

            _loadedScenes.RemoveAll(scene => markRemoveScenes.Contains(scene));
            markRemoveScenes.Clear();
        }

        private void BeginProgress(SceneSO mainScene)
        {
            _progressTotal = CountScenes(mainScene);
            _progressDone = 0;
            _lastProgress = -1f;
            RaiseProgress(0f);
        }

        private static int CountScenes(SceneSO sceneSO)
        {
            var count = 1;
            foreach (var dependentSceneSO in sceneSO.DependentScenes)
            {
                count += CountScenes(dependentSceneSO);
            }

            return count;
        }

        private void ReportProgress(AsyncOperationHandle<SceneInstance> handle)
        {
            var current = handle.IsValid() ? handle.PercentComplete : 0f;
            RaiseProgress((_progressDone + current) / _progressTotal);
        }

        // Scenes already loaded finish at once, and PercentComplete may step back between
        // operations, so only increases are raised.
        private void RaiseProgress(float progress)
        {
            progress = Mathf.Clamp01(progress);
            if (progress <= _lastProgress) return;

            _lastProgress = progress;
            if (_sceneLoadProgressEventChannel != null) _sceneLoadProgressEventChannel.RaiseEvent(progress);
        }
    }
}
