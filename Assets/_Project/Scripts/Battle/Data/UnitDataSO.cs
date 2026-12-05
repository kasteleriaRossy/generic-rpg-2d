using System.Collections.Generic;
using RpgProject.Battle.Visuals;
using RpgProject.Core;
using UnityEngine;

namespace RpgProject.Battle.Data
{
    /// <summary>
    /// Reusable archetype data for a hero or enemy combatant.
    /// </summary>
    [CreateAssetMenu(fileName = "Unit_New", menuName = "RPG/Battle/Unit Data")]
    public sealed class UnitDataSO : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Identificador interno único da unidade.")]
        [SerializeField] private string unitId;

        [Tooltip("Nome exibido na interface de combate.")]
        [SerializeField] private string displayName = "Unit";

        [Tooltip("Retrato (faceset) exibido no HUD inferior e na barra de turnos.")]
        [SerializeField] private Sprite portrait;

        [Tooltip("Lado padrão da unidade (Heróis ou Inimigos).")]
        [SerializeField] private TeamSide defaultSide = TeamSide.Heroes;

        [Header("Base Stats")]
        [Min(1)] [SerializeField] private int maxHp = 100;
        [Min(0)] [SerializeField] private int maxMp = 20;
        [Min(1)] [SerializeField] private int attack = 20;
        [Min(1)] [SerializeField] private int magicAttack = 20;
        [Min(0)] [SerializeField] private int defense = 10;
        [Min(0)] [SerializeField] private int magicDefense = 10;
        [Tooltip("Velocidade define com que frequência a unidade age na barra de iniciativa.")]
        [Min(1)] [SerializeField] private int speed = 10;

        [Header("Elemental Affinities")]
        [Tooltip("Elementos contra os quais esta unidade recebe dano aumentado (1.5x).")]
        [SerializeField] private List<ElementType> weaknesses = new();

        [Tooltip("Elementos contra os quais esta unidade recebe dano reduzido (0.6x).")]
        [SerializeField] private List<ElementType> resistances = new();

        [Header("Skills")]
        [Tooltip("Ataque básico padrão (custo 0 MP).")]
        [SerializeField] private SkillDataSO basicAttack;

        [Tooltip("Lista de magias e habilidades especiais.")]
        [SerializeField] private List<SkillDataSO> skills = new();

        [Header("Visuals")]
        [Tooltip("Animações de sprite sheet desta unidade (Idle, Attack, Guard, Cast, Hit).")]
        [SerializeField] private List<SpriteSheetAnimator.SpriteAnimationClip> animationClips = new();

        [Tooltip("Escala visual padrão do sprite na arena.")]
        [SerializeField] private float visualScale = 1f;

        [Tooltip("Deslocamento vertical do sprite acima da sombra (útil para criaturas voadoras como o morcego).")]
        [SerializeField] private float spriteOffsetY;

        [Tooltip("Escala da sombra elíptica no chão.")]
        [SerializeField] private Vector2 shadowScale = new(1.8f, 0.85f);

        [Tooltip("Deslocamento vertical da sombra.")]
        [SerializeField] private float shadowOffsetY = 0.05f;

        [Tooltip("Posição local (X, Y) do ponto acima da cabeça para setas de turno/alvo e barra de HP. Pode ser ajustada visualmente arrastando o OverheadAnchor na cena!")]
        [SerializeField] private Vector2 overheadAnchorOffset = new(0f, 1.85f);

        public string UnitId => unitId;
        public string DisplayName => displayName;
        public Sprite Portrait => portrait;
        public TeamSide DefaultSide => defaultSide;
        public int MaxHp => maxHp;
        public int MaxMp => maxMp;
        public int Attack => attack;
        public int MagicAttack => magicAttack;
        public int Defense => defense;
        public int MagicDefense => magicDefense;
        public int Speed => speed;
        public IReadOnlyList<ElementType> Weaknesses => weaknesses;
        public IReadOnlyList<ElementType> Resistances => resistances;
        public SkillDataSO BasicAttack => basicAttack;
        public IReadOnlyList<SkillDataSO> Skills => skills;
        public IReadOnlyList<SpriteSheetAnimator.SpriteAnimationClip> AnimationClips => animationClips;
        public float VisualScale => visualScale;
        public float SpriteOffsetY => spriteOffsetY;
        public Vector2 ShadowScale => shadowScale;
        public float ShadowOffsetY => shadowOffsetY;
        public Vector2 OverheadAnchorOffset => overheadAnchorOffset;

        public void SetOverheadAnchorOffset(Vector2 newOffset)
        {
            overheadAnchorOffset = newOffset;
        }

        public ElementAffinity GetAffinity(ElementType element)
        {
            if (weaknesses != null && weaknesses.Contains(element))
            {
                return ElementAffinity.Weak;
            }

            if (resistances != null && resistances.Contains(element))
            {
                return ElementAffinity.Resistant;
            }

            return ElementAffinity.Neutral;
        }

        public void ConfigureStats(
            string id,
            string nameText,
            TeamSide side,
            Sprite unitPortrait,
            int hp,
            int mp,
            int atk,
            int magAtk,
            int def,
            int magDef,
            int spd,
            List<ElementType> unitWeaknesses,
            List<ElementType> unitResistances,
            SkillDataSO basic,
            List<SkillDataSO> unitSkills)
        {
            unitId = id;
            displayName = nameText;
            defaultSide = side;
            portrait = unitPortrait;
            maxHp = hp;
            maxMp = mp;
            attack = atk;
            magicAttack = magAtk;
            defense = def;
            magicDefense = magDef;
            speed = spd;
            weaknesses = unitWeaknesses ?? new List<ElementType>();
            resistances = unitResistances ?? new List<ElementType>();
            basicAttack = basic;
            skills = unitSkills ?? new List<SkillDataSO>();
        }

        public void ConfigureVisuals(
            List<SpriteSheetAnimator.SpriteAnimationClip> clips,
            Vector2 shadowSize,
            float shadowY,
            float spriteY,
            float scale = 1f,
            Vector2? overheadOffset = null)
        {
            animationClips = clips ?? new List<SpriteSheetAnimator.SpriteAnimationClip>();
            shadowScale = shadowSize;
            shadowOffsetY = shadowY;
            spriteOffsetY = spriteY;
            visualScale = scale;
            overheadAnchorOffset = overheadOffset ?? new Vector2(0f, 1.85f);
        }
    }
}
