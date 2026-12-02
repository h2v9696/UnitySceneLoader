using H2V.SceneLoader.ScriptableObjects;
using H2V.SceneLoader.ScriptableObjects.Events;
using UnityEngine;
using UnityEngine.UI;

namespace H2V.SceneLoader.Samples.LoadingScreen
{
    /// <summary>Requests a linear load of <see cref="_targetScene"/> when the button is clicked.</summary>
    [RequireComponent(typeof(Button))]
    public class SceneSwitchButton : MonoBehaviour
    {
        [SerializeField] private SceneSO _targetScene;

        [Header("Raise")]
        [SerializeField] private SceneEventChannelSO _linearLoadSceneEvent;

        private Button _button;

        private void Awake()
        {
            _button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            _button.onClick.AddListener(RequestLoad);
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(RequestLoad);
        }

        private void RequestLoad()
        {
            _button.interactable = false;
            _linearLoadSceneEvent.RaiseEvent(_targetScene);
        }
    }
}
