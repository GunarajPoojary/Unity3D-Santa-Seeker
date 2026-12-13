using DG.Tweening;
using UnityEngine;

namespace SantaSeeker
{
    public class Treasure : MonoBehaviour
    {
        [SerializeField] private Sprite _icon;
        [SerializeField] private string _displayName = "treasure";

        [Header("Spawn")]
        [SerializeField] private float _spawnDropHeight = 0.45f;
        [SerializeField] private float _spawnDuration = 0.55f;

        [Header("Idle")]
        [SerializeField] private float _bobHeight = 0.09f;
        [SerializeField] private float _bobDuration = 1.2f;
        [Tooltip("Seconds for one full turn. 0 disables spinning.")]
        [SerializeField] private float _spinSeconds = 7f;
        [SerializeField] private float _breatheAmount = 0.05f;
        [SerializeField] private float _breatheDuration = 1.6f;

        [Header("Glow on the ground")]
        [SerializeField] private Color _glowColor = new Color(1f, 0.82f, 0.3f, 0.6f);
        [SerializeField] private float _glowRadius = 0.4f;
        [Tooltip("Height of the glow relative to the tile anchor. Lower it if it floats, raise it if it clips the path.")]
        [SerializeField] private float _glowOffsetY = -0.02f;

        [Header("Sparkles")]
        [SerializeField] private Color _sparkleColor = new Color(1f, 0.85f, 0.35f, 1f);
        [SerializeField] private float _sparkleRate = 8f;
        [SerializeField] private float _sparkleRadius = 0.25f;

        [Header("Collect")]
        [SerializeField] private float _collectRise = 0.6f;
        [SerializeField] private float _collectDuration = 0.45f;
        [SerializeField] private int _burstCount = 35;

        // shared by every treasure
        private static Texture2D _softTexture;
        private static Material _sparkleMaterial;
        private static Mesh _glowMesh;

        private bool _isCollected;
        private Vector3 _baseScale;
        private Vector3 _restPosition;

        private Transform _glow;
        private Material _glowMaterial;
        private ParticleSystem _sparkles;

        private Sequence _spawnSequence;
        private Tween _bobTween;
        private Tween _spinTween;
        private Tween _breatheTween;
        private Tween _glowScaleTween;
        private Tween _glowFadeTween;

        public Sprite Icon { get { return _icon; } }
        public string DisplayName { get { return _displayName; } }

        #region Unity API Methods

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        // The board attaches the treasure to a tile first, then activates it.
        private void OnEnable()
        {
            if (_isCollected) return;

            _restPosition = transform.localPosition;

            EnsureGlow();
            EnsureSparkles();
            PlaySpawn();
        }

        private void OnDisable()
        {
            KillIdleTweens();
            KillTween(ref _glowScaleTween);
            KillTween(ref _glowFadeTween);
            if (_spawnSequence != null && _spawnSequence.IsActive()) _spawnSequence.Kill();
            _spawnSequence = null;
        }

        private void OnDestroy()
        {
            if (_glow != null) Destroy(_glow.gameObject);
            if (_glowMaterial != null) Destroy(_glowMaterial);
        }

        #endregion

        public void Collect()
        {
            if (_isCollected) return;
            _isCollected = true;

            KillIdleTweens();
            if (_spawnSequence != null && _spawnSequence.IsActive()) _spawnSequence.Kill();
            StopSparkleLoop();
            PlayGlowOut();

            // hop up, spin and swell, burst into sparkles, then shrink away
            Sequence collect = DOTween.Sequence().SetLink(gameObject);
            collect.Append(transform.DOLocalMoveY(_restPosition.y + _collectRise, _collectDuration * 0.7f).SetEase(Ease.OutQuad));
            collect.Join(transform.DOLocalRotate(new Vector3(0f, 540f, 0f), _collectDuration, RotateMode.FastBeyond360)
                .SetRelative().SetEase(Ease.OutQuad));
            collect.Join(transform.DOScale(_baseScale * 1.35f, _collectDuration * 0.7f).SetEase(Ease.OutQuad));
            collect.AppendCallback(PlayBurst);
            collect.Append(transform.DOScale(0f, _collectDuration * 0.35f).SetEase(Ease.InBack));
            collect.OnComplete(() => Destroy(gameObject));
        }

        #region Spawn and idle

        private void PlaySpawn()
        {
            KillIdleTweens();
            if (_spawnSequence != null && _spawnSequence.IsActive()) _spawnSequence.Kill();

            transform.localScale = Vector3.zero;
            transform.localPosition = _restPosition + Vector3.up * _spawnDropHeight;

            _spawnSequence = DOTween.Sequence().SetLink(gameObject);
            _spawnSequence.Append(transform.DOScale(_baseScale, _spawnDuration * 0.7f).SetEase(Ease.OutBack));
            _spawnSequence.Join(transform.DOLocalMoveY(_restPosition.y, _spawnDuration).SetEase(Ease.OutBounce));
            _spawnSequence.OnComplete(StartIdle);

            // glow pops in with the treasure
            _glow.localScale = Vector3.zero;
            _glowMaterial.color = _glowColor;
            KillTween(ref _glowScaleTween);
            _glowScaleTween = _glow.DOScale(_glowRadius, _spawnDuration).SetEase(Ease.OutBack).SetLink(_glow.gameObject);

            _sparkles.Play();
        }

