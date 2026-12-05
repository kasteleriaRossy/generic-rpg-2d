using System;
using System.Collections.Generic;
using UnityEngine;

namespace RpgProject.Battle.Visuals
{
    /// <summary>
    /// Lightweight frame-by-frame sprite sheet animator for 2D battle combatants.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpriteSheetAnimator : MonoBehaviour
    {
        [Serializable]
        public struct SpriteAnimationClip
        {
            [Tooltip("Nome da animação (ex: Idle, Attack, Guard, Cast, Hit).")]
            public string Name;

            [Tooltip("Frames fatiados da sprite sheet em ordem de reprodução.")]
            public Sprite[] Frames;

            [Tooltip("Velocidade da animação em quadros por segundo.")]
            [Min(1f)]
            public float FramesPerSecond;

            [Tooltip("Se marcado, a animação repete continuamente (ideal para Idle).")]
            public bool Loop;
        }

        [Header("Clips")]
        [Tooltip("Lista de animações disponíveis para esta unidade.")]
        [SerializeField] private List<SpriteAnimationClip> clips = new();

        [Tooltip("Nome do clip reproduzido automaticamente ao iniciar.")]
        [SerializeField] private string defaultClipName = "Idle";

        private SpriteRenderer _spriteRenderer;
        private readonly Dictionary<string, int> _clipLookup = new(StringComparer.OrdinalIgnoreCase);

        private int _activeClipIndex = -1;
        private int _currentFrameIndex;
        private float _frameTimer;
        private Action _onClipCompleted;

        public string CurrentClipName => _activeClipIndex >= 0 && _activeClipIndex < clips.Count
            ? clips[_activeClipIndex].Name
            : string.Empty;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            RebuildLookup();
        }

        private void Start()
        {
            if (!string.IsNullOrEmpty(defaultClipName) && HasClip(defaultClipName))
            {
                Play(defaultClipName);
            }
            else if (clips.Count > 0)
            {
                Play(clips[0].Name);
            }
        }

        private void Update()
        {
            if (_activeClipIndex < 0 || _activeClipIndex >= clips.Count)
            {
                return;
            }

            SpriteAnimationClip clip = clips[_activeClipIndex];
            if (clip.Frames == null || clip.Frames.Length <= 1)
            {
                return;
            }

            float frameDuration = 1f / Mathf.Max(1f, clip.FramesPerSecond);
            _frameTimer += Time.deltaTime;

            if (_frameTimer < frameDuration)
            {
                return;
            }

            _frameTimer -= frameDuration;
            int nextFrame = _currentFrameIndex + 1;

            if (nextFrame >= clip.Frames.Length)
            {
                if (clip.Loop)
                {
                    _currentFrameIndex = 0;
                    ApplyCurrentFrame(clip);
                }
                else
                {
                    Action callback = _onClipCompleted;
                    _onClipCompleted = null;
                    callback?.Invoke();
                }
            }
            else
            {
                _currentFrameIndex = nextFrame;
                ApplyCurrentFrame(clip);
            }
        }

        public bool HasClip(string clipName)
        {
            if (_clipLookup.Count != clips.Count)
            {
                RebuildLookup();
            }

            return !string.IsNullOrEmpty(clipName) && _clipLookup.ContainsKey(clipName);
        }

        public void Play(string clipName, Action onCompleted = null)
        {
            if (_clipLookup.Count != clips.Count)
            {
                RebuildLookup();
            }

            if (string.IsNullOrEmpty(clipName) || !_clipLookup.TryGetValue(clipName, out int index))
            {
                onCompleted?.Invoke();
                return;
            }

            _activeClipIndex = index;
            _currentFrameIndex = 0;
            _frameTimer = 0f;
            _onClipCompleted = onCompleted;

            ApplyCurrentFrame(clips[index]);
        }

        public void PlayIdle()
        {
            Play(defaultClipName);
        }

        public void SetClips(List<SpriteAnimationClip> newClips, string idleName = "Idle")
        {
            clips = newClips ?? new List<SpriteAnimationClip>();
            defaultClipName = idleName;
            RebuildLookup();
        }

        private void RebuildLookup()
        {
            _clipLookup.Clear();
            for (int i = 0; i < clips.Count; i++)
            {
                string clipName = clips[i].Name;
                if (!string.IsNullOrEmpty(clipName) && !_clipLookup.ContainsKey(clipName))
                {
                    _clipLookup.Add(clipName, i);
                }
            }
        }

        private void ApplyCurrentFrame(SpriteAnimationClip clip)
        {
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (clip.Frames != null && _currentFrameIndex >= 0 && _currentFrameIndex < clip.Frames.Length)
            {
                _spriteRenderer.sprite = clip.Frames[_currentFrameIndex];
            }
        }
    }
}
