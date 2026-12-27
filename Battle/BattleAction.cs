using System;
using System.Collections.Generic;
using System.Text;

namespace ExampleYCHJL.Battle
{
    public enum ActionTargetType
    {
        SingleEnemy,
        AllEnemies,
        SingleAlly,
        AllAllies,
        Self
    }

    public enum BattleActionType
    {
        Attack,
        Item,
        Skill,
        Spell
    }

    public enum CostType
    {
        MP,
        HP,
    }

    public class BattleAction
    {
        #region 基础配置数据

        public string Code { get; set; }
        public string Name { get; set; }

        public BattleActionType Type { get; set; }

        public bool NeedsMovement { get; set; } = true;

        // 动画与时长
        public string WindupAnim { get; set; } = "Mov";
        public float Windup { get; set; } = 0.3f;

        public string RecoveryAnim { get; set; } = "Atk";
        public float Recovery { get; set; } = 0.35f;

        // 战斗数值与资源
        public float Power { get; set; } = 1.0f;
        public ActionTargetType TargetType { get; set; } = ActionTargetType.SingleEnemy;
        public string EffectPrefab { get; set; }
        public string SoundCode { get; set; }
        public string Description { get; set; }

        public bool Bullet { get; set; }

        public int Cost { get; set; }

        public CostType CostType { get; set; }
 

        #endregion

        #region 运行时数据

        public float ElapsedTimer { get; private set; }
        public bool IsFrozen { get; set; }

        public float TotalDuration => MathF.Max(0.0001f, Windup + Recovery);
        public float Progress => Math.Clamp(ElapsedTimer / TotalDuration, 0.0f, 1.0f);
        public float SplitPoint => Math.Clamp(Recovery / TotalDuration, 0.0f, 1.0f);
        public bool IsInRecovery => ElapsedTimer >= Windup;

        #endregion

        public void Start()
        {
            ElapsedTimer = 0f;
            IsFrozen = false;
        }

        public bool Tick(float dt)
        {
            if (IsFrozen) return false;
            ElapsedTimer += dt;
            return ElapsedTimer >= TotalDuration;
        }

        // 拷贝克隆方法（便于从全局配置模板生成战斗运行实例）
        public BattleAction Clone()
        {
            return (BattleAction)this.MemberwiseClone();
        }
    }
}