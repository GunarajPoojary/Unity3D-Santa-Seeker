using System.Collections;
using UnityEngine;

namespace SantaSeeker
{
    public class Treasure : MonoBehaviour
    {
        private bool _isCollected;

        public void Collect()
        {
            if (_isCollected) return;
            _isCollected = true;

            Destroy(gameObject);
        }
    }
}