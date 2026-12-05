using RpgProject.Core;
using UnityEngine;

namespace RpgProject.Battle.Data
{
    /// <summary>
    /// Data definition for a consumable battle item (potions, tonics, etc.).
    /// </summary>
    [CreateAssetMenu(fileName = "Item_New", menuName = "RPG/Battle/Item Data")]
    public sealed class ItemDataSO : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Identificador único do item.")]
        [SerializeField] private string itemId;

        [Tooltip("Nome exibido no menu de Itens.")]
        [SerializeField] private string displayName = "Potion";

        [Tooltip("Descrição curta do efeito.")]
        [TextArea(1, 2)]
        [SerializeField] private string description;

        [Tooltip("Ícone do item.")]
        [SerializeField] private Sprite icon;

        [Header("Effects")]
        [Tooltip("Escopo de alvo do item.")]
        [SerializeField] private TargetScope targetScope = TargetScope.SingleAlly;

        [Tooltip("Quantidade de HP restaurada.")]
        [Min(0)]
        [SerializeField] private int hpRestore;

        [Tooltip("Quantidade de MP restaurada.")]
        [Min(0)]
        [SerializeField] private int mpRestore;

        public string ItemId => itemId;
        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public TargetScope TargetScope => targetScope;
        public int HpRestore => hpRestore;
        public int MpRestore => mpRestore;

        public void Configure(
            string id,
            string nameText,
            string desc,
            TargetScope scope,
            int hp,
            int mp,
            Sprite itemIcon = null)
        {
            itemId = id;
            displayName = nameText;
            description = desc;
            targetScope = scope;
            hpRestore = hp;
            mpRestore = mp;
            icon = itemIcon;
        }
    }
}
