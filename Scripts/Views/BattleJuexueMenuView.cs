using System;
using System.Collections.Generic;
using ExampleYCHJL.Battle;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    /// <summary>
    /// 战斗绝学面板 - 菜单分类纯展现层（咒法 / 绝技，按钮与背景双层控制）
    /// </summary>
    public class BattleJuexueMenuView
    {
        public Node RootNode { get; }

        public static readonly (string name, BattleActionType type)[] SkillCategories = new[]
        {
            ("咒法", BattleActionType.Spell),
            ("绝技", BattleActionType.Skill)
        };

        private readonly Dictionary<BattleActionType, Node> _categoryBgNodes = new();
        private readonly Dictionary<BattleActionType, Node> _categoryBtnNodes = new();

        public BattleActionType CurrentCategory { get; private set; } = BattleActionType.Spell;
        public int CurrentCategoryIndex { get; private set; } = 0;

        public event Action<BattleActionType> OnCategoryChanged;
        public Func<bool> CanSwitchCategory { get; set; }

        public BattleJuexueMenuView(Node menuNode)
        {
            RootNode = menuNode;
            if (RootNode == null) return;

            var btnRoot = RootNode.GetChild("按钮");
            var bgRoot = RootNode.GetChild("背景");

            _categoryBtnNodes.Clear();
            _categoryBgNodes.Clear();

            for (int i = 0; i < SkillCategories.Length; i++)
            {
                var (catName, catType) = SkillCategories[i];
                int catIdx = i;

                var btnNode = btnRoot?.GetChild(catName);
                if (btnNode != null)
                {
                    _categoryBtnNodes[catType] = btnNode;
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
                    _categoryBgNodes[catType] = bgNode;
                }
            }

            UpdateVisuals();
        }

        public void Reset()
        {
            SelectCategoryIndex(0);
        }

        public void SelectCategoryIndex(int index)
        {
            if (index < 0 || index >= SkillCategories.Length) return;

            CurrentCategoryIndex = index;
            CurrentCategory = SkillCategories[CurrentCategoryIndex].type;

            UpdateVisuals();
            OnCategoryChanged?.Invoke(CurrentCategory);
        }

        public void SelectPreviousCategory()
        {
            int next = CurrentCategoryIndex - 1;
            if (next < 0) next = SkillCategories.Length - 1;
            SelectCategoryIndex(next);
        }

        public void SelectNextCategory()
        {
            int next = (CurrentCategoryIndex + 1) % SkillCategories.Length;
            SelectCategoryIndex(next);
        }

        private void UpdateVisuals()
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