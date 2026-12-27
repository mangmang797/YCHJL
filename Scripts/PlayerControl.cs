using ExampleYCHJL.Compontents;
using ExampleYCHJL.Dialogue;
using ExampleYCHJL.Scripts;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.Event;
using LazyCat.Core.Physics;
using System.Numerics;

namespace ExampleYCHJL
{

    public class GetDialogueManagerEvent : IStopableEvent
    {
        public LCID scene_id;

        public DialogueManager out_dm;

        public bool Handled { get; set; }
    }

    [AutoSerialize]
    public partial class PlayerControl : YScript,
        IEventHandler<CallSaveGame>
    {
        public PlayerControl(NewObjectContext noc) : base(noc)
        {

        }

        Collider collider;
        AnnotatedSprtieProxy proxy;

        Collider EventSensor;

        Node Sprite;


        [NeedSerialize]
        [EP]
        public float Speed { get; set; } = 5;

        [NeedSerialize]
        [EP]
        public float WalkSpeed { get; set; } = 2.5f;

        static readonly Vector3 Left = new(-1, 0, 0);
        static readonly Vector3 Right = new(1, 0, 0);
        static readonly Vector3 Up = new(0, 0, -1);
        static readonly Vector3 Down = new(0, 0, 1);
        static readonly Vector3 Stop = new(0, 0, 0);
        static readonly Vector3 Jump = new(0, 1, 0);

        // 当前动作与朝向状态
        public string CurrentAction { get; private set; } = "站立";
        public string CurrentDirection { get; private set; } = "正南";

        public string Atlas { get; set; } = "Sys_4";

        protected override void Init()
        {
            ILogger.GlobalLogger.Warning($"Init {Node.Position}");
        }

        bool ready = false;

        const ushort GROUND = 1 << 2;

        void CheckReady()
        {
            if (ready) return;

            if (collider == null)
            {
                collider = Node.GetComponent<Collider>();
                collider.ColliderEvent += Collider_ColliderEvent;
            }

            collider.Raycast(Node.Position + Vector3.UnitY, new Vector3(0, -1, 0), 10000, out var hit, true, GROUND);

            if (hit.HasHit())
            {
                ready = true;
                Node.Scene.PausePhysicsSystem = false;
            }

            if (Sprite == null)
            {
                Sprite = Node.GetChild("Sprite");
            }
        }

        public override void OnUpdate()
        {

            CheckReady();

            //Log();

            if (!ready) return;

            Move();
            Anim();

            TriggerEvent();

            Save();
        }

        void Log()
        {
            if (collider == null) return;

            collider.Raycast(Node.Position, new Vector3(0, -1, 0), 10000, out var hit, true, GROUND);

            ILogger.GlobalLogger.Warning($"{Node.Position} hit:{hit.HasHit()}");
        }

        void Anim()
        {
            proxy ??= Node.GetComponentInTree<AnnotatedSprtieProxy>();
            if (proxy == null) return;

            proxy.AtlasName = Atlas;

            // 根据状态组合动画名称（例如："奔跑_西南" / "站立_正南"）
            string animName = $"{CurrentAction}_{CurrentDirection}";
            if (proxy.AnimationName != animName)
            {
                proxy.AnimationName = animName;
            }
        }


        void TriggerEvent()
        {
            if (GameShared.Dialogue) return;

            EventSensor ??= Node.GetChild("EventSensor").GetComponent<Collider>();

            if (EventSensor == null) return;

            using var hits = CEM.TempList<OverlapHit>();

            EventSensor.Overlap(hits);

            if (!AreaEvent(hits))
            {
                if (!NPCEvent(hits))
                {

                }
            }
        }

        bool AreaEvent(IEnumerable<OverlapHit> hits)
        {
            const InteractionType type = InteractionType.接触;

            foreach (var hit in hits)
            {
                var inter = hit.Collider.Node.GetComponent<Interactive>();

                if (inter == null) continue;

                if (inter.IType != type) continue;

                if (!(inter.Limit == PlotEvent.Unknown || GameCore.Instance.GetPlotEvent(inter.Limit) == inter.LimitPlotValue)) continue;

                Publish(new GameEvent(inter));

                return true;
            }

            return false;

        }

        bool NPCEvent(IEnumerable<OverlapHit> hits)
        {
            if (Input.GetKey(Key.Space).keydown == false) return false;

            foreach (var h in hits)
            {
                if (h.Collider.Node.GetComponentInAncestors<INPCInfo>() is INPCInfo npc)
                {
                    Publish(new GameEvent { type = GEType.Dialogue, code = npc.NPCCode, scene_id = Node.SceneID });

                    return true;
                }
            }

            return false;
        }


        void Save()
        {
            if (Input.GetKey(Key.ControlLeft).pressed && Input.GetKey(Key.S).keydown)
            {
                Publish(new SaveGameEvent
                {
                    index = 0,
                    pos = Node.Position
                });
            }
        }

        void Move()
        {
            if (GameShared.Dialogue) return;

            if (collider == null) return;

            Vector3 moveInput = Stop;


            if (Input.GetKey(Key.W).pressed)
                moveInput += Up;
            if (Input.GetKey(Key.A).pressed)
                moveInput += Left;
            if (Input.GetKey(Key.S).pressed)
                moveInput += Down;
            if (Input.GetKey(Key.D).pressed)
                moveInput += Right;

            // 判断是否有移动输入
            bool isMoving = moveInput != Vector3.Zero;

            if (isMoving)
            {
                // 更新8方向朝向
                CurrentDirection = GetDirectionName(moveInput.X, moveInput.Z);

                // 判断是行走还是奔跑（默认按住Shift为行走，松开为奔跑）
                bool isWalking = Input.GetKey(Key.ShiftLeft).pressed;
                CurrentAction = isWalking ? "行走" : "奔跑";

                float currentSpeed = isWalking ? WalkSpeed : Speed;
                moveInput = Vector3.Normalize(moveInput) * currentSpeed;

                float targetAngle = MathF.Atan2(moveInput.X, moveInput.Z);

                Sprite.LocalRotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, targetAngle);
            }
            else
            {
                // 停止移动时切换为站立，保留最后的朝向
                CurrentAction = "站立";
            }

            moveInput.Y = collider.LinerVelocity.Y;
            collider.LinerVelocity = moveInput;


            // 跳跃检测
            if (Input.GetKey(Key.Space).keydown)
            {
                if (Math.Abs(moveInput.Y) < 0.01f)
                {
                    collider.AddForce(Jump * Speed * 50);
                }
            }

            GameShared.PlayerPositon = Node.Position;
        }

