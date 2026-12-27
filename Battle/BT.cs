using LazyCat.Core;

namespace ExampleYCHJL.Battle
{
    public enum BTStatus { 
        Success, 
        Failure, 
        Running
    }

    // 上下文：打包整场战斗的核心引用
    public class BattleContext
    {
        internal BattleManager Manager;
        public float DeltaTime;
        public Scene Scene;
    }

    public abstract class BTNode
    {
        public abstract BTStatus Tick(BattleContext ctx);
    }

    // 组合节点：顺序执行 (遇 Failure 则退出)
    public class BTSequence : BTNode
    {
        private readonly List<BTNode> _children = new();
        public BTSequence(params BTNode[] nodes) => _children.AddRange(nodes);

        public override BTStatus Tick(BattleContext ctx)
        {
            foreach (var child in _children)
            {
                var status = child.Tick(ctx);
                if (status != BTStatus.Success) return status;
            }
            return BTStatus.Success;
        }
    }

    // 组合节点：选择执行 (遇 Success 则退出)
    public class BTSelector : BTNode
    {
        private readonly List<BTNode> _children = new();
        public BTSelector(params BTNode[] nodes) => _children.AddRange(nodes);

        public override BTStatus Tick(BattleContext ctx)
        {
            foreach (var child in _children)
            {
                var status = child.Tick(ctx);
                if (status != BTStatus.Failure) return status;
            }
            return BTStatus.Failure;
        }
    }

    // 动作节点
    public class BTAction : BTNode
    {
        private readonly Func<BattleContext, BTStatus> _action;
        public BTAction(Func<BattleContext, BTStatus> action) => _action = action;
        public override BTStatus Tick(BattleContext ctx) => _action(ctx);
    }
}
