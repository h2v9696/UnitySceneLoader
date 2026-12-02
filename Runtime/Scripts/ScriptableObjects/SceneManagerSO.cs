using H2V.ExtensionsCore.AssetReferences;

#if UNITY_EDITOR
    using H2V.ExtensionsCore.Editor.Helpers;
    using UnityEditor.AddressableAssets;
#endif

namespace H2V.SceneLoader.ScriptableObjects
{
    public class SceneManagerSO : SceneSO
    {
        private const string SCENE_MANAGER_GUID = "c93932688e24e0843b61b851607ef2c6";
        private const string SCENE_GROUP = "SceneManager_Scenes";

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            // The shipped asset already references the scene, so a fresh project still needs the
            // Addressables entry that loading it by reference requires.
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings != null && settings.FindAssetEntry(SCENE_MANAGER_GUID) == null)
            {
                AddressableExtensions.SetObjectToAddressableGroup(SCENE_MANAGER_GUID, SCENE_GROUP, true);
            }

            if (SceneReference.RuntimeKeyIsValid()) return;
            this.SetPrivateProperty("SceneReference",
                new SceneAssetReference(SCENE_MANAGER_GUID), true);
        }
#endif
    }
}
