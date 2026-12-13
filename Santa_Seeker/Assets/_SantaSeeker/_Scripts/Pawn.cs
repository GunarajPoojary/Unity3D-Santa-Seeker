using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace SantaSeeker
{
    public class Pawn : MonoBehaviour
    {
        [Header("Jump")]
        [SerializeField] private float _jumpDuration = 0.32f;
        [SerializeField] private float _jumpHeight = 0.3f;

        [Header("Facing")]
        [SerializeField] private float _turnDuration = 0.15f;
        [Tooltip("Extra Y rotation if your character model doesn't face +Z by default.")]
        [SerializeField] private float _modelYawOffset = 0f;

        [Header("Landing squash")]
        [SerializeField] private float _landPunch = 0.12f;
        [SerializeField] private float _landPunchDuration = 0.2f;

        private MazeTile _tile;
        private Tween _jumpTween;
        private Tween _turnTween;
        private Vector3 _baseScale;

        public Vector2Int CurrentCell { get { return _tile.CurrentCell; } }

        public MazeTile CurrentTile { get { return _tile; } }

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        private void OnDisable()
        {
            KillTween(ref _jumpTween);
            KillTween(ref _turnTween);
        }

        public void AttachTo(MazeTile tile)
        {
            _tile = tile;
            transform.SetParent(tile.PawnAnchor);
            transform.localPosition = Vector3.zero;
        }

        public void Walk(IReadOnlyList<MazeTile> path, Action onArrived, Action<MazeTile> onStep = null)
        {
            // copy: the caller reuses its list for the next walk
            var steps = new List<MazeTile>(path);
            JumpToStep(steps, 0, onArrived, onStep);
        }

        private void JumpToStep(List<MazeTile> steps, int index, Action onArrived, Action<MazeTile> onStep)
        {
            if (index >= steps.Count)
            {
                onArrived?.Invoke();
                return;
            }

            MazeTile tile = steps[index];
            Vector3 start = transform.position;

            FaceTowards(tile.PawnAnchor.position - start);

            // The target is read every frame, because tiles may still be settling
            // (for example, lowering after being highlighted).
            float progress = 0f;
            KillTween(ref _jumpTween);
            _jumpTween = DOTween.To(() => progress, value =>
                {
                    progress = value;
                    Vector3 position = Vector3.Lerp(start, tile.PawnAnchor.position, value);
                    position.y += Mathf.Sin(value * Mathf.PI) * _jumpHeight;
                    transform.position = position;
                }, 1f, _jumpDuration)
                .SetEase(Ease.Linear)
                .SetLink(gameObject)
                .OnComplete(() =>
                {
                    AttachTo(tile);
                    PlayLandSquash();
                    onStep?.Invoke(tile);
                    JumpToStep(steps, index + 1, onArrived, onStep);
                });
        }

        private void FaceTowards(Vector3 worldDirection)
        {
            worldDirection.y = 0f;
            if (worldDirection.sqrMagnitude < 0.0001f) return;

            Quaternion target = Quaternion.LookRotation(worldDirection.normalized, Vector3.up)
                                * Quaternion.Euler(0f, _modelYawOffset, 0f);

            KillTween(ref _turnTween);
            _turnTween = transform.DORotateQuaternion(target, _turnDuration)
                .SetEase(Ease.OutQuad)
                .SetLink(gameObject);
        }

        private void PlayLandSquash()
        {
            transform.DOKill(true); // finish a previous squash so scale never drifts
            transform.localScale = _baseScale;
            transform.DOPunchScale(new Vector3(_landPunch, -_landPunch, _landPunch), _landPunchDuration, 1, 0.5f)
                .SetLink(gameObject);
        }

        private static void KillTween(ref Tween tween)
        {
            if (tween != null && tween.IsActive()) tween.Kill();
            tween = null;
        }
    }
}