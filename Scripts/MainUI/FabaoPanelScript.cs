using ExampleYCHJL.Systems;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.Event;
using LazyCat.Core.UI;
using System.Numerics;

namespace ExampleYCHJL.Scripts
{
    [AutoSerialize]
    public partial class FabaoPanelScript : YScript
        , IEventHandler<SwitchAnimationEvent>
    {
        public FabaoPanelScript(NewObjectContext noc) : base(noc)
        {
            UpdateOnInactive = true;
        }

        public MainMenuOption TargetOption => MainMenuOption.Fabao;
        private const string Group = "FabaoPanel";

        #region 1. 左右分块独立转场动效

        private UIPanelSlideTransition _transSubMenu;
        private UIPanelSlideTransition _transInventory;
        private UIPanelSlideTransition _transItemImage;
        private UIPanelSlideTransition _transItemDesc;

        #endregion

        #region 2. 纯展现视图类

        private FabaoSubMenuView _subMenuView;
        private BattleInventoryView _inventoryView;
        private BattleConfirmDialogView _confirmView;

        #endregion

        #region 3. 图像与说明预览

        private const string Url_NoItemIcon = @"res://Resources/UI/NoItemIcon.res";
        private UIImage _itemImage;
        private UIText _itemDescText;
        private Texture2D _noItemIcon;

        #endregion

        [EP]
        public FabaoCategory CurrentCategory
        {
            get => _subMenuView?.CurrentCategory ?? FabaoCategory.Zalei;
            set => _subMenuView?.SelectCategory(value);
        }

        [NeedSerialize]
        [ColorEP]
        public Vector4 SubMenuNormalColor
        {
            get => _subMenuView?.NormalColor ?? new Vector4(0.803f, 0.643f, 0.384f, 1f);
            set
            {
                if (_subMenuView != null)
                {
                    _subMenuView.NormalColor = value;
                    _subMenuView.UpdateVisuals();
                }
            }
        }

        [NeedSerialize]
        [ColorEP]
        public Vector4 SubMenuHighlightColor
        {
            get => _subMenuView?.HighlightColor ?? new Vector4(1f, 0.96f, 0.40f, 1f);
            set
            {
                if (_subMenuView != null)
                {
                    _subMenuView.HighlightColor = value;
                    _subMenuView.UpdateVisuals();
                }
            }
        }

        protected override void Init()
        {
            InitTransitions();

            // 1. 初始化拆分出的 Views
            var subMenuNode = Node.GetChild("子菜单");
            if (subMenuNode != null)
            {
                _subMenuView = new FabaoSubMenuView(subMenuNode)
                {
                    NormalColor = SubMenuNormalColor,
                    HighlightColor = SubMenuHighlightColor,
                    CanSwitchCategory = () => _confirmView == null || !_confirmView.IsOpen
                };
                _subMenuView.OnCategoryChanged += OnCategoryChanged;
            }

            var inventoryNode = Node.GetChild("库存");
            if (inventoryNode != null)
            {
                _inventoryView = new BattleInventoryView(inventoryNode, Group, showBottomActions: true);
                _inventoryView.CanInteract = () => _confirmView == null || !_confirmView.IsOpen;
                _inventoryView.OnSelectionChanged += UpdatePreview;
                _inventoryView.OnItemSubmitted += (item) => TryOpenConfirmDialog();

                // 绑定“弃置”按钮交互
                if (_inventoryView.DiscardButton != null)
                {
                    _inventoryView.DiscardButton.OnClick += () =>
                    {
                        if (_confirmView == null || !_confirmView.IsOpen)
                        {
                            TryOpenConfirmDialog();
                        }
                    };
                }

                // 绑定“分发”按钮交互（预留拓展）
                if (_inventoryView.DistributeButton != null)
                {
                    _inventoryView.DistributeButton.OnClick += () =>
                    {
                        // 分发逻辑
                    };
                }
            }

            var confirmNode = Node.GetChild("确认框");
            if (confirmNode != null)
            {
                _confirmView = new BattleConfirmDialogView(confirmNode);
                _confirmView.OnConfirm += OnConfirmDiscard;
            }

            // 2. 图像与说明预览控件
            _itemImage = Node.GetChild("物品图像")?.GetComponentInTree<UIImage>();
            _itemDescText = Node.GetChild("物品说明")?.GetComponentInTree<UIText>();
            _noItemIcon = ResourceManager.Instance.Load<Texture2D>(Url_NoItemIcon);
        }

        private void InitTransitions()
        {
            var subMenuNode = Node.GetChild("子菜单");
            if (subMenuNode != null)
            {
                _transSubMenu = new UIPanelSlideTransition(subMenuNode, (int)TargetOption, 50, SlideMode.FromRight);
                _transSubMenu.Init();
            }

            var inventoryNode = Node.GetChild("库存");
            if (inventoryNode != null)
            {
                _transInventory = new UIPanelSlideTransition(inventoryNode, (int)TargetOption, 50, SlideMode.FromRight);
                _transInventory.Init();
            }

            var itemImageNode = Node.GetChild("物品图像");
            if (itemImageNode != null)
            {
                _transItemImage = new UIPanelSlideTransition(itemImageNode, (int)TargetOption, 50, SlideMode.FromLeft);
                _transItemImage.Init();
            }

            var itemDescNode = Node.GetChild("物品说明");
            if (itemDescNode != null)
            {
                _transItemDesc = new UIPanelSlideTransition(itemDescNode, (int)TargetOption, 50, SlideMode.FromLeft);
                _transItemDesc.Init();
            }
        }

        void IEventHandler<SwitchAnimationEvent>.Handle(SwitchAnimationEvent e)
        {
            if (e.scene_id != Node.SceneID) return;
            if (e.option != TargetOption) return;

            if (e.mode == 0) // 进场
            {
                _confirmView?.Close();
                _subMenuView?.UpdateVisuals();
                _inventoryView?.Refresh(CurrentCategory);

                _transSubMenu?.PlayEntrance();
                _transInventory?.PlayEntrance();
                _transItemImage?.PlayEntrance();
                _transItemDesc?.PlayEntrance();
            }
            else if (e.mode == 1) // 退场
            {
                _confirmView?.Close();

                _transSubMenu?.PlayExit();
                _transInventory?.PlayExit();
                _transItemImage?.PlayExit();
                _transItemDesc?.PlayExit();
            }
        }

        public override void OnUpdate()
        {
            // 驱动内部 4 个部件的平滑进退场动效
            _transSubMenu?.Update();
            _transInventory?.Update();
            _transItemImage?.Update();
            _transItemDesc?.Update();

            if (!Active) return;

            _inventoryView?.CheckSelectionSync();
            HandleInput();
        }

        #region 事件与回调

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
                if(string.IsNullOrEmpty(icon))
                {
                    _itemImage.Image = _noItemIcon;
                }
                else
                {
                    var url = $"res://Resources/Items/{icon}.res";

                    var tex = ResourceManager.Instance.Load<Texture2D>(url);

                    _itemImage.Image = tex?? _noItemIcon;
                }
            }
        }

        #endregion

        #region 键盘交互

        private void HandleInput()
        {
            // 确认弹窗激活时输入托管给弹窗
            if (_confirmView != null && _confirmView.IsOpen)
            {
                HandleConfirmDialogInput();
                return;
            }

            // 浏览列表与分类导航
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
                _subMenuView?.SelectPrevious();
            }
            else if (Input.GetKey(Key.D).keydown || Input.GetKey(Key.Right).keydown)
            {
                _subMenuView?.SelectNext();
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

        #region 确认框与弃置行为

        private void TryOpenConfirmDialog()
        {
            if (_inventoryView == null || _inventoryView.GetSelectedItem() == null) return;
            _confirmView?.Open();
        }

        private void OnConfirmDiscard()
        {
            var item = _inventoryView?.GetSelectedItem();
            if (item != null)
            {
                // 非“杂类”允许丢弃
                if (CurrentCategory != FabaoCategory.Zalei)
                {
                    GameCore.Instance.Bag.Remove(item.Id);
                }
            }

            _confirmView?.Close();
            _inventoryView?.Refresh(CurrentCategory);
        }

        #endregion

        #region 编辑器测试

        private bool _testIni;

        [FunCallEP]
        internal string Test
        {
            get => "Test";
            set
            {
                if (!_testIni)
                {
                    Init();
                    _testIni = true;
                }
                _inventoryView?.Refresh(CurrentCategory);
            }
        }

        #endregion
    }
}

