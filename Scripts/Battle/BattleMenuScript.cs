using System;
using ExampleYCHJL.Battle;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.Event;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    public enum BattleCommand
    {
        Attack = 0,   // 攻击
        Artifact = 1, // 法宝
        Skill = 2,    // 绝学
        Status = 3,   // 诸态
        Defend = 4,   // 防御
        Escape = 5    // 退却
    }

    public struct BattleCommandEvent : IEvent
    {
        public CharaCode Character;
        public BattleCommand Command;
    }

    [AutoSerialize]
    public partial class BattleMenuScript : YScript,
        IEventHandler<MenuVisualEvent>
    {
        public BattleMenuScript(NewObjectContext noc) : base(noc)
        {
            UpdateOnInactive = true;
        }

        [EP]
        [NeedSerialize]
        public CharaCode CurrentChara { get; set; } = CharaCode.Xiahouyi;

        public event Action<CharaCode, BattleCommand> OnCommandExecuted;
        public event Action<BattleCommand> OnCursorChanged;

        private int _selectedIndex = 0;
        private readonly BattleMenuItemUI[] _items = new BattleMenuItemUI[6];
        private Node _menuRootNode;

        private static readonly (string name, BattleCommand cmd)[] CommandConfigs = new[]
        {
            ("攻击", BattleCommand.Attack),
            ("法宝", BattleCommand.Artifact),
            ("绝学", BattleCommand.Skill),
            ("诸态", BattleCommand.Status),
            ("防御", BattleCommand.Defend),
            ("退却", BattleCommand.Escape)
        };

        protected override void Init()
        {
            // 兼容挂在 BG 或直接挂在“主菜单”上的情况
            _menuRootNode = Node.Name == "主菜单" ? Node : (Node.GetChild("主菜单") ?? Node);

            for (int i = 0; i < CommandConfigs.Length; i++)
            {
                var (name, cmd) = CommandConfigs[i];
                int idx = i;

                _items[i].Init(_menuRootNode, name, cmd, () =>
                {
                    if (!_menuRootNode.ActiveSelf) return;
                    SelectIndex(idx);
                    ConfirmCurrent();
                });
            }

            UpdateCursorVisuals();

            // 开局先隐藏自身，静候跑条满
            Hide();
        }

        public override void OnUpdate()
        {
            // 1. 每帧严格根据 BattleManager.UIState 同步显隐
            SyncWithBattleManager();

            if (!_menuRootNode.ActiveSelf) return;

            // 2. 处于展示状态响应键盘操作
            HandleKeyboardInput();
        }

        #region 显隐控制与状态同步

        private void SyncWithBattleManager()
        {
            var mgr = BattleManager.Instance;
            if (mgr == null) return;

            if (mgr.IsBattleOver)
            {
                if (_menuRootNode.ActiveSelf) Hide();
                return;
            }

            // 当且仅当处于 CommandMenu 时显示主菜单
            bool shouldShow = (mgr.UIState.Stage == UIStage.CommandMenu);

            if (shouldShow && !_menuRootNode.ActiveSelf)
            {
                var chara = mgr.CurrentActivePlayer != null ? mgr.CurrentActivePlayer.Code : CurrentChara;
                Show(chara);
            }
            else if (!shouldShow && _menuRootNode.ActiveSelf)
            {
                Hide();
            }
        }

        public void Show(CharaCode chara, BattleCommand defaultCmd = BattleCommand.Attack)
        {
            CurrentChara = chara;
            _menuRootNode.ActiveSelf = true;

            for (int i = 0; i < _items.Length; i++)
            {
                if (_items[i].Command == defaultCmd)
                {
                    _selectedIndex = i;
                    break;
                }
            }

            UpdateCursorVisuals();
        }

        public void Hide()
        {
            _menuRootNode.ActiveSelf = false;
        }

        void IEventHandler<MenuVisualEvent>.Handle(MenuVisualEvent e)
        {
            if (e.scene_id != Node.SceneID) return;

            if (e.show) Show(e.code);
            else Hide();
        }

        #endregion

        #region 键盘导航与指令确认

        private void HandleKeyboardInput()
        {
            if (Input.GetKey(Key.W).keydown || Input.GetKey(Key.Up).keydown)
            {
                SelectPrevious();
            }
            else if (Input.GetKey(Key.S).keydown || Input.GetKey(Key.Down).keydown)
            {
                SelectNext();
            }
            else if (Input.GetKey(Key.Enter).keydown || Input.GetKey(Key.Space).keydown || Input.GetKey(Key.J).keydown)
            {
                ConfirmCurrent();
            }
        }

        public void SelectPrevious()
        {
            int next = _selectedIndex - 1;
            if (next < 0) next = _items.Length - 1;
            SelectIndex(next);
        }

        public void SelectNext()
        {
            int next = (_selectedIndex + 1) % _items.Length;
            SelectIndex(next);
        }

        public void SelectIndex(int index)
        {
            if (index < 0 || index >= _items.Length) return;

            if (_selectedIndex != index)
            {
                _selectedIndex = index;
                UpdateCursorVisuals();
                OnCursorChanged?.Invoke(_items[_selectedIndex].Command);
            }
        }

        public void ConfirmCurrent()
        {
            if (!_menuRootNode.ActiveSelf || _selectedIndex < 0 || _selectedIndex >= _items.Length) return;

            var cmd = _items[_selectedIndex].Command;

            // 派发指令，BattleManager 会处理 Stage 切换
            Publish(new BattleCommandEvent
            {
                Character = CurrentChara,
                Command = cmd
            });

            OnCommandExecuted?.Invoke(CurrentChara, cmd);
        }

        private void UpdateCursorVisuals()
        {
            for (int i = 0; i < _items.Length; i++)
            {
                _items[i].SetSelected(i == _selectedIndex);
            }
        }

        #endregion

        #region 子项 UI 封装

        private struct BattleMenuItemUI
        {
            public BattleCommand Command { get; private set; }
            public Node RootNode { get; private set; }
            private Node _leftCursor;
            private Node _rightCursor;
            private UIButton _button;
            private bool _inited;

            public void Init(Node menuRoot, string nodeName, BattleCommand cmd, Action onClick)
            {
                Command = cmd;
                RootNode = menuRoot.GetChild(nodeName);
                if (RootNode == null) return;

                _leftCursor = RootNode.GetChild("L");
                _rightCursor = RootNode.GetChild("R");

                _button = RootNode.GetComponentInTree<UIButton>();
                if (_button != null && onClick != null)
                {
                    _button.OnClick += onClick;
                }

                _inited = true;
            }

            public void SetSelected(bool isSelected)
            {
                if (!_inited) return;

                if (_leftCursor != null) _leftCursor.ActiveSelf = isSelected;
                if (_rightCursor != null) _rightCursor.ActiveSelf = isSelected;
            }
        }

        #endregion
    }
}