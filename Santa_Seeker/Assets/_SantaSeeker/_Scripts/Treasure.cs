using UnityEngine;

namespace SantaSeeker
{
    public class Treasure : MonoBehaviour
    {
        [SerializeField] private Sprite _icon;
        [SerializeField] private string _displayName = "treasure";
        private bool _isCollected;

        public Sprite Icon { get { return _icon; } }
        public string DisplayName { get { return _displayName; } }

        public void Collect()
        {
            if (_isCollected) return;
            _isCollected = true;

            Destroy(gameObject);
        }
    }
}