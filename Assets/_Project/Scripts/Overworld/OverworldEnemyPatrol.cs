using RpgProject.Battle.Data;
using RpgProject.Battle.Visuals;
using RpgProject.Core;
using UnityEngine;

namespace RpgProject.Overworld
{
    /// <summary>
    /// Visible patrolling Overworld enemy that chases nearby players and launches its assigned
    /// BattleEncounterSO upon 2D trigger contact. Automatically hides if already defeated.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class OverworldEnemyPatrol : MonoBehaviour
    {
        [Header("Encounter")]
        [Tooltip("ID único deste inimigo no mapa (usado para não renascer após ser derrotado).")]
        [SerializeField] private string encounterInstanceId = "enemy_01";

        [Tooltip("Encontro de batalha carregado ao encostar neste inimigo.")]
        [SerializeField] private BattleEncounterSO encounterData;

        [Header("Patrol & Chase")]
        [SerializeField] private Vector2[] patrolOffsets = { new(-1.5f, 0f), new(1.5f, 0f) };
        [SerializeField] private float patrolSpeed = 1.65f;
        [SerializeField] private float chaseSpeed = 2.75f;
        [SerializeField] private float aggroRadius = 3.2f;
        [SerializeField] private float leashRadius = 5.5f;

        [Header("Visual")]
        [SerializeField] private SpriteRenderer visualRenderer;
        [SerializeField] private AudioClip alertSfx;

        private Vector3 _homePosition;
        private int _waypointIndex;
        private Transform _playerTransform;
        private bool _triggered;
        private float _bobTimer;
        private Vector3 _visualBasePos;

        public void Configure(
            string instanceId,
            BattleEncounterSO encounter,
            Vector2[] offsets,
            SpriteRenderer renderer,
            float speedPatrol,
            float speedChase,
            float aggro,
            AudioClip alertClip = null)
        {
            encounterInstanceId = instanceId;
            encounterData = encounter;
            patrolOffsets = offsets;
            visualRenderer = renderer;
            patrolSpeed = speedPatrol;
            chaseSpeed = speedChase;
            aggroRadius = aggro;
            alertSfx = alertClip;
        }

        private void Awake()
        {
            _homePosition = transform.position;
            if (visualRenderer != null)
            {
                _visualBasePos = visualRenderer.transform.localPosition;
            }
        }

        private void Start()
        {
            if (GameSessionManager.Instance != null && GameSessionManager.Instance.IsEnemyDefeated(encounterInstanceId))
            {
                gameObject.SetActive(false);
                return;
            }

            OverworldPlayerController player = FindAnyObjectByType<OverworldPlayerController>();
            if (player != null)
            {
                _playerTransform = player.transform;
            }
        }

        private void Update()
        {
            if (_triggered || (GameSessionManager.Instance != null && GameSessionManager.Instance.IsTransitioning))
            {
                return;
            }

            Vector3 targetPos = ComputeNextTargetPosition(out bool isChasing);
            Vector3 toTarget = targetPos - transform.position;
            toTarget.z = 0f;

            float speed = isChasing ? chaseSpeed : patrolSpeed;
            if (toTarget.sqrMagnitude > 0.02f)
            {
                Vector3 dir = toTarget.normalized;
                transform.position += dir * (speed * Time.deltaTime);

                if (visualRenderer != null)
                {
                    if (dir.x < -0.05f) visualRenderer.flipX = true;
                    else if (dir.x > 0.05f) visualRenderer.flipX = false;

                    _bobTimer += Time.deltaTime * (isChasing ? 14f : 8f);
                    float bob = Mathf.Abs(Mathf.Sin(_bobTimer)) * 0.08f;
                    visualRenderer.transform.localPosition = _visualBasePos + new Vector3(0f, bob, 0f);
                }
            }
            else if (!isChasing && patrolOffsets != null && patrolOffsets.Length > 0)
            {
                _waypointIndex = (_waypointIndex + 1) % patrolOffsets.Length;
            }
        }

        private Vector3 ComputeNextTargetPosition(out bool isChasing)
        {
            isChasing = false;
            bool playerImmune = GameSessionManager.Instance != null && GameSessionManager.Instance.IsEncounterImmune;

            if (!playerImmune && _playerTransform != null)
            {
                float distToPlayer = Vector2.Distance(transform.position, _playerTransform.position);
                float distFromHome = Vector2.Distance(transform.position, _homePosition);
                if (distToPlayer <= aggroRadius && distFromHome <= leashRadius)
                {
                    isChasing = true;
                    return _playerTransform.position;
                }
            }

            if (patrolOffsets == null || patrolOffsets.Length == 0)
            {
                return _homePosition;
            }

            Vector2 offset = patrolOffsets[_waypointIndex];
            return _homePosition + new Vector3(offset.x, offset.y, 0f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_triggered || encounterData == null)
            {
                return;
            }

            if (GameSessionManager.Instance != null &&
                (GameSessionManager.Instance.IsEncounterImmune || GameSessionManager.Instance.IsTransitioning))
            {
                return;
            }

            OverworldPlayerController player = other.GetComponent<OverworldPlayerController>();
            if (player == null)
            {
                return;
            }

            _triggered = true;

            if (alertSfx != null)
            {
                AudioSource.PlayClipAtPoint(alertSfx, transform.position, 0.7f);
            }

            DamagePopup.Spawn(transform.position + Vector3.up * 0.9f, "!", new Color(1f, 0.90f, 0.24f, 1f), null, 0.85f);

            GameSessionManager session = GameSessionManager.GetOrCreate();
            session.StartBattleFromOverworld(encounterInstanceId, encounterData, player.transform.position);
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 origin = Application.isPlaying ? _homePosition : transform.position;

            Gizmos.color = new Color(1f, 0.35f, 0.35f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, aggroRadius);

            if (patrolOffsets != null && patrolOffsets.Length > 0)
            {
                Gizmos.color = new Color(1f, 0.9f, 0.25f, 0.85f);
                for (int i = 0; i < patrolOffsets.Length; i++)
                {
                    Vector3 wp = origin + new Vector3(patrolOffsets[i].x, patrolOffsets[i].y, 0f);
                    Gizmos.DrawWireSphere(wp, 0.16f);
                    Vector3 next = origin + new Vector3(patrolOffsets[(i + 1) % patrolOffsets.Length].x, patrolOffsets[(i + 1) % patrolOffsets.Length].y, 0f);
                    Gizmos.DrawLine(wp, next);
                }
            }
        }
    }
}
