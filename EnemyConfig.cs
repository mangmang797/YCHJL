using ExampleYCHJL.Battle;
using System;
using System.Collections.Generic;
using System.Text;

namespace ExampleYCHJL
{
    public enum SlotUse
    {
        S1x1,
        S2x1,
        S1x2,
        S2x2,
        S4x2
    }

    /// <summary>
    /// SlotUse 形状相对偏移工具（主槽位始终为相对 0）
    /// 网格按 4 列计算
    /// </summary>
    public static class SlotUseHelper
    {
        public static List<int> GetRelativeSlots(SlotUse use)
        {
            return use switch
            {
                SlotUse.S1x1 => new List<int> { 0 },
                SlotUse.S2x1 => new List<int> { 0, 1 },               // 横向 2 格
                SlotUse.S1x2 => new List<int> { 0, 4 },               // 纵向 2 格
                SlotUse.S2x2 => new List<int> { 0, 1, 4, 5 },         // 2×2
                SlotUse.S4x2 => new List<int> { 0, 1, 2, 3, 4, 5, 6, 7 }, // 4×2（两行）
                _ => new List<int> { 0 }
            };
        }
    }

    /// <summary>
    /// 敌人配置表条目
    /// </summary>
    public class EnemyConfig
    {
        public string Code { get; set; }
        public string Name { get; set; } = string.Empty;
        public SlotUse SlotUse { get; set; } = SlotUse.S1x1;
        public int DropExp { get; set; }

        public int DropMoney { get; set; }

        /// <summary>
        /// 0 近战 1 射击
        /// </summary>
        public byte AttackType { get; set; }

        public string BulletName { get; set; }

        public CharacterAttributes Attributes { get; set; } = new();

        /// <summary>
        /// 创建战斗实例
        /// </summary>
        public EnemyUnit CreateBattleUnit()
        {
            var unit = new EnemyUnit(Code, Name, SlotUse)
            {
                DropExp = DropExp,
                AttackType= AttackType,
                BulletName= BulletName
            };

            // 深拷贝一份属性赋予战斗实体，避免污染模板配置
            unit.Attributes.Level = Attributes.Level;
            unit.Attributes.HP = new ClampedStat((int)Attributes.HP.Max, (int)Attributes.HP.Max);
            unit.Attributes.MP = new ClampedStat((int)Attributes.MP.Max, (int)Attributes.MP.Max);

            unit.Attributes.Strength.BaseValue = Attributes.Strength.BaseValue;
            unit.Attributes.Power.BaseValue = Attributes.Power.BaseValue;
            unit.Attributes.Physique.BaseValue = Attributes.Physique.BaseValue;
            unit.Attributes.Agility.BaseValue = Attributes.Agility.BaseValue;
            unit.Attributes.Luck.BaseValue = Attributes.Luck.BaseValue;

            unit.Attributes.Fenghuo.BaseValue = Attributes.Fenghuo.BaseValue;
            unit.Attributes.Binglin.BaseValue = Attributes.Binglin.BaseValue;
            unit.Attributes.Leiying.BaseValue = Attributes.Leiying.BaseValue;
            unit.Attributes.Yeguang.BaseValue = Attributes.Yeguang.BaseValue;
            unit.Attributes.Moli.BaseValue = Attributes.Moli.BaseValue;
            unit.Attributes.Huaxiang.BaseValue = Attributes.Huaxiang.BaseValue;
            unit.Attributes.Xihun.BaseValue = Attributes.Xihun.BaseValue;
            unit.Attributes.Waifa.BaseValue = Attributes.Waifa.BaseValue;

            unit.Attributes.Attack.BaseValue = Attributes.Attack.BaseValue;
            unit.Attributes.Defense.BaseValue = Attributes.Defense.BaseValue;
            unit.Attributes.HitRate.BaseValue = Attributes.HitRate.BaseValue;
            unit.Attributes.Evasion.BaseValue = Attributes.Evasion.BaseValue;

            return unit;
        }
    }
}