using UnityEngine;

namespace RpgProject.Battle.Visuals
{
    /// <summary>
    /// Plays a one-shot pixel-art VFX sprite sequence at a world position and self-destructs on completion.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class OneShotSpriteVfx : MonoBehaviour
    {
        private SpriteRenderer _spriteRenderer;
        private Sprite[] _frames;
        private float _frameDuration;
        private float _timer;
        private int _frameIndex;

        public static OneShotSpriteVfx Spawn(
            Vector3 worldPos,
            Sprite[] frames,
            Color tint,
            float fps = 16f,
            float scale = 1.25f,
            int sortingOrder = 360)
        {
            if (frames == null || frames.Length == 0)
            {
                return null;
            }

            GameObject go = new("BattleVfx_OneShot");
            go.transform.position = worldPos;
            go.transform.localScale = Vector3.one * scale;

            OneShotSpriteVfx vfx = go.AddComponent<OneShotSpriteVfx>();
            vfx.Play(frames, tint, fps, sortingOrder);
            return vfx;
        }

        private void Play(Sprite[] frames, Color tint, float fps, int sortingOrder)
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _frames = frames;
            _frameDuration = 1f / Mathf.Max(1f, fps);
            _frameIndex = 0;
            _timer = 0f;

            _spriteRenderer.sprite = _frames[0];
            _spriteRenderer.color = tint;
            _spriteRenderer.sortingOrder = sortingOrder;
        }

        private void Update()
        {
            if (_frames == null || _frames.Length == 0)
            {
                Destroy(gameObject);
                return;
            }

            _timer += Time.deltaTime;
            if (_timer < _frameDuration)
            {
                return;
            }

            _timer -= _frameDuration;
            _frameIndex++;

            if (_frameIndex >= _frames.Length)
            {
                Destroy(gameObject);
                return;
            }

            _spriteRenderer.sprite = _frames[_frameIndex];
        }
    }
}
