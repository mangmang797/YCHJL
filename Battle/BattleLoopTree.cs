using ExampleYCHJL.Scripts;
using ExampleYCHJL.Scripts.Battle;
using LazyCat.Core;
using System.Numerics;

namespace ExampleYCHJL.Battle
{
    internal static class BattleLoopTree
    {
        private const float MOVE_SPEED_RATE = 3.0f; // 位移进度速率
        private const float HIT_STUN_TIME = 0.25f;  // 受击动作展现时长

        #region 1. 行为树根结构拼装 (只负责组装骨架)

        public static BTNode Create()
        {
            return new BTSelector(
                BuildBattleOverBranch(),
                BuildAtbChargingBranch(),
                BuildPlayerInputBranch(),
                BuildExecutionBranch()
            );
        }

        private static BTNode BuildBattleOverBranch()
        {
            return new BTSequence(
                new BTAction(Condition_IsCheckingBattleOver),
                new BTAction(Action_ProcessBattleOver)
            );
        }

        private static BTNode BuildAtbChargingBranch()
        {
            return new BTSequence(
                new BTAction(Condition_IsAtbCharging),
                new BTAction(Action_UpdateAtbProgress)
            );
        }

        private static BTNode BuildPlayerInputBranch()
        {
            return new BTSequence(
                new BTAction(Condition_IsWaitingPlayerInput),
                new BTAction(Action_CheckPlayerTargetSelected)
            );
        }

        private static BTNode BuildExecutionBranch()
        {
            return new BTSequence(
                new BTAction(Condition_IsActionExecuting),
                new BTAction(Action_StepActionExecution)
            );
        }

        #endregion

        #region 2. 状态条件检查函数 (Conditions)

        private static BTStatus Condition_IsCheckingBattleOver(BattleContext ctx)
        {
            return ctx.Manager.LoopState.Phase == LoopPhase.CheckBattleOver
                ? BTStatus.Success
                : BTStatus.Failure;
        }

        private static BTStatus Condition_IsAtbCharging(BattleContext ctx)
        {
            return ctx.Manager.LoopState.Phase == LoopPhase.AtbCharging
                ? BTStatus.Success
                : BTStatus.Failure;
        }

        private static BTStatus Condition_IsWaitingPlayerInput(BattleContext ctx)
        {
            return ctx.Manager.LoopState.Phase == LoopPhase.WaitingPlayerInput
                ? BTStatus.Success
                : BTStatus.Failure;
        }

        private static BTStatus Condition_IsActionExecuting(BattleContext ctx)
        {
            return ctx.Manager.LoopState.Phase == LoopPhase.ActionExecuting
                ? BTStatus.Success
                : BTStatus.Failure;
        }

        #endregion

        #region 3. 战斗终局结算子逻辑 (Battle Over)

        private static BTStatus Action_ProcessBattleOver(BattleContext ctx)
        {
            var mgr = ctx.Manager;

            // 已经结束过，直接成功（防止重复发事件）
            if (mgr.LoopState.IsBattleEnded)
            {
                // 继续回到跑条，让视觉逻辑继续跑
                mgr.LoopState.Phase = LoopPhase.AtbCharging;
                return BTStatus.Success;
            }

            if (mgr.EnemyField.GetAliveUnits().Count == 0)
            {
                SetBattleEnd(mgr, isVictory: true);
                return BTStatus.Success;
            }

            if (mgr.PlayerField.GetAliveUnits().Count == 0)
            {
                SetBattleEnd(mgr, isVictory: false);
                return BTStatus.Success;
            }

            // 胜负未分，回退到跑条
            mgr.LoopState.Phase = LoopPhase.AtbCharging;
            return BTStatus.Success;
        }

        private static void SetBattleEnd(BattleManager mgr, bool isVictory)
        {
            if (mgr.LoopState.IsBattleEnded) return;

            mgr.LoopState.IsBattleEnded = true;
            mgr.LoopState.IsVictory = isVictory;
            mgr.UIState.Stage = UIStage.None;

            // ★ 只发出结束事件，不锁死 Phase
            // 根据你项目的事件系统替换下面这行：
            // EventManager.Instance.Emit("BattleEnded", isVictory);
            // 或者 mgr.OnBattleEnded?.Invoke(isVictory);

            // 立刻回到 ATB 阶段，保证回退动画能继续驱动
            mgr.LoopState.Phase = LoopPhase.AtbCharging;

            float exp = 0;

            float money = 0;

            HashSet<BattleUnit> hs = [];

            foreach (var e in mgr.EnemyField)
            {
                if (hs.Contains(e)) continue;

                if (EnemyDatabase.Database.TryGetValue(e.CodeString, out var config))
                {
                    exp += config.DropExp;
                    money+= config.DropMoney;

                    hs.Add(e);
                }
            }

            GameShared.EventBus.Publish(new BattleEndEvent {  is_victory=isVictory, exp = exp, money = money });
        }

