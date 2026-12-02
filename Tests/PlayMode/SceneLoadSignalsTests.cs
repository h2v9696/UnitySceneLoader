using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using H2V.ExtensionsCore.Editor.Helpers;
using H2V.ExtensionsCore.Events.ScriptableObjects;
using H2V.SceneLoader.ScriptableObjects;
using H2V.SceneLoader.ScriptableObjects.Events;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace H2V.SceneLoader.Tests
{
    /// <summary>Load started and progress signals that loading screens and gates listen to.</summary>
    [TestFixture, Category("Integration Tests")]
    public class SceneLoadSignalsTests
    {
        private const string ASSET_FOLDER_PATH = SceneTestHelper.ASSET_FOLDER_PATH;
        private const string SCENE_MANAGER_SO = "SceneManagerSO";
        private const string SCENE_LOADED_EVENT = "SceneLoadedEvent";
        private const string SCENE_UNLOADED_EVENT = "SceneUnloadedEvent";
        private const string SCENE_LOAD_STARTED_EVENT = "SceneLoadStartedEvent";
        private const string SCENE_LOAD_PROGRESS_EVENT = "SceneLoadProgressEvent";
        private const string LINEAR_LOAD_SCENE_EVENT_NAME = "LinearLoadSceneEvent";
        private const string ADDITIVE_LOAD_SCENE_EVENT_NAME = "AdditiveLoadSceneEvent";
        private const string FIRST_SCENE_GUID = "a88f1ce33dcfd3c4d8f131e7c5370cf1";
        private const string LINEAR_SCENE_GUID = "d78fc1c1dd9254f4bacff6f658c6b859";
        private const string ADDITIVE_SCENE_GUID = "50bc3e1bcd96c124ea487fe724528979";
        private const string SECOND_DEPENDENT_SCENE_GUID = "386cab2bf697cfc459ef0a06a0f03ed8";
        private const string THIRD_DEPENDENT_SCENE_GUID = "b6dbcf532a193754d810caa369505933";
        private const string STARTED = "started";
        private const string UNLOADED = "unloaded";
        private const string LOADED = "loaded";

        private SceneEventChannelSO _linearLoadSceneEvent;
        private SceneEventChannelSO _additiveLoadSceneEvent;
        private SceneEventChannelSO _sceneLoadStartedEvent;
        private FloatEventChannelSO _sceneLoadProgressEvent;
        private VoidEventChannelSO _sceneLoadedEvent;
        private VoidEventChannelSO _sceneUnloadedEvent;

        private SceneSO _firstSceneSO;
        private SceneSO _linearSceneSO;
        private SceneSO _additiveSceneSO;
        private SceneSO _sceneManagerSO;

        private readonly List<string> _signals = new();
        private readonly List<float> _progress = new();
        private SceneSO _startedScene;
        private float _progressAtSceneLoaded;
        private bool _isSceneLoaded;

        [OneTimeSetUp]
        public void OneTimeSetup()
        {
            _linearLoadSceneEvent = Find<SceneEventChannelSO>(LINEAR_LOAD_SCENE_EVENT_NAME);
            _additiveLoadSceneEvent = Find<SceneEventChannelSO>(ADDITIVE_LOAD_SCENE_EVENT_NAME);
            _sceneLoadStartedEvent = Find<SceneEventChannelSO>(SCENE_LOAD_STARTED_EVENT);
            _sceneLoadProgressEvent = Find<FloatEventChannelSO>(SCENE_LOAD_PROGRESS_EVENT);
            _sceneLoadedEvent = Find<VoidEventChannelSO>(SCENE_LOADED_EVENT);
            _sceneUnloadedEvent = Find<VoidEventChannelSO>(SCENE_UNLOADED_EVENT);
            _sceneManagerSO = Find<SceneManagerSO>(SCENE_MANAGER_SO);

            var secondDependent = SceneTestHelper.CreateSceneSOAsset("SignalsSecondDependentSO", SECOND_DEPENDENT_SCENE_GUID);
            var thirdDependent = SceneTestHelper.CreateSceneSOAsset("SignalsThirdDependentSO", THIRD_DEPENDENT_SCENE_GUID);
            _firstSceneSO = SceneTestHelper.CreateSceneSOAsset("SignalsFirstSceneSO", FIRST_SCENE_GUID);
            _linearSceneSO = SceneTestHelper.CreateSceneSOAsset("SignalsLinearSceneSO", LINEAR_SCENE_GUID,
                secondDependent, thirdDependent);
            _additiveSceneSO = SceneTestHelper.CreateSceneSOAsset("SignalsAdditiveSceneSO", ADDITIVE_SCENE_GUID);
        }

        private static T Find<T>(string assetName) where T : UnityEngine.Object
        {
            var asset = AssetFinder.FindAssetWithNameInPath<T>(assetName, ASSET_FOLDER_PATH);
            Assert.IsNotNull(asset, $"{assetName} not found in {ASSET_FOLDER_PATH}");
            return asset;
        }

        [SetUp]
        public void Setup()
        {
            _sceneLoadStartedEvent.EventRaised += OnLoadStarted;
            _sceneLoadProgressEvent.EventRaised += OnProgress;
            _sceneLoadedEvent.EventRaised += OnSceneLoaded;
            _sceneUnloadedEvent.EventRaised += OnSceneUnloaded;
        }

        private void OnLoadStarted(SceneSO sceneSO)
        {
            _startedScene = sceneSO;
            _signals.Add(STARTED);
        }

        private void OnProgress(float progress) => _progress.Add(progress);

        private void OnSceneLoaded()
        {
            _progressAtSceneLoaded = _progress.Count > 0 ? _progress[^1] : -1f;
            _isSceneLoaded = true;
            _signals.Add(LOADED);
        }

        private void OnSceneUnloaded() => _signals.Add(UNLOADED);

        private IEnumerator LoadFirstScene()
        {
            yield return UniTask.ToCoroutine(
                () => _sceneManagerSO.SceneReference.TryLoadScene(LoadSceneMode.Single)
            );
            _linearLoadSceneEvent.RaiseEvent(_firstSceneSO);
            yield return SceneTestHelper.WaitUntil(() => _isSceneLoaded, "first scene loaded");
            ResetRecords();
        }

        [UnityTest]
        public IEnumerator LinearLoad_RaisesLoadStarted_BeforePreviousScenesUnload()
        {
            yield return LoadFirstScene();

            _linearLoadSceneEvent.RaiseEvent(_linearSceneSO);
            yield return SceneTestHelper.WaitUntil(() => _isSceneLoaded, "linear scene loaded");

            Assert.AreSame(_linearSceneSO, _startedScene);
            Assert.AreEqual(STARTED, _signals[0], string.Join(", ", _signals));
            Assert.Contains(UNLOADED, _signals);
            Assert.AreEqual(LOADED, _signals[^1], string.Join(", ", _signals));
        }

        [UnityTest]
        public IEnumerator AdditiveLoad_RaisesLoadStarted_AndUnloadsNothing()
        {
            yield return LoadFirstScene();

            _additiveLoadSceneEvent.RaiseEvent(_additiveSceneSO);
            yield return SceneTestHelper.WaitUntil(() => _isSceneLoaded, "additive scene loaded");

            Assert.AreSame(_additiveSceneSO, _startedScene);
            CollectionAssert.AreEqual(new[] { STARTED, LOADED }, _signals);
        }

        [UnityTest]
        public IEnumerator Progress_RisesFromZeroToOne_BeforeSceneLoaded()
        {
            yield return LoadFirstScene();

            _linearLoadSceneEvent.RaiseEvent(_linearSceneSO);
            yield return SceneTestHelper.WaitUntil(() => _isSceneLoaded, "linear scene loaded");

            var values = string.Join(", ", _progress);
            Assert.GreaterOrEqual(_progress.Count, 2, values);
            Assert.AreEqual(0f, _progress[0], values);
            Assert.AreEqual(1f, _progress[^1], values);
            Assert.AreEqual(1f, _progressAtSceneLoaded, values);
            for (var i = 1; i < _progress.Count; i++)
            {
                Assert.Greater(_progress[i], _progress[i - 1], values);
            }
        }

        private void ResetRecords()
        {
            _signals.Clear();
            _progress.Clear();
            _startedScene = null;
            _progressAtSceneLoaded = -1f;
            _isSceneLoaded = false;
        }

        [TearDown]
        public void TearDown()
        {
            _sceneLoadStartedEvent.EventRaised -= OnLoadStarted;
            _sceneLoadProgressEvent.EventRaised -= OnProgress;
            _sceneLoadedEvent.EventRaised -= OnSceneLoaded;
            _sceneUnloadedEvent.EventRaised -= OnSceneUnloaded;
            ResetRecords();
        }

        [OneTimeTearDown]
        public void OneTimeTearDown()
        {
            SceneTestHelper.DeleteTempAssets();
            SceneTestHelper.RemoveTestGroup();
            _sceneManagerSO.SceneReference.ReleaseAsset();
        }
    }
}
