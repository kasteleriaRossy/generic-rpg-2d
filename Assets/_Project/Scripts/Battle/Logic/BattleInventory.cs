using System;
using System.Collections.Generic;
using RpgProject.Battle.Data;
using UnityEngine;

namespace RpgProject.Battle.Logic
{
    [Serializable]
    public struct ItemStack
    {
        public ItemDataSO Item;
        [Min(1)] public int Quantity;
    }

    /// <summary>
    /// Manages consumable item quantities during battle.
    /// </summary>
    public sealed class BattleInventory
    {
        private readonly List<ItemStack> _stacks = new();

        public IReadOnlyList<ItemStack> Stacks => _stacks;

        public void Initialize(IReadOnlyList<ItemStack> startingItems)
        {
            _stacks.Clear();
            if (startingItems == null)
            {
                return;
            }

            for (int i = 0; i < startingItems.Count; i++)
            {
                ItemStack entry = startingItems[i];
                if (entry.Item == null || entry.Quantity <= 0)
                {
                    continue;
                }

                AddItem(entry.Item, entry.Quantity);
            }
        }

        public void AddItem(ItemDataSO item, int quantity)
        {
            if (item == null || quantity <= 0)
            {
                return;
            }

            for (int i = 0; i < _stacks.Count; i++)
            {
                if (_stacks[i].Item == item)
                {
                    ItemStack updated = _stacks[i];
                    updated.Quantity += quantity;
                    _stacks[i] = updated;
                    return;
                }
            }

            _stacks.Add(new ItemStack { Item = item, Quantity = quantity });
        }

        public bool HasItem(ItemDataSO item)
        {
            return GetQuantity(item) > 0;
        }

        public int GetQuantity(ItemDataSO item)
        {
            if (item == null)
            {
                return 0;
            }

            for (int i = 0; i < _stacks.Count; i++)
            {
                if (_stacks[i].Item == item)
                {
                    return _stacks[i].Quantity;
                }
            }

            return 0;
        }

        public bool TryConsume(ItemDataSO item)
        {
            if (item == null)
            {
                return false;
            }

            for (int i = 0; i < _stacks.Count; i++)
            {
                if (_stacks[i].Item == item && _stacks[i].Quantity > 0)
                {
                    ItemStack updated = _stacks[i];
                    updated.Quantity--;
                    if (updated.Quantity <= 0)
                    {
                        _stacks.RemoveAt(i);
                    }
                    else
                    {
                        _stacks[i] = updated;
                    }

                    return true;
                }
            }

            return false;
        }
    }
}
