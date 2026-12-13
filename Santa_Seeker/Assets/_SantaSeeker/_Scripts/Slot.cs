using DG.Tweening;
using UnityEngine;

namespace SantaSeeker
{
    public class Slot : MonoBehaviour
    {
        [Header("x = column, y = row")]
        [SerializeField] private Vector2Int _pointerCell;
        [SerializeField] private MazeBoardController _board;

        [Header("Visual")]
        [Tooltip("The SlotArrow model (child of this object, no rotation of its own). Rotate THIS object so the arrow points into the board.")]
        [SerializeField] private Transform _visual;

        [Header("Idle nudge (pushes towards the board)")]
        [SerializeField] private float _nudgeDistance = 0.07f;
        [SerializeField] private float _nudgeDuration = 0.6f;

        [Header("Hover")]
        [SerializeField] private float _hoverScale = 1.15f;
        [SerializeField] private float _hoverDuration = 0.15f;

        [Header("Click")]
        [SerializeField] private float _pressScale = 0.82f;
        [SerializeField] private float _pressDuration = 0.07f;

        [Header("Show / hide")]
        [SerializeField] private float _showDuration = 0.3f;
        [SerializeField] private float _hideDuration = 0.15f;

        [Header("Blocked slot (would undo the last push)")]
        [SerializeField] private Color _blockedColor = new Color(1f, 0.92f, 0.9f);
        [SerializeField] private float _blockedHeight = 0.16f;
        [SerializeField] private float _blockedSize = 1f;

        // shared by every slot
        private static Mesh _barMesh;
        private static Material _markerMaterial;

        private Vector3 _baseScale;
        private float _baseZ;
        private bool _isShown;
        private bool _isHovered;
        private bool _isBlocked;

        private Transform _blockedMarker;
        private Tween _idleTween;
        private Tween _scaleTween;
        private Tween _markerScaleTween;
        private Tween _markerPulseTween;

        #region Unity API Methods

        private void Awake()
        {
            // OnMouseDown needs a collider on this object. The .glb model has none.
            if (GetComponent<BoxCollider>() == null)
            {
                BoxCollider box = gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.12f, 0f);
                box.size = new Vector3(0.8f, 0.25f, 0.8f);
            }

            _baseScale = _visual.localScale;
            _baseZ = _visual.localPosition.z;
            _visual.localScale = Vector3.zero;
        }

        private void OnEnable()
        {
            if (_board != null) _board.OnPhaseChanged += HandlePhaseChanged;
        }

        private void OnDisable()
        {
            if (_board != null) _board.OnPhaseChanged -= HandlePhaseChanged;

            KillTween(ref _idleTween);
            KillTween(ref _scaleTween);
            KillTween(ref _markerScaleTween);
            KillTween(ref _markerPulseTween);
        }

        private void Start()
        {
            // the board has already picked its first phase in Awake
            HandlePhaseChanged(_board.Phase);
        }

        private void OnMouseEnter()
        {
            if (!_isShown || _isBlocked) return;

            _isHovered = true;
            ScaleTo(_baseScale * _hoverScale, _hoverDuration, Ease.OutBack);
        }

        private void OnMouseExit()
        {
            _isHovered = false;
            if (!_isShown || _isBlocked) return;

            ScaleTo(_baseScale, _hoverDuration, Ease.OutQuad);
        }

        private void OnMouseDown()
        {
            if (!_isShown) return;

            if (_isBlocked)
            {
                PlayBlockedShake();
                return;
            }

            PlayPress();
            _board.TryInsert(_pointerCell);
        }

        #endregion

