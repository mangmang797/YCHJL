using System;
using System.Collections.Generic;
using ExampleYCHJL.Systems;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    /// <summary>
    /// 法宝面板 - 菜单分类纯展现层（用器、兵刃、杂类、暂置）
    /// </summary>
    public class BattleFabaoMenuView
    {
        public Node RootNode { get; }

        public static readonly (string name, FabaoCategory cat)[] Categories = new[]
        {
            ("用器", FabaoCategory.Yongqi),
            ("兵刃", FabaoCategory.Bingren),
            ("杂类", FabaoCategory.Zalei),
            ("暂置", FabaoCategory.Zanzhi)
        };

        private readonly Dictionary<FabaoCategory, Node> _categoryBgNodes = new();
        private readonly Dictionary<FabaoCategory, Node> _categoryBtnNodes = new();

        public FabaoCategory CurrentCategory { get; private set; } = FabaoCategory.Yongqi;
        public int CurrentCategoryIndex { get; private set; } = 0;

        /// <summary>
        /// 当分类变更时触发，参数为新分类
        /// </summary>
        public event Action<FabaoCategory> OnCategoryChanged;

        /// <summary>
        /// 是否允许点击切换（例如弹窗打开时禁用）
        /// </summary>
        public Func<bool> CanSwitchCategory { get; set; }

        public BattleFabaoMenuView(Node menuNode)
        {
            RootNode = menuNode;
            if (RootNode == null) return;

            var btnRoot = RootNode.GetChild("按钮");
            var bgRoot = RootNode.GetChild("背景");

            _categoryBtnNodes.Clear();
            _categoryBgNodes.Clear();

            for (int i = 0; i < Categories.Length; i++)
            {
                var (catName, cat) = Categories[i];
                int catIdx = i;

                var btnNode = btnRoot?.GetChild(catName);
                if (btnNode != null)
                {
                    _categoryBtnNodes[cat] = btnNode;
                    btnNode.ActiveSelf = true;

                    var btn = btnNode.GetComponentInTree<UIButton>();
                    if (btn != null)
                    {
                        btn.OnClick += () =>
                        {
                            if (CanSwitchCategory != null && !CanSwitchCategory()) return;
                            SelectCategoryIndex(catIdx);
                        };
                    }
                }

                var bgNode = bgRoot?.GetChild(catName);
                if (bgNode != null)
                {
                    _categoryBgNodes[cat] = bgNode;
                }
            }

            UpdateCategoryVisuals();
        }

        public void Reset()
        {
            SelectCategoryIndex(0);
        }

        public void SelectCategoryIndex(int index)
        {
            if (index < 0 || index >= Categories.Length) return;

            CurrentCategoryIndex = index;
            CurrentCategory = Categories[CurrentCategoryIndex].cat;

            UpdateCategoryVisuals();
            OnCategoryChanged?.Invoke(CurrentCategory);
        }

        public void SelectPreviousCategory()
        {
            int next = CurrentCategoryIndex - 1;
            if (next < 0) next = Categories.Length - 1;
            SelectCategoryIndex(next);
        }

        public void SelectNextCategory()
        {
            int next = (CurrentCategoryIndex + 1) % Categories.Length;
            SelectCategoryIndex(next);
        }

        private void UpdateCategoryVisuals()
        {
            foreach (var kv in _categoryBgNodes)
            {
                if (kv.Value != null)
                {
                    kv.Value.ActiveSelf = (kv.Key == CurrentCategory);
                }
            }
        }
    }
}