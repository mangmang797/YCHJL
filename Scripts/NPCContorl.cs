using ExampleYCHJL.Battle;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.Event;
using LazyCat.Core.NPath;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace ExampleYCHJL.Scripts
{
    public interface INPCInfo
    {
        string NPCCode { get; }
    }


    internal static class GameShared
    {
        /// <summary>
        /// 正在对话
        /// </summary>
        public static bool Dialogue;

        public static LCID DialogueTarget;

        public static Vector3 PlayerPositon;

        public static bool UI;

        public static readonly EventBus EventBus  = new();

        public const float UIPanelSlideTransitionDuration = 0.25f;

        public static RenderTexture ColorCopy;
    }


    public enum EMoveMode
    {
        Loop,       // 循环往复
        PingPong,   // 往返播放
    }

    [Obsolete]
    [AutoSerialize]
    public partial class NPCContorl : YScript, INPCInfo
    {
        public NPCContorl(NewObjectContext noc) : base(noc)
        {
        }

        AnnotatedSprtieProxy proxy;
        Node Sprite;

        [EP]
        [NeedSerialize]
        public float WalkSpeed { get; set; } = 2.5f;

        [EP]
        [NeedSerialize]
        public string CurrentAction { get; private set; } = "stn"; // stn: 站立, wlk: 行走

        [EP]
        [NeedSerialize]
        public string CurrentDirection { get; private set; } = "n"; // 仅 4 方向: n, s, e, w

        [EP]
        [NeedSerialize]
        public string Atlas { get; set; } = "mp0102b_11";

        [EP]
        [NeedSerialize]
        public string NPCCode { get; set; } = UnitCode.Xiahouyizhimu;

        [EP]
        public Vector3 Speed { get; set; }

        [ResourceEP(ResourceType.Path)]
        public PathResource Path { get; set; }

        [EnumEP]
        public EMoveMode MoveMode { get; set; } = EMoveMode.PingPong;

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
        }

        public override void OnUpdate()
        {
            Move();
            Anim();
        }

        void Anim()
        {
            proxy ??= Node.GetComponentInTree<AnnotatedSprtieProxy>();
            if (proxy == null) return;

            proxy.AtlasName = Atlas;

            // 组合动画名称（例如："NPC01_wlk_n" / "NPC01_stn_s"）
            string animName = $"{NPCCode}_{CurrentAction}_{CurrentDirection}";
            if (proxy.AnimationName != animName)
            {
                proxy.AnimationName = animName;
            }
        }

        void Move()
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

            Speed = dir * WalkSpeed;
            Node.Position += Speed * (float)Time.RenderDelta;

            CurrentAction = "mov";
            CurrentDirection = GetDirectionName(dir.X, dir.Z);
        }

        /// <summary>
        /// 停下移动并重置为站立状态
        /// </summary>
        private void StopMove()
        {
            Speed = Vector3.Zero;
            CurrentAction = "stn";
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
        /// 更新展示 Sprite 节点的 Y 轴旋转（严格 4 方向）
        /// </summary>
        private void UpdateSpriteRotation()
        {
            Sprite ??= Node.GetChild("Sprite");
            if (Sprite == null) return;

            float y = CurrentDirection switch
            {
                "w" => 270f,
                "n" => 180f,
                "e" => 90f,
                _ => 0f    // "s" 正南
            };

            Sprite.LocalEuler = new Vector3(0, y, 0);
        }

        /// <summary>
        /// 依据 X 和 Z 的主导分量计算 4 个方向（Up = -Z, Down = +Z, Left = -X, Right = +X）
        /// </summary>
        private string GetDirectionName(float x, float z)
        {
            // 几乎没有位移时，保留原朝向
            if (MathF.Abs(x) < 0.0001f && MathF.Abs(z) < 0.0001f)
            {
                return CurrentDirection;
            }

            // 比较 X 与 Z 的绝对值，取移动幅度最大的那个轴作为主方向，解决斜向移动时的朝向抢占问题
            if (MathF.Abs(x) > MathF.Abs(z))
            {
                return x > 0 ? "e" : "w"; // 东西向主导
            }
            else
            {
                return z < 0 ? "n" : "s"; // 南北向主导
            }
        }

    }
}