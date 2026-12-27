using System;
using System.Numerics;
using ExampleYCHJL.Battle;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    /// <summary>
    /// 绝学面板 - 子菜单分类纯展现层（绝技 / 咒法）
    /// </summary>
    public class JuexueSubMenuView
    {
        public Node RootNode { get; }

        private readonly UIText _juejiLabel;
        private readonly UIText _zhoufaLabel;
        private readonly UIButton _juejiTabBtn;
        private readonly UIButton _zhoufaTabBtn;

        public BattleActionType CurrentCategory { get; private set; } = BattleActionType.Spell;

        public Vector4 NormalColor { get; set; } = new(0.803f, 0.643f, 0.384f, 1f);
        public Vector4 HighlightColor { get; set; } = new(1f, 0.96f, 0.40f, 1f);

        /// <summary>
        /// 当分类切换时触发
        /// </summary>
        public event Action<BattleActionType> OnCategoryChanged;

        public JuexueSubMenuView(Node subMenuNode)
        {
            RootNode = subMenuNode;
            if (RootNode == null) return;

            var juejiNode = RootNode.GetChild("绝技");
            _juejiLabel = juejiNode?.GetChild("Background")?.GetChild("Label")?.GetComponentInTree<UIText>()
                          ?? juejiNode?.GetComponentInTree<UIText>();
            _juejiTabBtn = juejiNode?.GetComponentInTree<UIButton>()
                          ?? juejiNode?.GetChild("Background")?.GetComponentInTree<UIButton>();

            if (_juejiTabBtn != null)
            {
                _juejiTabBtn.OnClick += () => SwitchCategory(BattleActionType.Skill);
            }

            var zhoufaNode = RootNode.GetChild("咒法");
            _zhoufaLabel = zhoufaNode?.GetChild("Background")?.GetChild("Label")?.GetComponentInTree<UIText>()
                           ?? zhoufaNode?.GetComponentInTree<UIText>();
            _zhoufaTabBtn = zhoufaNode?.GetComponentInTree<UIButton>()
                           ?? zhoufaNode?.GetChild("Background")?.GetComponentInTree<UIButton>();

            if (_zhoufaTabBtn != null)
            {
                _zhoufaTabBtn.OnClick += () => SwitchCategory(BattleActionType.Spell);
            }

            UpdateHighlight();
        }

        public void SwitchCategory(BattleActionType cat)
        {
            if (CurrentCategory == cat) return;

            CurrentCategory = cat;
            UpdateHighlight();
            OnCategoryChanged?.Invoke(CurrentCategory);
        }

        public void UpdateHighlight()
        {
            if (_juejiLabel != null)
            {
                _juejiLabel.Color = (CurrentCategory == BattleActionType.Skill) ? HighlightColor : NormalColor;
            }

            if (_zhoufaLabel != null)
            {
                _zhoufaLabel.Color = (CurrentCategory == BattleActionType.Spell) ? HighlightColor : NormalColor;
            }
        }
    }
}