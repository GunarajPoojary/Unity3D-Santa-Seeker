using System.Collections.Generic;
using UnityEngine;

namespace SantaSeeker
{
    public class Pawn : MonoBehaviour
    {
        [SerializeField] private float _moveSpeed = 8f;

        private MazeTile _tile;

        public Vector2Int CurrentCell { get { return _tile.CurrentCell; } }
        
        private void Update()
        {
            transform.localPosition = Vector3.MoveTowards(
                transform.localPosition, Vector3.zero, _moveSpeed * Time.deltaTime);
        }

        public void MoveTo(List<Vector3> path)
        {

        }

        public void WalkTo(MazeTile tile)
        {
            _tile = tile;
            transform.SetParent(tile.PawnAnchor, true); // keep world position, Update closes the gap
        }

        public void AttachTo(MazeTile tile)
        {
            _tile = tile;
            transform.SetParent(tile.PawnAnchor);
            transform.localPosition = Vector3.zero;
        }
    }
}
