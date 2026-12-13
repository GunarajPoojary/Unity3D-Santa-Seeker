using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SantaSeeker
{
    public class GameHUD : MonoBehaviour
    {
        [SerializeField] private MazeBoardController _board;

        [SerializeField] private TMP_Text _objectiveText;
        [SerializeField] private Image _objectiveIcon;

        [SerializeField] private TMP_Text _promptText;

        [SerializeField] private TMP_Text _toastText;
        [SerializeField] private float _toastSeconds = 1.5f;

        [SerializeField] private GameObject _winPanel;
        [SerializeField] private TMP_Text _winStatsText;
        [SerializeField] private Button _restartButton;
        [SerializeField] private float _winDelay = 0.8f;

        private Coroutine _toastRoutine;

        private void OnEnable()
        {
            _board.OnPhaseChanged += HandlePhaseChanged;
            _board.OnTreasureCollected += HandleTreasureCollected;
            _board.OnAllTreasuresCollected += HandleAllCollected;
        }

        private void OnDisable()
        {
            _board.OnPhaseChanged -= HandlePhaseChanged;
            _board.OnTreasureCollected -= HandleTreasureCollected;
            _board.OnAllTreasuresCollected -= HandleAllCollected;
        }

        private void Start()
        {
            _winPanel.SetActive(false);
            if (_toastText != null) _toastText.text = string.Empty;
            _restartButton.onClick.AddListener(Restart);

            RefreshObjective();
            HandlePhaseChanged(_board.Phase);
        }

        private void RefreshObjective()
        {
            Treasure target = _board.CurrentTreasure;

            if (target == null)
            {
                _objectiveText.text = "All treasures found!";
                if (_objectiveIcon != null) _objectiveIcon.enabled = false;
                return;
            }

            _objectiveText.text = $"Find: {target.DisplayName}  ({_board.CollectedCount + 1}/{_board.TreasureCount})";

            if (_objectiveIcon != null)
            {
                _objectiveIcon.enabled = target.Icon != null;
                _objectiveIcon.sprite = target.Icon;
            }
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            _promptText.text = phase switch
            {
                GamePhase.Insert => "Click the spare tile to rotate it, then click an arrow to push it in",
                GamePhase.Move => "Click a highlighted tile to walk there (your own tile to stay)",
                _ => string.Empty,
            };
        }

        private void HandleTreasureCollected(int collected, int total)
        {
            if (_toastText != null)
            {
                if (_toastRoutine != null) StopCoroutine(_toastRoutine);
                _toastRoutine = StartCoroutine(ToastRoutine($"Found {_board.GetTreasure(collected - 1).DisplayName}!"));
            }

            RefreshObjective();
        }

        private IEnumerator ToastRoutine(string message)
        {
            _toastText.text = message;
            yield return new WaitForSeconds(_toastSeconds);
            _toastText.text = string.Empty;
        }

        private void HandleAllCollected()
        {
            StartCoroutine(ShowWinRoutine());
        }

        private IEnumerator ShowWinRoutine()
        {
            yield return new WaitForSeconds(_winDelay);

            _winStatsText.text = $"Treasures found: {_board.TreasureCount}\nTiles pushed: {_board.PushCount}";
            _winPanel.SetActive(true);
        }

        private void Restart()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}