        #endregion

        #region 4. ATB 充能推进子逻辑 (ATB Charging)

        private static BTStatus Action_UpdateAtbProgress(BattleContext ctx)
        {
            // 始终驱动回退 / 受击表现（战斗结束也要跑完动画）
            UpdateVisualStates(ctx);

            // ★ 战斗已结束 → 只更新视觉，禁止任何新行动决策
            if (ctx.Manager.LoopState.IsBattleEnded)
            {
                return BTStatus.Running;
            }

            // 1. 推进我方行动条
            if (TryTriggerPlayerTurn(ctx))
            {
                return BTStatus.Success;
            }

            // 2. 推进敌方行动条
            if (TryTriggerEnemyTurn(ctx))
            {
                return BTStatus.Success;
            }

            return BTStatus.Running;
        }

        private static void UpdateVisualStates(BattleContext ctx)
        {
            float dt = ctx.DeltaTime;

            void StepUnitVisual(BattleUnit u)
            {
                // 回退跑位平滑插值
                if (u.AnimState == UnitBattleAnimationState.Bak)
                {
                    u.MoveProgress -= dt * MOVE_SPEED_RATE;
                    if (u.MoveProgress <= 0f)
                    {
                        u.MoveProgress = 0f;
                        u.AnimState = u.IsDefending ? UnitBattleAnimationState.Def : UnitBattleAnimationState.Stn;
                    }
                }

                // 受击状态计时自然恢复常态
                if (u.AnimState == UnitBattleAnimationState.Hit)
                {
                    u.AnimationTimer -= dt;
                    if (u.AnimationTimer <= 0f)
                    {
                        u.AnimationTimer = 0f;
                        u.AnimState = u.IsAlive ? UnitBattleAnimationState.Stn : UnitBattleAnimationState.Wek;
                    }
                }
            }

            // ★ 改为遍历所有单位（包含已死亡），保证死亡瞬间的回退也能跑完
            foreach (var p in ctx.Manager.PlayerField) StepUnitVisual(p);
            foreach (var e in ctx.Manager.EnemyField) StepUnitVisual(e);
        }

        private static bool TryTriggerPlayerTurn(BattleContext ctx)
        {
            var mgr = ctx.Manager;
            float dt = ctx.DeltaTime;

            foreach (var player in mgr.PlayerField.GetAliveUnits())
            {
                player.UpdateAtb(dt);
                if (player.AtbGauge >= BattleUnit.MAX_ATB)
                {
                    mgr.CurrentActivePlayer = (PlayerBattleUnit)player;
                    mgr.LoopState.Phase = LoopPhase.WaitingPlayerInput;
                    mgr.UIState.Stage = UIStage.CommandMenu;
                    return true;
                }
            }

            return false;
        }

        private static bool TryTriggerEnemyTurn(BattleContext ctx)
        {
            var mgr = ctx.Manager;
            float dt = ctx.DeltaTime;

            foreach (var enemy in mgr.EnemyField.GetAliveUnits())
            {
                enemy.UpdateAtb(dt);
                if (enemy.AtbGauge >= BattleUnit.MAX_ATB)
                {
                    // 简易仇恨：选取首个存活角色
                    var target = mgr.PlayerField.GetAliveUnits().FirstOrDefault();
                    if (target != null)
                    {
                        StartActorAction(mgr, enemy, target);
                        return true;
                    }
                }
            }

            return false;
        }

        #endregion

        #region 5. 玩家输入等待子逻辑 (Waiting Player Input)

