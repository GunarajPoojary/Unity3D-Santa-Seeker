using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace SantaSeeker
{
    [SelectionBase]
    public class MazeTile : MonoBehaviour
    {
        private enum TileShape
        {
            Straight,
            Corner,
            TJunction,
        }

        [Header("Movement")]
        [SerializeField] private float _moveDuration = 0.35f;
        [SerializeField] private Ease _moveEase = Ease.OutCubic;

        [Header("Eject (tile pushed off the board)")]
        [SerializeField] private float _ejectArcDuration = 0.65f;
        [Tooltip("Arc height for short and long flights. Longer flights are higher.")]
        [SerializeField] private float _ejectMinHeight = 1.0f;
        [SerializeField] private float _ejectMaxHeight = 2.2f;
        [SerializeField] private float _ejectSpinTurns = 1f;

        [Header("Rotation (spare tile)")]
        [SerializeField] private float _rotateDuration = 0.25f;
        [SerializeField] private Ease _rotateEase = Ease.OutBack;

        [Header("Highlight arrow (reachable tiles)")]
        [Tooltip("Optional. Your own arrow prefab (VFX, mesh...). Its pivot is where it hovers. Leave empty to use the built-in green arrow.")]
        [SerializeField] private GameObject _arrowPrefab;
        [Tooltip("Height above the tile where the arrow tip hovers. Raise it if it clips your character.")]
        [SerializeField] private float _arrowHeight = 0.85f;
        [SerializeField] private float _arrowScale = 1f;
        [SerializeField] private float _arrowBobAmount = 0.12f;
        [SerializeField] private float _arrowBobDuration = 0.5f;
        [Tooltip("Seconds of spin for one full turn. 0 disables spinning.")]
        [SerializeField] private float _arrowSpinSeconds = 2.5f;
        [Tooltip("Delay per cell step so the arrows bob in a ripple across the board.")]
        [SerializeField] private float _arrowStagger = 0.05f;

        [Header("Hierarchy")]
        [Tooltip("Rotates when the tile is rotated. The model is spawned under this.")]
        [SerializeField] private Transform _visual;
        [SerializeField] private Transform _pawnAnchor;
        [SerializeField] private Transform _gemAnchor;

        [Header("Models (imported .glb)")]
        [SerializeField] private GameObject _straightModel;
        [SerializeField] private GameObject _cornerModel;
        [SerializeField] private GameObject _tJunctionModel;

        [Header("Openings each model has when un-rotated")]
        [Tooltip("If a tile's path looks rotated wrong in game, fix the matching value here.")]
        [SerializeField] private Direction _straightNative = Direction.North | Direction.South;
        [SerializeField] private Direction _cornerNative = Direction.North | Direction.East;
        [SerializeField] private Direction _tJunctionNative = Direction.North | Direction.East | Direction.West;

        [Header("Debug")]
        [SerializeField] private bool _useDebug;

        // built-in arrow, shared by every tile
        private static Mesh _sharedArrowMesh;
        private static Material _sharedArrowMaterial;

        private Direction _pathDirections;
        private Vector2Int _currentCell;
        private Treasure _treasure;

        private GameObject _modelInstance;
        private float _visualAngle;  // angle currently shown
        private float _targetAngle;  // angle we are rotating towards

        private GameObject _arrow;
        private Tween _moveTween;
        private Tween _rotateTween;
        private Tween _arrowBobTween;
        private Tween _arrowSpinTween;
        private Tween _arrowScaleTween;

        public Direction PathDirections { get { return _pathDirections; } }
        public Vector2Int CurrentCell { get { return _currentCell; } }
        public Transform PawnAnchor { get { return _pawnAnchor; } }
        public Treasure Treasure { get { return _treasure; } }
        public bool IsMoving { get { return _moveTween != null && _moveTween.IsActive() && _moveTween.IsPlaying(); } }

        public event Action<MazeTile> OnTileClicked;

        #region Unity API Methods

        private void Awake()
        {
            // OnMouseDown needs a collider on this object. The .glb models have none.
            if (GetComponent<Collider>() == null)
            {
                BoxCollider box = gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.2f, 0f);
                box.size = new Vector3(1f, 0.4f, 1f);
            }
        }

        private void OnValidate()
        {
            if (!_useDebug) return;

            Debug.Log(_pathDirections);
        }

        private void OnDisable()
        {
            KillTween(ref _moveTween);
            KillTween(ref _rotateTween);
            KillArrowTweens();
        }

        private void OnMouseDown()
        {
            OnTileClicked?.Invoke(this);
        }

        #endregion

        #region Setup

        public void Init(Direction directions, Vector2Int cell)
        {
            _pathDirections = directions;
            _currentCell = cell;

            BuildModel(directions);
        }

        private void BuildModel(Direction directions)
        {
            TileShape shape = GetShape(directions);

            GameObject prefab;
            Direction nativeDirections;

            switch (shape)
            {
                case TileShape.Corner:
                    prefab = _cornerModel;
                    nativeDirections = _cornerNative;
                    break;
                case TileShape.TJunction:
                    prefab = _tJunctionModel;
                    nativeDirections = _tJunctionNative;
                    break;
                default:
                    prefab = _straightModel;
                    nativeDirections = _straightNative;
                    break;
            }

            if (prefab == null)
            {
                Debug.LogError($"MazeTile: no model assigned for {shape}", this);
                return;
            }

            if (_modelInstance != null) Destroy(_modelInstance);

            _modelInstance = Instantiate(prefab, _visual);
            Transform modelTransform = _modelInstance.transform;
            modelTransform.localPosition = Vector3.zero;
            modelTransform.localRotation = Quaternion.identity;
            modelTransform.localScale = Vector3.one;

            // Rotate the visual so the model's openings match the requested directions.
            _visualAngle = _targetAngle = CountClockwiseTurns(nativeDirections, directions) * 90f;
            ApplyVisualAngle();
        }

        private static TileShape GetShape(Direction directions)
        {
            int openings = 0;
            if ((directions & Direction.North) != 0) openings++;
            if ((directions & Direction.East) != 0) openings++;
            if ((directions & Direction.South) != 0) openings++;
            if ((directions & Direction.West) != 0) openings++;

            if (openings == 3) return TileShape.TJunction;

            if (openings == 2)
            {
                bool straight = directions == (Direction.North | Direction.South)
                             || directions == (Direction.East | Direction.West);
                return straight ? TileShape.Straight : TileShape.Corner;
            }

            Debug.LogError($"MazeTile: unsupported path directions {directions}");
            return TileShape.Straight;
        }

        // how many clockwise quarter turns take 'from' to 'to'
        private int CountClockwiseTurns(Direction from, Direction to)
        {
            Direction current = from;
            for (int turns = 0; turns < 4; turns++)
            {
                if (current == to) return turns;
                current = current.RotateClockwise();
            }

            Debug.LogError($"MazeTile: model openings {from} can't be rotated into {to}. Check the native openings.", this);
            return 0;
        }

        #endregion

        #region Rotation

        public void RotateClockwise()
        {
            _pathDirections = _pathDirections.RotateClockwise();
            _targetAngle += 90f;

            KillTween(ref _rotateTween);
            _rotateTween = DOTween.To(() => _visualAngle, SetVisualAngle, _targetAngle, _rotateDuration)
                .SetEase(_rotateEase)
                .SetLink(gameObject);
        }

        private void SetVisualAngle(float angle)
        {
            _visualAngle = angle;
            ApplyVisualAngle();
        }

        private void ApplyVisualAngle()
        {
            _visual.localRotation = Quaternion.Euler(0f, _visualAngle, 0f);
        }

        #endregion

        #region Highlight

        // Shows a floating, bobbing, spinning arrow above a reachable tile.
        public void Highlight()
        {
            EnsureArrow();
            KillArrowTweens();

            Transform arrowTransform = _arrow.transform;
            arrowTransform.localPosition = new Vector3(0f, _arrowHeight, 0f);
            arrowTransform.localRotation = Quaternion.identity;
            arrowTransform.localScale = Vector3.zero;
            _arrow.SetActive(true);

            // pop in
            _arrowScaleTween = arrowTransform.DOScale(_arrowScale, 0.25f)
                .SetEase(Ease.OutBack)
                .SetLink(_arrow);

            // float up and down, staggered by distance so it ripples across the board
            float delay = (_currentCell.x + _currentCell.y) * _arrowStagger;
            _arrowBobTween = arrowTransform.DOLocalMoveY(_arrowHeight + _arrowBobAmount, _arrowBobDuration)
                .SetDelay(delay)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(_arrow);

            // slow spin
            if (_arrowSpinSeconds > 0f)
            {
                _arrowSpinTween = arrowTransform.DOLocalRotate(new Vector3(0f, 360f, 0f), _arrowSpinSeconds, RotateMode.FastBeyond360)
                    .SetEase(Ease.Linear)
                    .SetLoops(-1, LoopType.Restart)
                    .SetLink(_arrow);
            }
        }

        public void UnHighlight()
        {
            if (_arrow == null || !_arrow.activeSelf) return;

            KillArrowTweens();

            GameObject arrow = _arrow;
            _arrowScaleTween = arrow.transform.DOScale(0f, 0.12f)
                .SetEase(Ease.InBack)
                .SetLink(arrow)
                .OnComplete(() => arrow.SetActive(false));
        }

        private void EnsureArrow()
        {
            if (_arrow != null) return;

            if (_arrowPrefab != null)
            {
                _arrow = Instantiate(_arrowPrefab, transform);
            }
            else
            {
                _arrow = new GameObject("HighlightArrow");
                _arrow.transform.SetParent(transform, false);

                MeshFilter filter = _arrow.AddComponent<MeshFilter>();
                filter.sharedMesh = GetArrowMesh();

                MeshRenderer meshRenderer = _arrow.AddComponent<MeshRenderer>();
                meshRenderer.sharedMaterial = GetArrowMaterial();
                meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                meshRenderer.receiveShadows = false;
            }

            _arrow.SetActive(false);
        }

        private void KillArrowTweens()
        {
            KillTween(ref _arrowBobTween);
            KillTween(ref _arrowSpinTween);
            KillTween(ref _arrowScaleTween);
        }

        // Unlit material that works in Built-in, URP and HDRP and reads vertex colours.
        private static Material GetArrowMaterial()
        {
            if (_sharedArrowMaterial == null)
            {
                _sharedArrowMaterial = new Material(Shader.Find("Sprites/Default"))
                {
                    name = "HighlightArrowMaterial",
                };
            }

            return _sharedArrowMaterial;
        }

        // A downward pointing arrow: tip at the origin, shaft above it.
        private static Mesh GetArrowMesh()
        {
            if (_sharedArrowMesh != null) return _sharedArrowMesh;

            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();

            // Both windings are added so the arrow is visible from every side.
            void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Color color)
            {
                int i = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                colors.Add(color);
                colors.Add(color);
                colors.Add(color);
                triangles.Add(i);
                triangles.Add(i + 1);
                triangles.Add(i + 2);
                triangles.Add(i);
                triangles.Add(i + 2);
                triangles.Add(i + 1);
            }

            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
            {
                AddTriangle(a, b, c, color);
                AddTriangle(a, c, d, color);
            }

            const float headHeight = 0.2f;
            const float headHalf = 0.13f;
            const float shaftHalf = 0.05f;
            const float shaftTop = 0.45f;

            Color light = new Color(0.45f, 1f, 0.5f);
            Color dark = new Color(0.1f, 0.75f, 0.3f);
            Color shaft = new Color(0.2f, 0.9f, 0.4f);

            Vector3 tip = Vector3.zero;
            Vector3[] head =
            {
                new Vector3(-headHalf, headHeight, -headHalf),
                new Vector3(-headHalf, headHeight,  headHalf),
                new Vector3( headHalf, headHeight,  headHalf),
                new Vector3( headHalf, headHeight, -headHalf),
            };
            Vector3[] shaftBottom =
            {
                new Vector3(-shaftHalf, headHeight, -shaftHalf),
                new Vector3(-shaftHalf, headHeight,  shaftHalf),
                new Vector3( shaftHalf, headHeight,  shaftHalf),
                new Vector3( shaftHalf, headHeight, -shaftHalf),
            };
            Vector3[] shaftUp =
            {
                new Vector3(-shaftHalf, shaftTop, -shaftHalf),
                new Vector3(-shaftHalf, shaftTop,  shaftHalf),
                new Vector3( shaftHalf, shaftTop,  shaftHalf),
                new Vector3( shaftHalf, shaftTop, -shaftHalf),
            };

            // pyramid head, alternating shades so it reads as 3D without lighting
            for (int i = 0; i < 4; i++)
                AddTriangle(tip, head[i], head[(i + 1) % 4], i % 2 == 0 ? light : dark);

            // top face of the head, around the shaft
            AddQuad(head[0], head[1], head[2], head[3], dark);

            // shaft
            for (int i = 0; i < 4; i++)
            {
                int next = (i + 1) % 4;
                AddQuad(shaftBottom[i], shaftBottom[next], shaftUp[next], shaftUp[i], i % 2 == 0 ? shaft : light);
            }
            AddQuad(shaftUp[0], shaftUp[1], shaftUp[2], shaftUp[3], light);

            _sharedArrowMesh = new Mesh { name = "HighlightArrowMesh" };
            _sharedArrowMesh.SetVertices(vertices);
            _sharedArrowMesh.SetColors(colors);
            _sharedArrowMesh.SetTriangles(triangles, 0);
            _sharedArrowMesh.RecalculateBounds();

            return _sharedArrowMesh;
        }

        #endregion

        #region Treasure

        public void AttachTreasure(Treasure treasure)
        {
            _treasure = treasure;
            Transform treasureTransform = treasure.transform;
            treasureTransform.SetParent(_gemAnchor, false);
            treasureTransform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        public void ReleaseTreasure()
        {
            _treasure = null;
        }

        #endregion

        #region Movement

        public void SnapTo(Vector3 worldPosition)
        {
            KillTween(ref _moveTween);
            transform.position = worldPosition;
        }

        public void SetCell(Vector2Int cell)
        {
            _currentCell = cell;
        }

        public void MoveTo(Vector3 worldPosition)
        {
            KillTween(ref _moveTween);
            _moveTween = transform.DOMove(worldPosition, _moveDuration)
                .SetEase(_moveEase)
                .SetLink(gameObject);
        }

        // The line pushes this tile one step off the board, then it arcs over to the spare spot.
        public void Eject(Vector3 pushedOutPosition, Vector3 landPosition)
        {
            KillTween(ref _moveTween);

            Vector3 arcStart = transform.position;
            float arcHeight = _ejectMinHeight;
            float progress = 0f;

            Sequence sequence = DOTween.Sequence().SetLink(gameObject);

            // 1. pushed out together with the rest of the line
            sequence.Append(transform.DOMove(pushedOutPosition, _moveDuration).SetEase(_moveEase));

            // 2. arc over the board. The start is read when this leg begins, not when it is created.
            sequence.AppendCallback(() =>
            {
                arcStart = transform.position;
                float distance = Vector3.Distance(arcStart, landPosition);
                arcHeight = Mathf.Clamp(distance * 0.3f, _ejectMinHeight, _ejectMaxHeight);
            });
            sequence.Append(DOTween.To(() => progress, value =>
                {
                    progress = value;
                    Vector3 position = Vector3.Lerp(arcStart, landPosition, value);
                    position.y += Mathf.Sin(value * Mathf.PI) * arcHeight;
                    transform.position = position;
                }, 1f, _ejectArcDuration)
                .SetEase(Ease.InOutSine));

            if (_ejectSpinTurns > 0f)
            {
                sequence.Join(transform.DORotate(new Vector3(0f, 360f * _ejectSpinTurns, 0f), _ejectArcDuration, RotateMode.FastBeyond360)
                    .SetRelative()
                    .SetEase(Ease.OutQuad));
            }

            // 3. land with a little squash
            sequence.AppendCallback(() => transform.position = landPosition);
            sequence.Append(transform.DOPunchScale(new Vector3(0.12f, -0.12f, 0.12f), 0.25f, 1, 0.5f));

            _moveTween = sequence;
        }

        #endregion

        private static void KillTween(ref Tween tween)
        {
            if (tween != null && tween.IsActive()) tween.Kill();
            tween = null;
        }
    }
}