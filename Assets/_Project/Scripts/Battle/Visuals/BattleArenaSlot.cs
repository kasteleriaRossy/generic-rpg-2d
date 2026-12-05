using RpgProject.Core;
using UnityEngine;

namespace RpgProject.Battle.Visuals
{
    /// <summary>
    /// Marks a standing position in the battle arena for either a hero or an enemy.
    /// </summary>
    public sealed class BattleArenaSlot : MonoBehaviour
    {
        [Tooltip("Lado da arena ao qual este slot pertence (Heróis à direita, Inimigos à esquerda).")]
        [SerializeField] private TeamSide teamSide = TeamSide.Heroes;

        [Tooltip("Índice do slot na formação (0, 1, 2...).")]
        [Min(0)]
        [SerializeField] private int slotIndex;

        public TeamSide TeamSide => teamSide;
        public int SlotIndex => slotIndex;

        public void Configure(TeamSide side, int index)
        {
            teamSide = side;
            slotIndex = index;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = teamSide == TeamSide.Heroes
                ? new Color(0.2f, 0.85f, 1f, 0.85f)
                : new Color(1f, 0.35f, 0.35f, 0.85f);

            Gizmos.DrawWireSphere(transform.position, 0.25f);
            Gizmos.DrawLine(transform.position + Vector3.left * 0.4f, transform.position + Vector3.right * 0.4f);
        }
    }
}
