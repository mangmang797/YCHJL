using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.Event;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts.Title
{
    public enum TitleMenuCommand
    {
        NewGame = 0, // 新章初始
        Load = 1,    // 前历再续
        Exit = 2     // 返回太虚
    }

    /// <summary>
    /// 开始新游戏事件
    /// </summary>
    public struct StartNewGameEvent : IEvent { 

    }

    public struct OpenLoadPanelEvent:IEvent
    {

    }

    
    public struct CloseLoadPanelEvent:IEvent
    {

    }


    [AutoSerialize]
    public partial class TitleMenuScript : YScript,
        IEventHandler<CloseLoadPanelEvent>
    {
        public TitleMenuScript(NewObjectContext noc) : base(noc)
        {
        }

        public event Action<TitleMenuCommand> OnCommandExecuted;

        private int _selectedIndex = 0;
        private readonly MenuItemUI[] _items = new MenuItemUI[3];

        private Node _menuRoot;

        private static readonly (string nodeName, TitleMenuCommand cmd)[] MenuConfigs = new[]
        {
            ("NewGame", TitleMenuCommand.NewGame),
            ("Load",    TitleMenuCommand.Load),
            ("Exit",    TitleMenuCommand.Exit)
        };

        protected override void Init()
        {
            // 兼容脚本挂在 Menu、ScaleRoot 或更上层的情况
            _menuRoot = Node.Name == "Menu" ? Node : (Node.GetChild("Menu") ?? Node);
            Node scaleRoot = _menuRoot.Parent ?? Node;

            Node btnsRoot = _menuRoot.GetChild("Btns") ?? _menuRoot;

            for (int i = 0; i < MenuConfigs.Length; i++)
            {
                var (nodeName, cmd) = MenuConfigs[i];
                int idx = i;

                _items[i].Init(btnsRoot, nodeName, cmd,
                    onClick: ConfirmCurrent);
            }

            // 默认聚焦在第一项（新章初始）
            _selectedIndex = 0;
            UpdateSelectionVisuals();

        }

        public override void OnUpdate()
        {

            // 2. 主菜单未激活时不响应输入
            if (!_menuRoot.ActiveSelf) return;

            // 3. 键盘导航处理
            HandleKeyboardInput();
        }

        #region 键盘与导航控制

        private void HandleKeyboardInput()
        {
       
            for (int i = 0; i < _items.Length; i++)
            {
                if (_items[i].IsHovering)
                {
                    SelectIndex(i);
                }
            }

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
                UpdateSelectionVisuals();
            }
        }

        public void ConfirmCurrent()
        {
            if (!_menuRoot.ActiveSelf) return;
            if (_selectedIndex < 0 || _selectedIndex >= _items.Length) return;

            var cmd = _items[_selectedIndex].Command;
            ExecuteCommand(cmd);
        }

        private void ExecuteCommand(TitleMenuCommand cmd)
        {
            OnCommandExecuted?.Invoke(cmd);

            switch (cmd)
            {
                case TitleMenuCommand.NewGame:
                    OnNewGame();
                    break;
                case TitleMenuCommand.Load:
                    OpenLoadPanel();
                    break;
                case TitleMenuCommand.Exit:
                    OnExitGame();
                    break;
            }
        }

        #endregion

        #region 菜单指令行为

        private void OnNewGame()
        {
            // 发布开始新游戏事件（可由场景/流程管理器接收并加载首个剧情场景）
            Publish(new StartNewGameEvent());
        }

        public void OpenLoadPanel()
        {
            // 切换至读档面板（如视频中所示隐藏主菜单文字）
            _menuRoot.ActiveSelf = false;
            Publish(new OpenLoadPanelEvent());
        }

        private void OnExitGame()
        {
            CEM.Exit();
        }

        private void UpdateSelectionVisuals()
        {
            for (int i = 0; i < _items.Length; i++)
            {
                _items[i].SetSelected(i == _selectedIndex);
            }
        }

        void IEventHandler<CloseLoadPanelEvent>.Handle(CloseLoadPanelEvent e)
        {
            _menuRoot?.ActiveSelf = true;
        }

        #endregion

        #region 菜单项 UI 封装

        private struct MenuItemUI
        {
            public TitleMenuCommand Command { get; private set; }
            public Node RootNode { get; private set; }
            private Node _highlightBg;
            private UIButton _button;
            private bool _inited;

            public bool IsHovering => _button?.IsHovering == true;

            public void Init(Node btnsRoot, string nodeName, TitleMenuCommand cmd, Action onClick)
            {
                Command = cmd;
                RootNode = btnsRoot.GetChild(nodeName);
                if (RootNode == null) return;

                // 选中时的底图发光框
                _highlightBg = RootNode.GetChild("BG");

                _button = RootNode.GetComponentInTree<UIButton>();
                if (_button != null)
                {
                    if (onClick != null) _button.OnClick += onClick;
                }

                _inited = true;
            }

            public void SetSelected(bool isSelected)
            {
                if (!_inited) return;

                // 当前选中的项激活 BG 显示底框高亮，未选中的隐藏
                if (_highlightBg != null)
                {
                    _highlightBg.ActiveSelf = isSelected;
                }
            }
        }

        #endregion
    }
}