        private void Collider_ColliderEvent(ColliderEvent obj)
        {
            if (obj.other.IsSensor)
            {
                if (obj.other.Node.GetComponent<TeleportPoint>() is TeleportPoint tp)
                {
                    if (tp.Scene.IsValid)
                    {
                        GameCore.Instance.Teleport(tp.Scene, tp.Position);
                    }
                }
            }
        }

        /// <summary>
        /// 根据 X 和 Z 输入计算 8 个方向名称
        /// Up = Z(-1), Down = Z(1), Left = X(-1), Right = X(1)
        /// </summary>
        private string GetDirectionName(float x, float z)
        {
            if (z < 0) // 北
            {
                if (x > 0) return "东北";
                if (x < 0) return "西北";
                return "正北";
            }
            if (z > 0) // 南
            {
                if (x > 0) return "东南";
                if (x < 0) return "西南";
                return "正南";
            }

            // z == 0 纯东西
            if (x > 0) return "正东";
            if (x < 0) return "正西";

            return CurrentDirection; // 容错回退
        }

        void IEventHandler<CallSaveGame>.Handle(CallSaveGame e)
        {
            if (e.scene_id != Node.SceneID) return;

            Publish(new SaveGameEvent
            {
                index = e.index,
                pos = Node.Position
            });
        }
    }



}
