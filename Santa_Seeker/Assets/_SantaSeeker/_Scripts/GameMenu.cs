using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace SantaSeeker
{
    public class GameMenu : MonoBehaviour
    {
        [Header("Scenes")]
        [Tooltip("Build index of the title scene.")]
        [SerializeField] private int _menuSceneIndex = 0;

        [SerializeField] private RectTransform _canvasRoot;
        [SerializeField] private Button _openButton;
        [SerializeField] private GameObject _overlay;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _panelRect;
        [SerializeField] private Slider _volumeSlider;
        [SerializeField] private TMP_Text _volumeValue;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _mainMenuButton;
        [SerializeField] private Button _quitButton;

        private Camera _camera;
        private int _savedEventMask;
        private bool _inputBlocked;
        private bool _isOpen;
        private bool _isLeaving;

        private void Start()
        {
            if (_openButton == null)
            {
                Debug.LogError("GameMenu: the UI isn't built yet. Right click the GameMenu component > Build Game Menu.", this);
                return;
            }

            WireUI();
            _overlay.SetActive(false);
        }

        private void OnDisable()
        {
            BlockBoardInput(false);
        }

        private void WireUI()
        {
            _openButton.onClick.AddListener(Open);
            _resumeButton.onClick.AddListener(Close);
            _restartButton.onClick.AddListener(OnRestartClicked);
            _mainMenuButton.onClick.AddListener(OnMainMenuClicked);

            if (Application.platform == RuntimePlatform.WebGLPlayer) _quitButton.gameObject.SetActive(false);
            else _quitButton.onClick.AddListener(OnQuitClicked);

            _volumeSlider.SetValueWithoutNotify(MusicManager.MusicVolume);
            UpdateVolumeText(_volumeSlider.value);
            _volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        }

        private void OnVolumeChanged(float value)
        {
            MusicManager.MusicVolume = value;
            UpdateVolumeText(value);
        }

        private void UpdateVolumeText(float value)
        {
            _volumeValue.text = Mathf.RoundToInt(value * 100f) + "%";
        }

        private void Open()
        {
            if (_isOpen || _isLeaving) return;
            _isOpen = true;

            BlockBoardInput(true);
            _overlay.SetActive(true);

            _group.DOKill();
            _panelRect.DOKill();
            _group.alpha = 0f;
            _panelRect.localScale = Vector3.one * 0.85f;

            _group.DOFade(1f, 0.2f).SetLink(gameObject);
            _panelRect.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetLink(gameObject);
        }

        private void Close()
        {
            if (!_isOpen) return;
            _isOpen = false;

            _group.DOKill();
            _panelRect.DOKill();

            _panelRect.DOScale(0.9f, 0.15f).SetLink(gameObject);
            _group.DOFade(0f, 0.15f)
                .SetLink(gameObject)
                .OnComplete(() =>
                {
                    _overlay.SetActive(false);
                    BlockBoardInput(false);
                });
        }

        private void BlockBoardInput(bool block)
        {
            if (block == _inputBlocked) return;

            if (block)
            {
                _camera = Camera.main;
                if (_camera == null) return;

                _savedEventMask = _camera.eventMask;
                _camera.eventMask = 0;
                _inputBlocked = true;
            }
            else
            {
                if (_camera != null) _camera.eventMask = _savedEventMask;
                _inputBlocked = false;
            }
        }

        private void OnRestartClicked()
        {
            if (_isLeaving) return;
            _isLeaving = true;

            SceneFader.ReloadCurrentScene();
        }

        private void OnMainMenuClicked()
        {
            if (_isLeaving) return;
            _isLeaving = true;

            SceneFader.LoadScene(_menuSceneIndex);
        }

        private void OnQuitClicked()
        {
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
