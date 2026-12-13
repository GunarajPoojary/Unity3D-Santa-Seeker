using System;
using System.Collections;
using UnityEngine;

namespace SantaSeeker
{
    [SelectionBase]
    public class MazeTile : MonoBehaviour
    {
        [SerializeField] private float _moveSpeed = 8f;

        [SerializeField] private MeshRenderer _baseRenderer;
        [SerializeField] private Color _highlightColor;
        [SerializeField] private Color _normalColor;

        [Header("Arms")]
        [SerializeField] private GameObject _northArm;
        [SerializeField] private GameObject _eastArm;
        [SerializeField] private GameObject _southArm;
        [SerializeField] private GameObject _westArm;
        [SerializeField] private Transform _pawnAnchor;
        [SerializeField] private Transform _gemAnchor;

        [SerializeField] private Direction _pathDirections;

        [Header("Debug")]
        [SerializeField] private bool _useDebug;
        private Vector2Int _currentCell;
        private Treasure _treasure;

        public Direction PathDirections { get { return _pathDirections; } }
        public Vector2Int CurrentCell { get { return _currentCell; } }
        public Transform PawnAnchor { get { return _pawnAnchor; } }
        public Treasure Treasure { get { return _treasure; } }




        public event Action<MazeTile> OnTileClicked;

        #region Unity API Methods

        private void OnValidate()
        {
            RefreshPathVisuals();
            if (!_useDebug) return;

            Debug.Log(_pathDirections);
        }

        private void OnDisable()
        {
            _moveRoutine = null;
        }

        private void OnMouseDown()
        {
            OnTileClicked?.Invoke(this);
        }

        #endregion

        public void RotateClockwise()
        {
            Debug.Log("Rotate clockwise");
            _pathDirections = _pathDirections.RotateClockwise();
            RefreshPathVisuals();
        }

        private void RefreshPathVisuals()
        {
            _northArm.SetActive((_pathDirections & Direction.North) != 0);
            _eastArm.SetActive((_pathDirections & Direction.East) != 0);
            _southArm.SetActive((_pathDirections & Direction.South) != 0);
            _westArm.SetActive((_pathDirections & Direction.West) != 0);
        }

        public void Init(Direction directions, Vector2Int cell)
        {
            _pathDirections = directions;
            _currentCell = cell;

            RefreshPathVisuals();
        }

        public void Highlight()
        {
            _baseRenderer.material.color = _highlightColor;
        }

        public void UnHighlight()
        {
            _baseRenderer.material.color = _normalColor;
        }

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









        private Coroutine _moveRoutine;


        public void SnapTo(Vector3 worldPosition)
        {
            StopMoving();
            transform.position = worldPosition;
        }

        public void SetCell(Vector2Int cell)
        {
            _currentCell = cell;
        }

        public void MoveTo(Vector3 worldPosition)
        {
            StopMoving();
            _moveRoutine = StartCoroutine(MoveRoutine(worldPosition));
        }

        private void StopMoving()
        {
            if (_moveRoutine == null) return;

            StopCoroutine(_moveRoutine);
            _moveRoutine = null;
        }

        private IEnumerator MoveRoutine(Vector3 target)
        {
            while (transform.position != target)
            {
                transform.position = Vector3.MoveTowards(transform.position, target, _moveSpeed * Time.deltaTime);
                yield return null;
            }

            _moveRoutine = null; // arrived
        }
    }
}