        private static BTStatus Action_CheckPlayerTargetSelected(BattleContext ctx)
        {
            var mgr = ctx.Manager;

            // 检查 UI 操作树是否已经给出了确认目标
            if (mgr.UIState.ConfirmedTarget != null)
            {
                var actor = mgr.CurrentActivePlayer;
                var target = mgr.UIState.ConfirmedTarget;

                // 消耗输入
                mgr.UIState.ConfirmedTarget = null;
                mgr.UIState.Stage = UIStage.None;

                StartActorAction(mgr, actor, target);
                return BTStatus.Success;
            }

            return BTStatus.Running;
        }

        #endregion

        private const string DAMAGE_TEXT_PREFAB_URL = @"res://Resources/BattleText.res";

        #region 6. 动作执行与位移/伤害结算推进 (Action Execution)

        public static void StartActorAction(BattleManager mgr, BattleUnit actor, BattleUnit target, BattleAction action = null)
        {
            actor.ResetTimers();
            actor.CurrentTarget = target;
            actor.MoveProgress = 0f;

            // 若未传入特定动作，默认使用普通攻击
            if (action == null)
            {
                if (actor.AttackType == 0)
                {
                    action = SkillDatabase.Get("Attack").Clone();
                }
                else
                {
                    action = SkillDatabase.Get("Shoot").Clone();
                }
            }

            actor.CurrentAction = action;
            action.Start();

            // === 计算打击接触点 (StrikeTargetPos) ===
            if (target != null)
            {
                // 计算从目标指向自己的方向向量
                Vector3 offsetDir = actor.OriginWorldPos - target.OriginWorldPos;

                // 如果距离极近或重叠，给一个默认偏移方向防除以0
                if (offsetDir.LengthSquared() > 0.001f)
                {
                    offsetDir = Vector3.Normalize(offsetDir);
                }
                else
                {
                    offsetDir = Vector3.UnitZ;
                }

                // 停在目标身前 0.8f 的位置
                actor.StrikeTargetPos = target.OriginWorldPos + offsetDir * 0.8f;
            }
            else
            {
                // 没有目标（如自我施法、使用物品），接触点就是自身原点
                actor.StrikeTargetPos = actor.OriginWorldPos;
            }

            // 设置初始前摇动画状态与主循环状态
            if (action.NeedsMovement)
            {
                actor.AnimState = UnitBattleAnimationState.Mov;
            }
            else
            {
                actor.AnimState = Enum.TryParse<UnitBattleAnimationState>(action.WindupAnim, out var anim)
                    ? anim
                    : UnitBattleAnimationState.Mag;
            }

            mgr.LoopState.CurrentActor = actor;
            mgr.LoopState.IsHitCalculated = false;
            mgr.LoopState.Phase = LoopPhase.ActionExecuting;
        }

        private static BTStatus Action_StepActionExecution(BattleContext ctx)
        {
            var actor = ctx.Manager.LoopState.CurrentActor;
            if (actor == null) return BTStatus.Failure;

            var action = actor.CurrentAction;
            if (action == null) return BTStatus.Failure;

            var target = actor.CurrentTarget;
            float dt = ctx.DeltaTime;

            // 推进动作计时
            bool isFinished = action.Tick(dt);

            // 阶段状态驱动
            if (!action.IsInRecovery)
            {
                // === 前摇阶段 ===
                if (action.NeedsMovement)
                {
                    actor.AnimState = UnitBattleAnimationState.Mov;
                    // 位移插值严格跟随前摇进度 (0.0 ~ 1.0)
                    actor.MoveProgress = Math.Clamp(action.ElapsedTimer / MathF.Max(0.0001f, action.Windup), 0.0f, 1.0f);
                }
                else
                {
                    // 原地施法/聚气前摇
                    actor.AnimState = Enum.TryParse<UnitBattleAnimationState>(action.WindupAnim, out var anim)
                        ? anim
                        : UnitBattleAnimationState.Mag;
                }
            }
            else
            {
                if (actor.AttackType == 1 && !action.Bullet)
                {
                    action.Bullet = true;
                    SpawnBullet(ctx, actor, target);
                }

                // === 后摇阶段 ===
                if (action.NeedsMovement)
                {
                    actor.MoveProgress = 1.0f;
                }

                // 播放攻击动画或法术释放动画
                actor.AnimState = Enum.TryParse<UnitBattleAnimationState>(action.RecoveryAnim, out var anim)
                    ? anim
                    : UnitBattleAnimationState.Atk;
            }

            // === 后摇结束：统一结算伤害！===
            if (isFinished)
            {
                ExecuteHitCalculation(ctx, actor, target);

                // 准备退回原位：仅切换为 Bak 动画，不阻塞战斗主循环
                if (action.NeedsMovement)
                {
                    actor.AnimState = UnitBattleAnimationState.Bak;
                    actor.MoveProgress = 1.0f;
                }
                else
                {
                    actor.AnimState = actor.IsDefending ? UnitBattleAnimationState.Def : UnitBattleAnimationState.Stn;
                    actor.MoveProgress = 0f;
                }

                // 动作完成，重置 ATB
                actor.ResetAtb();
                actor.CurrentAction = null;

                // 推进循环状态机至终局检测并恢复跑条
                ctx.Manager.LoopState.CurrentActor = null;
                ctx.Manager.LoopState.Phase = LoopPhase.CheckBattleOver;
                return BTStatus.Success;
            }

            return BTStatus.Running;
        }

