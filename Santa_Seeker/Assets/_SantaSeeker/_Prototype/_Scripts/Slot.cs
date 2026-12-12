using System;
using UnityEngine;

namespace SantaSeeker
{
    public class Slot : MonoBehaviour
    {
        [Header("x = column, y = row")]
        [SerializeField] private Vector2Int _pointerCell;
        [SerializeField] private MazeBoardController _board;

        private void OnMouseDown()
        {
            _board.TryInsert(_pointerCell);
        }
    }
}
