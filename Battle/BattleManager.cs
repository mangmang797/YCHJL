using ExampleYCHJL.Battle.BT;
using ExampleYCHJL.Scripts;
using ExampleYCHJL.Systems;
using LazyCat.Core;
using LazyCat.Core.Event;
using LazyCat.Core.GlobalSystem;

namespace ExampleYCHJL.Battle
{
    public struct UIOperationState
    {
        public UIStage Stage;
        public BattleCommandType PendingCommand;

        public string PendingActionCode;

        public int SelectedSubMenuIndex;

        // 拾取目标信息
        public int HoveredSlot;
        public BattleFaction HoveredFaction;
        public BattleUnit ConfirmedTarget;

        public static UIOperationState Default => new UIOperationState
        {
            Stage = UIStage.None,
            PendingCommand = BattleCommandType.Attack,
            PendingActionCode = null,
            SelectedSubMenuIndex = -1,
            HoveredSlot = -1,
            HoveredFaction = BattleFaction.Enemy,
            ConfirmedTarget = null
        };
    }

    public enum LoopPhase
    {
        AtbCharging,        // ATB 推进中
        WaitingPlayerInput, // 玩家指令等待中
        ActionExecuting,    // 正在演出行动 (冲刺/攻击/折返)
        CheckBattleOver,    // 胜负检测
        BattleOver          // 战斗终局
    }

    public struct BattleLoopState
    {
        public LoopPhase Phase;
        public BattleUnit CurrentActor;     // 当前执行动作的单位
        public bool IsHitCalculated;        // 本次动作是否已计算过伤害
        public bool IsVictory;              // 胜负结果
        public bool IsBattleEnded;          // ★ 新增：战斗是否已结束（只发事件，不阻塞动画）

        public static BattleLoopState Default => new BattleLoopState
        {
            Phase = LoopPhase.AtbCharging,
            CurrentActor = null,
            IsHitCalculated = false,
            IsVictory = false,
            IsBattleEnded = false
        };
    }

    public enum UIStage
    {
        None,               // 锁定输入 (跑条或动画演出中)
        CommandMenu,        // 选一级指令 (普攻/绝学/法宝/诸态/防御)
        SubMenu,            // 选二级子菜单 (具体技能/具体道具)
        TargetSelect        // 选目标 (鼠标悬停拾取、高亮)
    }

    [ManagedSystem]
    internal partial class BattleManager : YGlobalSystem
        , IEventHandler<BattleCommandEvent>
        , IEventHandler<BattleEndEvent>
    {
        public static BattleManager Instance { get; private set; } = new BattleManager();

        #region 1. 状态定义与实例

        public UIOperationState UIState = UIOperationState.Default;
        public BattleLoopState LoopState = BattleLoopState.Default;
        public PlayerBattleUnit CurrentActivePlayer;

        public BattleField PlayerField { get; private set; } = new();
        public BattleField EnemyField { get; private set; } = new();

        public bool IsBattleOver => LoopState.Phase == LoopPhase.BattleOver;

        #endregion

        #region 2. 行为树与主循环驱动

        private BTNode _uiTree;
        private BTNode _loopTree;
        private BattleContext _context;
        private Scene _scene;

        public override void Update()
        {
            if (IsBattleOver || _context == null) return;

            _context.DeltaTime = (float)Time.RenderDelta;

            // 1. 驱动 UI 操作行为树 (按键、拾取、目标确认)
            _uiTree.Tick(_context);

            // 2. 驱动战斗主循环行为树 (ATB、行动演出推进、胜负判定)
            _loopTree.Tick(_context);

            if (LoopState.IsBattleEnded && Time.RenderBegin - 2 > battle_over_time)
            {
                if (Input.AnyKeydown)
                {
                    GameCore.Instance.EndBattle();
                }
            }
        }

        #endregion




        public void Handle(BattleCommandEvent e)
        {
            if (UIState.Stage != UIStage.CommandMenu || CurrentActivePlayer == null) return;

            UIState.PendingCommand = (BattleCommandType)e.Command;

            switch (UIState.PendingCommand)
            {
                case BattleCommandType.Attack:
                    // 普攻直接绑定基础普攻 ActionCode，直接切入选目标
                    UIState.PendingActionCode = "attack"; // 或者取角色的专属普攻 CurrentActivePlayer.NormalAttackCode
                    UIState.Stage = UIStage.TargetSelect;
                    break;

                case BattleCommandType.Skill:
                case BattleCommandType.MagicItem:
                case BattleCommandType.Stance:
                    // 绝学/法宝切入二级菜单，等待玩家在子菜单中选具体是哪一个技能
                    UIState.Stage = UIStage.SubMenu;
                    break;

                case BattleCommandType.Defend:
                    // 防御直接原地生效并结束玩家回合
                    CurrentActivePlayer.IsDefending = true;
                    CurrentActivePlayer.AnimState = UnitBattleAnimationState.Def;
                    CurrentActivePlayer.ResetAtb();

                    UIState.Stage = UIStage.None;
                    CurrentActivePlayer = null;
                    LoopState.Phase = LoopPhase.AtbCharging;
                    break;

                case BattleCommandType.Flee:
                    GameCore.Instance.EndBattle();
                    break;
            }
        }

        #region 4. 战场初始化

        public void StartBattle(Scene scene, BattleField playerTeam, BattleField enemies)
        {
            _scene = scene;
            CurrentActivePlayer = null;
            UIState = UIOperationState.Default;
            LoopState = BattleLoopState.Default;
            battle_over_time = float.MaxValue;

            PlayerField = playerTeam;
            EnemyField = enemies;

            // 初始化行为树与上下文
            _uiTree = UIOperationTree.Create();
            _loopTree = BattleLoopTree.Create();
            _context = new BattleContext
            {
                Manager = this,
                Scene = _scene
            };

            Publish(new StartBattleEvent());
        }

        public void Handle(BattleEndEvent e)
        {
            battle_over_time = (float)Time.Now;
        }

        float battle_over_time = float.MaxValue;

        #endregion
    }
}