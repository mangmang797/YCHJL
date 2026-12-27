using ExampleYCHJL.Battle;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    /// <summary>
    /// 战斗诸态 - 左侧视图纯展现层（头像、等级、气血历练、五魂三化抗性）
    /// </summary>
    public class BattleZhoutaiLeftStatsView
    {
        public Node RootNode { get; }

        private readonly UIImage _portrait;
        private readonly UIText _nameText;
        private readonly UIText _levelText;

        private readonly UIText _hpText;
        private readonly UIText _maxHpText;
        private readonly UIText _mpText;
        private readonly UIText _maxMpText;
        private readonly UIText _expText;

        // 五魂抗性
        private readonly UIText _fireText;
        private readonly UIText _iceText;
        private readonly UIText _thunderText;
        private readonly UIText _lightText;
        private readonly UIText _darkText;

        // 三化抗性
        private readonly UIText _morphText;  // 化
        private readonly UIText _soulText;   // 析
        private readonly UIText _waifaText;  // 法

        public BattleZhoutaiLeftStatsView(Node leftNode)
        {
            RootNode = leftNode;
            if (leftNode == null) return;

            _portrait = leftNode.GetChild("头像")?.GetComponentInTree<UIImage>();
            _nameText = leftNode.GetChild("名字")?.GetComponentInTree<UIText>();
            _levelText = leftNode.GetChild("位阶")?.GetComponentInTree<UIText>();

            _hpText = leftNode.GetChild("HP")?.GetComponentInTree<UIText>();
            _maxHpText = leftNode.GetChild("MaxHP")?.GetComponentInTree<UIText>();
            _mpText = leftNode.GetChild("MP")?.GetComponentInTree<UIText>();
            _maxMpText = leftNode.GetChild("MaxMP")?.GetComponentInTree<UIText>();
            _expText = leftNode.GetChild("历练")?.GetComponentInTree<UIText>();

            _fireText = leftNode.GetChild("火")?.GetComponentInTree<UIText>();
            _iceText = leftNode.GetChild("冰")?.GetComponentInTree<UIText>();
            _thunderText = leftNode.GetChild("雷")?.GetComponentInTree<UIText>();
            _lightText = leftNode.GetChild("光")?.GetComponentInTree<UIText>();
            _darkText = leftNode.GetChild("暗")?.GetComponentInTree<UIText>();

            _morphText = leftNode.GetChild("化")?.GetComponentInTree<UIText>();
            _soulText = leftNode.GetChild("析")?.GetComponentInTree<UIText>();
            _waifaText = leftNode.GetChild("法")?.GetComponentInTree<UIText>();
        }

        public void Update(CharaCode code, CharacterAttributes attr)
        {
            if (attr == null || RootNode == null) return;

            // 1. 头像贴图
            if (_portrait != null)
            {
                string path = GetPortraitPath(code);
                if (!string.IsNullOrEmpty(path))
                {
                    _portrait.Image = ResourceManager.Instance.Load<Texture2D>(path);
                }
            }

            // 2. 名字与基础属性
            if (_nameText != null) _nameText.Text = GetCharaDisplayName(code);
            if (_levelText != null) _levelText.Text = EM.ToCn(attr.Level);

            if (_hpText != null) _hpText.Text = EM.ToCn((int)attr.HP.Current);
            if (_maxHpText != null) _maxHpText.Text = EM.ToCn((int)attr.HP.Max);
            if (_mpText != null) _mpText.Text = EM.ToCn((int)attr.MP.Current);
            if (_maxMpText != null) _maxMpText.Text = EM.ToCn((int)attr.MP.Max);
            if (_expText != null) _expText.Text = EM.ToCn((int)attr.Exp.Current);

            // 3. 五魂抗性
            if (_fireText != null) _fireText.Text = EM.ToCn((int)attr.Fenghuo.Total);
            if (_iceText != null) _iceText.Text = EM.ToCn((int)attr.Binglin.Total);
            if (_thunderText != null) _thunderText.Text = EM.ToCn((int)attr.Leiying.Total);
            if (_lightText != null) _lightText.Text = EM.ToCn((int)attr.Yeguang.Total);
            if (_darkText != null) _darkText.Text = EM.ToCn((int)attr.Moli.Total);

            // 4. 三化抗性
            if (_morphText != null) _morphText.Text = EM.ToCn((int)attr.Huaxiang.Total);
            if (_soulText != null) _soulText.Text = EM.ToCn((int)attr.Xihun.Total);
            if (_waifaText != null) _waifaText.Text = EM.ToCn((int)attr.Waifa.Total);
        }

        private static string GetPortraitPath(CharaCode code)
        {
            return code switch
            {
                CharaCode.Xiahouyi => @"res://Resources/BattleUI/ItfDir_2-1.res",
                CharaCode.Bingli => @"res://Resources/BattleUI/ItfDir_2-2.res",
                CharaCode.Fenglingsheng => @"res://Resources/BattleUI/ItfDir_2-3.res",
                CharaCode.Murongxuanji => @"res://Resources/BattleUI/ItfDir_2-4.res",
                CharaCode.Gulunde => @"res://Resources/BattleUI/ItfDir_2-5.res",
                CharaCode.Geyunyi => @"res://Resources/BattleUI/ItfDir_2-6.res",
                CharaCode.Huoyong => @"res://Resources/BattleUI/ItfDir_2-7.res",
                _ => string.Empty
            };
        }

        private static string GetCharaDisplayName(CharaCode code)
        {
            return code switch
            {
                CharaCode.Xiahouyi => "夏侯仪",
                CharaCode.Bingli => "冰璃",
                CharaCode.Fenglingsheng => "封铃笙",
                CharaCode.Murongxuanji => "慕容璇玑",
                CharaCode.Gulunde => "古伦德",
                CharaCode.Geyunyi => "葛云衣",
                CharaCode.Huoyong => "霍雍",
                _ => code.ToString()
            };
        }
    }
}