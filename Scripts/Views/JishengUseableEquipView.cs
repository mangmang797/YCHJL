using System;
using System.Collections.Generic;
using ExampleYCHJL.Systems;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    public class JishengEquipDto
    {
        public Equipment Equipment;
        public int Quantity;
    }

    /// <summary>
    /// 及身面板 - 可穿戴装备库存纯展现层
    /// </summary>
    public class JishengUseableEquipView
    {
        public Node RootNode { get; }
        public const string Group = "UseableEquip";

        private const string Url_ItemUI = @"res://Resources/UI/ItemUI.res";
        private Node _content;
        private Prefab _preItemUI;

        private readonly Dictionary<ItemID, JishengEquipDto> _equipsMap = new();
        private readonly List<JishengEquipDto> _displayList = new();
        private readonly List<ItemScript> _itemsUI = new();

        public int SelectedIndex { get; private set; } = -1;
        public int Count => _displayList.Count;

        /// <summary>
        /// 选中装备变化时回调（用于触发诸能属性对比预览）
        /// </summary>
        public event Action<Equipment> OnSelectionChanged;

        /// <summary>
        /// 重复点击或确认装备时回调（用于直接执行穿戴逻辑）
        /// </summary>
        public event Action<Equipment> OnEquipSubmitted;

        public JishengUseableEquipView(Node inventoryNode)
        {
            RootNode = inventoryNode;
            if (RootNode == null) return;

            var scrollView = RootNode.GetChild("ScrollView");
            _content = scrollView?.GetChild("Mask")?.GetChild("Content") ?? RootNode.GetChild("Content");
        }

        public void Refresh(CharaCode charaCode, EquipSlot slot)
        {
            _content ??= RootNode?.GetChild("ScrollView")?.GetChild("Mask")?.GetChild("Content")
                         ?? RootNode?.GetChild("Content");

            _preItemUI ??= ResourceManager.Instance.Load<Prefab>(Url_ItemUI);
            if (_content == null || _preItemUI == null) return;

            var chara = GameCore.Instance.GetCharacter(charaCode);
            int charaLevel = chara?.Level ?? 1;

            _equipsMap.Clear();
            _displayList.Clear();

            // 1. 按角色专属限定与槽位过滤背包
            foreach (var itemId in GameCore.Instance.Bag)
            {
                var equip = ItemSystem.Instance.GetEquip(itemId);
                if (equip == null) continue;
                if (!equip.UsableMask.HasFlag(charaCode)) continue;
                if (equip.SlotType != slot) continue;

                if (_equipsMap.TryGetValue(equip.Id, out var dto))
                {
                    dto.Quantity++;
                }
                else
                {
                    var newDto = new JishengEquipDto { Equipment = equip, Quantity = 1 };
                    _equipsMap[equip.Id] = newDto;
                    _displayList.Add(newDto);
                }
            }

            // 2. 池化复用 ItemScript
            int i = 0;
            foreach (var dto in _displayList)
            {
                if (i >= _itemsUI.Count)
                {
                    var newNode = _content.NewChildNode(_preItemUI);
                    var itemScript = newNode.GetComponentInTree<ItemScript>();
                    _itemsUI.Add(itemScript);

                    var btn = newNode.GetComponentInTree<UIButton>();
                    if (btn != null)
                    {
                        btn.OnClick += () => OnItemClicked(itemScript);
                    }
                }

                var uiItem = _itemsUI[i];
                uiItem.Quantity = dto.Quantity;
                uiItem.Item = dto.Equipment.Id.Value;
                uiItem.Index = i;
                uiItem.Group = Group;
                // 校验等级需求，决定是否灰显
                uiItem.Useable = dto.Equipment.CanEquip(charaCode, (byte)charaLevel);
                uiItem.Node.ActiveSelf = true;

                i++;
            }

            for (int j = i; j < _itemsUI.Count; j++)
            {
                _itemsUI[j].Node.ActiveSelf = false;
            }

            // 3. 默认选中项处理
            if (_displayList.Count == 0)
            {
                SelectedIndex = -1;
                ItemScript.SetSelectedIndex(Group, -1);
                OnSelectionChanged?.Invoke(null);
            }
            else
            {
                SetSelectedIndex(0);
            }
        }

        private void OnItemClicked(ItemScript clicked)
        {
            if (!clicked.Node.ActiveSelf) return;

            int cur = ItemScript.GetSelectedIndex(Group);
            if (cur == clicked.Index)
            {
                OnEquipSubmitted?.Invoke(GetSelectedEquip());
            }
            else
            {
                SetSelectedIndex(clicked.Index);
            }
        }

        public void CheckSelectionSync()
        {
            int cur = ItemScript.GetSelectedIndex(Group);
            if (cur != SelectedIndex)
            {
                SetSelectedIndex(cur);
            }
        }

        public void SetSelectedIndex(int index)
        {
            if (_displayList.Count == 0)
            {
                SelectedIndex = -1;
                ItemScript.SetSelectedIndex(Group, -1);
                OnSelectionChanged?.Invoke(null);
                return;
            }

            index = Math.Clamp(index, 0, _displayList.Count - 1);
            SelectedIndex = index;
            ItemScript.SetSelectedIndex(Group, index);
            OnSelectionChanged?.Invoke(GetSelectedEquip());
        }

        public void SelectPrevious()
        {
            if (_displayList.Count == 0) return;
            int prev = SelectedIndex - 1;
            if (prev < 0) prev = _displayList.Count - 1;
            SetSelectedIndex(prev);
        }

        public void SelectNext()
        {
            if (_displayList.Count == 0) return;
            int next = (SelectedIndex + 1) % _displayList.Count;
            SetSelectedIndex(next);
        }

        public Equipment GetSelectedEquip()
        {
            if (SelectedIndex >= 0 && SelectedIndex < _displayList.Count)
            {
                return _displayList[SelectedIndex].Equipment;
            }
            return null;
        }
    }
}