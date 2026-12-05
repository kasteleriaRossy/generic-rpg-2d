using System;
using System.Collections.Generic;
using UnityEngine;

namespace RpgProject.Battle.Data
{
    /// <summary>
    /// Defines a complete battle encounter: background scenery, enemies, and optional formation overrides.
    /// Supports 1 boss, 2 enemies, 6+ swarms, or any custom layout without duplicating scenes.
    /// </summary>
    [CreateAssetMenu(fileName = "Encounter_New", menuName = "RPG/Battle/Encounter Data")]
    public sealed class BattleEncounterSO : ScriptableObject
    {
        [Serializable]
        public struct EnemySpawnEntry
        {
            [Tooltip("Dados do inimigo a ser instanciado.")]
            public UnitDataSO UnitData;

            [Tooltip("Se marcado, ignora a formação automática e usa a posição customizada abaixo.")]
            public bool UseCustomPosition;

            [Tooltip("Posição manual na arena (útil para Bosses gigantes ou formações especiais).")]
            public Vector2 CustomPosition;

            [Tooltip("Multiplicador de escala opcional para este encontro (1 = tamanho padrão).")]
            [Min(0.25f)]
            public float ScaleMultiplier;
        }

        [Header("Encounter Info")]
        [Tooltip("Nome descritivo do encontro.")]
        [SerializeField] private string encounterName = "Battle Encounter";

        [Tooltip("Cenário de fundo carregado dinamicamente para esta batalha.")]
        [SerializeField] private Sprite battleBackground;

        [Tooltip("Escala do cenário de fundo na câmera 16:9.")]
        [SerializeField] private Vector2 backgroundScale = new(1.36f, 0.85f);

        [Tooltip("Permite fugir deste encontro? Desmarque para lutas contra Chefes.")]
        [SerializeField] private bool canFlee = true;

        [Header("Enemies")]
        [Tooltip("Lista de inimigos neste encontro (1 Boss, 2 inimigos, 6 morcegos, etc.).")]
        [SerializeField] private List<EnemySpawnEntry> enemies = new();

        public string EncounterName => encounterName;
        public Sprite BattleBackground => battleBackground;
        public Vector2 BackgroundScale => backgroundScale;
        public bool CanFlee => canFlee;
        public IReadOnlyList<EnemySpawnEntry> Enemies => enemies;

        public void Configure(
            string nameText,
            Sprite background,
            bool fleeAllowed,
            List<EnemySpawnEntry> spawnEntries)
        {
            encounterName = nameText;
            battleBackground = background;
            canFlee = fleeAllowed;
            enemies = spawnEntries ?? new List<EnemySpawnEntry>();
        }
    }
}
