using ExampleYCHJL.Battle;
using ExampleYCHJL.Compontents;
using ExampleYCHJL.Serialize;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.NPath;
using LazyCat.Core.Serialize;
using System.Numerics;
using System.Reflection.Emit;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace ExampleYCHJL.Scripts
{
    public enum NPCAction
    {
        stn,    // 站立
        wlk,    // 行走
    }

    public enum NPCDir
    {
        n,      // 北 (上)
        s,      // 南 (下)
        e,      // 东 (右)
        w,      // 西 (左)
    }

    public struct NPCAnimPack
    {
        [EP]
        public string atlas;
        [EP]
        public string stn_n;

        [EP]
        public string stn_s;

        [EP]
        public string stn_e;

        [EP]
        public string stn_w;

        [EP]
        public string wlk_n;

        [EP]
        public string wlk_s;

        [EP]
        public string wlk_e;

        [EP]
        public string wlk_w;

        /// <summary>
        /// 根据动作与朝向获取对应的动画名
        /// </summary>
        public readonly string GetAnimName(NPCAction action, NPCDir dir)
        {
            return (action, dir) switch
            {
                (NPCAction.stn, NPCDir.n) => stn_n,
                (NPCAction.stn, NPCDir.s) => stn_s,
                (NPCAction.stn, NPCDir.e) => stn_e,
                (NPCAction.stn, NPCDir.w) => stn_w,

                (NPCAction.wlk, NPCDir.n) => wlk_n,
                (NPCAction.wlk, NPCDir.s) => wlk_s,
                (NPCAction.wlk, NPCDir.e) => wlk_e,
                (NPCAction.wlk, NPCDir.w) => wlk_w,

                _ => string.Empty
            };
        }
    }


    [AutoSerialize]
    public partial class NPCContorl2 : YScript, INPCInfo
    {
        public NPCContorl2(NewObjectContext noc) : base(noc)
        {
        }

        private AnnotatedSprtieProxy proxy;
        private Node Sprite;


        [EP]
        [NeedSerialize]
        public float WalkSpeed { get; set; } = 2.5f;

        [EnumEP]
        [NeedSerialize]
        public NPCAction CurrentAction { get; private set; } = NPCAction.stn;

        [EnumEP]
        [NeedSerialize]
        public NPCDir CurrentDirection { get; private set; } = NPCDir.s;

        [SimpleStructEP]
        [NeedSerialize(typeof(Serializer_NPCAnimPack))]
        public NPCAnimPack Animation { get; set; }

        [EP]
        [NeedSerialize]
        public string NPCCode { get; set; } = UnitCode.Xiahouyizhimu;


        [ResourceEP(ResourceType.Path)]
        [NeedSerialize]
        public PathResource Path { get; set; }

        [EnumEP]
        [NeedSerialize]
        public EMoveMode MoveMode { get; set; } = EMoveMode.PingPong;

        Interactive interactive;

        Vector3 speed;

        // ---------- 寻路控制变量 ----------
        private int _currentPointIndex = 0;
        private int _pingPongStep = 1;              // PingPong 步进方向（+1 向前，-1 向后）
        private const float ArriveDistance = 0.05f; // 到达路点的判定容差距离

        protected override void Init()
        {
            base.Init();

            if (Path == null)
            {
                var pc = Node.GetComponent<PathCreater>();
                Path = pc?.Path;
            }

            interactive = Node.GetComponentInTree<Interactive>();
        }

        public override void OnUpdate()
        {
            Move();
            LookAt();
            Anim();
        }

        /// <summary>
        /// 播放对应动画，不再拼接字符串，直接根据当前状态从配置包中读取
        /// </summary>
        private void Anim()
        {
            proxy ??= Node.GetComponentInTree<AnnotatedSprtieProxy>();
            if (proxy == null) return;

            string animName = Animation.GetAnimName(CurrentAction, CurrentDirection);

            if (!AnnotatedSprtieAnimationSystem.Instance.Exist(Animation.atlas, animName))
            {
                return;
            }

            // 设置图集
            if (!string.IsNullOrEmpty(Animation.atlas) && proxy.AtlasName != Animation.atlas)
            {
                proxy.AtlasName = Animation.atlas;
            }

            // 从预设的 8 个动画中精准匹配目标动画名

            if (!string.IsNullOrEmpty(animName) && proxy.AnimationName != animName)
            {
                proxy.AnimationName = animName;
            }


        }

        private void LookAt()
        {
            if(GameShared.Dialogue)
            {
                if(GameShared.DialogueTarget== interactive?.ObjectID)
                {
                    Vector3 dir = Vector3.Normalize(GameShared.PlayerPositon-Node.Position);

                    CurrentAction = NPCAction.stn;
                    CurrentDirection = GetDirection(dir.X, dir.Z);
                }
            }
        }

        private void Move()
        {
            if (GameShared.Dialogue)
            {
                StopMove();
                return;
            }

            List<Vector3> points = Path?.Points;

            // 1. 无有效路径时停止移动
            if (points == null || points.Count == 0)
            {
                StopMove();
                UpdateSpriteRotation();
                return;
            }

            // 2. 只有 1 个点时，移到目标点后站立
            if (points.Count == 1)
            {
                Vector3 singleTarget = points[0];
                Vector3 toTarget = singleTarget - Node.Position;
                if (toTarget.Length() > ArriveDistance)
                {
                    StepTowards(singleTarget);
                }
                else
                {
                    Node.Position = singleTarget;
                    StopMove();
                }
                UpdateSpriteRotation();
                return;
            }

            // 3. 校验路点索引边界
            if (_currentPointIndex < 0 || _currentPointIndex >= points.Count)
            {
                _currentPointIndex = 0;
            }

            Vector3 targetPoint = points[_currentPointIndex];
            Vector3 diff = targetPoint - Node.Position;
            float distance = diff.Length();
            float moveStep = WalkSpeed * (float)Time.RenderDelta;

            // 4. 到达当前目标点判定
            if (distance <= MathF.Max(ArriveDistance, moveStep))
            {
                Node.Position = targetPoint; // 吸附对齐当前路点
                SelectNextPoint(points.Count);
            }
            else
            {
                // 朝当前目标点走一步
                StepTowards(targetPoint);
            }

            // 5. 更新 Sprite 旋转
            UpdateSpriteRotation();
        }

        /// <summary>
        /// 朝目标路点移动一步
        /// </summary>
        private void StepTowards(Vector3 target)
        {
            Vector3 diff = target - Node.Position;
            Vector3 dir = Vector3.Normalize(diff);

            speed = dir * WalkSpeed;
            Node.Position += speed * (float)Time.RenderDelta;

            CurrentAction = NPCAction.wlk;
            CurrentDirection = GetDirection(dir.X, dir.Z);
        }

        /// <summary>
        /// 停下移动并重置为站立状态
        /// </summary>
        private void StopMove()
        {
            speed = Vector3.Zero;
            CurrentAction = NPCAction.stn;
        }

        /// <summary>
        /// 切换下一个路点索引
        /// </summary>
        private void SelectNextPoint(int totalPoints)
        {
            switch (MoveMode)
            {
                case EMoveMode.Loop:
                    _currentPointIndex = (_currentPointIndex + 1) % totalPoints;
                    break;

                case EMoveMode.PingPong:
                    _currentPointIndex += _pingPongStep;
                    if (_currentPointIndex >= totalPoints)
                    {
                        _pingPongStep = -1;
                        _currentPointIndex = totalPoints - 2;
                    }
                    else if (_currentPointIndex < 0)
                    {
                        _pingPongStep = 1;
                        _currentPointIndex = 1;
                    }
                    break;
            }
        }

        /// <summary>
        /// 更新展示 Sprite 节点的 Y 轴旋转（严格 4 方向枚举）
        /// </summary>
        private void UpdateSpriteRotation()
        {
            Sprite ??= Node.GetChild("Sprite");
            if (Sprite == null) return;

            float y = CurrentDirection switch
            {
                NPCDir.w => 270f,
                NPCDir.n => 180f,
                NPCDir.e => 90f,
                _ => 0f // NPCDir.s 正南
            };

            Sprite.LocalEuler = new Vector3(0, y, 0);
        }

        /// <summary>
        /// 依据 X 和 Z 的主导分量计算枚举朝向（Up = -Z, Down = +Z, Left = -X, Right = +X）
        /// </summary>
        private NPCDir GetDirection(float x, float z)
        {
            // 几乎没有位移时，保留原朝向
            if (MathF.Abs(x) < 0.0001f && MathF.Abs(z) < 0.0001f)
            {
                return CurrentDirection;
            }

            // 比较 X 与 Z 的绝对值，取移动幅度最大的轴作为主方向
            if (MathF.Abs(x) > MathF.Abs(z))
            {
                return x > 0 ? NPCDir.e : NPCDir.w;
            }
            else
            {
                return z < 0 ? NPCDir.n : NPCDir.s;
            }
        }
    }
}