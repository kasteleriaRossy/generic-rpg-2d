using System;
using RpgProject.Battle.Data;
using RpgProject.Core;
using UnityEngine;

namespace RpgProject.Battle.Logic
{
    /// <summary>
    /// Runtime combat state for a single hero or enemy participating in a battle.
    /// </summary>
    public sealed class BattleUnit
    {
        public string RuntimeId { get; }
        public UnitDataSO Data { get; }
        public TeamSide Side { get; }
        public int FormationIndex { get; }
        public string DisplayName { get; }

        public int MaxHp { get; }
        public int MaxMp { get; }
        public int CurrentHp { get; private set; }
        public int CurrentMp { get; private set; }
        public bool IsDefending { get; private set; }

        public int Attack => Data.Attack;
        public int MagicAttack => Data.MagicAttack;
        public int Defense => Data.Defense;
        public int MagicDefense => Data.MagicDefense;
        public int Speed => Mathf.Max(1, Data.Speed);

        public bool IsAlive => CurrentHp > 0;
        public float NormalizedHp => MaxHp > 0 ? (float)CurrentHp / MaxHp : 0f;
        public float NormalizedMp => MaxMp > 0 ? (float)CurrentMp / MaxMp : 0f;

        public BattleUnit(UnitDataSO data, TeamSide side, int formationIndex, string displayNameOverride = null)
        {
            Data = data ?? throw new ArgumentNullException(nameof(data));
            Side = side;
            FormationIndex = formationIndex;
            RuntimeId = $"{side}_{data.UnitId}_{formationIndex}";
            DisplayName = string.IsNullOrEmpty(displayNameOverride) ? data.DisplayName : displayNameOverride;

            MaxHp = Mathf.Max(1, data.MaxHp);
            MaxMp = Mathf.Max(0, data.MaxMp);
            CurrentHp = MaxHp;
            CurrentMp = MaxMp;
            IsDefending = false;
        }

        public void SetInitialResources(int hp, int mp)
        {
            CurrentHp = Mathf.Clamp(hp, 0, MaxHp);
            CurrentMp = Mathf.Clamp(mp, 0, MaxMp);
        }

        public int ApplyDamage(int rawAmount)
        {
            if (!IsAlive || rawAmount <= 0)
            {
                return 0;
            }

            int previousHp = CurrentHp;
            CurrentHp = Mathf.Max(0, CurrentHp - rawAmount);
            if (!IsAlive)
            {
                IsDefending = false;
            }

            return previousHp - CurrentHp;
        }

        public int ApplyHeal(int amount)
        {
            if (!IsAlive || amount <= 0)
            {
                return 0;
            }

            int previousHp = CurrentHp;
            CurrentHp = Mathf.Min(MaxHp, CurrentHp + amount);
            return CurrentHp - previousHp;
        }

        public bool CanAfford(SkillDataSO skill)
        {
            return skill != null && CurrentMp >= skill.MpCost;
        }

        public bool SpendMp(int cost)
        {
            if (cost <= 0)
            {
                return true;
            }

            if (CurrentMp < cost)
            {
                return false;
            }

            CurrentMp -= cost;
            return true;
        }

        public int RestoreMp(int amount)
        {
            if (!IsAlive || amount <= 0)
            {
                return 0;
            }

            int previousMp = CurrentMp;
            CurrentMp = Mathf.Min(MaxMp, CurrentMp + amount);
            return CurrentMp - previousMp;
        }

        public void SetDefending(bool defending)
        {
            IsDefending = IsAlive && defending;
        }
    }
}
