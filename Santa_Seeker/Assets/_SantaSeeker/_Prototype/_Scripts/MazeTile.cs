using System;
using UnityEngine;

namespace SantaSeeker
{
    [SelectionBase]
    public class MazeTile : MonoBehaviour
    {
        [SerializeField] private MeshRenderer _baseRenderer;
        [SerializeField] private Color _highlightColor;
        [SerializeField] private Color _normalColor;

        [Header("Arms")]
        [SerializeField] private GameObject _northArm;
        [SerializeField] private GameObject _eastArm;
        [SerializeField] private GameObject _southArm;
        [SerializeField] private GameObject _westArm;
        [SerializeField] private Transform _pawnAnchor;

        [SerializeField] private Direction _pathDirections;

        [Header("Debug")]
        [SerializeField] private bool _useDebug;
        private Vector2Int _currentCell;

        public Direction PathDirections { get { return _pathDirections; } }
        public Vector2Int CurrentCell { get { return _currentCell; } }
        public Transform PawnAnchor { get { return _pawnAnchor; } }

        public event Action<MazeTile> OnTileClicked;

        #region Unity API Methods

        private void OnValidate()
        {
            RefreshPathVisuals();
            if (!_useDebug) return;

            Debug.Log(_pathDirections);
        }

        private void OnMouseDown()
        {
            OnTileClicked?.Invoke(this);
        }

        #endregion

        /// <summary>
        /// Move towards arrow
        /// </summary>
        public void MoveTo()
        {

        }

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








        private Vector3 _target;
        private bool _isMoving;


        public void SnapTo(Vector3 worldPosition)
        {
            _isMoving = false;
            _target = worldPosition;
            transform.position = worldPosition;
        }

        public void SetCell(Vector2Int cell)
        {
            _currentCell = cell;
        }

        public void MoveTo(Vector3 worldPosition)
        {
            _target = worldPosition;
            _isMoving = true;
        }




        [SerializeField] private float _moveSpeed = 8f;

        private void Update()
        {
            if (!_isMoving) return;

            transform.position = Vector3.MoveTowards(transform.position, _target, _moveSpeed * Time.deltaTime);

            if (transform.position == _target)
                _isMoving = false;
        }
    }
}