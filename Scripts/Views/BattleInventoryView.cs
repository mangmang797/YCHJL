using System;
using System.Collections.Generic;
using ExampleYCHJL.Systems;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    public class FabaoItemDto
    {
        public ItemID Id;
        public int Quantity;
    }

    /// <summary>
    /// 法宝面板 - 物品库存纯展现层（主菜单与战斗共用）
    /// </summary>
    public class BattleInventoryView
    {
        public Node RootNode { get; }
        public string Group { get; }

        private Node _content;
        private Prefab _preItemUI;
        private const string Url_ItemUI = @"res://Resources/UI/ItemUI.res";

        private readonly Dictionary<ItemID, FabaoItemDto> _itemsMap = new();
        private readonly List<FabaoItemDto> _displayList = new();
        private readonly List<ItemScript> _itemUIList = new();

        private int _lastSelectedIndex = -1;

        // 底部动作按钮（主菜单使用）
        public UIButton DiscardButton { get; }
        public UIButton DistributeButton { get; }

        public event Action<FabaoItemDto> OnSelectionChanged;
        public event Action<FabaoItemDto> OnItemSubmitted;
        public Func<bool> CanInteract { get; set; }

        public BattleInventoryView(Node inventoryNode, string group = "FabaoPanel", bool showBottomActions = true)
        {
            RootNode = inventoryNode;
            Group = group;

            if (RootNode != null)
            {
                var discardNode = RootNode.GetChild("弃置");
                var distributeNode = RootNode.GetChild("分发");

                if (!showBottomActions)
                {
                    if (discardNode != null) discardNode.ActiveSelf = false;
                    if (distributeNode != null) distributeNode.ActiveSelf = false;
                }
                else
                {
                    DiscardButton = discardNode?.GetComponentInTree<UIButton>();
                    DistributeButton = distributeNode?.GetComponentInTree<UIButton>();
                }
            }
        }

        public int DisplayCount => _displayList.Count;

        public void Refresh(FabaoCategory category)
        {
            _content ??= RootNode?.GetChild("ScrollView")?.GetChild("Mask")?.GetChild("Content")
                         ?? RootNode?.GetChild("Content");

            _preItemUI ??= ResourceManager.Instance.Load<Prefab>(Url_ItemUI);

            if (_content == null || _preItemUI == null) return;

            _itemsMap.Clear();
            _displayList.Clear();

            foreach (var itemId in GameCore.Instance.Bag)
            {
                var item = ItemSystem.Instance.GetItem(itemId);
                if (item == null || item.Type != category) continue;

                if (_itemsMap.TryGetValue(itemId, out var dto))
                {
                    dto.Quantity++;
                }
                else
                {
                    var newDto = new FabaoItemDto { Id = itemId, Quantity = 1 };
                    _itemsMap[itemId] = newDto;
                    _displayList.Add(newDto);
                }
            }

            int i = 0;
            foreach (var dto in _displayList)
            {
                if (i >= _itemUIList.Count)
                {
                    var node = _content.NewChildNode(_preItemUI);
                    var itemScript = node.GetComponentInTree<ItemScript>();
                    _itemUIList.Add(itemScript);

                    var btn = node.GetComponentInTree<UIButton>();
                    if (btn != null)
                    {
                        btn.OnClick += () => OnItemClicked(itemScript);
                    }
                }

                var uiItem = _itemUIList[i];
                uiItem.Quantity = dto.Quantity;
                uiItem.Item = dto.Id.Value;
                uiItem.Index = i;
                uiItem.Group = Group;
                uiItem.Useable = true;
                uiItem.Node.ActiveSelf = true;

                i++;
            }

            for (int j = i; j < _itemUIList.Count; j++)
            {
                _itemUIList[j].Node.ActiveSelf = false;
            }

            SetSelectedIndex(0);
        }

        private void OnItemClicked(ItemScript clicked)
        {
            if (CanInteract != null && !CanInteract()) return;
            if (!clicked.Node.ActiveSelf) return;

            int cur = ItemScript.GetSelectedIndex(Group);
            if (cur == clicked.Index)
            {
                OnItemSubmitted?.Invoke(GetSelectedItem());
            }
            else
            {
                SetSelectedIndex(clicked.Index);
            }
        }

        public void CheckSelectionSync()
        {
            int cur = ItemScript.GetSelectedIndex(Group);
            if (cur != _lastSelectedIndex)
            {
                _lastSelectedIndex = cur;
                OnSelectionChanged?.Invoke(GetSelectedItem());
            }
        }

        public void SetSelectedIndex(int index)
        {
            if (_displayList.Count == 0)
            {
                ItemScript.SetSelectedIndex(Group, -1);
                _lastSelectedIndex = -1;
                OnSelectionChanged?.Invoke(null);
                return;
            }

            index = Math.Clamp(index, 0, _displayList.Count - 1);
            ItemScript.SetSelectedIndex(Group, index);
            _lastSelectedIndex = index;
            OnSelectionChanged?.Invoke(GetSelectedItem());
        }

        public void SelectPrevious()
        {
            if (_displayList.Count == 0) return;
            int cur = ItemScript.GetSelectedIndex(Group);
            int prev = cur - 1;
            if (prev < 0) prev = _displayList.Count - 1;
            SetSelectedIndex(prev);
        }

        public void SelectNext()
        {
            if (_displayList.Count == 0) return;
            int cur = ItemScript.GetSelectedIndex(Group);
            int next = (cur + 1) % _displayList.Count;
            SetSelectedIndex(next);
        }

        public FabaoItemDto GetSelectedItem()
        {
            int idx = ItemScript.GetSelectedIndex(Group);
            if (idx >= 0 && idx < _displayList.Count)
            {
                return _displayList[idx];
            }
            return null;
        }
    }
}