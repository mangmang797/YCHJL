using LazyCat.Core;
using System.Numerics;

namespace ExampleYCHJL.Scripts.Plot
{
    /// <summary>
    /// 剧情指令抽象基类
    /// </summary>
    public abstract class PlotCommand
    {
        internal bool HasStarted { get; set; } = false;

        /// <summary> 指令首次执行时调用一次 </summary>
        public virtual void OnEnter() { }

        /// <summary> 每帧更新，返回 true 表示当前指令完成，可以进行下一个 </summary>
        public abstract bool OnUpdate(float deltaTime);

        /// <summary> 指令完成离开时调用一次 </summary>
        public virtual void OnExit() { }
    }

    /// <summary>
    /// 剧情顺序执行队列
    /// </summary>
    public class PlotSequence
    {
        private readonly Queue<PlotCommand> _commands = new Queue<PlotCommand>();

        /// <summary> 当前正在执行的指令（调试时可以在 Inspector 直接看它） </summary>
        public PlotCommand CurrentCommand => _commands.Count > 0 ? _commands.Peek() : null;

        /// <summary> 是否全部执行完毕 </summary>
        public bool IsFinished => _commands.Count == 0;

        /// <summary> 链式添加指令 </summary>
        public PlotSequence Add(PlotCommand cmd)
        {
            if (cmd != null) _commands.Enqueue(cmd);
            return this;
        }

        /// <summary> 在 Update 里驱动队列推进 </summary>
        public void Update(float deltaTime)
        {
            // 防御性计数，防止全是死循环指令卡死主线程
            int executeCount = 0;
            const int maxInstantCommandsPerFrame = 100;

            while (_commands.Count > 0 && executeCount < maxInstantCommandsPerFrame)
            {
                executeCount++;
                var cmd = _commands.Peek();

                // 首次进入触发 OnEnter
                if (!cmd.HasStarted)
                {
                    cmd.HasStarted = true;
                    cmd.OnEnter();
                }

                // 轮询当前指令
                if (cmd.OnUpdate(deltaTime))
                {
                    cmd.OnExit();
                    _commands.Dequeue();
                    // 【关键改动】：弹掉完成的指令后，不跳出！继续 while 循环立刻执行下一个！
                }
                else
                {
                    // 碰到了耗时指令（如路径移动、等动画、等对话），本帧才真正挂起等待
                    break;
                }
            }
        }

        /// <summary> 调试神器：一键跳过当前指令 </summary>
        public void SkipCurrent()
        {
            if (_commands.Count > 0)
            {
                var cmd = _commands.Dequeue();
                cmd.OnExit();
            }
        }
    }

    #region 常用通用指令封装 (可随项目按需扩展)

    /// <summary> 瞬时执行一个委托（如开关节点、改标志位） </summary>
    public class ActionCmd : PlotCommand
    {
        private readonly Action _action;
        public ActionCmd(Action action) => _action = action;

        public override bool OnUpdate(float deltaTime)
        {
            _action?.Invoke();
            return true; // 瞬时完成
        }
    }

    /// <summary> 节点显隐控制指令 </summary>
    public class SetActiveCmd : PlotCommand
    {
        private readonly Node _node;
        private readonly bool _active;
        public SetActiveCmd(Node node, bool active) { _node = node; _active = active; }

        public override bool OnUpdate(float deltaTime)
        {
            if (_node != null) _node.ActiveSelf = _active;
            return true;
        }
    }

    public class SetPositionCmd : PlotCommand
    {
        private readonly Node _node;
        private readonly Vector3 _value;
        public SetPositionCmd(Node node, Vector3 active) { _node = node; _value = active; }

        public override bool OnUpdate(float deltaTime)
        {
            if (_node != null) _node.Position = _value;
            return true;
        }
    }

    public class MovePathCmd : PlotCommand
    {
        private readonly Node _node;
        private readonly PathResource _path;
        public float Speed { get; set; }
        private readonly NPCAnimPack _animPack;
        private readonly NPCDir? _endDirection; // 可选：到达终点后的强制朝向，为空则保持移动结束时的朝向

        private Node _sprite;
        private AnnotatedSprtieProxy _proxy;
        private int _currentIndex = 0;
        private NPCDir _currentDirection = NPCDir.s;
        private const float ArriveDistance = 0.05f;

        /// <summary>
        /// 构造函数 1：自动从节点上的 NPCContorl2 读取 Animation 动画包、WalkSpeed 和初始朝向
        /// </summary>
        public MovePathCmd(Node node, PathResource path, NPCDir? endDirection = null)
        {
            _node = node;
            _path = path;
            _endDirection = endDirection;

            // 尝试从节点获取 NPCContorl2 预设信息
            var ctrl = node.GetComponent<NPCContorl2>();
            if (ctrl != null)
            {
                _animPack = ctrl.Animation;
                Speed = ctrl.WalkSpeed;
                _currentDirection = ctrl.CurrentDirection;
            }
            else
            {
                Speed = 2.5f;
                _currentDirection = NPCDir.s;
                _animPack = default;
            }
        }

