using System.Numerics;
using ExampleYCHJL.Battle;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.Event;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    [AutoSerialize]
    public partial class JuexuePanelScript : YScript
        , IEventHandler<SwitchAnimationEvent>
    {
        public JuexuePanelScript(NewObjectContext noc) : base(noc)
        {
            UpdateOnInactive = true;
        }

        public MainMenuOption TargetOption => MainMenuOption.Juexue;

        #region 1. 左右分块独立转场动效

        private UIPanelSlideTransition _transSubMenu;
        private UIPanelSlideTransition _transList;
        private UIPanelSlideTransition _transDesc;

        #endregion

        #region 2. 纯展现视图类

        private JuexueSubMenuView _subMenuView;
        private JuexueListView _listView;

        #endregion

        #region 3. 描述文本控件

        private UIText _descLabel;

        #endregion

        [EP]
        public CharaCode Chara { get; set; } = CharaCode.Xiahouyi;

        [EP]
        public BattleActionType CurrentCategory
        {
            get => _subMenuView?.CurrentCategory ?? BattleActionType.Spell;
            set => _subMenuView?.SwitchCategory(value);
        }

        [NeedSerialize]
        [ColorEP]
        public Vector4 SubMenuNormalColor
        {
            get => _subMenuView?.NormalColor ?? new Vector4(0.803f, 0.643f, 0.384f, 1f);
            set
            {
                if (_subMenuView != null)
                {
                    _subMenuView.NormalColor = value;
                    _subMenuView.UpdateHighlight();
                }
            }
        }

        [NeedSerialize]
        [ColorEP]
        public Vector4 SubMenuHighlightColor
        {
            get => _subMenuView?.HighlightColor ?? new Vector4(1f, 0.96f, 0.40f, 1f);
            set
            {
                if (_subMenuView != null)
                {
                    _subMenuView.HighlightColor = value;
                    _subMenuView.UpdateHighlight();
                }
            }
        }

        private bool _isDirty = true;
        private CharaCode _lastChara = CharaCode.None;

        protected override void Init()
        {
            InitTransitions();

            // 1. 初始化子菜单 View
            var subMenuNode = Node.GetChild("子菜单");
            if (subMenuNode != null)
            {
                _subMenuView = new JuexueSubMenuView(subMenuNode)
                {
                    NormalColor = SubMenuNormalColor,
                    HighlightColor = SubMenuHighlightColor
                };
                _subMenuView.OnCategoryChanged += (cat) =>
                {
                    MarkDirty();
                };
            }

            // 2. 初始化列表 View
            var listNode = Node.GetChild("列表");
            if (listNode != null)
            {
                _listView = new JuexueListView(listNode);
                _listView.OnSelectionChanged += UpdateDesc;
            }

            // 3. 初始化简单的描述节点
            _descLabel = Node.GetChild("描述")?.GetChild("Label")?.GetComponentInTree<UIText>()
                         ?? Node.GetChild("描述")?.GetComponentInTree<UIText>();

            _isDirty = true;
        }

        private void InitTransitions()
        {
            var subMenuNode = Node.GetChild("子菜单");
            if (subMenuNode != null)
            {
                _transSubMenu = new UIPanelSlideTransition(subMenuNode, (int)TargetOption, 50, SlideMode.FromRight);
                _transSubMenu.Init();
            }

            var listNode = Node.GetChild("列表");
            if (listNode != null)
            {
                _transList = new UIPanelSlideTransition(listNode, (int)TargetOption, 50, SlideMode.FromRight);
                _transList.Init();
            }

            var descNode = Node.GetChild("描述");
            if (descNode != null)
            {
                _transDesc = new UIPanelSlideTransition(descNode, (int)TargetOption, 50, SlideMode.FromLeft);
                _transDesc.Init();
            }
        }

        void IEventHandler<SwitchAnimationEvent>.Handle(SwitchAnimationEvent e)
        {
            if (e.scene_id != Node.SceneID) return;
            if (e.option != TargetOption) return;

            if (e.mode == 0) // 进场
            {
                MarkDirty();

                _transSubMenu?.PlayEntrance();
                _transList?.PlayEntrance();
                _transDesc?.PlayEntrance();
            }
            else if (e.mode == 1) // 退场
            {
                _transSubMenu?.PlayExit();
                _transList?.PlayExit();
                _transDesc?.PlayExit();
            }
        }

        public override void OnUpdate()
        {
            _transSubMenu?.Update();
            _transList?.Update();
            _transDesc?.Update();

            if (!Active) return;

            Chara = GameCore.Instance.ui_opeartion_chara;
            if (Chara != _lastChara)
            {
                _lastChara = Chara;
                MarkDirty();
            }

            if (_isDirty)
            {
                _isDirty = false;
                _subMenuView?.UpdateHighlight();
                _listView?.Refresh(Chara, CurrentCategory);
            }
        }

        private void UpdateDesc(BattleAction action)
        {
            if (_descLabel != null)
            {
                _descLabel.Text = action != null ? action.Description : string.Empty;
            }
        }

        public void MarkDirty() => _isDirty = true;

        #region 编辑器测试

        private bool _testIni;

        [FunCallEP]
        internal string Test
        {
            get => "Test";
            set
            {
                if (!_testIni)
                {
                    Init();
                    _testIni = true;
                }
                MarkDirty();
                _listView?.Refresh(Chara, CurrentCategory);
            }
        }

        #endregion
    }
}

