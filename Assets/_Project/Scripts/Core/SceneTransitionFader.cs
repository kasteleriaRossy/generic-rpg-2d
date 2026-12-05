using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RpgProject.Core
{
    /// <summary>
    /// Lightweight persistent fullscreen black fader for smooth Overworld <-> Battle transitions.
    /// </summary>
    public sealed class SceneTransitionFader : MonoBehaviour
    {
        private static SceneTransitionFader _instance;

        private CanvasGroup _canvasGroup;
        private Coroutine _transitionRoutine;

        public static SceneTransitionFader GetOrCreate()
        {
            if (_instance != null)
            {
                return _instance;
            }

            GameObject go = new("SceneTransitionFader");
            return go.AddComponent<SceneTransitionFader>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            BuildOverlayCanvas();
        }

        public void TransitionToScene(string sceneName, Action onCompleted = null)
        {
            if (_transitionRoutine != null)
            {
                StopCoroutine(_transitionRoutine);
            }

            _transitionRoutine = StartCoroutine(TransitionRoutine(sceneName, onCompleted));
        }

        private IEnumerator TransitionRoutine(string sceneName, Action onCompleted)
        {
            Time.timeScale = 1f;
            yield return Fade(0f, 1f, 0.25f);

            AsyncOperation loadOp = SceneManager.LoadSceneAsync(sceneName);
            while (loadOp != null && !loadOp.isDone)
            {
                yield return null;
            }

            yield return Fade(1f, 0f, 0.28f);

            _transitionRoutine = null;
            onCompleted?.Invoke();
        }

        private IEnumerator Fade(float from, float to, float duration)
        {
            if (_canvasGroup == null)
            {
                yield break;
            }

            _canvasGroup.blocksRaycasts = true;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                _canvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            _canvasGroup.alpha = to;
            _canvasGroup.blocksRaycasts = to > 0.05f;
        }

        private void BuildOverlayCanvas()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;

            _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;

            GameObject imgGo = new("FadeImage");
            imgGo.transform.SetParent(transform, false);
            RectTransform rt = imgGo.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            UnityEngine.UI.Image img = imgGo.AddComponent<UnityEngine.UI.Image>();
            img.color = Color.black;
            img.raycastTarget = true;
        }
    }
}
