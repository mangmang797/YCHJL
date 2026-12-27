using ExampleYCHJL.Systems;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.Event;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    [AutoSerialize]
    public partial class JishengPanelScript : YScript
        , IEventHandler<SwitchAnimationEvent>
    {
        public MainMenuOption TargetOption => MainMenuOption.Jisheng;

        [NeedSerialize]
        [EP]
        public CharaCode Chara { get; set; } = CharaCode.Xiahouyi;

        #region 1. 分块滑动转场动效

        private UIPanelSlideTransition _transResistance;
        private UIPanelSlideTransition _transEquip;
        private UIPanelSlideTransition _transInventory;

        #endregion

        #region 2. 纯展现视图类

        private ResistanceCardView _resistanceView;
        private JishengEquipView _equipView;
        private JishengUseableEquipView _inventoryView;

        #endregion

        private CharaCode _lastChara = CharaCode.None;
        private bool _isDirty = true;

        public JishengPanelScript(NewObjectContext noc) : base(noc)
        {
            UpdateOnInactive = true;
        }

        protected override void Init()
        {
            InitTransitions();

            // 1. 初始化抗性 View
            var resistanceNode = Node.GetChild("抗性");
            if (resistanceNode != null)
            {
                _resistanceView = new ResistanceCardView(resistanceNode);
            }

            // 2. 初始化装备卡片 View
            var equipNode = Node.GetChild("装备");
            if (equipNode != null)
            {
                _equipView = new JishengEquipView(equipNode);
                _equipView.OnSlotClicked += OnSlotChanged;
            }

            // 3. 初始化库存装备 View
            var inventoryNode = Node.GetChild("库存");
            if (inventoryNode != null)
            {
                _inventoryView = new JishengUseableEquipView(inventoryNode);
                // 列表选中改变 -> 联动刷新装备卡片的属性增减预览 (▲ Rise / ▼ Des)
                _inventoryView.OnSelectionChanged += OnPreviewEquipChanged;
                // 再次点击/确认 -> 执行换装
                _inventoryView.OnEquipSubmitted += OnEquipSubmitted;
            }

            _isDirty = true;
        }

        private void InitTransitions()
        {
            var resistanceNode = Node.GetChild("抗性");
            if (resistanceNode != null)
            {
                _transResistance = new UIPanelSlideTransition(resistanceNode, (int)TargetOption, 50f, SlideMode.FromLeft);
                _transResistance.Init();
            }

            var equipNode = Node.GetChild("装备");
            if (equipNode != null)
            {
                _transEquip = new UIPanelSlideTransition(equipNode, (int)TargetOption, 50f, SlideMode.FromLeft);
                _transEquip.Init();
            }

            var inventoryNode = Node.GetChild("库存");
            if (inventoryNode != null)
            {
                _transInventory = new UIPanelSlideTransition(inventoryNode, (int)TargetOption, 50f, SlideMode.FromRight);
                _transInventory.Init();
            }
        }

        void IEventHandler<SwitchAnimationEvent>.Handle(SwitchAnimationEvent e)
        {
            if (e.scene_id != Node.SceneID) return;
            if (e.option != TargetOption) return;

            if (e.mode == 0) // 进场
            {
                _isDirty = true;
                _transResistance?.PlayEntrance();
                _transEquip?.PlayEntrance();
                _transInventory?.PlayEntrance();
            }
            else if (e.mode == 1) // 退场
            {
                _transResistance?.PlayExit();
                _transEquip?.PlayExit();
                _transInventory?.PlayExit();
            }
        }

        public override void OnUpdate()
        {
            _transResistance?.Update();
            _transEquip?.Update();
            _transInventory?.Update();

            if (!Active) return;

            // 同步当前操作角色
            Chara = GameCore.Instance.ui_opeartion_chara;
            if (Chara != _lastChara)
            {
                _lastChara = Chara;
                _isDirty = true;
            }

            if (_isDirty)
            {
                _isDirty = false;
                RefreshAll();
            }

            _inventoryView?.CheckSelectionSync();
            HandleInput();
        }

        #region 数据联动刷新

        private void RefreshAll()
        {
            var chara = GameCore.Instance.GetCharacter(Chara);
            if (chara == null) return;

            var currentSlot = GameCore.Instance.ui_opeartion_equip_slot;
            _equipView?.SelectSlot(currentSlot);

            // 刷新库存列表
            _inventoryView?.Refresh(Chara, currentSlot);

            // 刷新抗性数值
            _resistanceView?.Update(chara);
        }

        private void OnSlotChanged(EquipSlot slot)
        {
            GameCore.Instance.ui_opeartion_equip_slot = slot;
            _inventoryView?.Refresh(Chara, slot);
        }

        private void OnPreviewEquipChanged(Equipment previewEquip)
        {
            var chara = GameCore.Instance.GetCharacter(Chara);
            if (chara == null) return;

            _equipView?.Update(chara, previewEquip);
        }

        private void OnEquipSubmitted(Equipment equip)
        {
            if (equip == null) return;

            var chara = GameCore.Instance.GetCharacter(Chara);
            if (chara == null) return;

            if (!equip.CanEquip(Chara, chara.Level)) return;

            // 穿戴并替换原装备
            ItemID oldEquipId = equip.SlotType switch
            {
                EquipSlot.Weapon => chara.Weapon,
                EquipSlot.Armor => chara.Armor,
                EquipSlot.Accessory => chara.Accessory,
                _ => ItemID.Null
            };

            // 穿上新装备
            switch (equip.SlotType)
            {
                case EquipSlot.Weapon: chara.Weapon = equip.Id; break;
                case EquipSlot.Armor: chara.Armor = equip.Id; break;
                case EquipSlot.Accessory: chara.Accessory = equip.Id; break;
            }

            // 背包扣减新装备，收回旧装备
            GameCore.Instance.Bag.Remove(equip.Id);
            if (oldEquipId != ItemID.Null)
            {
                GameCore.Instance.Bag.Add(oldEquipId);
            }

            // 重新刷新界面
            _isDirty = true;
        }

        #endregion

        #region 键盘交互

        private void HandleInput()
        {
            // 上下切换库存装备列表
            if (Input.GetKey(Key.W).keydown || Input.GetKey(Key.Up).keydown)
            {
                _inventoryView?.SelectPrevious();
            }
            else if (Input.GetKey(Key.S).keydown || Input.GetKey(Key.Down).keydown)
            {
                _inventoryView?.SelectNext();
            }
            // 左右切换部位槽位（兵刃 -> 护甲 -> 饰物）
            else if (Input.GetKey(Key.A).keydown || Input.GetKey(Key.Left).keydown)
            {
                SwitchPreviousSlot();
            }
            else if (Input.GetKey(Key.D).keydown || Input.GetKey(Key.Right).keydown)
            {
                SwitchNextSlot();
            }
            // 回车/空格/J 执行穿戴
            else if (Input.GetKey(Key.Enter).keydown || Input.GetKey(Key.Space).keydown || Input.GetKey(Key.J).keydown)
            {
                OnEquipSubmitted(_inventoryView?.GetSelectedEquip());
            }
        }

        private void SwitchPreviousSlot()
        {
            var cur = GameCore.Instance.ui_opeartion_equip_slot;
            var next = cur switch
            {
                EquipSlot.Armor => EquipSlot.Weapon,
                EquipSlot.Accessory => EquipSlot.Armor,
                _ => EquipSlot.Accessory
            };
            _equipView?.SelectSlot(next);
        }

        private void SwitchNextSlot()
        {
            var cur = GameCore.Instance.ui_opeartion_equip_slot;
            var next = cur switch
            {
                EquipSlot.Weapon => EquipSlot.Armor,
                EquipSlot.Armor => EquipSlot.Accessory,
                _ => EquipSlot.Weapon
            };
            _equipView?.SelectSlot(next);
        }

        #endregion
    }
}