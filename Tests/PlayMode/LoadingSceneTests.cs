using System.Collections;
using Cysharp.Threading.Tasks;
using H2V.ExtensionsCore.Editor.Helpers;
using H2V.ExtensionsCore.Events.ScriptableObjects;
using H2V.SceneLoader.Editor;
using H2V.SceneLoader.ScriptableObjects;
using H2V.SceneLoader.ScriptableObjects.Events;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace H2V.SceneLoader.Tests
{
    [TestFixture, Category("Integration Tests")]
    public class LoadingSceneTests
    {
        private const string ASSET_FOLDER_PATH = SceneTestHelper.ASSET_FOLDER_PATH;
        private const string SCENE_MANAGER_SO = "SceneManagerSO";
        private const string COLD_BOOT_PREFAB = "ColdBoot";
        private const string LOADING_SCENE_PREFAB = "LoadingSceneBehaviour";

        private const string SCENE_LOADED_EVENT = "SceneLoadedEvent";
        private const string SCENE_UNLOADED_EVENT = "SceneUnloadedEvent";
        private const string LINEAR_LOAD_SCENE_EVENT_NAME = "LinearLoadSceneEvent";
        private const string FIRST_SCENE_GUID = "a88f1ce33dcfd3c4d8f131e7c5370cf1";
        private const string LINEAR_SCENE_GUID = "d78fc1c1dd9254f4bacff6f658c6b859";
        private const string LOADING_SCENE_GUID = "c2481a5b7fa3cc74c883fbb3e1efd2cb";

        private SceneEventChannelSO _linearLoadSceneEvent;
        private VoidEventChannelSO _sceneLoadedEvent;
        private VoidEventChannelSO _sceneUnloadedEvent;

        private SceneSO _firstSceneSO;
        private SceneSO _plainFirstSceneSO;
        private SceneSO _linearWithLoadingSceneSO;
        private SceneSO _loadingSceneSO;
        private SceneSO _sceneManagerSO;
        private GameObject _coldBootObject;
        private GameObject _loadingSceneObject;

        private bool _isSceneLoaded;
        private bool _isSceneUnloaded;
        private bool _wasLoadingSceneShownAtFirstUnload;
        private string _scenesAtFirstUnload;

        [OneTimeSetUp]
        public void OneTimeSetup()
        {
            _linearLoadSceneEvent = AssetFinder.FindAssetWithNameInPath<SceneEventChannelSO>(
                LINEAR_LOAD_SCENE_EVENT_NAME, ASSET_FOLDER_PATH);
            _sceneLoadedEvent = AssetFinder.FindAssetWithNameInPath<VoidEventChannelSO>(
                SCENE_LOADED_EVENT, ASSET_FOLDER_PATH);
            _sceneUnloadedEvent = AssetFinder.FindAssetWithNameInPath<VoidEventChannelSO>(
                SCENE_UNLOADED_EVENT, ASSET_FOLDER_PATH);

            _loadingSceneSO = SceneTestHelper.CreateSceneSOAsset("LoadingSceneSO", LOADING_SCENE_GUID);
            // Older setup: the loading scene is a dependent scene, so it loads after the previous scenes unload.
            _firstSceneSO = SceneTestHelper.CreateSceneSOAsset("FirstSceneWithLoadingDependencySO", FIRST_SCENE_GUID,
                _loadingSceneSO);
            _plainFirstSceneSO = SceneTestHelper.CreateSceneSOAsset("PlainFirstSceneSO", FIRST_SCENE_GUID);
            _linearWithLoadingSceneSO = SceneTestHelper.CreateSceneSOAsset("LinearWithLoadingSceneSO", LINEAR_SCENE_GUID);
            SceneTestHelper.SetLoadingScene(_linearWithLoadingSceneSO, _loadingSceneSO);

            _sceneManagerSO = AssetFinder.FindAssetWithNameInPath<SceneManagerSO>(
                SCENE_MANAGER_SO, ASSET_FOLDER_PATH);
            _coldBootObject = AssetFinder.FindAssetWithNameInPath<GameObject>(
                COLD_BOOT_PREFAB, ASSET_FOLDER_PATH);
            _loadingSceneObject = AssetFinder.FindAssetWithNameInPath<GameObject>(
                LOADING_SCENE_PREFAB, ASSET_FOLDER_PATH);
            var loadingSceneBehaviour = _loadingSceneObject.GetComponent<LoadingSceneBehaviour>();
            loadingSceneBehaviour.SetPrivateProperty("_thisSceneSO", _loadingSceneSO);
        }

        private void OnSceneLoaded()
        {
            _isSceneLoaded = true;
        }

        private void OnSceneUnloaded()
        {
            if (!_isSceneUnloaded)
            {
                _wasLoadingSceneShownAtFirstUnload = SceneTestHelper.IsSceneLoaded(_loadingSceneSO);
                _scenesAtFirstUnload = SceneTestHelper.DescribeLoadedScenes();
            }

            _isSceneUnloaded = true;
        }

        private IEnumerator LoadSceneManager()
        {
            yield return UniTask.ToCoroutine(
                () => _sceneManagerSO.SceneReference.TryLoadScene(LoadSceneMode.Single)
            );
            _sceneLoadedEvent.EventRaised += OnSceneLoaded;
            _sceneUnloadedEvent.EventRaised += OnSceneUnloaded;
        }

        [UnityTest]
        public IEnumerator LinearLoadScene_SceneLoaded_LoadingSceneUnloaded()
        {
            yield return LoadSceneManager();
            _linearLoadSceneEvent.RaiseEvent(_firstSceneSO);

            yield return SceneTestHelper.WaitUntil(() => _isSceneLoaded, "scene loaded event");
            yield return SceneTestHelper.WaitUntil(() => _isSceneUnloaded, "loading scene unloaded event");

            SceneTestHelper.AssertSceneNotLoaded(_loadingSceneSO);
        }

        [UnityTest]
        public IEnumerator ColdBoot_LoadingSceneUnloaded()
        {
            yield return Addressables.LoadSceneAsync(_firstSceneSO.SceneReference, LoadSceneMode.Single);

            var coldBoot = _coldBootObject.GetComponent<ColdBoot>();
            coldBoot.SetPrivateProperty("_thisSceneSO", _firstSceneSO);
            GameObject.Instantiate(_coldBootObject);

            _sceneLoadedEvent.EventRaised += OnSceneLoaded;
            _sceneUnloadedEvent.EventRaised += OnSceneUnloaded;
            yield return SceneTestHelper.WaitUntil(() => _isSceneLoaded, "scene loaded event");

            yield return SceneTestHelper.WaitUntil(() => _isSceneUnloaded, "loading scene unloaded event");
            SceneTestHelper.AssertSceneNotLoaded(_loadingSceneSO);
        }

        [UnityTest]
        public IEnumerator LinearLoadScene_WithLoadingScene_LoadingSceneShownBeforePreviousSceneUnloads()
        {
            yield return LoadSceneManager();
            _linearLoadSceneEvent.RaiseEvent(_plainFirstSceneSO);
            yield return SceneTestHelper.WaitUntil(() => _isSceneLoaded, "first scene loaded");
            // The manager scene may survive from an earlier test and unload that test's scenes above.
            _isSceneLoaded = false;
            _isSceneUnloaded = false;
            _wasLoadingSceneShownAtFirstUnload = false;

            _linearLoadSceneEvent.RaiseEvent(_linearWithLoadingSceneSO);

            yield return SceneTestHelper.WaitUntil(() => _isSceneLoaded, "scene with loading scene loaded");
            Assert.IsTrue(_isSceneUnloaded, "previous scene was not unloaded");
            Assert.IsTrue(_wasLoadingSceneShownAtFirstUnload,
                $"loading scene was not loaded yet when the previous scene unloaded; loaded: {_scenesAtFirstUnload}");
            SceneTestHelper.AssertSceneLoadedProperly(_linearWithLoadingSceneSO, LINEAR_SCENE_GUID);
            SceneTestHelper.AssertSceneNotLoaded(_plainFirstSceneSO);

            yield return SceneTestHelper.WaitUntil(() => !SceneTestHelper.IsSceneLoaded(_loadingSceneSO),
                "loading scene unloads itself");
        }

        [TearDown]
        public void TearDown()
        {
            _sceneUnloadedEvent.EventRaised -= OnSceneUnloaded;
            _sceneLoadedEvent.EventRaised -= OnSceneLoaded;
            _isSceneLoaded = false;
            _isSceneUnloaded = false;
            _wasLoadingSceneShownAtFirstUnload = false;
            _scenesAtFirstUnload = null;
        }

        [OneTimeTearDown]
        public void OneTimeTearDown()
        {
            var coldBoot = _coldBootObject.GetComponent<ColdBoot>();
            coldBoot.SetPrivateProperty("_thisSceneSO", null);
            var loadingSceneBehaviour = _loadingSceneObject.GetComponent<LoadingSceneBehaviour>();
            loadingSceneBehaviour.SetPrivateProperty("_thisSceneSO", null);

            SceneTestHelper.DeleteTempAssets();
            SceneTestHelper.RemoveTestGroup();
            _sceneManagerSO.SceneReference.ReleaseAsset();
        }
    }
}
