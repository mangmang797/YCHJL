using ExampleYCHJL.Scripts;
using LazyCat.Core;
using LazyCat.Core.Event;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace ExampleYCHJL.Battle
{
    /// <summary>
    /// 阵营
    /// </summary>
    public enum BattleFaction
    {
        Player, // 我方
        Enemy   // 敌方
    }

    /// <summary>
    /// 单位行动条/生命周期状态
    /// </summary>
    public enum UnitBattleState
    {
        Charging,       // 行动条充能中 (跑条)
        ReadyToAct,     // 充能已满，等待输入/决策 (排队待命)
        Casting,        // 绝学/咒法蓄力咏唱中
        Acting,         // 正在执行动作表演/判定
        Recovery,       // 动作后硬直
        Dead            // 阵亡/退场
    }

    /// <summary>
    /// 打开战斗二级面板事件（法宝、绝学、诸态）
    /// </summary>
    public struct OpenBattleSubMenuEvent : IEvent
    {
        public LCID SceneId;
        public BattleCommand Command;
        public CharaCode Character;
    }

    /// <summary>
    /// 关闭二级面板并返回主菜单事件
    /// </summary>
    public struct ReturnToBattleMenuEvent : IEvent
    {
        public LCID SceneId;
        public CharaCode Character;
    }

    [Flags]
    public enum BattleState : ulong
    {
        None = 0,

        // 1. 核心交互阶段
        Idle = 1UL << 0,  // ATB 流逝推进中
        CommandMenu = 1UL << 1,  // 指令菜单激活中
        TargetSelection = 1UL << 2,  // 目标拾取中（射线检测）
        ActionExecution = 1UL << 3,  // 动作/技能动画演出中
        BattleOver = 1UL << 4,  // 战斗结束

        // 2. 行为/权限位
        AllowRaycast = 1UL << 8,  // 允许鼠标射线拾取场景单位
        AllowMenuInput = 1UL << 9,  // 允许响应 UI 菜单按键
        AllowConfirm = 1UL << 10, // 允许按键/点击确认
        AllowCancel = 1UL << 11, // 允许取消/回退（ESC / 右键）
        AllowAtbTick = 1UL << 12, // 允许 ATB 行动条推进

        // 3. 约束与诸态位（角色带入）
        Immobilized = 1UL << 16, // 定身（禁物理攻击）
        Silenced = 1UL << 17, // 封咒（禁法宝/绝学）
        Stunned = 1UL << 18, // 晕眩（不可行动）

        // 4. 复合常用状态模板
        Phase_Charging = Idle | AllowAtbTick,
        Phase_CommandMenu = CommandMenu | AllowMenuInput | AllowConfirm,
        Phase_SelectTarget = TargetSelection | AllowRaycast | AllowConfirm | AllowCancel,
        Phase_Executing = ActionExecution,

        PhaseMask = Idle | CommandMenu | TargetSelection | ActionExecution | BattleOver
    }


    public enum UnitBattleAnimationState
    {
        Stn,
        Mov,
        Atk,

        Def,
        Mag,
        Bak,
        /// <summary>
        /// 未命中
        /// </summary>
        Mis,
        /// <summary>
        /// 回避
        /// </summary>
        Red,
        /// <summary>
        /// 虚弱(死亡)
        /// </summary>
        Wek,
        Lup,
        Use,
        /// <summary>
        /// 受到攻击
        /// </summary>
        Hit,
        /// <summary>
        /// 战斗胜利
        /// </summary>
        End,
    }

    /// <summary>
    /// [逻辑 -> 表现] 逻辑层发起行动演出命令
    /// </summary>
    public struct BattlePerformAttackEvent : IEvent
    {
        public BattleUnit Attacker;
        public BattleUnit Defender;
    }

    /// <summary>
    /// [表现 -> 逻辑] 表现脚本跑到目标身前，请求逻辑层结算命中与伤害
    /// </summary>
    public struct BattleHitRequestEvent : IEvent
    {
        public BattleUnit Attacker;
        public BattleUnit Defender;

        public bool ForceMiss;
    }

    /// <summary>
    /// [逻辑 -> 表现/UI] 逻辑层广播命中与伤害判定结果（用于飘字、播放受击/回避动画）
    /// </summary>
    public struct BattleHitResultEvent : IEvent
    {
        public BattleUnit Attacker;
        public BattleUnit Defender;
        public bool IsHit;
        public float Damage;
        public bool IsDefenderDead;
    }

    public class GetBattlePos : IEvent
    {
        public BattleFaction faction;

        public int slot;

        public Vector3 out_pos;
    }

    public struct AtkCmdEvent : IEvent
    {
        public BattleUnit who;

        public BattleUnit tar;
    }

    public struct StartBattleEvent : IEvent
    {

    }

    public struct DeadEvent:IEvent
    {
        public BattleUnit u;
    }

    public struct BattleEndEvent:IEvent
    {
        public float money;

        public float exp;

        public bool is_victory;
    }

    /// <summary>
    /// [表现 -> 逻辑] 表现脚本跑回原位，通知逻辑层本次行动演出完全结束
    /// </summary>
    public struct BattleActionEndEvent : IEvent
    {
        public BattleUnit Unit;
    }

    /// <summary>
    /// 战斗菜单指令
    /// </summary>
    public enum BattleCommandType
    {
        Attack,     // 攻击
        MagicItem,  // 法宝
        Skill,      // 绝学
        Stance,     // 诸态
        Defend,     // 防御
        Flee        // 退却
    }
}
