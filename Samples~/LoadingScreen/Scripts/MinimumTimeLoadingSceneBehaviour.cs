using Cysharp.Threading.Tasks;
using UnityEngine;

namespace H2V.SceneLoader.Samples.LoadingScreen
{
    /// <summary>
    /// Keeps the loading scene up for at least a minimum time, so a fast load does not flash it.
    /// Shows how to override <see cref="LoadingSceneBehaviour"/> to decide when the loading scene leaves.
    /// </summary>
    public class MinimumTimeLoadingSceneBehaviour : LoadingSceneBehaviour
    {
        [SerializeField, Min(0f)] private float _minimumSeconds = 1f;

        private float _shownAt;

        protected override void OnEnable()
        {
            base.OnEnable();
            _shownAt = Time.realtimeSinceStartup;
        }

        protected override void UnloadThisScene()
        {
            UnloadAfterMinimumTime().Forget();
        }

        private async UniTaskVoid UnloadAfterMinimumTime()
        {
            var remaining = _shownAt + _minimumSeconds - Time.realtimeSinceStartup;
            if (remaining > 0f)
            {
                await UniTask.Delay(System.TimeSpan.FromSeconds(remaining), DelayType.Realtime);
            }

            base.UnloadThisScene();
        }
    }
}
