using System;
using System.Collections;
using H2V.ExtensionsCore.AssetReferences;
using H2V.SceneLoader.ScriptableObjects;
using UnityEngine;
using H2V.ExtensionsCore.Editor.Helpers;
using UnityEngine.SceneManagement;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace H2V.SceneLoader.Tests
{
    public static class SceneTestHelper
    {
        public const string ASSET_FOLDER_PATH = "Packages/h2v.scene-loader";
        public static string TEST_GROUP = "TestGroup";

        // Test SceneSOs live in the host project, never in the package: a SceneSO that references an
        // in-memory SceneSO loses that reference when it is saved or the domain reloads.
        private const string TEMP_FOLDER = "Assets/H2VSceneLoaderTestTemp";
        private const float DEFAULT_TIMEOUT_SECONDS = 10f;

        /// <summary>Creates a SceneSO asset in the temp folder; its scene goes into the test Addressables group.</summary>
        public static SceneSO CreateSceneSOAsset(string assetName, string sceneGuid, params SceneSO[] dependentScenes)
        {
            if (!AssetDatabase.IsValidFolder(TEMP_FOLDER))
            {
                AssetDatabase.CreateFolder("Assets", TEMP_FOLDER.Substring("Assets/".Length));
            }

            var sceneSO = InitSceneSO(sceneGuid, dependentScenes);
            var path = $"{TEMP_FOLDER}/{assetName}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(sceneSO, path);
            AssetDatabase.SaveAssets();
            return sceneSO;
        }

        public static void SetLoadingScene(SceneSO sceneSO, SceneSO loadingScene)
        {
            sceneSO.SetPrivateProperty("LoadingScene", loadingScene, true);
        }

        public static string GetAssetGuid(UnityEngine.Object asset)
        {
            return AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset));
        }

        public static void DeleteTempAssets()
        {
            AssetDatabase.DeleteAsset(TEMP_FOLDER);
        }

        public static void RemoveTestGroup()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            var group = settings == null ? null : settings.FindGroup(TEST_GROUP);
            if (group != null) settings.RemoveGroup(group);
        }

        public static SceneSO InitSceneSO(string sceneGuid, params SceneSO[] dependentScenes)
        {
            AddAssetToTempGroup(sceneGuid);
            return CreateSceneSO(sceneGuid, dependentScenes);
        }

        public static SceneSO CreateSceneSO(string sceneGuid, params SceneSO[] dependentScenes)
        {
            var sceneSO = ScriptableObject.CreateInstance<SceneSO>();
            sceneSO.SetPrivateProperty("SceneReference",
                new SceneAssetReference(sceneGuid), true);
            sceneSO.SetPrivateArrayProperty("DependentScenes", dependentScenes, true);
            return sceneSO;
        }

        public static void AddAssetToTempGroup(string assetGuid)
        {
            AddressableExtensions.SetObjectToAddressableGroup(assetGuid, TEST_GROUP);
        }

        /// <summary>Waits until <paramref name="condition"/> holds; fails the test instead of hanging.</summary>
        public static IEnumerator WaitUntil(Func<bool> condition, string description,
            float timeoutSeconds = DEFAULT_TIMEOUT_SECONDS)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    Assert.Fail($"Timed out after {timeoutSeconds} s waiting for: {description}");
                }

                yield return null;
            }
        }

        public static bool IsSceneLoaded(SceneSO sceneSO)
        {
            return SceneManager.GetSceneByName(sceneSO.SceneReference.editorAsset.name).isLoaded;
        }

        public static string DescribeLoadedScenes()
        {
            var names = new string[SceneManager.sceneCount];
            for (var i = 0; i < names.Length; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                names[i] = scene.isLoaded ? scene.name : scene.name + " (loading)";
            }

            return string.Join(", ", names);
        }

        public static void AssertSceneLoadedProperly(SceneSO sceneSO, string guid)
        {
            var loadedScene = SceneManager.GetSceneByName(sceneSO.SceneReference.editorAsset.name);
            Assert.IsTrue(loadedScene.isLoaded);
            var scenePath = AssetDatabase.GUIDToAssetPath(guid);
            Assert.AreEqual(loadedScene.path, scenePath);

            foreach (var scene in sceneSO.DependentScenes)
            {
                Assert.IsNotNull(scene.SceneReference.OperationHandle.Result);
                var dependentScene = (SceneInstance) scene.SceneReference.OperationHandle.Result;
                Assert.IsTrue(dependentScene.Scene.isLoaded);
            }
        }

        public static void AssertSceneNotLoaded(SceneSO sceneSO)
        {
            Assert.IsFalse(IsSceneLoaded(sceneSO), $"{sceneSO.SceneReference.editorAsset.name} is still loaded");
        }
    }
}
