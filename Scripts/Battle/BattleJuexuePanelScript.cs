using ExampleYCHJL.Battle;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    [AutoSerialize]
    public partial class BattleJuexuePanelScript : YScript
    {
        public BattleJuexuePanelScript(NewObjectContext noc) : base(noc)
        {
            UpdateOnInactive = true;
        }

        #region 1. 分块滑动转场动效

        private UIPanelSlideTransition _transSubMenu;
        private UIPanelSlideTransition _transList;
        private UIPanelSlideTransition _transDesc;

        #endregion

        #region 2. 纯展现视图类

        private BattleJuexueMenuView _menuView;
        private JuexueListView _listView;
        private BattleConfirmDialogView _confirmView;

        #endregion

        #region 3. 描述文本控件

        private UIText _descText;

        #endregion

        [EP]
        public BattleActionType CurrentCategory
        {
            get => _menuView?.CurrentCategory ?? BattleActionType.Spell;
            set => _menuView?.SelectCategoryIndex(value == BattleActionType.Spell ? 0 : 1);
        }

        protected override void Init()
        {
            InitTransitions();

            // 1. 初始化拆分出的 Views
            var menuNode = Node.GetChild("菜单");
            if (menuNode != null)
            {
                _menuView = new BattleJuexueMenuView(menuNode);
                _menuView.CanSwitchCategory = () => _confirmView == null || !_confirmView.IsOpen;
                _menuView.OnCategoryChanged += OnCategoryChanged;
            }

            var listNode = Node.GetChild("列表");
            if (listNode != null)
            {
                _listView = new JuexueListView(listNode);
                _listView.CanInteract = () => _confirmView == null || !_confirmView.IsOpen;
                _listView.OnSelectionChanged += UpdatePreview;
                _listView.OnItemSubmitted += (action) => TryOpenConfirmDialog();
            }

            var confirmNode = Node.GetChild("确认框");
            if (confirmNode != null)
            {
                _confirmView = new BattleConfirmDialogView(confirmNode);
                _confirmView.OnConfirm += ConfirmCurrentSkill;
            }

            // 2. 描述文本控件
            _descText = Node.GetChild("描述")?.GetChild("Label")?.GetComponentInTree<UIText>()
                        ?? Node.GetChild("描述")?.GetComponentInTree<UIText>();

            Node.ActiveSelf = false;
        }

        private void InitTransitions()
        {
            var menuNode = Node.GetChild("菜单");
            if (menuNode != null)
            {
                _transSubMenu = new UIPanelSlideTransition(menuNode, 0, 50f, SlideMode.FromRight)
                {
                    InitOffscreen = true,
                    HideOnExited = false
                };
                _transSubMenu.Init();
            }

            var listNode = Node.GetChild("列表");
            if (listNode != null)
            {
                _transList = new UIPanelSlideTransition(listNode, 0, 50f, SlideMode.FromRight)
                {
                    InitOffscreen = true,
                    HideOnExited = false
                };
                _transList.Init();
            }

            var descNode = Node.GetChild("描述");
            if (descNode != null)
            {
                _transDesc = new UIPanelSlideTransition(descNode, 0, 50f, SlideMode.FromLeft)
                {
                    InitOffscreen = true,
                    HideOnExited = false
                };
                _transDesc.Init();
            }
        }

        public override void OnUpdate()
        {
            _transSubMenu?.Update();
            _transList?.Update();
            _transDesc?.Update();

            // 与 BattleManager 严格同步显隐
            SyncWithBattleManager();

            if (!Node.ActiveSelf) return;

            HandleInput();
        }

        #region 显隐控制与状态同步

        private void SyncWithBattleManager()
        {
            var mgr = BattleManager.Instance;
            if (mgr == null) return;

            bool shouldShow = (mgr.UIState.Stage == UIStage.SubMenu &&
                               mgr.UIState.PendingCommand == BattleCommandType.Skill) &&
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

            _confirmView?.Close();
            _menuView?.Reset();

            _transSubMenu?.PlayEntrance();
            _transList?.PlayEntrance();
            _transDesc?.PlayEntrance();
        }

        public void ClosePanel()
        {
            _transSubMenu?.PlayExit();
            _transList?.PlayExit();
            _transDesc?.PlayExit();

            Node.ActiveSelf = false;
        }

        #endregion

        #region 视图刷新与描述回调

        private void OnCategoryChanged(BattleActionType cat)
        {
            var activePlayer = BattleManager.Instance?.CurrentActivePlayer;
            CharaCode charaCode = activePlayer != null ? activePlayer.Code : CharaCode.Xiahouyi;

            _listView?.Refresh(charaCode, cat);
        }

        private void UpdatePreview(BattleAction action)
        {
            if (_descText != null)
            {
                _descText.Text = action != null ? action.Description : string.Empty;
            }
        }

        #endregion

        #region 键盘输入交互

        private void HandleInput()
        {
            // 确认弹窗模式：输入托管给弹窗
            if (_confirmView != null && _confirmView.IsOpen)
            {
                HandleConfirmDialogInput();
                return;
            }

            // 列表浏览模式
            if (Input.GetKey(Key.W).keydown || Input.GetKey(Key.Up).keydown)
            {
                _listView?.SelectPrevious();
            }
            else if (Input.GetKey(Key.S).keydown || Input.GetKey(Key.Down).keydown)
            {
                _listView?.SelectNext();
            }
            else if (Input.GetKey(Key.A).keydown || Input.GetKey(Key.Left).keydown)
            {
                _menuView?.SelectPreviousCategory();
            }
            else if (Input.GetKey(Key.D).keydown || Input.GetKey(Key.Right).keydown)
            {
                _menuView?.SelectNextCategory();
            }
            else if (Input.GetKey(Key.Enter).keydown || Input.GetKey(Key.Space).keydown || Input.GetKey(Key.J).keydown)
            {
                TryOpenConfirmDialog();
            }
        }

        private void HandleConfirmDialogInput()
        {
            if (Input.GetKey(Key.W).keydown || Input.GetKey(Key.Up).keydown ||
                Input.GetKey(Key.A).keydown || Input.GetKey(Key.Left).keydown)
            {
                _confirmView?.SelectConfirm();
            }
            else if (Input.GetKey(Key.S).keydown || Input.GetKey(Key.Down).keydown ||
                     Input.GetKey(Key.D).keydown || Input.GetKey(Key.Right).keydown)
            {
                _confirmView?.SelectCancel();
            }
            else if (Input.GetKey(Key.Enter).keydown || Input.GetKey(Key.Space).keydown || Input.GetKey(Key.J).keydown)
            {
                _confirmView?.Submit();
            }
            else if (Input.GetKey(Key.Escape).keydown || Input.GetMouseBtn(MouseButton.Right).keydown)
            {
                _confirmView?.Close();
            }
        }

        #endregion

        #region 确认框与技能选取

        private void TryOpenConfirmDialog()
        {
            if (_listView == null || _listView.GetSelectedSkill() == null) return;
            _confirmView?.Open();
        }

        private void ConfirmCurrentSkill()
        {
            var chosen = _listView?.GetSelectedSkill();
            if (chosen == null) return;

            var mgr = BattleManager.Instance;
            if (mgr != null)
            {
                mgr.UIState.PendingCommand = BattleCommandType.Skill;
                mgr.UIState.PendingActionCode = chosen.Code;
                mgr.UIState.Stage = UIStage.TargetSelect;
            }
        }

        #endregion
    }
}
