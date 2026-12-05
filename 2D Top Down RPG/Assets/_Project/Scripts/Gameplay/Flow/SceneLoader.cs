using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Keeps the Boot scene loaded and swaps exactly one content scene beside it (additive). The old content scene is
    /// unloaded first so its Bootstrapper teardown never runs after the new scene's setup. Fades through <see cref="ScreenTransition"/>.
    /// </summary>
    public sealed class SceneLoader
    {
        private readonly ScreenTransition _transition;

        public SceneLoader(ScreenTransition transition) { _transition = transition; }

        public string Current { get; private set; } = string.Empty;
        public bool IsLoading { get; private set; }

        /// <summary>Fades out, swaps the content scene, then fades in. <paramref name="onLoaded"/> runs while the screen is covered.</summary>
        public async Awaitable LoadAsync(string sceneName, Action onLoaded = null)
        {
            if (IsLoading) return;
            IsLoading = true;
            try
            {
                await CloseAsync();
                if (!string.IsNullOrEmpty(Current)) await WaitFor(SceneManager.UnloadSceneAsync(Current));
                await WaitFor(SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive));
                Scene scene = SceneManager.GetSceneByName(sceneName);
                if (scene.IsValid()) SceneManager.SetActiveScene(scene);
                Current = sceneName;
                onLoaded?.Invoke();
                await OpenAsync();
            }
            finally { IsLoading = false; }
        }

        private static async Awaitable WaitFor(AsyncOperation op)
        {
            if (op == null) return;
            while (!op.isDone) await Awaitable.NextFrameAsync();
        }

        private async Awaitable CloseAsync()
        {
            if (_transition == null) return;
            bool done = false;
            _transition.Close(() => done = true);
            while (!done) await Awaitable.NextFrameAsync();
        }

        private async Awaitable OpenAsync()
        {
            if (_transition == null) return;
            bool done = false;
            _transition.Open(() => done = true);
            while (!done) await Awaitable.NextFrameAsync();
        }
    }
}
