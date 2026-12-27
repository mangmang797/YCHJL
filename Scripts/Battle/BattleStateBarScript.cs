using ExampleYCHJL.Battle;
using ExampleYCHJL.Shaders;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.Event;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    /// <summary>
    /// 战斗界面顶部 5 人同伴状态栏脚本 (BattleUI/BG/State)
    /// </summary>
    [AutoSerialize]
    public partial class BattleStateBarScript : YScript,
        IEventHandler<StartBattleEvent>
    {
        public BattleStateBarScript(NewObjectContext noc) : base(noc)
        {

        }

        // 5 个队伍槽位的 UI 包装
        private readonly BattleSlotUI[] _slots = new BattleSlotUI[5];

        protected override void Init()
        {
            Node root = Node.Name == "State" ? Node : (Node.GetChild("State") ?? Node);

            for (int i = 0; i < _slots.Length; i++)
            {
                var slotNode = root.GetChild($"Slot{i}");
                _slots[i].Init(slotNode, i);
            }
        }


        public override void OnUpdate()
        {
            if (!Active) return;

            // 遍历 5 个卡槽，驱动对应出战角色数据
            for (int i = 0; i < _slots.Length; i++)
            {
                if (i < pbus.Count)
                {
                    _slots[i].SetActive(true);
                    _slots[i].UpdateData(pbus[i], pbus[i].Code);
                    continue;
                }

                // 未出战或无角色时隐藏卡槽
                _slots[i].SetActive(false);
            }
        }

        readonly List<PlayerBattleUnit> pbus = [];

        void IEventHandler<StartBattleEvent>.Handle(StartBattleEvent e)
        {
            pbus.Clear();

            foreach (var p in BattleManager.Instance.PlayerField)
            {
                if (p is PlayerBattleUnit pbu)
                {
                    pbus.Add(pbu);
                }
            }
        }

        #region 单个卡槽 UI 结构包装

        private struct BattleSlotUI
        {
            public Node RootNode { get; private set; }
            public int Index { get; private set; }

            private UIImage _portrait;
            private UIText _levelText; // 对应 Slot 下的 Curr (位阶 \ XX)

            // HP 相关
            private UIText _hpCurr;
            private UIText _hpTotal;
            private UIImage _hpBar;

            // MP 相关
            private UIText _mpCurr;
            private UIText _mpTotal;
            private UIImage _mpBar;

            // 行动条节点与组件 (ATB)
            private Node _actNode;
            private UIImage _actionBar;

            // 前摇后摇招式进度条节点与组件
            private Node _actNode2;
            private UIImage _actionBar2;

            private bool _inited;

            public void Init(Node slotNode, int index)
            {
                RootNode = slotNode;
                Index = index;
                if (RootNode == null) return;

                // 1. 头像与位阶
                _portrait = RootNode.GetChild("Portrait")?.GetComponentInTree<UIImage>();
                _levelText = RootNode.GetChild("Level")?.GetComponentInTree<UIText>();

                // 2. HP 部件
                var hpNode = RootNode.GetChild("HP");
                if (hpNode != null)
                {
                    _hpCurr = hpNode.GetChild("Curr")?.GetComponentInTree<UIText>();
                    _hpTotal = hpNode.GetChild("Total")?.GetComponentInTree<UIText>();
                    _hpBar = hpNode.GetChild("ProcessBar1")?.GetChild("Inner")?.GetComponentInTree<UIImage>()
                             ?? hpNode.GetChild("ProcessBar1")?.GetComponentInTree<UIImage>();
                }

                // 3. MP 部件
                var mpNode = RootNode.GetChild("MP");
                if (mpNode != null)
                {
                    _mpCurr = mpNode.GetChild("Curr")?.GetComponentInTree<UIText>();
                    _mpTotal = mpNode.GetChild("Total")?.GetComponentInTree<UIText>();
                    _mpBar = mpNode.GetChild("ProcessBar1")?.GetChild("Inner")?.GetComponentInTree<UIImage>()
                             ?? mpNode.GetChild("ProcessBar1")?.GetComponentInTree<UIImage>();
                }

                // 4. 底部行动条 (ProcessBar1 -> Inner)
                _actNode = RootNode.GetChild("ActionBar");
                _actionBar = _actNode?.GetChild("Inner")?.GetComponentInTree<UIImage>()
                             ?? _actNode?.GetComponentInTree<UIImage>();

                _actNode2 = RootNode.GetChild("ActionBar2");
                _actionBar2 = _actNode2?.GetChild("Inner")?.GetComponentInTree<UIImage>()
                              ?? _actNode2?.GetComponentInTree<UIImage>();

                _inited = true;
            }

            public void SetActive(bool active)
            {
                if (RootNode != null && RootNode.ActiveSelf != active)
                {
                    RootNode.ActiveSelf = active;
                }
            }

            public void UpdateData(BattleUnit bu, CharaCode code)
            {
                if (!_inited || RootNode == null) return;

                var ch = bu.Attributes;

                // 1. 位阶显示（幽城原版格式：位阶 \ 52）
                if (_levelText != null)
                {
                    _levelText.Text = ch.Level.ToString();
                }

                // 2. 生命值与进度条
                if (_hpCurr != null) _hpCurr.Text = $"{(int)ch.HP.Current}";
                if (_hpTotal != null) _hpTotal.Text = $"{(int)ch.HP.Max}";
                _hpBar?.SetInstanceData(nameof(UISS_ProgressBar.PROGRESS), ch.HP.Rate);

                // 3. 气力值与进度条
                if (_mpCurr != null) _mpCurr.Text = $"{(int)ch.MP.Current}";
                if (_mpTotal != null) _mpTotal.Text = $"{(int)ch.MP.Max}";
                _mpBar?.SetInstanceData(nameof(UISS_ProgressBar.PROGRESS), ch.MP.Rate);

                // 4. 行动条 (ATB 跑条 vs 动作前后摇进度条互斥显隐)
                bool isActing = bu.CurrentAction != null;

                if (_actNode != null && _actNode.ActiveSelf == isActing)
                {
                    _actNode.ActiveSelf = !isActing;
                }

                if (_actNode2 != null && _actNode2.ActiveSelf != isActing)
                {
                    _actNode2.ActiveSelf = isActing;
                }

                if (isActing)
                {
                    _actionBar2?.SetInstanceData(nameof(UISS_ActionProgressBar.SPLIT_POINT), bu.CurrentAction.SplitPoint);
                    _actionBar2?.SetInstanceData(nameof(UISS_ActionProgressBar.PROGRESS), bu.CurrentAction.Progress);
                }
                else
                {
                    _actionBar?.SetInstanceData(nameof(UISS_ProgressBar.PROGRESS), bu.AtbRate);
                }

                _portrait?.Image = GetPortrait(code);
            }

            static readonly Dictionary<CharaCode, string> Portraits = CreateDict();

            static Dictionary<CharaCode, string> CreateDict()
            {
                Dictionary<CharaCode, string> dict = new Dictionary<CharaCode, string>
                {
                    { CharaCode.Xiahouyi, @"res://Resources/BattleUI/ItfDir_2-1.res" },
                    { CharaCode.Bingli, @"res://Resources/BattleUI/ItfDir_2-2.res" },
                    { CharaCode.Fenglingsheng, @"res://Resources/BattleUI/ItfDir_2-3.res" },
                    { CharaCode.Murongxuanji, @"res://Resources/BattleUI/ItfDir_2-4.res" },
                    { CharaCode.Gulunde, @"res://Resources/BattleUI/ItfDir_2-5.res" },
                    { CharaCode.Geyunyi, @"res://Resources/BattleUI/ItfDir_2-6.res" },
                    { CharaCode.Huoyong, @"res://Resources/BattleUI/ItfDir_2-7.res" },
                };

                return dict;
            }

            static Texture2D GetPortrait(CharaCode code)
            {
                if (Portraits.TryGetValue(code, out var url))
                {
                    return ResourceManager.Instance.Load<Texture2D>(url);
                }

                return Texture2D.Empty;
            }
        }

        #endregion

        bool test_ini;

        [FunCallEP]
        internal string Test
        {
            get => "Test";
            set
            {
                if (!test_ini) { Init(); test_ini = true; }

                OnUpdate();
            }
        }
    }
}