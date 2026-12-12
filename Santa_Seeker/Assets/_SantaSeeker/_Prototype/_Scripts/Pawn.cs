using System.Collections.Generic;
using UnityEngine;

namespace SantaSeeker
{
    public class Pawn : MonoBehaviour
    {
        private Vector2Int _currentCell;
        public Vector2Int CurrentCell { get { return _currentCell; } }

        public void Place(Vector2Int cell, Vector3 world)
        {
            _currentCell = cell;
            transform.position = world;
        }

        public void MoveTo(List<Vector3> path)
        {
            
        }
    }
}
