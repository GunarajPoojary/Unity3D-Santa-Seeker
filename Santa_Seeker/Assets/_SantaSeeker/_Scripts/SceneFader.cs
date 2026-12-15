using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SantaSeeker
{
    public class SceneFader : MonoBehaviour
    {
        private const float FadeOutSeconds = 0.35f;
        private const float FadeInSeconds = 0.5f;

        private static SceneFader _instance;

        private CanvasGroup _group;
        private bool _isLoading;

        public static void LoadScene(int buildIndex)
        {
            GetInstance().Begin(() => SceneManager.LoadSceneAsync(buildIndex));
        }

        public static void ReloadCurrentScene()
        {
            LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private static SceneFader GetInstance()
        {
            if (_instance != null) return _instance;

            var go = new GameObject("SceneFader");
            DontDestroyOnLoad(go);

            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;

            Image black = go.AddComponent<Image>();
            black.color = Color.black;

            CanvasGroup group = go.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            _instance = go.AddComponent<SceneFader>();
            _instance._group = group;
            return _instance;
        }

        private void Begin(Func<AsyncOperation> load)
        {
            if (_isLoading) return;
            _isLoading = true;

            _group.blocksRaycasts = true; // no clicks while fading
            _group.DOKill();
            _group.DOFade(1f, FadeOutSeconds)
                .SetUpdate(true)
                .OnComplete(() => StartCoroutine(LoadRoutine(load)));
        }

        private IEnumerator LoadRoutine(Func<AsyncOperation> load)
        {
            AsyncOperation operation = load();
            while (!operation.isDone) yield return null;

            yield return null; // let the new scene run its Awake and Start while still black

            _group.DOFade(0f, FadeInSeconds)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    _group.blocksRaycasts = false;
                    _isLoading = false;
                });
        }
    }
}