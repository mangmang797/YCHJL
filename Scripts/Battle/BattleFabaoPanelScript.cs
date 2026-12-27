using ExampleYCHJL.Battle;
using ExampleYCHJL.Systems;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    [AutoSerialize]
    public partial class BattleFabaoPanelScript : YScript
    {
        public BattleFabaoPanelScript(NewObjectContext noc) : base(noc)
        {
            UpdateOnInactive = true;
        }

        #region 1. 分块滑动转场动效

        private UIPanelSlideTransition _transSubMenu;
        private UIPanelSlideTransition _transInventory;
        private UIPanelSlideTransition _transItemImage;
        private UIPanelSlideTransition _transItemDesc;

        #endregion

        #region 2. 纯展现视图类

        private BattleFabaoMenuView _menuView;
        private BattleInventoryView _inventoryView;
        private BattleConfirmDialogView _confirmView;

        #endregion

        #region 3. 图像与描述预览控件

        private const string Url_NoItemIcon = @"res://Resources/UI/NoItemIcon.res";
        private UIImage _itemImage;
        private UIText _itemDescText;
        private Texture2D _noItemIcon;

        #endregion

        [EP]
        public FabaoCategory CurrentCategory
        {
            get => _menuView?.CurrentCategory ?? FabaoCategory.Yongqi;
            set => _menuView?.SelectCategoryIndex((int)value);
        }

        protected override void Init()
        {
            InitTransitions();

            // 1. 初始化拆分出的 Views
            var menuNode = Node.GetChild("菜单");
            if (menuNode != null)
            {
                _menuView = new BattleFabaoMenuView(menuNode);
                _menuView.CanSwitchCategory = () => _confirmView == null || !_confirmView.IsOpen;
                _menuView.OnCategoryChanged += OnCategoryChanged;
            }

            var inventoryNode = Node.GetChild("库存");
            if (inventoryNode != null)
            {
                _inventoryView = new BattleInventoryView(inventoryNode);
                _inventoryView.CanInteract = () => _confirmView == null || !_confirmView.IsOpen;
                _inventoryView.OnSelectionChanged += UpdatePreview;
                _inventoryView.OnItemSubmitted += (item) => TryOpenConfirmDialog();
            }

            var confirmNode = Node.GetChild("确认框");
            if (confirmNode != null)
            {
                _confirmView = new BattleConfirmDialogView(confirmNode);
                _confirmView.OnConfirm += ConfirmCurrentItem;
            }

            // 2. 图像与描述预览
            _itemImage = Node.GetChild("图像")?.GetComponentInTree<UIImage>()
                         ?? Node.GetChild("物品图像")?.GetComponentInTree<UIImage>();

            _itemDescText = Node.GetChild("描述")?.GetChild("Label")?.GetComponentInTree<UIText>()
                            ?? Node.GetChild("描述")?.GetComponentInTree<UIText>();

            _noItemIcon = ResourceManager.Instance.Load<Texture2D>(Url_NoItemIcon);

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

            var inventoryNode = Node.GetChild("库存");
            if (inventoryNode != null)
            {
                _transInventory = new UIPanelSlideTransition(inventoryNode, 0, 50f, SlideMode.FromLeft)
                {
                    InitOffscreen = true,
                    HideOnExited = false
                };
                _transInventory.Init();
            }

            var itemImageNode = Node.GetChild("图像") ?? Node.GetChild("物品图像");
            if (itemImageNode != null)
            {
                _transItemImage = new UIPanelSlideTransition(itemImageNode, 0, 50f, SlideMode.FromLeft)
                {
                    InitOffscreen = true,
                    HideOnExited = false
                };
                _transItemImage.Init();
            }

            var itemDescNode = Node.GetChild("描述") ?? Node.GetChild("物品说明");
            if (itemDescNode != null)
            {
                _transItemDesc = new UIPanelSlideTransition(itemDescNode, 0, 50f, SlideMode.FromLeft)
                {
                    InitOffscreen = true,
                    HideOnExited = false
                };
                _transItemDesc.Init();
            }
        }

        public override void OnUpdate()
        {
            _transSubMenu?.Update();
            _transInventory?.Update();
            _transItemImage?.Update();
            _transItemDesc?.Update();

            // 严格与 BattleManager 同步显隐
            SyncWithBattleManager();

            if (!Node.ActiveSelf) return;

            _inventoryView?.CheckSelectionSync();
            HandleInput();
        }

        #region 显隐控制与状态同步

        private void SyncWithBattleManager()
        {
            var mgr = BattleManager.Instance;
            if (mgr == null) return;

            bool shouldShow = (mgr.UIState.Stage == UIStage.SubMenu &&
                               mgr.UIState.PendingCommand == BattleCommandType.MagicItem) &&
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
            _transInventory?.PlayEntrance();
            _transItemImage?.PlayEntrance();
            _transItemDesc?.PlayEntrance();
        }

        public void ClosePanel()
        {
            _transSubMenu?.PlayExit();
            _transInventory?.PlayExit();
            _transItemImage?.PlayExit();
            _transItemDesc?.PlayExit();

            Node.ActiveSelf = false;
        }

        #endregion

        #region 事件回调与预览更新

        private void OnCategoryChanged(FabaoCategory cat)
        {
            _inventoryView?.Refresh(cat);
        }

        private void UpdatePreview(FabaoItemDto dto)
        {
            if (dto == null)
            {
                if (_itemDescText != null) _itemDescText.Text = string.Empty;
                if (_itemImage != null) _itemImage.Image = _noItemIcon;
                return;
            }

            var equip = ItemSystem.Instance.GetEquip(dto.Id);
            var item = ItemSystem.Instance.GetItem(dto.Id);

            string desc = equip?.Description ?? item?.Description ?? string.Empty;
            string icon = equip?.IconId ?? item?.IconId ?? string.Empty;

            if (_itemDescText != null) _itemDescText.Text = desc;
            if (_itemImage != null)
            {
                _itemImage.Image = !string.IsNullOrEmpty(icon)
                    ? (ResourceManager.Instance.Load<Texture2D>(icon) ?? _noItemIcon)
                    : _noItemIcon;
            }
        }

        #endregion

        #region 键盘输入交互

        private void HandleInput()
        {
            // 确认弹窗模式
            if (_confirmView != null && _confirmView.IsOpen)
            {
                HandleConfirmDialogInput();
                return;
            }

            // 列表浏览模式
            if (Input.GetKey(Key.W).keydown || Input.GetKey(Key.Up).keydown)
            {
                _inventoryView?.SelectPrevious();
            }
            else if (Input.GetKey(Key.S).keydown || Input.GetKey(Key.Down).keydown)
            {
                _inventoryView?.SelectNext();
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

        #region 确认交互行为

        private void TryOpenConfirmDialog()
        {
            if (_inventoryView == null || _inventoryView.GetSelectedItem() == null) return;
            _confirmView?.Open();
        }

        private void ConfirmCurrentItem()
        {
            var chosen = _inventoryView?.GetSelectedItem();
            if (chosen == null) return;

            var mgr = BattleManager.Instance;
            if (mgr != null)
            {
                mgr.UIState.PendingCommand = BattleCommandType.MagicItem;
                mgr.UIState.PendingActionCode = chosen.Id.ToString();
                mgr.UIState.Stage = UIStage.TargetSelect;
            }
        }

        #endregion
    }
}