        /// <summary>
        /// 构造函数 2：手动指定独立的动画包配置与移动速度
        /// </summary>
        public MovePathCmd(Node node, PathResource path, NPCAnimPack animPack, float speed = 2.5f, NPCDir? endDirection = null)
        {
            _node = node;
            _path = path;
            _animPack = animPack;
            Speed = speed;
            _endDirection = endDirection;
        }

        public override void OnEnter()
        {
            _currentIndex = 0;
            _proxy = _node.GetComponentInTree<AnnotatedSprtieProxy>();
            _sprite = _node.GetChild("Sprite");

            // 如果节点上挂了自主巡逻的 NPCContorl2，剧情接管时先将自主脚本禁用，防止行为冲突
            var ctrl = _node.GetComponent<NPCContorl2>();
            if (ctrl != null)
            {
                ctrl.IsEnabled = false;
            }

            if (_path != null && _path.Points.Count > 0)
            {
                _node.Position = _path.Points[0];
            }
        }

        public override bool OnUpdate(float deltaTime)
        {
            List<Vector3> points = _path?.Points;

            // 无有效路径直接结束
            if (points == null || points.Count == 0)
            {
                SetStandAnim();
                return true;
            }

            // 已经到达全部路点终点
            if (_currentIndex >= points.Count)
            {
                SetStandAnim();
                return true;
            }

            Vector3 targetPoint = points[_currentIndex];
            Vector3 diff = targetPoint - _node.Position;
            float distance = diff.Length();
            float moveStep = Speed * deltaTime;

            // 到达当前路点判定（参考 NPCContorl2）
            if (distance <= MathF.Max(ArriveDistance, moveStep))
            {
                _node.Position = targetPoint; // 吸附对齐当前路点
                _currentIndex++;

                if (_currentIndex >= points.Count)
                {
                    SetStandAnim();
                    return true; // 走完全部路点
                }
            }
            else
            {
                // 向目标路点步进
                Vector3 dir = Vector3.Normalize(diff);
                _node.Position += dir * moveStep;

                // 更新 4 方向枚举
                _currentDirection = GetDirection(dir.X, dir.Z, _currentDirection);

                // 更新走动动画与 Sprite 旋转
                UpdateAnimAndRotation(isMoving: true);
            }

            return false;
        }

        public override void OnExit()
        {
            // 如果指定了最终站立朝向，则强制应用
            if (_endDirection.HasValue)
            {
                _currentDirection = _endDirection.Value;
            }

            SetStandAnim();
        }

        /// <summary>
        /// 设置为站立状态动画
        /// </summary>
        private void SetStandAnim()
        {
            UpdateAnimAndRotation(isMoving: false);
        }

        /// <summary>
        /// 更新动画和 Sprite 节点的局部 Y 轴旋转（严格匹配 NPCContorl2 规则）
        /// </summary>
        private void UpdateAnimAndRotation(bool isMoving)
        {
            NPCAction action = isMoving ? NPCAction.wlk : NPCAction.stn;

            // 1. 播放动画，从 NPCAnimPack 直接读取，不再拼接字符串
            if (_proxy != null)
            {
                if (!string.IsNullOrEmpty(_animPack.atlas) && _proxy.AtlasName != _animPack.atlas)
                {
                    _proxy.AtlasName = _animPack.atlas;
                }

                string animName = _animPack.GetAnimName(action, _currentDirection);
                if (!string.IsNullOrEmpty(animName) && _proxy.AnimationName != animName)
                {
                    _proxy.AnimationName = animName;
                }
            }

            // 2. 旋转 Sprite 节点（4 方向枚举分支）
            if (_sprite != null)
            {
                float y = _currentDirection switch
                {
                    NPCDir.w => 270f,
                    NPCDir.n => 180f,
                    NPCDir.e => 90f,
                    _ => 0f // NPCDir.s 正南
                };
                _sprite.LocalEuler = new Vector3(0, y, 0);
            }
        }

