using H2V.ExtensionsCore.Editor.Helpers;
using UnityEditor;
using UnityEngine;

namespace H2V.SceneLoader.Samples.LoadingScreen.Editor
{
    /// <summary>Adds the sample scenes to Addressables: SceneSOs load their scenes by Addressables reference.</summary>
    public static class LoadingScreenSampleSetup
    {
        private const string GROUP = "SceneLoaderSample";
        private const string SCENE_MANAGER_GUID = "c93932688e24e0843b61b851607ef2c6";

        [MenuItem("Tools/H2V/Scene Loader/Set Up Loading Screen Sample")]
        public static void SetUp()
        {
            var folder = SampleFolder();
            AddressableExtensions.SetObjectToAddressableGroup(SCENE_MANAGER_GUID, "SceneManager_Scenes", true);
            var guids = AssetDatabase.FindAssets("t:Scene", new[] { folder });
            foreach (var guid in guids)
            {
                AddressableExtensions.SetObjectToAddressableGroup(guid, GROUP, true);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[SceneLoader sample] {guids.Length} scenes added to Addressables group '{GROUP}'. " +
                      "Open SampleHome and press Play.");
        }

        private static string SampleFolder()
        {
            var script = AssetDatabase.FindAssets($"t:MonoScript {nameof(LoadingScreenSampleSetup)}");
            var path = AssetDatabase.GUIDToAssetPath(script[0]);
            // <sample>/Editor/LoadingScreenSampleSetup.cs -> <sample>
            return System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(path)).Replace('\\', '/');
        }
    }
}
