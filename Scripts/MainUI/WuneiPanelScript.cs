using ExampleYCHJL.Systems;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.Event;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    [AutoSerialize]
    public partial class WuneiPanelScript : YScript
        , IEventHandler<SwitchAnimationEvent>
    {
        public MainMenuOption TargetOption => MainMenuOption.Wunei;

        [NeedSerialize]
        [EP]
        public CharaCode Chara { get; set; } = CharaCode.Xiahouyi;

        #region 1. 分块滑动转场动效

        private UIPanelSlideTransition _transConfig;
        private UIPanelSlideTransition _transResistance;

        #endregion

        #region 2. 纯展现视图类

        private WuneiConfigView _configView;
        private ResistanceCardView _resistanceView;

        #endregion

        private CharaCode _lastChara = CharaCode.None;
        private bool _isDirty = true;

        public WuneiPanelScript(NewObjectContext noc) : base(noc)
        {
            UpdateOnInactive = true;
        }

        protected override void Init()
        {
            InitTransitions();

            // 1. 初始化五内配置 View
            var configNode = Node.GetChild("配置");
            if (configNode != null)
            {
                _configView = new WuneiConfigView(configNode);
                _configView.OnSubmitted += SubmitPoints;
            }

            // 2. 初始化抗性 View
            var resistanceNode = Node.GetChild("抗性");
            if (resistanceNode != null)
            {
                _resistanceView = new ResistanceCardView(resistanceNode);
            }

            _isDirty = true;
        }

        private void InitTransitions()
        {
            // 配置居左：从左滑入
            var configNode = Node.GetChild("配置");
            if (configNode != null)
            {
                _transConfig = new UIPanelSlideTransition(configNode, (int)TargetOption, 50f, SlideMode.FromLeft);
                _transConfig.Init();
            }

            // 抗性居右：从右滑入
            var resistanceNode = Node.GetChild("抗性");
            if (resistanceNode != null)
            {
                _transResistance = new UIPanelSlideTransition(resistanceNode, (int)TargetOption, 50f, SlideMode.FromRight);
                _transResistance.Init();
            }
        }

        void IEventHandler<SwitchAnimationEvent>.Handle(SwitchAnimationEvent e)
        {
            if (e.scene_id != Node.SceneID) return;
            if (e.option != TargetOption) return;

            if (e.mode == 0) // 进场
            {
                _isDirty = true;
                _transConfig?.PlayEntrance();
                _transResistance?.PlayEntrance();
            }
            else if (e.mode == 1) // 退场
            {
                _transConfig?.PlayExit();
                _transResistance?.PlayExit();
            }
        }

        public override void OnUpdate()
        {
            _transConfig?.Update();
            _transResistance?.Update();

            if (!Active) return;

            Chara = GameCore.Instance.ui_opeartion_chara;
            if (Chara != _lastChara)
            {
                _lastChara = Chara;
                _isDirty = true;
            }

            if (_isDirty)
            {
                _isDirty = false;
                RefreshAll();
            }

            HandleInput();
        }

        private void RefreshAll()
        {
            var chara = GameCore.Instance.GetCharacter(Chara);
            if (chara == null) return;

            _configView?.Refresh(chara);
            _resistanceView?.Update(chara);
        }

        private void SubmitPoints()
        {
            var chara = GameCore.Instance.GetCharacter(Chara);
            if (chara == null) return;

            _configView?.ApplyToCharacter(chara);
            _resistanceView?.Update(chara);
        }

        private void HandleInput()
        {
            // 回车键/空格快捷提交加点
            if (Input.GetKey(Key.Enter).keydown || Input.GetKey(Key.Space).keydown)
            {
                SubmitPoints();
            }
        }
    }
}