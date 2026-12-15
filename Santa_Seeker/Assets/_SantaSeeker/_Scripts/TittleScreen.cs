using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SantaSeeker
{
    public class TitleScreen : MonoBehaviour
    {
        [Header("Scene")]
        [Tooltip("Name of the gameplay scene. It must be in the Build Settings.")]
        [SerializeField] private int _gameSceneIndex = 1;

        [SerializeField] private RectTransform _canvasRoot;
        [SerializeField] private RectTransform _titleRect;
        [SerializeField] private Button _playButton;
        [SerializeField] private Button _howToButton;
        [SerializeField] private Button _quitButton;
        [SerializeField] private GameObject _howToOverlay;
        [SerializeField] private CanvasGroup _howToGroup;
        [SerializeField] private RectTransform _howToPanel;
        [SerializeField] private Button _howToCloseButton;

        private bool _isLeaving;

        private void Awake()
        {
            // this screen runs a couple of hundred tweens (snow and stars)
            DOTween.SetTweensCapacity(600, 100);
        }

        private void OnEnable()
        {
            WireButtons();
        }

        private void Start()
        {
            if (_titleRect == null)
            {
                Debug.LogError("TitleScreen: the UI isn't built yet. Right click the TitleScreen component > Build Title UI.", this);
                return;
            }
        }

        private void WireButtons()
        {
            _playButton.onClick.AddListener(OnPlayClicked);
            _howToButton.onClick.AddListener(OpenHowTo);
            _howToCloseButton.onClick.AddListener(CloseHowTo);

            if (_quitButton != null)
            {
                if (Application.platform == RuntimePlatform.WebGLPlayer) _quitButton.gameObject.SetActive(false);
                else _quitButton.onClick.AddListener(OnQuitClicked);
            }
        }

        private void OnPlayClicked()
        {
            if (_isLeaving) return;
            _isLeaving = true;

            SceneFader.LoadScene(_gameSceneIndex);
        }

        private void OnQuitClicked()
        {
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OpenHowTo()
        {
            _howToOverlay.SetActive(true);

            _howToGroup.DOKill();
            _howToPanel.DOKill();
            _howToGroup.alpha = 0f;
            _howToPanel.localScale = Vector3.one * 0.85f;

            _howToGroup.DOFade(1f, 0.2f).SetLink(gameObject);
            _howToPanel.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetLink(gameObject);
        }

        private void CloseHowTo()
        {
            _howToGroup.DOKill();
            _howToPanel.DOKill();

            _howToPanel.DOScale(0.9f, 0.15f).SetLink(gameObject);
            _howToGroup.DOFade(0f, 0.15f)
                .SetLink(gameObject)
                .OnComplete(() => _howToOverlay.SetActive(false));
        }
    }
}