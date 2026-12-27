using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    /// <summary>
    /// 抗性卡片纯展现层（五内面板与及身面板共用）
    /// </summary>
    public class ResistanceCardView
    {
        public Node RootNode { get; }

        private struct ResistanceItemUI
        {
            private UIText _curr;
            private UIText _total;
            private UIImage _innerBar;
            private bool _inited;

            public void Update(Node root, string primaryName, CoreStat stat, string aliasName = null)
            {
                if (!_inited)
                {
                    var itemNode = root.GetChild(primaryName);
                    if (itemNode == null && !string.IsNullOrEmpty(aliasName))
                    {
                        itemNode = root.GetChild(aliasName);
                    }

                    if (itemNode != null)
                    {
                        _curr = itemNode.GetChild("Curr")?.GetComponentInTree<UIText>();
                        _total = itemNode.GetChild("Total")?.GetComponentInTree<UIText>();
                        _innerBar = itemNode.GetChild("PB")?.GetChild("Inner")?.GetComponentInTree<UIImage>()
                                    ?? itemNode.GetChild("PB")?.GetComponentInTree<UIImage>();
                        _inited = true;
                    }
                }

                if (_curr != null) _curr.Text = EM.ToCn((int)stat.Total);
                if (_total != null) _total.Text = $"{EM.ToCn((int)stat.BaseValue)}";
            }
        }

        private ResistanceItemUI _fenghuoUI;
        private ResistanceItemUI _binglinUI;
        private ResistanceItemUI _leiyingUI;
        private ResistanceItemUI _yeguangUI;
        private ResistanceItemUI _moliUI;
        private ResistanceItemUI _huaxiangUI;
        private ResistanceItemUI _xihunUI;
        private ResistanceItemUI _waifaUI;

        public ResistanceCardView(Node resistanceNode)
        {
            RootNode = resistanceNode;
        }

        public void Update(CharacterAttributes chara)
        {
            if (chara == null || RootNode == null) return;

            _fenghuoUI.Update(RootNode, "焚火", chara.Fenghuo);
            _binglinUI.Update(RootNode, "冰凌", chara.Binglin, aliasName: "冰凛");
            _leiyingUI.Update(RootNode, "雷荧", chara.Leiying);
            _yeguangUI.Update(RootNode, "晔光", chara.Yeguang);
            _moliUI.Update(RootNode, "魔历", chara.Moli, aliasName: "魔厉");

            _huaxiangUI.Update(RootNode, "化象", chara.Huaxiang, aliasName: "化相");
            _xihunUI.Update(RootNode, "析魂", chara.Xihun);
            _waifaUI.Update(RootNode, "外法", chara.Waifa);
        }
    }
}