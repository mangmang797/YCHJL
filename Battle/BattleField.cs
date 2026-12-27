using System.Collections;
using System.Collections.Generic;

namespace ExampleYCHJL.Battle
{
    public class BattleField : IEnumerable<BattleUnit>
    {
        public const int MAX_SLOTS = 8;

        // 槽位索引对应站位单位的引用
        private readonly BattleUnit[] _slots = new BattleUnit[MAX_SLOTS];

        public BattleUnit this[int slotIndex] => _slots[slotIndex];

        public void Reset()
        {
            Array.Clear(_slots);
        }

        /// <summary>
        /// 检查指定起始槽位是否能放下该单位（按形状偏移检查）
        /// </summary>
        public bool CanOccupy(BattleUnit unit, int startSlot)
        {
            if (unit == null || startSlot < 0)
                return false;

            var relatives = GetRelativeSlots(unit);

            foreach (int offset in relatives)
            {
                int s = startSlot + offset;
                if (s < 0 || s >= MAX_SLOTS)
                    return false;
                if (_slots[s] != null)
                    return false;
            }
            return true;
        }

        /// <summary>
        /// 放置单位进槽位（按 SlotUse 形状写入 OccupiedSlots）
        /// </summary>
        public bool PlaceUnit(BattleUnit unit, int startSlot)
        {
            if (!CanOccupy(unit, startSlot))
                return false;

            var relatives = GetRelativeSlots(unit);

            unit.OccupiedSlots.Clear();
            foreach (int offset in relatives)
            {
                int s = startSlot + offset;
                _slots[s] = unit;
                unit.OccupiedSlots.Add(s);
            }
            return true;
        }

        /// <summary>
        /// 移除单位（死亡或退场）
        /// </summary>
        public void RemoveUnit(BattleUnit unit)
        {
            for (int i = 0; i < MAX_SLOTS; i++)
            {
                if (_slots[i] == unit)
                {
                    _slots[i] = null;
                }
            }
            unit.OccupiedSlots.Clear();
        }

        /// <summary>
        /// 获取所有非重复的存活单位
        /// </summary>
        public List<BattleUnit> GetAliveUnits()
        {
            var list = new List<BattleUnit>();
            for (int i = 0; i < MAX_SLOTS; i++)
            {
                var u = _slots[i];
                if (u != null && u.IsAlive && !list.Contains(u))
                {
                    list.Add(u);
                }
            }
            return list;
        }

        public IEnumerator<BattleUnit> GetEnumerator()
        {
            for (int i = 0; i < MAX_SLOTS; i++)
            {
                if (_slots[i] == null) continue;
                yield return _slots[i];
            }
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        /// <summary>
        /// 统一获取相对偏移（Enemy 用 SlotUse，Player 默认单格）
        /// </summary>
        private static List<int> GetRelativeSlots(BattleUnit unit)
        {
            if (unit is EnemyUnit enemy)
            {
                return SlotUseHelper.GetRelativeSlots(enemy.SlotUse);
            }

            // 玩家或其它单位默认占 1 格
            return new List<int> { 0 };
        }
    }
}