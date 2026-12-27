using System.Numerics;

namespace ExampleYCHJL.Battle
{
    public abstract class BattleUnit
    {
        public string Name { get; set; } = "未知单位";
        public abstract string CodeString { get; }
        public BattleFaction Faction { get; protected set; }
        public CharacterAttributes Attributes { get; protected set; }
        public List<int> OccupiedSlots { get; } = new();

        #region ATB 与生命周期
        public const float MAX_ATB = 1000f;
        public float AtbGauge { get; set; }
        public float AtbRate => Math.Clamp(AtbGauge / MAX_ATB, 0f, 1f);
        public bool IsAlive => Attributes.HP.Current > 0;
        public bool IsDefending { get; set; }

        public string BulletName { get; set; }

        /// <summary>
        /// 0 近战 1 射击
        /// </summary>
        public byte AttackType { get; set; }


        public virtual float ActionSpeed => Math.Max(10f, Attributes.Agility.Total * 2.5f) * 10;

        #endregion

        #region 动画状态与计时器 (由行为树驱动数值，脚本只读)
        // 资源动画状态 (Stn, Mov, Atk, Def, Mag, Bak, Mis, Red, Wek, Lup, Use, Hit, End)
        public UnitBattleAnimationState AnimState { get; set; } = UnitBattleAnimationState.Stn;

        // 当前正在执行的动作 (前摇/后摇中不为 null)
        public BattleAction CurrentAction { get; set; }

        // 动画前/后摇通用停顿计时器 (挥刀、施法、用道具、受击硬直等)
        public float AnimationTimer { get; set; } = 0f;

        // 位移插值进度 (0.0f ~ 1.0f)，冲刺与折返跑专用
        public float MoveProgress { get; set; } = 0f;
        public Vector3 OriginWorldPos { get; set; }

        public Vector3 StrikeTargetPos { get; set; }

        public Vector3 CurrPos => Vector3.Lerp(OriginWorldPos, StrikeTargetPos, MoveProgress);

        // 当前锁定的交互/攻击目标
        public BattleUnit CurrentTarget { get; set; }

        #endregion

        public void ResetTimers()
        {
            AnimationTimer = 0f;
            MoveProgress = 0f;
            CurrentTarget = null;
            CurrentAction = null;
        }

        public virtual void UpdateAtb(float dt)
        {
            if (!IsAlive) return;
            AtbGauge = Math.Min(MAX_ATB, AtbGauge + ActionSpeed * dt);
        }

        public virtual void ResetAtb()
        {
            AtbGauge = 0f;
            IsDefending = false;
        }
    }

    /// <summary>
    /// 我方角色战斗包装
    /// </summary>
    public class PlayerBattleUnit : BattleUnit
    {
        public CharaCode Code { get; }

        public override string CodeString => Code.ToString();

        public PlayerBattleUnit(CharaCode code, CharacterAttributes attr, string name)
        {
            Code = code;
            Attributes = attr;
            Name = name;
            Faction = BattleFaction.Player;
            // 玩家固定 1 格，OccupiedSlots 由外部放置逻辑填充
        }
    }

    public static class UnitCode
    {
        public const string Zhoushibing = "Zhoushibing";
        public const string Juxie = "Juxie";
        public const string VFX001 = "VFX001";

        public const string VFX002 = "VFX002";
        public const string Xiahouyizhimu = "Xiahouyizhimu";
    }

    /// <summary>
    /// 敌人类 (配置模板 + 战斗实例)
    /// </summary>
    public class EnemyUnit : BattleUnit
    {
        public string Code { get; set; }
        public override string CodeString => Code;

        public SlotUse SlotUse { get; private set; }

        // 掉落经验与金钱/物品
        public int DropExp { get; set; }
        public List<ItemID> DropItems { get; } = new();

        public EnemyUnit(string enemyId, string name, SlotUse slotUse)
        {
            Code = enemyId;
            Name = name;
            Faction = BattleFaction.Enemy;
            SlotUse = slotUse;

            Attributes = new CharacterAttributes();
            InitStats();
        }

        private void InitStats()
        {
            Attributes.HP = new ClampedStat(500, 500);
            Attributes.MP = new ClampedStat(200, 200);
            Attributes.Agility.BaseValue = 40;
            Attributes.Strength.BaseValue = 60;
            Attributes.Defense.BaseValue = 40;
        }
    }
}