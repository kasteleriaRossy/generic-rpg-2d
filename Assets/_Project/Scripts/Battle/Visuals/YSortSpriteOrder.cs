using UnityEngine;

namespace RpgProject.Battle.Visuals
{
    /// <summary>
    /// Automatically sorts 2D sprites by their vertical Y position so lower units render in front.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class YSortSpriteOrder : MonoBehaviour
    {
        [Tooltip("Ordem base de renderização na arena (mantenha acima do fundo).")]
        [SerializeField] private int baseSortingOrder = 100;

        [Tooltip("Ajuste fino opcional (ex: -1 para sombra ficar atrás do personagem).")]
        [SerializeField] private int sortingOffset = 0;

        [Tooltip("Multiplicador de precisão para converter posição Y em Sorting Order.")]
        [SerializeField] private float yPrecision = 10f;

        [Tooltip("Transform de referência no chão para ordenação (evita erro em unidades voadoras).")]
        [SerializeField] private Transform sortReference;

        private SpriteRenderer _spriteRenderer;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            UpdateSortingOrder();
        }

        private void LateUpdate()
        {
            UpdateSortingOrder();
        }

        public void Configure(int baseOrder, int offset, Transform reference = null)
        {
            baseSortingOrder = baseOrder;
            sortingOffset = offset;
            sortReference = reference;
            UpdateSortingOrder();
        }

        private void UpdateSortingOrder()
        {
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (_spriteRenderer == null)
            {
                return;
            }

            float referenceY = sortReference != null ? sortReference.position.y : transform.position.y;
            int yOrder = -Mathf.RoundToInt(referenceY * yPrecision);
            _spriteRenderer.sortingOrder = baseSortingOrder + yOrder + sortingOffset;
        }
    }
}
