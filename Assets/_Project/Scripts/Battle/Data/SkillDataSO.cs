using RpgProject.Core;
using UnityEngine;

namespace RpgProject.Battle.Data
{
    /// <summary>
    /// Data definition for a basic attack, spell, or healing skill.
    /// </summary>
    [CreateAssetMenu(fileName = "Skill_New", menuName = "RPG/Battle/Skill Data")]
    public sealed class SkillDataSO : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Identificador único interno da habilidade.")]
        [SerializeField] private string skillId;

        [Tooltip("Nome exibido nos menus de combate.")]
        [SerializeField] private string displayName = "Attack";

        [Tooltip("Descrição curta exibida no menu.")]
        [TextArea(1, 3)]
        [SerializeField] private string description;

        [Tooltip("Ícone opcional da habilidade.")]
        [SerializeField] private Sprite icon;

        [Header("Combat Rules")]
        [Tooltip("Custo de MP para usar a habilidade (0 para ataque básico).")]
        [Min(0)]
        [SerializeField] private int mpCost;

        [Tooltip("Categoria define qual atributo escala o efeito (Ataque Físico, Mágico ou Cura).")]
        [SerializeField] private SkillCategory category = SkillCategory.Physical;

        [Tooltip("Elemento usado para checar fraquezas e resistências.")]
        [SerializeField] private ElementType element = ElementType.Physical;

        [Tooltip("Quem pode ser alvo desta habilidade.")]
        [SerializeField] private TargetScope targetScope = TargetScope.SingleEnemy;

        [Tooltip("Multiplicador de poder (ex: 1.0 = ataque normal, 1.5 = golpe forte, 45 = base de cura).")]
        [Min(0.1f)]
        [SerializeField] private float power = 1f;

        [Tooltip("Marca se este é o ataque básico padrão da unidade.")]
        [SerializeField] private bool isBasicAttack;

        [Header("Presentation")]
        [Tooltip("Nome do clip no SpriteSheetAnimator (ex: Attack, Cast, Special).")]
        [SerializeField] private string animationClipName = "Attack";

        public string SkillId => skillId;
        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public int MpCost => mpCost;
        public SkillCategory Category => category;
        public ElementType Element => element;
        public TargetScope TargetScope => targetScope;
        public float Power => power;
        public bool IsBasicAttack => isBasicAttack;
        public string AnimationClipName => animationClipName;

        public void Configure(
            string id,
            string nameText,
            string desc,
            int cost,
            SkillCategory skillCategory,
            ElementType skillElement,
            TargetScope scope,
            float skillPower,
            bool basicAttack,
            string animClip,
            Sprite skillIcon = null)
        {
            skillId = id;
            displayName = nameText;
            description = desc;
            mpCost = cost;
            category = skillCategory;
            element = skillElement;
            targetScope = scope;
            power = skillPower;
            isBasicAttack = basicAttack;
            animationClipName = animClip;
            icon = skillIcon;
        }
    }
}