        private static void ExecuteHitCalculation(BattleContext ctx, BattleUnit actor, BattleUnit target)
        {
            // 命中率判定
            bool isHit = false;

            if (target != null && target.IsAlive)
            {
                if (target.MoveProgress < 0.01f)
                {
                    isHit = true;
                }
            }

            if (target != null)
            {
                if (isHit)
                {
                    // 命中：扣血并飘出伤害数字
                    ApplyDamage(ctx, actor, target);

                    // 死亡则直接虚弱倒下，存活则播放简短受击硬直动作
                    target.AnimState = target.IsAlive ? UnitBattleAnimationState.Hit : UnitBattleAnimationState.Wek;
                    target.AnimationTimer = target.IsAlive ? HIT_STUN_TIME : 0f;
                }
                else
                {
                    if (target.MoveProgress < 0.01f)
                    {
                        // 未命中：飘出 MISS 提示
                        target.AnimState = UnitBattleAnimationState.Red;
                        target.AnimationTimer = HIT_STUN_TIME;
                    }

                    SpawnDamageText(ctx.Scene, target.OriginWorldPos, "MISS");
                }
            }

            ctx.Manager.LoopState.IsHitCalculated = true;
        }

        private static void ApplyDamage(BattleContext ctx, BattleUnit attacker, BattleUnit defender)
        {
            // 1. 数值计算
            float rawAtk = attacker.Attributes.Attack.Total + attacker.Attributes.Strength.Total;
            float rawDef = defender.Attributes.Defense.Total + defender.Attributes.Physique.Total;
            float damage = MathF.Max(1.0f, rawAtk - rawDef * 0.5f);

            if (defender.IsDefending)
            {
                damage = MathF.Max(1.0f, damage * 0.5f);
            }

            // 2. 扣减 HP
            defender.Attributes.HP.Modify(-damage);

            // 3. 在受击者头顶生成飘字预制体
            SpawnDamageText(ctx.Scene, defender.OriginWorldPos, $"{(int)damage}");

            if(defender.Attributes.HP.Current<=0)
            {
                GameShared.EventBus.Publish(new DeadEvent { u =defender });
            }
        }

        private static void SpawnBullet(BattleContext ctx, BattleUnit actor, BattleUnit target)
        {
            var bullet = ResourceManager.Instance.Load<Prefab>($"{CONS.ResDir}/Bullets/{actor.BulletName}.res");

            if (bullet == null) return;

            var node = ctx.Scene.NewNode(bullet, pos: actor.CurrPos);

            var s = node.GetComponent<BulletScript>();
            s.target_pos = target.OriginWorldPos;
        }

        /// <summary>
        /// 生成浮动伤害文字
        /// </summary>
        private static void SpawnDamageText(Scene scene, Vector3 worldPos, string text)
        {
            if (scene == null) return;

            var prefab = ResourceManager.Instance.Load<Prefab>(DAMAGE_TEXT_PREFAB_URL);
            if (prefab == null) return;

            // 在目标世界坐标上方 1 个单位处生成
            var node = scene.NewNode(prefab, pos: worldPos + Vector3.UnitY);
            if (node == null) return;

            var tex = node.GetComponent<TextRender3D>();
            if (tex != null)
            {
                tex.Text = text;
            }

            var script = node.GetComponent<DamageTextScript>();
            script?.Start();
        }

        #endregion
    }
}