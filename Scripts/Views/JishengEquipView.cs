using System;
using ExampleYCHJL.Systems;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    /// <summary>
    /// 及身面板 - 装备槽位与诸能数值对比纯展现层
    /// </summary>
    public class JishengEquipView
    {
        public Node RootNode { get; }

        #region 内部槽位包装结构

        private struct EquipSlotUIItem
        {
            public EquipSlot Slot { get; private set; }
            private UIText _nameText;
            public UIButton Btn { get; private set; }

            private Node _activeNode;
            private UIImage _activeImage;
            private bool _inited;

            public void Init(Node root, string slotNodeName, EquipSlot slot)
            {
                Slot = slot;
                var slotNode = root.GetChild(slotNodeName);
                if (slotNode == null) return;

                _nameText = slotNode.GetChild("Name")?.GetComponentInTree<UIText>();

                var btnNode = slotNode.GetChild("Btn");
                if (btnNode != null)
                {
                    Btn = btnNode.GetComponentInTree<UIButton>();
                    var imgNode = btnNode.GetChild("Image");
                    _activeNode = imgNode ?? btnNode;
                    _activeImage = imgNode?.GetComponentInTree<UIImage>() ?? btnNode.GetComponentInTree<UIImage>();
                }

                _inited = true;
            }

            public void Update(CharacterAttributes chara, EquipSlot currentSlot)
            {
                if (!_inited) return;

                ItemID equipId = Slot switch
                {
                    EquipSlot.Weapon => chara.Weapon,
                    EquipSlot.Armor => chara.Armor,
                    EquipSlot.Accessory => chara.Accessory,
                    _ => ItemID.Null
                };

                if (_nameText != null)
                {
                    _nameText.Text = GetEquipDisplayName(equipId);
                }

                SetSelected(Slot == currentSlot);
            }

            public void SetSelected(bool isSelected)
            {
                if (_activeNode != null) _activeNode.ActiveSelf = isSelected;
                if (_activeImage != null) _activeImage.IsEnabled = isSelected;
            }

            private static string GetEquipDisplayName(ItemID equipId)
            {
                if (equipId == ItemID.Null) return "";
                var item = ItemSystem.Instance.GetItem(equipId);
                return item != null ? item.Name : equipId.ToString();
            }
        }

        #endregion

        #region 内部属性对比包装结构

        private struct StatUIItem
        {
            private UIText _totalText;
            private UIText _currText;
            private Node _riseNode;
            private Node _desNode;
            private bool _inited;

            public void Update(Node root, string statNodeName, float currentValue, float previewValue)
            {
                if (!_inited)
                {
                    var node = root.GetChild(statNodeName);
                    if (node != null)
                    {
                        _totalText = node.GetChild("Total")?.GetComponentInTree<UIText>();
                        var currNode = node.GetChild("Curr");
                        if (currNode != null)
                        {
                            _currText = currNode.GetComponentInTree<UIText>();
                            _riseNode = currNode.GetChild("Rise");
                            _desNode = currNode.GetChild("Des");
                        }
                        _inited = true;
                    }
                }

                if (_totalText != null) _totalText.Text = EM.ToCn((int)currentValue);
                if (_currText != null) _currText.Text = EM.ToCn((int)previewValue);

                bool isRise = previewValue > currentValue;
                bool isDes = previewValue < currentValue;

                if (_riseNode != null) _riseNode.ActiveSelf = isRise;
                if (_desNode != null) _desNode.ActiveSelf = isDes;
            }
        }

        #endregion

        private EquipSlotUIItem _weaponSlotUI;
        private EquipSlotUIItem _armorSlotUI;
        private EquipSlotUIItem _accessorySlotUI;

        private StatUIItem _attackUI;
        private StatUIItem _defenseUI;
        private StatUIItem _hitRateUI;
        private StatUIItem _evasionUI;

        public EquipSlot CurrentSlot { get; private set; } = EquipSlot.Weapon;
        public event Action<EquipSlot> OnSlotClicked;

        public JishengEquipView(Node equipNode)
        {
            RootNode = equipNode;
            if (RootNode == null) return;

            _weaponSlotUI.Init(RootNode, "兵刃", EquipSlot.Weapon);
            if (_weaponSlotUI.Btn != null) _weaponSlotUI.Btn.OnClick += () => SelectSlot(EquipSlot.Weapon);

            _armorSlotUI.Init(RootNode, "护甲", EquipSlot.Armor);
            if (_armorSlotUI.Btn != null) _armorSlotUI.Btn.OnClick += () => SelectSlot(EquipSlot.Armor);

            _accessorySlotUI.Init(RootNode, "饰物", EquipSlot.Accessory);
            if (_accessorySlotUI.Btn != null) _accessorySlotUI.Btn.OnClick += () => SelectSlot(EquipSlot.Accessory);
        }

        public void SelectSlot(EquipSlot slot)
        {
            CurrentSlot = slot;
            _weaponSlotUI.SetSelected(CurrentSlot == EquipSlot.Weapon);
            _armorSlotUI.SetSelected(CurrentSlot == EquipSlot.Armor);
            _accessorySlotUI.SetSelected(CurrentSlot == EquipSlot.Accessory);

            OnSlotClicked?.Invoke(slot);
        }

        public void Update(CharacterAttributes chara, Equipment previewEquip)
        {
            if (chara == null || RootNode == null) return;

            // 1. 更新槽位文本和选中标记
            _weaponSlotUI.Update(chara, CurrentSlot);
            _armorSlotUI.Update(chara, CurrentSlot);
            _accessorySlotUI.Update(chara, CurrentSlot);

            // 2. 计算穿上预览装备后的数值对比
            CalculatePreviewStats(chara, previewEquip, out float prevAtk, out float prevDef, out float prevHit, out float prevEva);

            _attackUI.Update(RootNode, "攻击", chara.Attack.Total, prevAtk);
            _defenseUI.Update(RootNode, "护御", chara.Defense.Total, prevDef);
            _hitRateUI.Update(RootNode, "命中", chara.HitRate.Total, prevHit);
            _evasionUI.Update(RootNode, "闪避", chara.Evasion.Total, prevEva);
        }

        private static void CalculatePreviewStats(CharacterAttributes chara, Equipment previewEquip,
            out float atk, out float def, out float hit, out float eva)
        {
            atk = chara.Attack.Total;
            def = chara.Defense.Total;
            hit = chara.HitRate.Total;
            eva = chara.Evasion.Total;

            if (previewEquip == null) return;

            ItemID oldEquipId = previewEquip.SlotType switch
            {
                EquipSlot.Weapon => chara.Weapon,
                EquipSlot.Armor => chara.Armor,
                EquipSlot.Accessory => chara.Accessory,
                _ => ItemID.Null
            };

            var oldEquip = ItemSystem.Instance.GetEquip(oldEquipId);

            atk = Math.Max(0, atk - (oldEquip?.Attack ?? 0) + previewEquip.Attack);
            def = Math.Max(0, def - (oldEquip?.Defense ?? 0) + previewEquip.Defense);
            hit = Math.Max(0, hit - (oldEquip?.HitRate ?? 0) + previewEquip.HitRate);
            eva = Math.Max(0, eva - (oldEquip?.Evasion ?? 0) + previewEquip.Evasion);
        }
    }
}