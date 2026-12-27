using System;
using System.Collections.Generic;
using ExampleYCHJL.Battle;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    /// <summary>
    /// 绝学面板 - 技能列表纯展现层（主菜单与战斗共用）
    /// </summary>
    public class JuexueListView
    {
        public Node RootNode { get; }

        private const string Url_SkillUIItem = @"res://Resources/UI/SkillUIItem.res";

        private Node _contentNode;
        private Prefab _preSkillUI;

        private readonly List<BattleAction> _currentSkillList = new();
        private readonly List<SkillUIHolder> _holders = new();

        public int SelectedIndex { get; private set; } = -1;
        public int Count => _currentSkillList.Count;

        /// <summary>
        /// 选中项变更时触发（用于刷新描述）
        /// </summary>
        public event Action<BattleAction> OnSelectionChanged;

        /// <summary>
        /// 重复点击已选中的技能项时触发（用于打开确认框）
        /// </summary>
        public event Action<BattleAction> OnItemSubmitted;

        /// <summary>
        /// 是否允许点击交互
        /// </summary>
        public Func<bool> CanInteract { get; set; }

        public JuexueListView(Node listNode)
        {
            RootNode = listNode;
            if (RootNode == null) return;

            var scrollView = RootNode.GetChild("ScrollView");
            _contentNode = scrollView?.GetChild("Mask")?.GetChild("Content") ?? RootNode.GetChild("Content");
        }

        public void Refresh(CharaCode charaCode, BattleActionType category)
        {
            if (_contentNode == null) return;

            FilterCharacterSkills(charaCode, category);

            int count = _currentSkillList.Count;
            _preSkillUI ??= ResourceManager.Instance.Load<Prefab>(Url_SkillUIItem);

            for (int i = 0; i < count; i++)
            {
                if (i >= _holders.Count)
                {
                    Node newNode = _preSkillUI != null ? _contentNode.NewChildNode(_preSkillUI) : null;
                    if (newNode != null)
                    {
                        var holder = new SkillUIHolder(newNode);
                        holder.OnClicked += (idx) => OnHolderClicked(idx);
                        _holders.Add(holder);
                    }
                }

                if (i < _holders.Count)
                {
                    _holders[i].Update(_currentSkillList[i], i, i == SelectedIndex);
                }
            }

            for (int j = count; j < _holders.Count; j++)
            {
                _holders[j].CurrentIndex = -1;
                _holders[j].Node.ActiveSelf = false;
            }

            if (count == 0)
            {
                SelectedIndex = -1;
                OnSelectionChanged?.Invoke(null);
            }
            else
            {
                if (SelectedIndex < 0 || SelectedIndex >= count) SelectedIndex = 0;
                SelectSkill(SelectedIndex, forceNotify: true);
            }
        }

        private void FilterCharacterSkills(CharaCode charaCode, BattleActionType category)
        {
            _currentSkillList.Clear();

            var chara = GameCore.Instance.GetCharacter(charaCode);
            if (chara == null || chara.Skills == null) return;

            foreach (var code in chara.Skills)
            {
                if (string.IsNullOrEmpty(code)) continue;
                var action = SkillDatabase.Get(code);
                if (action == null || action.Type != category) continue;

                _currentSkillList.Add(action);
            }
        }

        private void OnHolderClicked(int index)
        {
            if (CanInteract != null && !CanInteract()) return;

            if (SelectedIndex == index)
            {
                OnItemSubmitted?.Invoke(GetSelectedSkill());
            }
            else
            {
                SelectSkill(index);
            }
        }

        public void SelectSkill(int index, bool forceNotify = false)
        {
            if (index < 0 || index >= _currentSkillList.Count) return;

            if (index == SelectedIndex && !forceNotify) return;

            if (SelectedIndex >= 0 && SelectedIndex < _holders.Count)
            {
                _holders[SelectedIndex].SetHighlighted(false);
            }

            SelectedIndex = index;

            if (SelectedIndex >= 0 && SelectedIndex < _holders.Count)
            {
                _holders[SelectedIndex].SetHighlighted(true);
            }

            OnSelectionChanged?.Invoke(_currentSkillList[SelectedIndex]);
        }

        public void SelectPrevious()
        {
            if (_currentSkillList.Count == 0) return;
            int next = SelectedIndex - 1;
            if (next < 0) next = _currentSkillList.Count - 1;
            SelectSkill(next);
        }

        public void SelectNext()
        {
            if (_currentSkillList.Count == 0) return;
            int next = (SelectedIndex + 1) % _currentSkillList.Count;
            SelectSkill(next);
        }

        public BattleAction GetSelectedSkill()
        {
            if (SelectedIndex >= 0 && SelectedIndex < _currentSkillList.Count)
            {
                return _currentSkillList[SelectedIndex];
            }
            return null;
        }

        #region 内部条目包装体

        private class SkillUIHolder
        {
            public Node Node { get; }
            public UIButton Btn { get; }
            public Node HintNode { get; }
            public UIText NameText { get; }
            public UIText CostText { get; }
            public Node MpIcon { get; }
            public Node HpIcon { get; }

            public int CurrentIndex { get; set; } = -1;
            public event Action<int> OnClicked;

            public SkillUIHolder(Node node)
            {
                Node = node;
                HintNode = node.GetChild("Hint");
                NameText = node.GetChild("Name")?.GetComponentInTree<UIText>();
                CostText = node.GetChild("Quantity")?.GetComponentInTree<UIText>();

                var iconNode = node.GetChild("Icon");
                MpIcon = iconNode?.GetChild("MPIcon");
                HpIcon = iconNode?.GetChild("HPIcon");

                Btn = node.GetComponentInTree<UIButton>();
                if (Btn != null)
                {
                    Btn.OnClick += () =>
                    {
                        if (CurrentIndex >= 0)
                        {
                            OnClicked?.Invoke(CurrentIndex);
                        }
                    };
                }
            }

            public void Update(BattleAction action, int index, bool isSelected)
            {
                CurrentIndex = index;
                Node.ActiveSelf = true;

                if (NameText != null) NameText.Text = action.Name;
                if (CostText != null) CostText.Text = EM.ToCn(action.Cost);

                if (MpIcon != null) MpIcon.ActiveSelf = action.CostType == CostType.MP;
                if (HpIcon != null) HpIcon.ActiveSelf = action.CostType == CostType.HP;

                SetHighlighted(isSelected);
            }

            public void SetHighlighted(bool highlighted)
            {
                if (HintNode != null && HintNode.ActiveSelf != highlighted)
                {
                    HintNode.ActiveSelf = highlighted;
                }
            }
        }

        #endregion
    }
}