        /// <summary>
        /// 依据 X 和 Z 的位移主导分量计算 4 个方向（移植自 NPCContorl2）
        /// </summary>
        private static NPCDir GetDirection(float x, float z, NPCDir currentDir)
        {
            if (MathF.Abs(x) < 0.0001f && MathF.Abs(z) < 0.0001f)
            {
                return currentDir;
            }

            // 比较 X 与 Z 的绝对值，取移动幅度最大的轴作为主方向
            if (MathF.Abs(x) > MathF.Abs(z))
            {
                return x > 0 ? NPCDir.e : NPCDir.w; // 东西向
            }
            else
            {
                return z < 0 ? NPCDir.n : NPCDir.s; // 南北向
            }
        }
    }
    ///// <summary>
    ///// 角色沿路径移动指令（完全还原 NPCContorl 的移动、4方向计算、Sprite旋转与动画切换）
    ///// </summary>
    //public class MovePathCmd : PlotCommand
    //{
    //    private readonly Node _node;
    //    private readonly PathResource _path;
    //    private readonly float _speed;
    //    private readonly string _npcCode;
    //    private readonly string _atlas;
    //    private readonly string _endDirection; // 可选：到达终点后的强制朝向，为空则保持移动结束时的朝向

    //    private Node _sprite;
    //    private AnnotatedSprtieProxy _proxy;
    //    private int _currentIndex = 0;
    //    private string _currentDirection = "s";
    //    private const float ArriveDistance = 0.05f;

    //    /// <summary>
    //    /// 构造函数 1：自动从节点上的 NPCContorl 读取 NPCCode、Atlas 和 WalkSpeed
    //    /// </summary>
    //    public MovePathCmd(Node node, PathResource path, string endDirection = null)
    //    {
    //        _node = node;
    //        _path = path;
    //        _endDirection = endDirection;

    //        // 尝试从节点获取 NPCContorl 预设信息
    //        var ctrl = node.GetComponent<NPCContorl>();
    //        if (ctrl != null)
    //        {
    //            _npcCode = ctrl.NPCCode;
    //            _atlas = ctrl.Atlas;
    //            _speed = ctrl.WalkSpeed;
    //            _currentDirection = ctrl.CurrentDirection;
    //        }
    //        else
    //        {
    //            _speed = 2.5f;
    //            _currentDirection = "s";
    //        }
    //    }

    //    /// <summary>
    //    /// 构造函数 2：手动指定角色代号与图集
    //    /// </summary>
    //    public MovePathCmd(Node node, PathResource path, string npcCode, string atlas, float speed = 2.5f, string endDirection = null)
    //    {
    //        _node = node;
    //        _path = path;
    //        _npcCode = npcCode;
    //        _atlas = atlas;
    //        _speed = speed;
    //        _endDirection = endDirection;
    //    }

    //    public override void OnEnter()
    //    {
    //        _currentIndex = 0;
    //        _proxy = _node.GetComponentInTree<AnnotatedSprtieProxy>();
    //        _sprite = _node.GetChild("Sprite");

    //        // 如果节点上挂了自主巡逻的 NPCContorl，剧情接管时先将自主脚本禁用，防止逻辑冲突
    //        var ctrl = _node.GetComponent<NPCContorl>();
    //        if (ctrl != null)
    //        {
    //            ctrl.IsEnabled = false;
    //        }

    //        if (_path != null && _path.Points.Count > 0)
    //        {
    //            _node.Position = _path.Points[0];
    //        }
    //    }

    //    public override bool OnUpdate(float deltaTime)
    //    {
    //        List<Vector3> points = _path?.Points;

    //        // 无有效路径直接结束
    //        if (points == null || points.Count == 0)
    //        {
    //            SetStandAnim();
    //            return true;
    //        }

    //        // 已经到终点
    //        if (_currentIndex >= points.Count)
    //        {
    //            SetStandAnim();
    //            return true;
    //        }

    //        Vector3 targetPoint = points[_currentIndex];
    //        Vector3 diff = targetPoint - _node.Position;
    //        float distance = diff.Length();
    //        float moveStep = _speed * deltaTime;

    //        // 到达当前路点判定（参考 NPCContorl）
    //        if (distance <= MathF.Max(ArriveDistance, moveStep))
    //        {
    //            _node.Position = targetPoint; // 吸附对齐当前路点
    //            _currentIndex++;

    //            if (_currentIndex >= points.Count)
    //            {
    //                SetStandAnim();
    //                return true; // 走完全部路点
    //            }
    //        }
    //        else
    //        {
    //            // 向目标路点步进
    //            Vector3 dir = Vector3.Normalize(diff);
    //            _node.Position += dir * moveStep;

    //            // 更新 4 方向
    //            _currentDirection = GetDirectionName(dir.X, dir.Z, _currentDirection);

    //            // 更新走动动画与 Sprite 旋转
    //            UpdateAnimAndRotation(isMoving: true);
    //        }

    //        return false;
    //    }

    //    public override void OnExit()
    //    {
    //        // 如果指定了最终站立朝向，则应用最终朝向
    //        if (!string.IsNullOrEmpty(_endDirection))
    //        {
    //            _currentDirection = _endDirection;
    //        }

