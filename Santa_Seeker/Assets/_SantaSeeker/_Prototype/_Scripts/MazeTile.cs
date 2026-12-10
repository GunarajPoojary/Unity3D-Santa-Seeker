using UnityEngine;

namespace SantaSeeker
{
    [System.Serializable]
    public class TileData
    {
        public Direction pathDirections = Direction.None;
        public bool isFixed;
    }
    public class MazeTile : MonoBehaviour
    {
        [SerializeField] private Direction _pathDirections;
        [SerializeField] private GameObject _northArm;
        [SerializeField] private GameObject _eastArm;
        [SerializeField] private GameObject _southArm;
        [SerializeField] private GameObject _westArm;

        [SerializeField] private bool _useDebug;

        private TileData _tileData = new();

        public TileData TileData { get { return _tileData; } }

        #region Unity API Methods

        private void OnValidate()
        {
            RefreshPathVisuals();
            if (!_useDebug) return;

            Debug.Log(_pathDirections);
        }

        private void OnMouseDown()
        {
            RotateClockwise();
        }

        #endregion

        /// <summary>
        /// Move towards arrow
        /// </summary>
        public void MoveTo()
        {

        }

        private void RefreshPathVisuals()
        {
            _northArm.SetActive((_pathDirections & Direction.North) != 0);
            _eastArm.SetActive((_pathDirections & Direction.East) != 0);
            _southArm.SetActive((_pathDirections & Direction.South) != 0);
            _westArm.SetActive((_pathDirections & Direction.West) != 0);
        }

        private void RotateClockwise()
        {
            Debug.Log("Rotate clockwise");
            _pathDirections = _pathDirections.RotateClockwise();
            RefreshPathVisuals();
        }
    }
}