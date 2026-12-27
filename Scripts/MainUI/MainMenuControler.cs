using ExampleYCHJL.Scripts;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.Event;
using LazyCat.Core.UI;
using System.Collections.Generic;

namespace ExampleYCHJL
{
    [AutoSerialize]
    public partial class MainMenuControler : YScript
       , IEventHandler<CloseMainMenuEvent>
       , IEventHandler<SwitchOptionMenuEvent>
    {
        private Node _mainMenuNode;
        private Node _characterNode;

        private UIText _money;

        private UIPanelSlideTransition _transTeamStatus;
        private UIPanelSlideTransition _transMenuBar;

        public MainMenuControler(NewObjectContext noc) : base(noc)
        {
            UpdateOnInactive = true;
        }

        private MainMenuState State { get => GameCore.Instance.state; set => GameCore.Instance.state = value; }
        private MainMenuOption CurrOption { get => GameCore.Instance.curr_option; set => GameCore.Instance.curr_option = value; }

        private static InputSetting GetInputSetting() => InputSetting.Default;

        private readonly Dictionary<MainMenuOption, Node> _panels = new();

        private enum TransitionPhase
        {
            Idle,
            WaitingExit,
        }

        private TransitionPhase _phase = TransitionPhase.Idle;
        private MainMenuOption _pendingOption;
        private MainMenuOption _exitingOption;
        private float _timer = 0f;

        private const float SlideAnimDuration = 0.25f;

        [RangeEP(0, 100)]
        public float MoveTop { get; set; } = 25;

        private Node GetNode(string name)
        {
            if (Node.Name == name) return Node;
            return Node.GetChild(name);
        }

        protected override void Init()
        {
            _mainMenuNode ??= GetNode("MainMenu") ?? Node;
            _characterNode = _mainMenuNode.GetChild("人物");
            _money = _characterNode.GetChild("金钱").GetComponentInTree<UIText>();

            var teamStatusNode = _mainMenuNode.GetChild("同伴状态");
            var menuBarNode = _mainMenuNode.GetChild("菜单");

            if (teamStatusNode != null)
            {
                _transTeamStatus = new UIPanelSlideTransition(teamStatusNode, 0, MoveTop, SlideMode.FromTop)
                {
                    InitOffscreen = false,
                    HideOnExited = true
                };
                _transTeamStatus.Init();
            }

            if (menuBarNode != null)
            {
                _transMenuBar = new UIPanelSlideTransition(menuBarNode, 0, MoveTop, SlideMode.FromTop)
                {
                    InitOffscreen = false,
                    HideOnExited = false
                };
                _transMenuBar.Init();
            }

            _panels.Clear();
            AddPanel(MainMenuOption.Zhuangtai, "状态面板");
            AddPanel(MainMenuOption.Fabao, "法宝面板");
            AddPanel(MainMenuOption.Juexue, "绝学面板");
            AddPanel(MainMenuOption.Jisheng, "及身面板");
            AddPanel(MainMenuOption.Wunei, "五内面板");
            AddPanel(MainMenuOption.Zhenxing, "阵形面板", "阵型面板");
            AddPanel(MainMenuOption.Tianshu, "天书面板");
            AddPanel(MainMenuOption.Jineng, "机能面板");

            // 场景切换后重置状态机，防止继承旧场景未完结的状态
            _phase = TransitionPhase.Idle;
            _timer = 0f;

            // 无论 GameCore 残留什么，场景初始化一律默认回到“状态”面板
            CurrOption = MainMenuOption.Zhuangtai;
            ForceShowSinglePanel(CurrOption);

            if (_characterNode != null)
            {
                _characterNode.ActiveSelf = true;
            }

            // 若 UI 开局为激活状态，触发一次初始进场
            if (_mainMenuNode.ActiveSelf)
            {
                _transTeamStatus?.PlayEntrance();
                _transMenuBar?.PlayEntrance();

                Publish(new SwitchAnimationEvent
                {
                    scene_id = Node.SceneID,
                    option = CurrOption,
                    mode = 0
                });
            }
        }

        private void AddPanel(MainMenuOption opt, string name, string aliasName = null)
        {
            var n = _mainMenuNode.GetChild(name, false, false);
            if (n == null && !string.IsNullOrEmpty(aliasName))
            {
                n = _mainMenuNode.GetChild(aliasName, false, false);
            }

            if (n != null)
            {
                _panels[opt] = n;
            }
        }

        /// <summary>
        /// 菜单处于打开状态时的面板平滑切换
        /// </summary>
        void IEventHandler<SwitchOptionMenuEvent>.Handle(SwitchOptionMenuEvent e)
        {
            if (e.scene_id != Node.SceneID) return;
            if (e.option == CurrOption && _phase == TransitionPhase.Idle) return;

            // 1. 若上次退场动画尚未跑完，强制立刻关闭旧面板，防止动画叠加残留
            if (_phase == TransitionPhase.WaitingExit)
            {
                FinishExit(_exitingOption);
            }

            _exitingOption = CurrOption;
            _pendingOption = e.option;
            CurrOption = e.option;

            // 2. 联动同伴栏、菜单栏、人物立绘
            HandleCommonUI(_pendingOption, _exitingOption);

            // 3. 第一阶段：通知旧面板播退场动画 (mode = 1)
            Publish(new SwitchAnimationEvent
            {
                scene_id = Node.SceneID,
                option = _exitingOption,
                mode = 1
            });

            _timer = SlideAnimDuration;
            _phase = TransitionPhase.WaitingExit;
        }

        private void HandleCommonUI(MainMenuOption next, MainMenuOption prev)
        {
            if (_characterNode != null)
            {
                _characterNode.ActiveSelf = (next != MainMenuOption.Tianshu);
            }

            // 天书面板是全屏面板：切入时栏位滑出，切出时栏位滑回
            if (next == MainMenuOption.Tianshu)
            {
                _transTeamStatus?.PlayExit();
                _transMenuBar?.PlayExit();
            }
            else if (prev == MainMenuOption.Tianshu || prev == next)
            {
                _transTeamStatus?.PlayEntrance();
                _transMenuBar?.PlayEntrance();
            }
        }

        public override void OnUpdate()
        {
            if (_mainMenuNode == null)
            {
                GameShared.UI = false;
                return;
            }

            // 无论主节点是否隐藏，持续推进滑动组件，确保坐标位移计算正确
            _transTeamStatus?.Update();
            _transMenuBar?.Update();

            // 串行转场：等待旧面板退场完毕 -> 关旧面板 -> 启新面板 -> 播新面板进场
            if (_phase == TransitionPhase.WaitingExit)
            {
                _timer -= (float)Time.RenderDelta;
                if (_timer <= 0f)
                {
                    _phase = TransitionPhase.Idle;

                    // 1. 彻底关闭旧面板
                    FinishExit(_exitingOption);

                    // 2. 激活新面板
                    if (_panels.TryGetValue(_pendingOption, out var nextNode) && nextNode != null)
                    {
                        nextNode.ActiveSelf = true;
                    }

                    // 3. 第二阶段：通知新面板播进场动画 (mode = 0)
                    Publish(new SwitchAnimationEvent
                    {
                        scene_id = Node.SceneID,
                        option = _pendingOption,
                        mode = 0
                    });
                }
            }

            OpenMenu();

            _money.Text = EM.ToCn(GameCore.Instance.Money);

            GameShared.UI = State== MainMenuState.Open;
        }   

        private void FinishExit(MainMenuOption opt)
        {
            if (_panels.TryGetValue(opt, out var prevNode) && prevNode != null)
            {
                prevNode.ActiveSelf = false;
            }
        }

        /// <summary>
        /// 暴力干净地关闭所有其他面板，仅显示指定面板，杜绝残留
        /// </summary>
        private void ForceShowSinglePanel(MainMenuOption targetOpt)
        {
            foreach (var kv in _panels)
            {
                if (kv.Value != null)
                {
                    kv.Value.ActiveSelf = (kv.Key == targetOpt);
                }
            }
        }

        private void OpenMenu()
        {
            if (Input.GetKey(GetInputSetting().OpenManuMenu).keydown)
            {
                if (_mainMenuNode.ActiveSelf) return;

                // 1. 打断任何未完成的退场计时
                if (_phase == TransitionPhase.WaitingExit)
                {
                    FinishExit(_exitingOption);
                }
                _phase = TransitionPhase.Idle;

                // 2. 强制复位为默认的“状态面板”，干净利落地只开状态面板，其他全部关闭
                CurrOption = MainMenuOption.Zhuangtai;
                ForceShowSinglePanel(CurrOption);

                _mainMenuNode.ActiveSelf = true;
                State = MainMenuState.Open;

                // 3. 打开菜单时，同伴栏与菜单栏必须显式播放进场滑入
                _transTeamStatus?.PlayEntrance();
                _transMenuBar?.PlayEntrance();

                if (_characterNode != null)
                {
                    _characterNode.ActiveSelf = true;
                }

                // 4. 广播进场动画事件
                Publish(new SwitchAnimationEvent
                {
                    scene_id = Node.SceneID,
                    option = CurrOption,
                    mode = 0
                });
            }
        }

        private void CloseMenu()
        {
            // 如果在 0.25 秒的退场过程中直接按键关闭，强制关闭旧面板并重置状态机
            if (_phase == TransitionPhase.WaitingExit)
            {
                FinishExit(_exitingOption);
                _phase = TransitionPhase.Idle;
            }

            _mainMenuNode.ActiveSelf = false;
            State = MainMenuState.Close;
        }

        void IEventHandler<CloseMainMenuEvent>.Handle(CloseMainMenuEvent e)
        {
            if (e.scene_id != Node.SceneID) return;

            CloseMenu();
        }
    }
}