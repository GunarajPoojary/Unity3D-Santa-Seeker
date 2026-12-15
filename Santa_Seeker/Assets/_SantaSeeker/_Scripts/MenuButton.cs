using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SantaSeeker
{
    public class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private Image _fill;
        [SerializeField] private float _hoverScale = 1.07f;
        [SerializeField] private float _pressScale = 0.94f;

        private Color _baseColor;
        private Color _hoverColor;
        private bool _isHovered;

        public void Configure(Image fill)
        {
            _fill = fill;
        }

        private void Awake()
        {
            if (_fill == null) return;

            _baseColor = _fill.color;
            _hoverColor = Color.Lerp(_baseColor, Color.white, 0.25f);
        }

        private void OnDisable()
        {
            _isHovered = false;
            transform.DOKill();
            transform.localScale = Vector3.one;

            if (_fill == null) return;
            _fill.DOKill();
            _fill.color = _baseColor;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _isHovered = true;
            transform.DOKill();
            transform.DOScale(_hoverScale, 0.15f).SetEase(Ease.OutBack).SetLink(gameObject);

            if (_fill == null) return;
            _fill.DOKill();
            _fill.DOColor(_hoverColor, 0.15f).SetLink(gameObject);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            transform.DOKill();
            transform.DOScale(1f, 0.15f).SetEase(Ease.OutQuad).SetLink(gameObject);

            if (_fill == null) return;
            _fill.DOKill();
            _fill.DOColor(_baseColor, 0.15f).SetLink(gameObject);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            transform.DOKill();
            transform.DOScale(_pressScale, 0.07f).SetLink(gameObject);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            transform.DOKill();
            transform.DOScale(_isHovered ? _hoverScale : 1f, 0.12f).SetEase(Ease.OutBack).SetLink(gameObject);
        }
    }
}