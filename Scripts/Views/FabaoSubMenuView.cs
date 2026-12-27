using System;
using System.Collections.Generic;
using System.Numerics;
using ExampleYCHJL.Systems;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    /// <summary>
    /// 主菜单法宝面板 - 6项分类子菜单呈现类
    /// </summary>
    public class FabaoSubMenuView
    {
        public Node RootNode { get; }

        public static readonly (string name, FabaoCategory cat)[] Categories = new[]
        {
            ("暂置", FabaoCategory.Zanzhi),
            ("杂类", FabaoCategory.Zalei),
            ("饰物", FabaoCategory.Shiwu),
            ("护甲", FabaoCategory.Hujia),
            ("兵刃", FabaoCategory.Bingren),
            ("用器", FabaoCategory.Yongqi)
        };

        private readonly Dictionary<FabaoCategory, UIText> _tabLabels = new();
        public FabaoCategory CurrentCategory { get; private set; } = FabaoCategory.Zalei;
        public int CurrentIndex { get; private set; } = 1;

        public Vector4 NormalColor { get; set; } = new(0.803f, 0.643f, 0.384f, 1f);
        public Vector4 HighlightColor { get; set; } = new(1f, 0.96f, 0.40f, 1f);

        public event Action<FabaoCategory> OnCategoryChanged;
        public Func<bool> CanSwitchCategory { get; set; }

        public FabaoSubMenuView(Node subMenuNode)
        {
            RootNode = subMenuNode;
            if (RootNode == null) return;

            for (int i = 0; i < Categories.Length; i++)
            {
                var (catName, cat) = Categories[i];
                int catIdx = i;

                var tabNode = RootNode.GetChild(catName);
                if (tabNode == null) continue;

                var label = tabNode.GetChild("Background")?.GetChild("Label")?.GetComponentInTree<UIText>()
                            ?? tabNode.GetComponentInTree<UIText>();
                if (label != null)
                {
                    _tabLabels[cat] = label;
                }

                var btn = tabNode.GetComponentInTree<UIButton>()
                          ?? tabNode.GetChild("Background")?.GetComponentInTree<UIButton>();
                if (btn != null)
                {
                    btn.OnClick += () =>
                    {
                        if (CanSwitchCategory != null && !CanSwitchCategory()) return;
                        SelectCategoryIndex(catIdx);
                    };
                }
            }

            UpdateVisuals();
        }

        public void SelectCategoryIndex(int index)
        {
            if (index < 0 || index >= Categories.Length) return;

            CurrentIndex = index;
            CurrentCategory = Categories[CurrentIndex].cat;

            UpdateVisuals();
            OnCategoryChanged?.Invoke(CurrentCategory);
        }

        public void SelectCategory(FabaoCategory cat)
        {
            for (int i = 0; i < Categories.Length; i++)
            {
                if (Categories[i].cat == cat)
                {
                    SelectCategoryIndex(i);
                    return;
                }
            }
        }

        public void SelectPrevious()
        {
            int next = CurrentIndex - 1;
            if (next < 0) next = Categories.Length - 1;
            SelectCategoryIndex(next);
        }

        public void SelectNext()
        {
            int next = (CurrentIndex + 1) % Categories.Length;
            SelectCategoryIndex(next);
        }

        public void UpdateVisuals()
        {
            foreach (var kv in _tabLabels)
            {
                if (kv.Value != null)
                {
                    kv.Value.Color = (kv.Key == CurrentCategory) ? HighlightColor : NormalColor;
                }
            }
        }
    }
}