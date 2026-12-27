using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.Event;
using LazyCat.Core.UI;
using System;
using System.Collections.Generic;

namespace ExampleYCHJL.Scripts.Title
{
    [AutoSerialize]
    public partial class LoadPanelScript : YScript,
        IEventHandler<OpenLoadPanelEvent>,
        IEventHandler<SwitchAnimationEvent>
    {
        public LoadPanelScript(NewObjectContext noc) : base(noc)
        {
            UpdateOnInactive = true;
        }

        /// <summary>
        /// 0 欢迎界面 1 main ui
        /// </summary>
        [EP]
        [NeedSerialize]
        public byte Mode { get; set; }

        private const int SlotsPerPage = 4;
        private readonly SaveSlotItemUI[] _items = new SaveSlotItemUI[SlotsPerPage];
        private int _selectedIndex = 0;

        private PageButtonUI _btnPrePage;
        private PageButtonUI _btnNextPage;
        private int _currentPage = 0;
        private int _totalPages = 8;
        private List<SaveHeaderData> _allHeaders = new();

        private bool _isAnimating = false;
        private float _animTimer = 0f;
        private const float SlideDuration = 0.32f;
        private const float StaggerDelay = 0.05f;

        [EP]
        [NeedSerialize]
        public float BottomOffsetY { get; set; } = 600f;

        [EP]
        [NeedSerialize]
        public float SubMenuSlideOffset { get; set; } = 100f;

        private UIPanelSlideTransition _transSubMenu;
        private LoadSubMenuView _subMenuView;

        protected override void Init()
        {
            Node listRoot = Node.GetChild("SaveDataList") ?? Node;

            for (int i = 0; i < SlotsPerPage; i++)
            {
                int slotIdx = i;
                Node itemNode = listRoot.GetChild($"Item{i}");
                _items[i] = new SaveSlotItemUI();
                _items[i].Init(itemNode, slotIdx,
                    onClick: () =>
                    {
                        if (_isAnimating) return;
                        if (_subMenuView != null && _subMenuView.IsOpen) return;
                        SelectIndex(slotIdx);
                        ConfirmCurrent();
                    });
            }

            Node prePageNode = Node.GetChild("PrePage");
            _btnPrePage.Init(prePageNode, () =>
            {
                if (_isAnimating) return;
                if (_subMenuView != null && _subMenuView.IsOpen) return;
                PreviousPage();
            });

            Node nextPageNode = Node.GetChild("NextPage");
            _btnNextPage.Init(nextPageNode, () =>
            {
                if (_isAnimating) return;
                if (_subMenuView != null && _subMenuView.IsOpen) return;
                NextPage();
            });

            InitSubMenu();

            _allHeaders = CreateMockHeaders();
            _totalPages = Math.Max(1, (int)Math.Ceiling(_allHeaders.Count / (double)SlotsPerPage));

            RefreshCurrentPageSlots();
        }

        private void InitSubMenu()
        {
            Node subMenuNode = Node.GetChild("SubMenu");
            if (subMenuNode == null) return;

            _transSubMenu = new UIPanelSlideTransition(subMenuNode, 0, SubMenuSlideOffset, SlideMode.FromBottom)
            {
                InitOffscreen = true,
                HideOnExited = true
            };
            _transSubMenu.Init();

            _subMenuView = new LoadSubMenuView(subMenuNode, _transSubMenu);
            _subMenuView.OnSave += OnSubMenuSave;
            _subMenuView.OnLoad += OnSubMenuLoad;
            _subMenuView.HideImmediately();
        }

        void IEventHandler<SwitchAnimationEvent>.Handle(SwitchAnimationEvent e)
        {
            if (e.scene_id != Node.SceneID) return;

            if (e.option != MainMenuOption.Tianshu) return;

            if (e.mode == 0) // 进场
            {
                Open(CreateMockHeaders());
            }
            else if (e.mode == 1) // 退场
            {
                Close();
            }
        }

        public override void OnUpdate()
        {
            _transSubMenu?.Update();

            if (_isAnimating)
            {
                UpdateSlideInAnimation();
            }

            if (!Active) return;

            // 子菜单打开时，输入完全交由子菜单处理
            if (_subMenuView != null && _subMenuView.IsOpen)
            {
                HandleSubMenuInput();
                return;
            }

            if (Input.GetKey(Key.Escape).keydown || Input.GetKey(Key.Backspace).keydown || Input.GetMouseBtn(MouseButton.Right).keydown)
            {
                if(Mode == 0)
                {
                    Close();
                    return;
                }      
            }

            if (_isAnimating) return;

            HandlePageInput();
            HandleKeyboardInput();
        }

        #region 分页与数据

        public void PreviousPage()
        {
            int prev = _currentPage - 1;
            if (prev < 0) prev = _totalPages - 1;
            ChangePage(prev);
        }

        public void NextPage()
        {
            int next = (_currentPage + 1) % _totalPages;
            ChangePage(next);
        }

        public void ChangePage(int newPage)
        {
            if (newPage == _currentPage) return;
            _currentPage = newPage;
            RefreshCurrentPageSlots();
        }

        private void RefreshCurrentPageSlots()
        {
            int startIndex = _currentPage * SlotsPerPage;
            for (int i = 0; i < SlotsPerPage; i++)
            {
                int globalIndex = startIndex + i;
                SaveHeaderData data = (globalIndex < _allHeaders.Count) ? _allHeaders[globalIndex] : SaveHeaderData.Empty;
                _items[i].BindData(data, globalIndex);
            }

            UpdateSelectionVisuals();
        }

        public void SetAllHeaders(List<SaveHeaderData> headers)
        {
            _allHeaders = headers ?? new List<SaveHeaderData>();
            _totalPages = Math.Max(1, (int)Math.Ceiling(_allHeaders.Count / (double)SlotsPerPage));
            _currentPage = 0;
            RefreshCurrentPageSlots();
        }

        #endregion

        #region 动画与输入

        public void Open(List<SaveHeaderData> headers = null)
        {
            Node.ActiveSelf = true;
            _subMenuView?.HideImmediately();

            if (headers != null)
            {
                SetAllHeaders(headers);
            }
            else
            {
                RefreshCurrentPageSlots();
            }
            StartSlideInAnimation();
        }

        public void Close()
        {
            _subMenuView?.HideImmediately();

            Publish(new CloseLoadPanelEvent());
            Node.ActiveSelf = false;
        }

        private void StartSlideInAnimation()
        {
            _isAnimating = true;
            _animTimer = 0f;

            for (int i = 0; i < SlotsPerPage; i++)
            {
                _items[i].PrepareSlide(BottomOffsetY);
            }
        }

        private void UpdateSlideInAnimation()
        {
            _animTimer += (float)Time.RenderDelta;
            bool allFinished = true;

            for (int i = 0; i < SlotsPerPage; i++)
            {
                float itemStartTime = i * StaggerDelay;
                float itemElapsed = _animTimer - itemStartTime;

                if (itemElapsed < 0f)
                {
                    allFinished = false;
                    continue;
                }

                float progress = Math.Clamp(itemElapsed / SlideDuration, 0f, 1f);
                float ease = 1f - MathF.Pow(1f - progress, 3);

                _items[i].UpdateSlide(ease);

                if (progress < 1f) allFinished = false;
            }

            if (allFinished)
            {
                _isAnimating = false;
                UpdateSelectionVisuals();
            }
        }

        private void HandlePageInput()
        {
            if (Input.GetKey(Key.PageUp).keydown || Input.GetKey(Key.A).keydown || Input.GetKey(Key.Left).keydown)
            {
                PreviousPage();
            }
            else if (Input.GetKey(Key.PageDown).keydown || Input.GetKey(Key.D).keydown || Input.GetKey(Key.Right).keydown)
            {
                NextPage();
            }
        }

        private void HandleKeyboardInput()
        {
            for (int i = 0; i < SlotsPerPage; i++)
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

        private void HandleSubMenuInput()
        {
            _subMenuView.UpdateHover();

            if (Input.GetKey(Key.Escape).keydown || Input.GetKey(Key.Backspace).keydown || Input.GetMouseBtn(MouseButton.Right).keydown)
            {
                _subMenuView.Close();
                return;
            }

            if (Input.GetKey(Key.W).keydown || Input.GetKey(Key.Up).keydown ||
                Input.GetKey(Key.A).keydown || Input.GetKey(Key.Left).keydown)
            {
                _subMenuView.SelectPrevious();
            }
            else if (Input.GetKey(Key.S).keydown || Input.GetKey(Key.Down).keydown ||
                     Input.GetKey(Key.D).keydown || Input.GetKey(Key.Right).keydown)
            {
                _subMenuView.SelectNext();
            }
            else if (Input.GetKey(Key.Enter).keydown || Input.GetKey(Key.Space).keydown || Input.GetKey(Key.J).keydown)
            {
                _subMenuView.Submit();
            }
        }

        public void SelectPrevious()
        {
            int next = _selectedIndex - 1;
            if (next < 0) next = SlotsPerPage - 1;
            SelectIndex(next);
        }

        public void SelectNext()
        {
            int next = (_selectedIndex + 1) % SlotsPerPage;
            SelectIndex(next);
        }

        public void SelectIndex(int index)
        {
            if (index < 0 || index >= SlotsPerPage) return;
            if (_selectedIndex != index)
            {
                _selectedIndex = index;
                UpdateSelectionVisuals();
            }
        }

        public void ConfirmCurrent()
        {
            if (_selectedIndex < 0 || _selectedIndex >= SlotsPerPage) return;
            var item = _items[_selectedIndex];
            int globalSlot = _currentPage * SlotsPerPage + _selectedIndex;


            if (Mode == 1)
            {
                _subMenuView?.Open(globalSlot, item.HasData);
                return;
            }

            if (!item.HasData) return;


            Publish(new LoadGameData { index = globalSlot });
        }

        private void OnSubMenuLoad(int globalSlot, bool hasData)
        {
            if (!hasData) return;

            _subMenuView?.Close();
            Publish(new LoadGameData { index = globalSlot });
        }

        private void OnSubMenuSave(int globalSlot)
        {
            // TODO: 替换为实际的存档逻辑，例如：
            // Publish(new SaveGameData { index = globalSlot });
            // 或 SaveDataHandler.Instance.Save(globalSlot);

            Publish(new CallSaveGame { scene_id = Node.SceneID, index = globalSlot });

            _subMenuView?.Close();
            SetAllHeaders(CreateMockHeaders());
        }

        private void UpdateSelectionVisuals()
        {
            for (int i = 0; i < SlotsPerPage; i++)
            {
                _items[i].SetSelected(i == _selectedIndex);
            }
        }

        #endregion

        #region 数据桩

        private List<SaveHeaderData> CreateMockHeaders()
        {
            return SaveDataHandler.Instance.GetHeaders();
        }

        void IEventHandler<OpenLoadPanelEvent>.Handle(OpenLoadPanelEvent e)
        {
            if (Mode == 1) return;

            Open(CreateMockHeaders());
        }

        #endregion

        #region 内部 UI 结构体与视图

        private class LoadSubMenuView
        {
            private enum OptionType
            {
                Save = 0,   // 今况记录
                Load = 1,   // 前历再续
                Cancel = 2  // 取消
            }

            private readonly Node _rootNode;
            private readonly UIPanelSlideTransition _transition;
            private readonly Node[] _bgNodes = new Node[3];
            private readonly UIButton[] _buttons = new UIButton[3];

            private int _selectedIndex = 0;
            private int _targetGlobalSlot = -1;
            private bool _targetHasData = false;

            public bool IsOpen { get; private set; }

            public event Action<int> OnSave;
            public event Action<int, bool> OnLoad;

            public LoadSubMenuView(Node rootNode, UIPanelSlideTransition transition)
            {
                _rootNode = rootNode;
                _transition = transition;

                Node bgRoot = _rootNode?.GetChild("背景");
                Node btnRoot = _rootNode?.GetChild("按钮");

                BindOption((int)OptionType.Save, bgRoot, btnRoot, "今况记录");
                BindOption((int)OptionType.Load, bgRoot, btnRoot, "前历再续");
                BindOption((int)OptionType.Cancel, bgRoot, btnRoot, "取消");
            }

            private void BindOption(int index, Node bgRoot, Node btnRoot, string childName)
            {
                _bgNodes[index] = bgRoot?.GetChild(childName);

                var btn = btnRoot?.GetChild(childName)?.GetComponentInTree<UIButton>();
                _buttons[index] = btn;

                if (btn != null)
                {
                    int capturedIndex = index;
                    btn.OnClick += () =>
                    {
                        if (!IsOpen) return;
                        SelectIndex(capturedIndex);
                        Submit();
                    };
                }
            }

            public void Open(int globalSlot, bool hasData)
            {
                _targetGlobalSlot = globalSlot;
                _targetHasData = hasData;
                IsOpen = true;

                SelectIndex((int)OptionType.Save);
                _transition?.PlayEntrance();
            }

            public void Close()
            {
                if (!IsOpen) return;
                IsOpen = false;
                _transition?.PlayExit();
            }

            public void HideImmediately()
            {
                IsOpen = false;
                _transition?.HideImmediately();
                if (_rootNode != null) _rootNode.ActiveSelf = false;
            }

            public void UpdateHover()
            {
                if (!IsOpen) return;
                for (int i = 0; i < _buttons.Length; i++)
                {
                    if (_buttons[i] != null && _buttons[i].IsHovering)
                    {
                        SelectIndex(i);
                    }
                }
            }

            public void SelectPrevious()
            {
                int prev = _selectedIndex - 1;
                if (prev < 0) prev = _bgNodes.Length - 1;
                SelectIndex(prev);
            }

            public void SelectNext()
            {
                int next = (_selectedIndex + 1) % _bgNodes.Length;
                SelectIndex(next);
            }

            public void SelectIndex(int index)
            {
                if (index < 0 || index >= _bgNodes.Length) return;
                _selectedIndex = index;
                RefreshBackgroundVisuals();
            }

            public void Submit()
            {
                if (!IsOpen) return;

                switch ((OptionType)_selectedIndex)
                {
                    case OptionType.Save:
                        OnSave?.Invoke(_targetGlobalSlot);
                        break;
                    case OptionType.Load:
                        OnLoad?.Invoke(_targetGlobalSlot, _targetHasData);
                        break;
                    case OptionType.Cancel:
                        Close();
                        break;
                }
            }

            private void RefreshBackgroundVisuals()
            {
                for (int i = 0; i < _bgNodes.Length; i++)
                {
                    if (_bgNodes[i] != null)
                    {
                        _bgNodes[i].ActiveSelf = (i == _selectedIndex);
                    }
                }
            }
        }

        private struct PageButtonUI
        {
            public Node RootNode { get; private set; }
            private UIButton _button;

            public void Init(Node rootNode, Action onClick)
            {
                RootNode = rootNode;
                if (RootNode == null) return;

                _button = RootNode.GetComponentInTree<UIButton>();
                if (_button != null && onClick != null) _button.OnClick += onClick;
            }
        }

        private struct SaveSlotItemUI
        {
            public int LocalSlotIndex { get; private set; }
            public int GlobalSlotIndex { get; private set; }
            public bool HasData { get; private set; }
            public Node RootNode { get; private set; }

            private Node _bg;
            private Node _content;
            private Node _noDataBg;
            private UIButton _button;

            private UIText _txtLocation;
            private UIText _txtLevel;
            private UIText _txtYear;
            private UIText _txtMonth;
            private UIText _txtDay;
            private UIText _txtHour;
            private UIText _txtMin;

            private UIText _txtIndex;

            public bool IsHovering => _button != null && _button.IsHovering;

            private readonly Dictionary<CharaCode, Node> _memberNodes;
            private LVector4 _desginePos;
            private float _slideStartY;

            public SaveSlotItemUI()
            {
                LocalSlotIndex = 0;
                GlobalSlotIndex = 0;
                HasData = false;
                RootNode = null;
                _bg = null;
                _content = null;
                _noDataBg = null;
                _button = null;
                _txtLocation = null;
                _txtLevel = null;
                _txtYear = null;
                _txtMonth = null;
                _txtDay = null;
                _txtHour = null;
                _txtMin = null;
                _txtIndex = null;
                _memberNodes = new Dictionary<CharaCode, Node>();
                _desginePos = LVector4.Default;
                _slideStartY = 0f;
            }

            public void Init(Node rootNode, int localIndex, Action onClick)
            {
                LocalSlotIndex = localIndex;
                RootNode = rootNode;
                if (RootNode == null) return;

                _desginePos = RootNode.UIElement.Poistion;

                _bg = RootNode.GetChild("BG");
                _content = RootNode.GetChild("Content");
                _noDataBg = RootNode.GetChild("NoDataBG");
                _txtIndex = RootNode.GetChild("Index").GetComponent<UIText>();

                if (_content != null)
                {
                    _txtLocation = _content.GetChild("Location")?.GetComponent<UIText>();
                    _txtLevel = _content.GetChild("Level")?.GetComponent<UIText>();
                    _txtYear = _content.GetChild("Year")?.GetComponent<UIText>();
                    _txtMonth = _content.GetChild("Month")?.GetComponent<UIText>();
                    _txtDay = _content.GetChild("Day")?.GetComponent<UIText>();
                    _txtHour = _content.GetChild("Hour")?.GetComponent<UIText>();
                    _txtMin = _content.GetChild("Min")?.GetComponent<UIText>();

                    Node members = _content.GetChild("Members");
                    if (members != null)
                    {
                        RegisterMember(members, "Xiahouyi", CharaCode.Xiahouyi);
                        RegisterMember(members, "Bingli", CharaCode.Bingli);
                        RegisterMember(members, "Fenglingsheng", CharaCode.Fenglingsheng);
                        RegisterMember(members, "Murongxuanji", CharaCode.Murongxuanji);
                        RegisterMember(members, "Gulunde", CharaCode.Gulunde);
                        RegisterMember(members, "Geyunyi", CharaCode.Geyunyi);
                        RegisterMember(members, "Huoyong", CharaCode.Huoyong);
                    }
                }

                _button = RootNode.GetComponentInTree<UIButton>();
                if (_button != null && onClick != null) _button.OnClick += onClick;
            }

            private void RegisterMember(Node members, string name, CharaCode flag)
            {
                var node = members.GetChild(name);
                if (node != null) _memberNodes[flag] = node;
            }

            public void BindData(SaveHeaderData data, int globalSlotIndex)
            {
                GlobalSlotIndex = globalSlotIndex;
                HasData = data.IsValid;

                if (_content != null) _content.ActiveSelf = HasData;
                if (_noDataBg != null) _noDataBg.ActiveSelf = !HasData;
                if (_txtIndex != null) _txtIndex.Text = EM.ToCn(GlobalSlotIndex+1);

                if (!HasData) return;

                if (_txtLocation != null) _txtLocation.Text = data.LocationName;
                if (_txtLevel != null) _txtLevel.Text = ToChineseNumber(data.TeamLevel);
                if (_txtYear != null) _txtYear.Text = ToChineseDigits(data.Year);
                if (_txtMonth != null) _txtMonth.Text = ToChineseNumber(data.Month);
                if (_txtDay != null) _txtDay.Text = ToChineseNumber(data.Day);
                if (_txtHour != null) _txtHour.Text = ToChineseNumber(data.Hour);
                if (_txtMin != null) _txtMin.Text = ToChineseNumber(data.Minute);


                foreach (var kv in _memberNodes)
                {
                    kv.Value.ActiveSelf = data.HasMember(kv.Key);
                }
            }

            public void SetSelected(bool isSelected) { }

            public void PrepareSlide(float offsetY)
            {
                if (RootNode == null) return;
                _slideStartY = _desginePos.Y.Value + offsetY;

                var t = RootNode.UIElement.Poistion;
                t.Y = LValue.Point(_slideStartY);
                RootNode.UIElement.Poistion = t;
            }

            public void UpdateSlide(float easeProgress)
            {
                if (RootNode == null) return;
                float currentY = _slideStartY + (_desginePos.Y.Value - _slideStartY) * easeProgress;

                var t = RootNode.UIElement.Poistion;
                t.Y = LValue.Point(currentY);
                RootNode.UIElement.Poistion = t;
            }

            private static string ToChineseDigits(int num)
            {
                string[] digits = { "零", "一", "二", "三", "四", "五", "六", "七", "八", "九" };
                string s = Math.Abs(num).ToString();
                char[] chars = new char[s.Length];
                for (int i = 0; i < s.Length; i++) chars[i] = digits[s[i] - '0'][0];
                return new string(chars);
            }

            private static string ToChineseNumber(int num)
            {
                if (num < 10) return ToChineseDigits(num);
                if (num == 10) return "十";
                if (num < 20) return "十" + ToChineseDigits(num % 10);
                if (num < 100)
                {
                    int ten = num / 10;
                    int single = num % 10;
                    return ToChineseDigits(ten) + (single == 0 ? "十" : ToChineseDigits(single));
                }
                return ToChineseDigits(num);
            }
        }

        #endregion

        [FunCallEP]
        internal string Test
        {
            get => "Test";
            set => Init();
        }
    }
}