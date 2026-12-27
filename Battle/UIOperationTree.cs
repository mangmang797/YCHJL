using ExampleYCHJL.Battle;
using LazyCat.Core;
using LazyCat.Core.Physics;
using System.Collections.Generic;

namespace ExampleYCHJL.Battle.BT
{
    public static class UIOperationTree
    {
        public static BTNode Create()
        {
            return new BTSelector(
                BuildTargetSelectionBranch(),
                BuildSubMenuBranch(),
                BuildCommandMenuWaitBranch()
            );
        }

        // 分支 1：选目标阶段 (Stage == TargetSelect)
        private static BTNode BuildTargetSelectionBranch()
        {
            return new BTSequence(
                new BTAction(Condition_IsTargetSelectStage),
                new BTSelector(
                    new BTAction(Action_TryCancelTargetSelect),
                    new BTAction(Action_UpdateMouseRaycast),
                    new BTAction(Action_TryConfirmTarget)
                )
            );
        }

        // 分支 2：二级子菜单阶段 (Stage == SubMenu，法宝/绝学/诸态)
        private static BTNode BuildSubMenuBranch()
        {
            return new BTSequence(
                new BTAction(Condition_IsSubMenuStage),
                new BTSelector(
                    new BTAction(Action_TryCancelSubMenu), // ← 关键：全局监听子菜单取消！
                    new BTAction(Action_WaitSubMenuInput)
                )
            );
        }

        // 分支 3：主菜单阶段 (Stage == CommandMenu)
        private static BTNode BuildCommandMenuWaitBranch()
        {
            return new BTSequence(
                new BTAction(Condition_IsCommandMenuStage),
                new BTAction(Action_WaitMenuInput)
            );
        }

        #region 条件检查

        private static BTStatus Condition_IsTargetSelectStage(BattleContext ctx) =>
            ctx.Manager.UIState.Stage == UIStage.TargetSelect ? BTStatus.Success : BTStatus.Failure;

        private static BTStatus Condition_IsSubMenuStage(BattleContext ctx) =>
            ctx.Manager.UIState.Stage == UIStage.SubMenu ? BTStatus.Success : BTStatus.Failure;

        private static BTStatus Condition_IsCommandMenuStage(BattleContext ctx) =>
            ctx.Manager.UIState.Stage == UIStage.CommandMenu ? BTStatus.Success : BTStatus.Failure;

        #endregion

        #region 取消与交互逻辑

        // 选目标取消：法宝/绝学回退到 SubMenu，普攻回退到 CommandMenu
        private static BTStatus Action_TryCancelTargetSelect(BattleContext ctx)
        {
            if (Input.GetKey(Key.Escape).keydown || Input.GetMouseBtn(MouseButton.Right).keydown)
            {
                ctx.Manager.UIState.HoveredSlot = -1;

                if (ctx.Manager.UIState.PendingCommand == BattleCommandType.MagicItem ||
                    ctx.Manager.UIState.PendingCommand == BattleCommandType.Skill)
                {
                    ctx.Manager.UIState.Stage = UIStage.SubMenu;
                }
                else
                {
                    ctx.Manager.UIState.Stage = UIStage.CommandMenu;
                }

                return BTStatus.Success;
            }

            return BTStatus.Failure;
        }

        // 二级菜单取消：按 ESC / 右键 100% 稳妥回退到主菜单！
        private static BTStatus Action_TryCancelSubMenu(BattleContext ctx)
        {
            if (Input.GetKey(Key.Escape).keydown || Input.GetMouseBtn(MouseButton.Right).keydown)
            {
                ctx.Manager.UIState.Stage = UIStage.CommandMenu;
                return BTStatus.Success;
            }

            return BTStatus.Failure;
        }

        private static BTStatus Action_UpdateMouseRaycast(BattleContext ctx)
        {
            var cam = ctx.Scene.GetNode("MainCamera")?.GetComponent<Camera>();
            if (cam == null) return BTStatus.Failure;

            var ray = cam.GetRayFromMouse();
            var hits = new List<RaycastHit>();
            ctx.Scene.RaycastAll(ray.Origin, ray.Direction, float.MaxValue, hits);

            ctx.Manager.UIState.HoveredSlot = -1;

            foreach (var hit in hits)
            {
                var slot = hit.Collider?.Node.GetComponentInAncestors<IBattleSlot>();
                if (slot != null && slot.Faction == BattleFaction.Enemy)
                {
                    ctx.Manager.UIState.HoveredSlot = slot.Slot;
                    ctx.Manager.UIState.HoveredFaction = slot.Faction;
                    break;
                }
            }

            return BTStatus.Failure;
        }

        private static BTStatus Action_TryConfirmTarget(BattleContext ctx)
        {
            if (!Input.GetMouseBtn(MouseButton.Left).keydown && !Input.GetKey(Key.Enter).keydown)
            {
                return BTStatus.Running;
            }

            int slot = ctx.Manager.UIState.HoveredSlot;
            if (slot < 0) return BTStatus.Running;

            var target = ctx.Manager.EnemyField[slot];
            if (target != null && target.IsAlive)
            {
                ctx.Manager.UIState.ConfirmedTarget = target;
                ctx.Manager.UIState.Stage = UIStage.None;
                return BTStatus.Success;
            }

            return BTStatus.Running;
        }

        private static BTStatus Action_WaitSubMenuInput(BattleContext ctx) => BTStatus.Running;
        private static BTStatus Action_WaitMenuInput(BattleContext ctx) => BTStatus.Running;

        #endregion
    }
}