        private void StartIdle()
        {
            _bobTween = transform.DOLocalMoveY(_restPosition.y + _bobHeight, _bobDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(gameObject);

            if (_spinSeconds > 0f)
            {
                _spinTween = transform.DOLocalRotate(new Vector3(0f, 360f, 0f), _spinSeconds, RotateMode.FastBeyond360)
                    .SetEase(Ease.Linear)
                    .SetLoops(-1, LoopType.Restart)
                    .SetLink(gameObject);
            }

            _breatheTween = transform.DOScale(_baseScale * (1f + _breatheAmount), _breatheDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(gameObject);

            // the glow breathes out of sync with the bob
            KillTween(ref _glowScaleTween);
            _glowScaleTween = _glow.DOScale(_glowRadius * 1.18f, _breatheDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(_glow.gameObject);

            KillTween(ref _glowFadeTween);
            _glowFadeTween = _glowMaterial.DOFade(_glowColor.a * 0.5f, _breatheDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(_glow.gameObject);
        }

        private void KillIdleTweens()
        {
            KillTween(ref _bobTween);
            KillTween(ref _spinTween);
            KillTween(ref _breatheTween);
        }

        #endregion

        #region Glow

        private void EnsureGlow()
        {
            if (_glow != null) return;

            var go = new GameObject("TreasureGlow");
            // child of the tile anchor, so it stays on the ground while the treasure bobs
            Transform parent = transform.parent != null ? transform.parent : transform;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, _glowOffsetY, 0f);
            _glow = go.transform;

            go.AddComponent<MeshFilter>().sharedMesh = GetGlowMesh();
            MeshRenderer meshRenderer = go.AddComponent<MeshRenderer>();

            _glowMaterial = new Material(Shader.Find("Sprites/Default")) { name = "TreasureGlowMaterial" };
            _glowMaterial.mainTexture = GetSoftTexture();
            _glowMaterial.color = _glowColor;
            meshRenderer.sharedMaterial = _glowMaterial;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
        }

        private void PlayGlowOut()
        {
            if (_glow == null) return;

            KillTween(ref _glowScaleTween);
            KillTween(ref _glowFadeTween);

            GameObject glow = _glow.gameObject;
            _glowScaleTween = _glow.DOScale(_glowRadius * 2.2f, 0.4f).SetEase(Ease.OutQuad);
            _glowFadeTween = _glowMaterial.DOFade(0f, 0.4f).OnComplete(() => Destroy(glow));
        }

        // flat quad facing up, half-size 1 so localScale equals the radius
        private static Mesh GetGlowMesh()
        {
            if (_glowMesh != null) return _glowMesh;

            _glowMesh = new Mesh { name = "TreasureGlowQuad" };
            _glowMesh.vertices = new[]
            {
                new Vector3(-1f, 0f, -1f), new Vector3(1f, 0f, -1f),
                new Vector3(1f, 0f, 1f), new Vector3(-1f, 0f, 1f),
            };
            _glowMesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            _glowMesh.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 }; // both sides
            _glowMesh.RecalculateNormals();
            _glowMesh.RecalculateBounds();
            return _glowMesh;
        }

        #endregion

        #region Sparkles

        private void EnsureSparkles()
        {
            if (_sparkles != null) return;

            var go = new GameObject("TreasureSparkles");
            go.transform.SetParent(transform, false);
            _sparkles = go.AddComponent<ParticleSystem>();
            _sparkles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = _sparkles.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.1f);
            main.startColor = new ParticleSystem.MinMaxGradient(_sparkleColor, Color.white);
            main.gravityModifier = -0.04f; // drift upwards
            main.maxParticles = 200;

            ParticleSystem.EmissionModule emission = _sparkles.emission;
            emission.rateOverTime = _sparkleRate;

            ParticleSystem.ShapeModule shape = _sparkles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = _sparkleRadius;

            // fade in and out
            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = _sparkles.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(fade);

            // shrink while fading
            ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = _sparkles.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            ParticleSystemRenderer particleRenderer = go.GetComponent<ParticleSystemRenderer>();
            particleRenderer.sharedMaterial = GetSparkleMaterial();
            particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            particleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            particleRenderer.receiveShadows = false;
        }

        private void StopSparkleLoop()
        {
            if (_sparkles == null) return;

            _sparkles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }

        // Detach the sparkles so they keep flying after the treasure shrinks away.
        private void PlayBurst()
        {
            if (_sparkles == null) return;

            Transform sparkleTransform = _sparkles.transform;
            sparkleTransform.SetParent(null, true);

            ParticleSystem.MainModule main = _sparkles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.13f);
            main.gravityModifier = 0.6f; // sparkles fall back down

            ParticleSystem.ShapeModule shape = _sparkles.shape;
            shape.radius = 0.05f;

            _sparkles.Emit(_burstCount);
            Destroy(sparkleTransform.gameObject, 1.5f);
        }

        private static Material GetSparkleMaterial()
        {
            if (_sparkleMaterial == null)
            {
                _sparkleMaterial = new Material(Shader.Find("Sprites/Default")) { name = "TreasureSparkleMaterial" };
                _sparkleMaterial.mainTexture = GetSoftTexture();
            }

            return _sparkleMaterial;
        }

        #endregion

        // soft round gradient, used for sparkles and the ground glow
        private static Texture2D GetSoftTexture()
        {
            if (_softTexture != null) return _softTexture;

            const int size = 64;
            _softTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "SoftCircle",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float alpha = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    _softTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
                }
            }

            _softTexture.Apply();
            return _softTexture;
        }

        private static void KillTween(ref Tween tween)
        {
            if (tween != null && tween.IsActive()) tween.Kill();
            tween = null;
        }
    }
}