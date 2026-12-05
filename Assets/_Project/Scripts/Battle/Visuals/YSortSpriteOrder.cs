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

        public void Configure(int baseOrder, int offset)
        {
            baseSortingOrder = baseOrder;
            sortingOffset = offset;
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

            int yOrder = -Mathf.RoundToInt(transform.position.y * yPrecision);
            _spriteRenderer.sortingOrder = baseSortingOrder + yOrder + sortingOffset;
        }
    }
}
