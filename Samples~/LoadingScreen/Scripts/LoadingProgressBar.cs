using H2V.ExtensionsCore.Events.ScriptableObjects;
using UnityEngine;

namespace H2V.SceneLoader.Samples.LoadingScreen
{
    /// <summary>Stretches the fill rect across its parent with the scene loader's progress (0..1).</summary>
    public class LoadingProgressBar : MonoBehaviour
    {
        [Tooltip("Child of the bar, anchored to its left edge; its right anchor follows the progress.")]
        [SerializeField] private RectTransform _fill;

        [Header("Listen to")]
        [SerializeField] private FloatEventChannelSO _sceneLoadProgressEvent;

        private void OnEnable()
        {
            SetProgress(0f);
            _sceneLoadProgressEvent.EventRaised += SetProgress;
        }

        private void OnDisable()
        {
            _sceneLoadProgressEvent.EventRaised -= SetProgress;
        }

        private void SetProgress(float progress)
        {
            _fill.anchorMax = new Vector2(progress, 1f);
        }
    }
}
