using System.Collections;
using H2V.ExtensionsCore.AssetReferences;
using H2V.ExtensionsCore.Editor.Helpers;
using H2V.ExtensionsCore.Events.ScriptableObjects;
using H2V.SceneLoader.ScriptableObjects;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace H2V.SceneLoader.Tests
{
    [TestFixture, Category("Integration Tests")]
    public class StartupLoaderTests
    {
        private const string ASSET_FOLDER_PATH = SceneTestHelper.ASSET_FOLDER_PATH;
        private const string STARTUP_SCENE_PATH = ASSET_FOLDER_PATH + "/Runtime/Scenes/StartupScene.unity";
        private const string STARTUP_PREFAB = "StartupLoader";
        private const string SCENE_MANAGER_SO = "SceneManagerSO";
        private const string LINEAR_LOAD_SCENE_EVENT_NAME = "LinearLoadSceneEvent";
        private const string SCENE_MANAGER_GUID = "c93932688e24e0843b61b851607ef2c6";
        private const string FIRST_SCENE_GUID = "a88f1ce33dcfd3c4d8f131e7c5370cf1";
        private const string SCENE_LOADED_EVENT = "SceneLoadedEvent";
        private const string FIRST_SCENE_REFERENCE_FIELD = "_firstSceneSOReference";

        private SceneSO _firstSceneSO;
        private SceneSO _sceneManagerSO;
        private VoidEventChannelSO _sceneLoadedEvent;
        private GameObject _startupLoaderObject;

        private bool _isSceneLoaded;

        [OneTimeSetUp]
        public void OneTimeSetup()
        {
            _sceneLoadedEvent = AssetFinder.FindAssetWithNameInPath<VoidEventChannelSO>(
                SCENE_LOADED_EVENT, ASSET_FOLDER_PATH);
            _sceneLoadedEvent.EventRaised += OnSceneLoaded;

            _firstSceneSO = SceneTestHelper.CreateSceneSOAsset("StartupFirstSceneSO", FIRST_SCENE_GUID);
            _sceneManagerSO = AssetFinder.FindAssetWithNameInPath<SceneManagerSO>(
                SCENE_MANAGER_SO, ASSET_FOLDER_PATH);
            var linearLoadSceneEvent = AssetFinder.FindAssetWithNameInPath<ScriptableObject>(
                LINEAR_LOAD_SCENE_EVENT_NAME, ASSET_FOLDER_PATH);

            // StartupLoader loads these through Addressables.
            SceneTestHelper.AddAssetToTempGroup(SceneTestHelper.GetAssetGuid(_firstSceneSO));
            SceneTestHelper.AddAssetToTempGroup(SceneTestHelper.GetAssetGuid(_sceneManagerSO));
            SceneTestHelper.AddAssetToTempGroup(SceneTestHelper.GetAssetGuid(linearLoadSceneEvent));

            _startupLoaderObject = AssetFinder.FindAssetWithNameInPath<GameObject>(
                STARTUP_PREFAB, ASSET_FOLDER_PATH);
            var startupLoader = _startupLoaderObject.GetComponent<StartupLoader>();
            startupLoader.SetPrivateProperty(FIRST_SCENE_REFERENCE_FIELD,
                new ScriptableObjectAssetReference<SceneSO>(SceneTestHelper.GetAssetGuid(_firstSceneSO)));

            EditorSceneManager.LoadSceneInPlayMode(STARTUP_SCENE_PATH, new LoadSceneParameters(LoadSceneMode.Single));
        }

        private void OnSceneLoaded()
        {
            _isSceneLoaded = true;
        }

        [UnityTest]
        public IEnumerator StartupLoader_LoadsStartupScene_FirstSceneAndManagerLoaded()
        {
            yield return SceneTestHelper.WaitUntil(() => _isSceneLoaded, "first scene loaded");
            AssertSceneLoadedProperly(_firstSceneSO, FIRST_SCENE_GUID);
            AssertSceneLoadedProperly(_sceneManagerSO, SCENE_MANAGER_GUID);
            yield return SceneTestHelper.WaitUntil(
                () => !SceneManager.GetSceneByPath(STARTUP_SCENE_PATH).isLoaded, "startup scene unloads itself");
        }

        private void AssertSceneLoadedProperly(SceneSO sceneSO, string guid)
        {
            var loadedScene = SceneManager.GetSceneByName(sceneSO.SceneReference.editorAsset.name);
            Assert.IsTrue(loadedScene.isLoaded);
            var scenePath = AssetDatabase.GUIDToAssetPath(guid);
            Assert.AreEqual(loadedScene.path, scenePath);
        }

        [OneTimeTearDown]
        public void OneTimeTearDown()
        {
            _sceneLoadedEvent.EventRaised -= OnSceneLoaded;
            _isSceneLoaded = false;
            var startupLoader = _startupLoaderObject.GetComponent<StartupLoader>();
            startupLoader.SetPrivateProperty(FIRST_SCENE_REFERENCE_FIELD,
                new ScriptableObjectAssetReference<SceneSO>(string.Empty));

            SceneTestHelper.DeleteTempAssets();
            SceneTestHelper.RemoveTestGroup();
            _sceneManagerSO.SceneReference.ReleaseAsset();
        }
    }
}
