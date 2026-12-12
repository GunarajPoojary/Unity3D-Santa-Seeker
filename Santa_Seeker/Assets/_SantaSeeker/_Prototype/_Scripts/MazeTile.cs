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

        [Header("Debug")]
        [SerializeField] private bool _useDebug;

        [SerializeField] private Direction _pathDirections;
        private bool _isFixed;
        private Vector2Int _currentCell;

        public Direction PathDirections { get { return _pathDirections; } }

        public Vector2Int CurrentCell { get { return _currentCell; } }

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

        public void Init(Direction directions, bool isFixed, Vector2Int cell)
        {
            _pathDirections = directions;
            _isFixed = isFixed;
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
    }
}