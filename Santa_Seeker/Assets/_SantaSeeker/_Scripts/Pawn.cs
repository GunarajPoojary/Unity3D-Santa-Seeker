using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SantaSeeker
{
    public class Pawn : MonoBehaviour
    {
        [SerializeField] private float _moveSpeed = 4f;

        private MazeTile _tile;

        public Vector2Int CurrentCell { get { return _tile.CurrentCell; } }

        public MazeTile CurrentTile { get { return _tile; } } 





        public void AttachTo(MazeTile tile)
        {
            _tile = tile;
            transform.SetParent(tile.PawnAnchor);
            transform.localPosition = Vector3.zero;
        }

        public void Walk(IReadOnlyList<MazeTile> path, Action onArrived, Action<MazeTile> onStep = null)
        {
            StartCoroutine(WalkRoutine(path, onArrived, onStep));
        }

        private IEnumerator WalkRoutine(IReadOnlyList<MazeTile> path, Action onArrived, Action<MazeTile> onStep)
        {
            foreach (MazeTile tile in path)
            {
                while (transform.position != tile.PawnAnchor.position)
                {
                    transform.position = Vector3.MoveTowards(
                        transform.position, tile.PawnAnchor.position, _moveSpeed * Time.deltaTime);
                    yield return null;
                }

                AttachTo(tile);
                onStep?.Invoke(tile); 
            }

            onArrived?.Invoke();
        }
    }
}