    //        SetStandAnim();
    //    }

    //    /// <summary>
    //    /// 设置为站立状态动画
    //    /// </summary>
    //    private void SetStandAnim()
    //    {
    //        UpdateAnimAndRotation(isMoving: false);
    //    }

    //    /// <summary>
    //    /// 更新动画和 Sprite 节点的局部 Y 轴旋转（严格匹配 NPCContorl 规则）
    //    /// </summary>
    //    private void UpdateAnimAndRotation(bool isMoving)
    //    {
    //        string action = isMoving ? "mov" : "stn";

    //        // 1. 播放动画，格式：{NPCCode}_{Action}_{Direction}
    //        if (_proxy != null)
    //        {
    //            if (!string.IsNullOrEmpty(_atlas))
    //            {
    //                _proxy.AtlasName = _atlas;
    //            }

    //            if (!string.IsNullOrEmpty(_npcCode))
    //            {
    //                string animName = $"{_npcCode}_{action}_{_currentDirection}";
    //                if (_proxy.AnimationName != animName)
    //                {
    //                    _proxy.AnimationName = animName;
    //                }
    //            }
    //        }

    //        // 2. 旋转 Sprite 节点
    //        if (_sprite != null)
    //        {
    //            float y = _currentDirection switch
    //            {
    //                "w" => 270f,
    //                "n" => 180f,
    //                "e" => 90f,
    //                _ => 0f // "s" 正南
    //            };
    //            _sprite.LocalEuler = new Vector3(0, y, 0);
    //        }
    //    }

    //    /// <summary>
    //    /// 依据 X 和 Z 的位移主导分量计算 4 个方向（完全移植自 NPCContorl）
    //    /// </summary>
    //    private static string GetDirectionName(float x, float z, string currentDir)
    //    {
    //        if (MathF.Abs(x) < 0.0001f && MathF.Abs(z) < 0.0001f)
    //        {
    //            return currentDir;
    //        }

    //        // 比较 X 与 Z 的绝对值，取移动幅度最大的轴作为主方向
    //        if (MathF.Abs(x) > MathF.Abs(z))
    //        {
    //            return x > 0 ? "e" : "w"; // 东西向
    //        }
    //        else
    //        {
    //            return z < 0 ? "n" : "s"; // 南北向
    //        }
    //    }
    //}

    /// <summary> 播放动画并等待播放完毕的指令 </summary>
    public class PlayAnimWaitCmd : PlotCommand
    {
        private readonly Node _node;
        private readonly string _atlas;
        private readonly string _anim;
        private float _endTime;

        public PlayAnimWaitCmd(Node node, string atlas, string anim)
        {
            _node = node;
            _atlas = atlas;
            _anim = anim;
        }

        public override void OnEnter()
        {
            var proxy = _node.GetComponent<AnnotatedSprtieProxy>();
            proxy.AtlasName = _atlas;
            proxy.AnimationName = _anim;

            var info = proxy.GetAnimaInfo();
            // 计算动画结束的时间戳
            _endTime = (float)(Time.RenderBegin + (info.frame_count / info.fps));
        }

        public override bool OnUpdate(float deltaTime)
        {
            return Time.RenderBegin >= _endTime;
        }
    }

    /// <summary> 纯播放动画不等待的指令 </summary>
    public class PlayAnimCmd : PlotCommand
    {
        private readonly Node _node;
        private readonly string _atlas;
        private readonly string _anim;

        public PlayAnimCmd(Node node, string atlas, string anim)
        {
            _node = node;
            _atlas = atlas;
            _anim = anim;
        }

        public override bool OnUpdate(float deltaTime)
        {
            var proxy = _node.GetComponent<AnnotatedSprtieProxy>();
            proxy.AtlasName = _atlas;
            proxy.AnimationName = _anim;
            return true;
        }
    }

    /// <summary> 触发对话并等待对话结束的指令 </summary>
    public class DialogueCmd : PlotCommand
    {
        private readonly string _dialogueCode;
        private readonly Action<GameEvent> _publisher;

        private readonly LCID scene_id;

        public DialogueCmd(string dialogueCode, LCID scene_id, Action<GameEvent> publisher)
        {
            this.scene_id = scene_id;
            _dialogueCode = dialogueCode;
            _publisher = publisher;
        }

        public override void OnEnter()
        {
            _publisher?.Invoke(new GameEvent
            {
                code = _dialogueCode,
                type = GEType.Dialogue,
                scene_id = scene_id,
            });
        }

        public override bool OnUpdate(float deltaTime)
        {
            // 当 GameShared.Dialogue 变为 false 时表示对话结束
            return !GameShared.Dialogue;
        }
    }

    #endregion
}