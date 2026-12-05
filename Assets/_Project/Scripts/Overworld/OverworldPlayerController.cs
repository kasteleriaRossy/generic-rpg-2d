using RpgProject.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RpgProject.Overworld
{
    /// <summary>
    /// Top-down 8-direction Overworld player controller using Unity 6 Rigidbody2D.linearVelocity
    /// and the modern Input System (WASD, Arrow Keys, and Gamepad Left Stick).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class OverworldPlayerController : MonoBehaviour
    {
        [Tooltip("Velocidade de caminhada no Overworld (unidades por segundo).")]
        [Min(0.5f)]
        [SerializeField] private float moveSpeed = 4.6f;

        [Tooltip("SpriteRenderer filho do personagem (usado para flip horizontal e leve balanço ao caminhar).")]
        [SerializeField] private SpriteRenderer visualRenderer;

        private Rigidbody2D _rb;
        private Vector2 _moveInput;
        private Vector3 _visualBaseLocalPos;
        private float _walkAnimTime;

        public void ConfigureVisual(SpriteRenderer renderer)
        {
            visualRenderer = renderer;
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            if (visualRenderer != null)
            {
                _visualBaseLocalPos = visualRenderer.transform.localPosition;
            }
        }

        private void Update()
        {
            if (GameSessionManager.Instance != null && GameSessionManager.Instance.IsTransitioning)
            {
                _moveInput = Vector2.zero;
                return;
            }

            _moveInput = ReadMovementInput();

            if (visualRenderer != null)
            {
                if (_moveInput.x < -0.05f)
                {
                    visualRenderer.flipX = true;
                }
                else if (_moveInput.x > 0.05f)
                {
                    visualRenderer.flipX = false;
                }

                // Subtle retro step bobbing while moving
                if (_moveInput.sqrMagnitude > 0.01f)
                {
                    _walkAnimTime += Time.deltaTime * 13f;
                    float bob = Mathf.Abs(Mathf.Sin(_walkAnimTime)) * 0.08f;
                    visualRenderer.transform.localPosition = _visualBaseLocalPos + new Vector3(0f, bob, 0f);
                }
                else
                {
                    _walkAnimTime = 0f;
                    visualRenderer.transform.localPosition = _visualBaseLocalPos;
                }

                // Subtle blink while post-flee encounter immunity is active
                bool immune = GameSessionManager.Instance != null && GameSessionManager.Instance.IsEncounterImmune;
                Color c = visualRenderer.color;
                c.a = immune ? (Mathf.PingPong(Time.unscaledTime * 10f, 1f) > 0.4f ? 1f : 0.45f) : 1f;
                visualRenderer.color = c;
            }
        }

        private void FixedUpdate()
        {
            _rb.linearVelocity = _moveInput * moveSpeed;
        }

        private static Vector2 ReadMovementInput()
        {
            Vector2 input = Vector2.zero;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1f;
            }

            Gamepad gp = Gamepad.current;
            if (gp != null)
            {
                Vector2 stick = gp.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.04f)
                {
                    input += stick;
                }
                else
                {
                    Vector2 dpad = gp.dpad.ReadValue();
                    if (dpad.sqrMagnitude > 0.04f)
                    {
                        input += dpad;
                    }
                }
            }

            return input.sqrMagnitude > 1f ? input.normalized : input;
        }
    }
}