        private void HandlePhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.Insert) Show();
            else Hide();
        }

        private void Show()
        {
            if (_isShown) return;
            _isShown = true;
            _isBlocked = _board.IsEntryBlocked(_pointerCell);

            // small stagger so the slots pop in one after another
            float delay = (_pointerCell.x + _pointerCell.y) * 0.02f;

            if (_isBlocked)
            {
                ShowBlockedMarker(delay);
                return;
            }

            KillTween(ref _scaleTween);
            _scaleTween = _visual.DOScale(_baseScale, _showDuration)
                .SetDelay(delay)
                .SetEase(Ease.OutBack)
                .SetLink(gameObject);

            StartIdle();
        }

        private void Hide()
        {
            if (!_isShown) return;
            _isShown = false;
            _isHovered = false;

            KillTween(ref _idleTween);
            KillTween(ref _scaleTween);
            _scaleTween = _visual.DOScale(0f, _hideDuration)
                .SetEase(Ease.InBack)
                .SetLink(gameObject);
            _visual.DOLocalMoveZ(_baseZ, _hideDuration).SetLink(gameObject);

            HideBlockedMarker();
        }

        private void StartIdle()
        {
            KillTween(ref _idleTween);
            _idleTween = _visual.DOLocalMoveZ(_baseZ + _nudgeDistance, _nudgeDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetDelay((_pointerCell.x + _pointerCell.y) * 0.03f)
                .SetLink(gameObject);
        }

        // quick squash, then back to the hover or normal size
        private void PlayPress()
        {
            KillTween(ref _scaleTween);

            Vector3 restScale = _isHovered ? _baseScale * _hoverScale : _baseScale;
            Sequence press = DOTween.Sequence();
            press.Append(_visual.DOScale(_baseScale * _pressScale, _pressDuration).SetEase(Ease.OutQuad));
            press.Append(_visual.DOScale(restScale, _hoverDuration).SetEase(Ease.OutBack));
            press.SetLink(gameObject);
            _scaleTween = press;
        }

        private void ScaleTo(Vector3 target, float duration, Ease ease)
        {
            KillTween(ref _scaleTween);
            _scaleTween = _visual.DOScale(target, duration).SetEase(ease).SetLink(gameObject);
        }

        #region Blocked marker

        // A flat X replaces the arrow on the slot that would undo the previous push.
        private void ShowBlockedMarker(float delay)
        {
            EnsureBlockedMarker();
            KillTween(ref _markerScaleTween);
            KillTween(ref _markerPulseTween);

            _blockedMarker.localScale = Vector3.zero;
            _blockedMarker.gameObject.SetActive(true);

            _markerScaleTween = _blockedMarker.DOScale(_blockedSize, _showDuration)
                .SetDelay(delay)
                .SetEase(Ease.OutBack)
                .SetLink(gameObject)
                .OnComplete(StartMarkerPulse);
        }

        private void StartMarkerPulse()
        {
            KillTween(ref _markerPulseTween);
            _markerPulseTween = _blockedMarker.DOScale(_blockedSize * 0.88f, 0.7f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(gameObject);
        }

        private void HideBlockedMarker()
        {
            if (_blockedMarker == null || !_blockedMarker.gameObject.activeSelf) return;

            KillTween(ref _markerScaleTween);
            KillTween(ref _markerPulseTween);

            GameObject marker = _blockedMarker.gameObject;
            _markerScaleTween = _blockedMarker.DOScale(0f, _hideDuration)
                .SetEase(Ease.InBack)
                .SetLink(gameObject)
                .OnComplete(() => marker.SetActive(false));
        }

        private void PlayBlockedShake()
        {
            KillTween(ref _markerPulseTween);
            KillTween(ref _markerScaleTween);

            _blockedMarker.localScale = Vector3.one * _blockedSize;
            _markerScaleTween = _blockedMarker.DOPunchRotation(new Vector3(0f, 35f, 0f), 0.35f, 10, 0.6f)
                .SetLink(gameObject)
                .OnComplete(StartMarkerPulse);
        }

        private void EnsureBlockedMarker()
        {
            if (_blockedMarker != null) return;

            var root = new GameObject("BlockedMarker");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0f, _blockedHeight, 0f);
            _blockedMarker = root.transform;

            for (int i = 0; i < 2; i++)
            {
                var bar = new GameObject("Bar" + i);
                bar.transform.SetParent(root.transform, false);
                bar.transform.localRotation = Quaternion.Euler(0f, i == 0 ? 45f : -45f, 0f);

                bar.AddComponent<MeshFilter>().sharedMesh = GetBarMesh();
                MeshRenderer meshRenderer = bar.AddComponent<MeshRenderer>();
                meshRenderer.sharedMaterial = GetMarkerMaterial();
                meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                meshRenderer.receiveShadows = false;
            }

            root.SetActive(false);
        }

        private Material GetMarkerMaterial()
        {
            if (_markerMaterial == null)
            {
                _markerMaterial = new Material(Shader.Find("Sprites/Default"))
                {
                    name = "BlockedMarkerMaterial",
                    color = _blockedColor,
                };
            }

            return _markerMaterial;
        }

        // flat bar, 0.5 long, 0.1 wide, 0.05 thick, centred on the origin
        private static Mesh GetBarMesh()
        {
            if (_barMesh != null) return _barMesh;

            Vector3 h = new Vector3(0.05f, 0.025f, 0.25f);
            Vector3[] corners =
            {
                new Vector3(-h.x, -h.y, -h.z), new Vector3( h.x, -h.y, -h.z),
                new Vector3( h.x,  h.y, -h.z), new Vector3(-h.x,  h.y, -h.z),
                new Vector3(-h.x, -h.y,  h.z), new Vector3( h.x, -h.y,  h.z),
                new Vector3( h.x,  h.y,  h.z), new Vector3(-h.x,  h.y,  h.z),
            };

            // both windings, so the bar shows from every side with an unlit shader
            int[][] faces =
            {
                new[] { 0, 3, 2, 1 }, new[] { 4, 5, 6, 7 }, new[] { 0, 1, 5, 4 },
                new[] { 3, 7, 6, 2 }, new[] { 0, 4, 7, 3 }, new[] { 1, 2, 6, 5 },
            };

            var triangles = new System.Collections.Generic.List<int>();
            foreach (int[] f in faces)
            {
                triangles.AddRange(new[] { f[0], f[1], f[2], f[0], f[2], f[3] });
                triangles.AddRange(new[] { f[0], f[2], f[1], f[0], f[3], f[2] });
            }

            _barMesh = new Mesh { name = "BlockedBarMesh" };
            _barMesh.vertices = corners;
            _barMesh.triangles = triangles.ToArray();
            _barMesh.RecalculateNormals();
            _barMesh.RecalculateBounds();
            return _barMesh;
        }

        #endregion

        private static void KillTween(ref Tween tween)
        {
            if (tween != null && tween.IsActive()) tween.Kill();
            tween = null;
        }
    }
}