using ExampleYCHJL.Battle;
using ExampleYCHJL.Scripts.Zhuangtai;
using LazyCat.Base;
using LazyCat.Core;

namespace ExampleYCHJL.Scripts
{
    [AutoSerialize]
    public partial class BattleZhutaiPanelScript : YScript
    {
        public BattleZhutaiPanelScript(NewObjectContext noc) : base(noc)
        {
            UpdateOnInactive = true;
        }

        #region 1. 分块滑动转场动效

        private UIPanelSlideTransition _transLeft;
        private UIPanelSlideTransition _transRight;

        #endregion

        #region 2. 角色切换数据

        [EP]
        public CharaCode CurrentChara { get; set; } = CharaCode.Xiahouyi;

        private readonly List<CharaCode> _teamMembers = new();
        private int _currentMemberIndex = 0;

        #endregion

        #region 3. 左右分块纯展现视图

        private BattleZhoutaiLeftStatsView _leftView;
        private EquipCardView _rightView;

        #endregion

        private Node _mainMenuNode;

        protected override void Init()
        {
            // 缓存同级主菜单引用
            var bgNode = Node.Parent ?? Node;
            _mainMenuNode = bgNode.GetChild("主菜单");

            InitTransitions();

            var leftNode = Node.GetChild("左");
            if (leftNode != null)
            {
                _leftView = new BattleZhoutaiLeftStatsView(leftNode);
            }

            var rightNode = Node.GetChild("右");
            if (rightNode != null)
            {
                _rightView = new EquipCardView(rightNode);
            }

            Node.ActiveSelf = false;
        }

        private void InitTransitions()
        {
            var leftNode = Node.GetChild("左");
            if (leftNode != null)
            {
                _transLeft = new UIPanelSlideTransition(leftNode, 0, 50f, SlideMode.FromLeft)
                {
                    InitOffscreen = true,
                    HideOnExited = false
                };
                _transLeft.Init();
            }

            var rightNode = Node.GetChild("右");
            if (rightNode != null)
            {
                _transRight = new UIPanelSlideTransition(rightNode, 0, 50f, SlideMode.FromRight)
                {
                    InitOffscreen = true,
                    HideOnExited = false
                };
                _transRight.Init();
            }
        }

        public override void OnUpdate()
        {
            _transLeft?.Update();
            _transRight?.Update();

            // 严格与 BattleManager 状态同步显隐
            SyncWithBattleManager();

            if (!Node.ActiveSelf) return;

            HandleInput();
        }

        #region 显隐控制与状态闭环

        private void SyncWithBattleManager()
        {
            var mgr = BattleManager.Instance;
            if (mgr == null) return;

            // 当且仅当处于 SubMenu 且指令是 Stance (诸态) 时显示
            bool shouldShow = (mgr.UIState.Stage == UIStage.SubMenu &&
                               mgr.UIState.PendingCommand == BattleCommandType.Stance) &&
                              !mgr.IsBattleOver;

            if (shouldShow && !Node.ActiveSelf)
            {
                OpenPanel();
            }
            else if (!shouldShow && Node.ActiveSelf)
            {
                ClosePanel();
            }
        }

        public void OpenPanel()
        {
            Node.ActiveSelf = true;

            // 1. 刷新场上我方队伍列表
            RefreshTeamMembers();

            // 2. 默认展示当前行动玩家角色
            var activePlayer = BattleManager.Instance?.CurrentActivePlayer;
            CurrentChara = activePlayer != null ? activePlayer.Code : CharaCode.Xiahouyi;

            _currentMemberIndex = _teamMembers.IndexOf(CurrentChara);
            if (_currentMemberIndex < 0) _currentMemberIndex = 0;
            if (_teamMembers.Count > 0) CurrentChara = _teamMembers[_currentMemberIndex];

            // 3. 渲染左右内容
            RenderCurrentCharacter();

            // 4. 播放分块滑入动画
            _transLeft?.PlayEntrance();
            _transRight?.PlayEntrance();
        }

        public void ClosePanel()
        {
            _transLeft?.PlayExit();
            _transRight?.PlayExit();

            Node.ActiveSelf = false;
        }

        private void CancelToMainMenu()
        {
            ClosePanel();

            if (_mainMenuNode != null)
            {
                _mainMenuNode.ActiveSelf = true;
            }

            if (BattleManager.Instance != null)
            {
                BattleManager.Instance.UIState.Stage = UIStage.CommandMenu;
            }
        }

        #endregion

        #region 键盘交互与角色切换

        private void HandleInput()
        {
            // A / Left：切换上一个队伍成员
            if (Input.GetKey(Key.A).keydown || Input.GetKey(Key.Left).keydown)
            {
                SwitchToPreviousMember();
            }
            // D / Right：切换下一个队伍成员
            else if (Input.GetKey(Key.D).keydown || Input.GetKey(Key.Right).keydown)
            {
                SwitchToNextMember();
            }
            // ESC / 鼠标右键：退出诸态，退回主菜单
            else if (Input.GetKey(Key.Escape).keydown || Input.GetMouseBtn(MouseButton.Right).keydown)
            {
                CancelToMainMenu();
            }
        }

        private void RefreshTeamMembers()
        {
            _teamMembers.Clear();

            var mgr = BattleManager.Instance;
            if (mgr != null)
            {
                foreach (var unit in mgr.PlayerField.GetAliveUnits())
                {
                    if (unit is PlayerBattleUnit player && !_teamMembers.Contains(player.Code))
                    {
                        _teamMembers.Add(player.Code);
                    }
                }
            }

            // 兜底防空
            if (_teamMembers.Count == 0)
            {
                _teamMembers.Add(CurrentChara);
            }
        }

        private void SwitchToPreviousMember()
        {
            if (_teamMembers.Count <= 1) return;

            _currentMemberIndex--;
            if (_currentMemberIndex < 0) _currentMemberIndex = _teamMembers.Count - 1;

            CurrentChara = _teamMembers[_currentMemberIndex];
            RenderCurrentCharacter();
        }

        private void SwitchToNextMember()
        {
            if (_teamMembers.Count <= 1) return;

            _currentMemberIndex = (_currentMemberIndex + 1) % _teamMembers.Count;

            CurrentChara = _teamMembers[_currentMemberIndex];
            RenderCurrentCharacter();
        }

        private void RenderCurrentCharacter()
        {
            var charaAttr = GameCore.Instance.GetCharacter(CurrentChara);
            if (charaAttr == null) return;

            // 1. 渲染左侧五魂抗性与基础属性
            _leftView?.Update(CurrentChara, charaAttr);

            // 2. 渲染右侧装备与衍生诸能
            _rightView?.Update(charaAttr);
        }

        #endregion
    }
}

