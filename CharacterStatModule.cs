using ExampleYCHJL.Systems;
using System;
using System.Collections.Generic;
using System.Text;

namespace ExampleYCHJL
{
    public static class CharacterStatModule
    {
        /// <summary>
        /// 重新计算并刷新角色身上所有装备带来的诸能加成 (ExtraValue)
        /// </summary>
        public static void RefreshEquipmentStats(CharacterAttributes chara)
        {
            if (chara == null) return;

            // 1. 清空诸能4项的装备附加值 (ExtraValue)，保留 BaseValue 不受影响
            chara.Attack.ExtraValue = 0;
            chara.Defense.ExtraValue = 0;
            chara.HitRate.ExtraValue = 0;
            chara.Evasion.ExtraValue = 0;

            // 2. 累加 3 个槽位装备的数值
            ApplyEquipBonus(chara, chara.Weapon);
            ApplyEquipBonus(chara, chara.Armor);
            ApplyEquipBonus(chara, chara.Accessory);

            // 3. （可选扩展）如果有基础五维对诸能的换算，也可在此统一刷新
            // 例如：攻击 = 力量基础加成 + 装备加成
        }

        /// <summary>
        /// 单件装备数值累加
        /// </summary>
        private static void ApplyEquipBonus(CharacterAttributes chara, ItemID equipId)
        {
            if (equipId.IsNull) return;

            var equip = ItemSystem.Instance.GetEquip(equipId);
            if (equip == null) return;

            // 累加诸能 4 项
            chara.Attack.ExtraValue += equip.Attack;
            chara.Defense.ExtraValue += equip.Defense;
            chara.HitRate.ExtraValue += equip.HitRate;
            chara.Evasion.ExtraValue += equip.Evasion;

            // （若未来装备还附加五魂/状态抗性，也可在此一并累加到 chara.Fenghuo.ExtraValue 等）
        }

        /// <summary>
        /// 穿戴装备的完整逻辑：
        /// 校验 -> 旧装备退回背包 -> 新装备扣除 -> 槽位替换 -> 刷新数值
        /// </summary>
        /// <returns>是否穿戴成功</returns>
        public static bool TryEquip(CharacterAttributes chara, CharaCode code, ItemID newItemId, System.Collections.Generic.List<ItemID> bag)
        {
            if (chara == null || newItemId.IsNull) return false;

            var equip = ItemSystem.Instance.GetEquip(newItemId);
            if (equip == null) return false;

            // 等级与角色可用性校验
            if (!equip.CanEquip(code, chara.Level))
            {
                return false;
            }

            // 获取被替换部位的原装备
            ref ItemID targetSlot = ref GetSlotRef(chara, equip.SlotType);
            ItemID oldEquipId = targetSlot;

            // 更新槽位为新装备
            targetSlot = newItemId;

            // 背包联动：扣除新装备，退回旧装备
            if (bag != null)
            {
                bag.Remove(newItemId);

                if (!oldEquipId.IsNull)
                {
                    bag.Add(oldEquipId);
                }
            }

            // 刷新属性
            RefreshEquipmentStats(chara);
            return true;
        }

        /// <summary>
        /// 卸下指定部位的装备
        /// </summary>
        public static bool TryUnequip(CharacterAttributes chara, EquipSlot slot, System.Collections.Generic.List<ItemID> bag)
        {
            if (chara == null) return false;

            ref ItemID targetSlot = ref GetSlotRef(chara, slot);
            if (targetSlot.IsNull) return false;

            ItemID oldEquipId = targetSlot;
            targetSlot = ItemID.Null;

            // 将卸下的装备退回背包
            if (bag != null && !oldEquipId.IsNull)
            {
                bag.Add(oldEquipId);
            }

            // 刷新属性
            RefreshEquipmentStats(chara);
            return true;
        }

        /// <summary>
        /// 内部引用辅助：直接定位装备槽位字段
        /// </summary>
        private static ref ItemID GetSlotRef(CharacterAttributes chara, EquipSlot slot)
        {
            switch (slot)
            {
                case EquipSlot.Weapon:
                    return ref chara.Weapon;
                case EquipSlot.Armor:
                    return ref chara.Armor;
                case EquipSlot.Accessory:
                    return ref chara.Accessory;
                default:
                    throw new ArgumentOutOfRangeException(nameof(slot), $"未知槽位: {slot}");
            }
        }
    }
}
