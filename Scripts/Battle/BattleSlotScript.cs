using ExampleYCHJL.Battle;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.Event;
using System.Numerics;

namespace ExampleYCHJL.Scripts.Battle
{
    [AutoSerialize]
    public partial class BattleSlotScript : YScript, IBattleSlot
        ,IEventHandler<StartBattleEvent>
        ,IEventHandler<DeadEvent>
    {
        public BattleSlotScript(NewObjectContext noc) : base(noc) { }

        [EP]
        [NeedSerialize]
        public int Slot { get; set; }

        [EnumEP]
        [NeedSerialize]
        public BattleFaction Faction { get; set; }

        public BattleUnit Unit { get; private set; }

        private Collider InteractionArea;
        private MeshRender render;
        private AnimationPlayer anima_player;

        private UnitBattleAnimationState _currentPlayingAnim;
        private bool _isHighlighted;
        private bool ini = false;

        private static Dictionary<(string unit_code, UnitBattleAnimationState state), Animation> animas;

        #region 初始化与单位绑定

        private void Ini()
        {
            if (ini) return;

            LoadAnimas();

            // 仅保留供鼠标射线拾取的碰撞区域
            InteractionArea = Node.GetChild("InteractionArea")?.GetComponentInTree<Collider>();
            if (InteractionArea != null)
            {
                InteractionArea.PhyLayer |= GameCore.INTERACTION_AREA;
            }

            render = Node.GetChild("Sprite")?.GetComponentInTree<MeshRender>();
            anima_player = Node.GetComponent<AnimationPlayer>();

            ini = true;
        }

        private void SetUnit(BattleUnit unit)
        {
            Ini();

            Unit = unit;

            // 设定网格中心坐标，并同步给 Unit 作为世界坐标原点
            Node.LocalPosition = CalculateCenterPosition(unit.OccupiedSlots, unit is EnemyUnit);
            Unit.OriginWorldPos = Node.Position;

            if (render != null)
            {
                render.Material = ResourceManager.Instance.Load<Material>(EM.GetBattleAnimationMatUrl(Unit.CodeString));
            }

            {
                var p = Node.GetChild("Sprite").GetComponent<AnnotatedSprtieProxy>();
                if (p != null)
                {
                    p.AtlasName = EM.GetBattleAnimationAtlas(Unit.CodeString);
                    p.AnimationName = EM.GetBattleAnimationName(Unit.CodeString, UnitBattleAnimationState.Stn);
                }
            }

            InteractionArea?.IsEnabled = true;
            render?.SetInstanceData(nameof(RSS_AnnotatedSprtieAnimation.DissolveStartTime), 0f);

            _currentPlayingAnim = UnitBattleAnimationState.Stn;
            Unit.AnimState = UnitBattleAnimationState.Stn;
            PlayAnim(UnitBattleAnimationState.Stn);
  
        }

        #endregion

        #region 每帧呈现 (只读数据，驱动动画与插值位移)

        public override void OnUpdate()
        {
            var manager = BattleManager.Instance;
            bool isHovered = (Slot == manager.UIState.HoveredSlot) && (Faction == manager.UIState.HoveredFaction);
            SetHighlight(isHovered);

            if (Unit == null) return;

            // 1. 响应行为树改变的动画状态
            if (_currentPlayingAnim != Unit.AnimState)
            {
                _currentPlayingAnim = Unit.AnimState;
                PlayAnim(Unit.AnimState);
            }

            // 2. 依据动画状态精确锚定坐标
            switch (Unit.AnimState)
            {
                // 冲刺与折返阶段：平滑插值移动
                case UnitBattleAnimationState.Mov:
                case UnitBattleAnimationState.Bak:
                    Node.Position = Vector3.Lerp(Unit.OriginWorldPos, Unit.StrikeTargetPos, Unit.MoveProgress);
                    break;

                // 挥刀打击 / 挥空停顿阶段：固定在目标身前的接触点！
                case UnitBattleAnimationState.Atk:
                case UnitBattleAnimationState.Mis:
                    {
                        if (Unit.AttackType == 0)
                            Node.Position = Unit.StrikeTargetPos;
                        break;
                    }
                // 常驻待机、受击、倒地、防御等阶段：固定在各自原本的槽位上
                default:
                    Node.Position = Unit.OriginWorldPos;
                    break;
            }
        }

        public void SetHighlight(bool highlight)
        {
            if (_isHighlighted == highlight) return;
            _isHighlighted = highlight;

            if (render != null && render.Node != null)
            {
                render.Node.LocalScale = highlight ? new Vector3(1.1f, 1.1f, 1.1f) : Vector3.One;
            }
        }

        #endregion

        #region 战斗开局布局

        void IEventHandler<StartBattleEvent>.Handle(StartBattleEvent e)
        {
            Ini();

            var manager = BattleManager.Instance;
            var field = Faction == BattleFaction.Player ? manager.PlayerField : manager.EnemyField;
            var unit = field[Slot];

            // 1. 空槽位隐藏节点
            if (unit == null)
            {
                Node.ActiveSelf = false;
                return;
            }

            // 2. 多格巨怪只在主槽位（首个槽位）居中生成并显示
            if (unit.OccupiedSlots[0] != Slot)
            {
                Node.ActiveSelf = false;
                return;
            }

            Node.ActiveSelf = true;
            SetUnit(unit);
        }

        /// <summary>
        /// 计算一组 slot 的几何中心位置（适配敌我镜像 + 2×2 编队）
        /// </summary>
        /// <param name="slots">选中的 slot 列表</param>
        /// <param name="isEnemySide">是否是敌方阵营（需要镜像 Z）</param>
        private static Vector3 CalculateCenterPosition(List<int> slots, bool isEnemySide)
        {
            if (slots == null || slots.Count == 0)
                return Vector3.Zero;

            const float STEP_X = 1.5f;
            const float STEP_Z = 1.5f;
            const int COLS = 4;          // 每行 4 列
            const int MAX_ROW = 1;       // 目前是 2 行（0 和 1）

            Vector3 sum = Vector3.Zero;
            int count = 0;

            for (int i = 0; i < slots.Count; i++)
            {
                int slot = slots[i];
                if (slot < 0) continue;

                int col = slot % COLS;
                int row = slot / COLS;

                float x = col * STEP_X;
                float z;

                if (isEnemySide)
                {
                    // 敌方镜像：row 0 → z = 1.5，row 1 → z = 0
                    z = (MAX_ROW - row) * STEP_Z;
                }
                else
                {
                    // 我方正常：row 0 → z = 0，row 1 → z = 1.5
                    z = row * STEP_Z;
                }

                sum += new Vector3(x, 0f, z);
                count++;
            }

            if (count == 0)
                return Vector3.Zero;

            return sum / count;
        }

        //private static Vector3 CalculateCenterPosition(List<int> slots)
        //{
        //    if (slots == null || slots.Count == 0) return Vector3.Zero;

        //    const float STEP_X = 1.5f;
        //    const float STEP_Z = 1.5f;

        //    Vector3 sum = Vector3.Zero;
        //    for (int i = 0; i < slots.Count; i++)
        //    {
        //        int col = slots[i] % 4;
        //        int row = slots[i] / 4;
        //        sum += new Vector3(col * STEP_X, 0, row * STEP_Z);
        //    }

        //    return sum / slots.Count;
        //}

        #endregion

        #region 动画资源管理

        private void PlayAnim(UnitBattleAnimationState state)
        {
            if (anima_player != null && animas != null)
            {
                if (animas.TryGetValue((Unit.CodeString, state), out var vfx))
                {
                    anima_player.Play(vfx);
                }
            }
        }

        private static void LoadAnimas()
        {
            if (animas != null) return;
            animas = new();

            foreach (var dir in ResourceManager.Instance.GetDirectories($"{CONS.ResDir}/Animations"))
            {
                var di = new DirectoryInfo(dir);
                string unit_code = di.Name;

                foreach (var res in ResourceManager.Instance.GetResources(dir))
                {
                    if (res.type == ResourceType.Animation)
                    {
                        if (Enum.TryParse<UnitBattleAnimationState>(res.name, out var state))
                        {
                            animas.TryAdd((unit_code, state), ResourceManager.Instance.Load<Animation>(res.rid));
                        }
                    }
                }
            }
        }

        #endregion

        public override void Dispose()
        {
            SetHighlight(false);
            Unit = null;
            base.Dispose();
        }

        void IEventHandler<DeadEvent>.Handle(DeadEvent e)
        {
            if (e.u == Unit)
            {
                render.SetInstanceData(nameof(RSS_AnnotatedSprtieAnimation.DissolveStartTime), (float)Time.RenderBegin);
                InteractionArea?.IsEnabled = false;
            }
        }

        [FunCallEP]
        internal string TestDead
        {
            get => "TestDead";

            set
            {
                render.SetInstanceData(nameof(RSS_AnnotatedSprtieAnimation.DissolveStartTime), (float)Time.RenderBegin);
                InteractionArea?.IsEnabled = false;
            }
        } 
    }
}