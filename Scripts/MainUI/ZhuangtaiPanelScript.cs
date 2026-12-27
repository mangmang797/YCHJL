using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.Event;

namespace ExampleYCHJL.Scripts.Zhuangtai
{
    [AutoSerialize]
    public partial class ZhuangtaiPanelScript : YScript
        , IEventHandler<SwitchAnimationEvent>
    {
        [NeedSerialize]
        [EP]
        public CharaCode Chara { get; set; }

        private StateCardView _stateCardView;
        private EquipCardView _equipCardView;

        private UIPanelSlideTransition _stateTransition;
        private UIPanelSlideTransition _equipTransition;

        public ZhuangtaiPanelScript(NewObjectContext noc) : base(noc)
        {
            UpdateOnInactive = true;
        }

        protected override void Init()
        {
            // 获取对应的子节点
            var stateNode = Node.GetChild("属性");
            var equipNode = Node.GetChild("装备");

            // 初始化纯展现层
            if (stateNode != null)
            {
                _stateCardView = new StateCardView(stateNode);
                _stateTransition = new UIPanelSlideTransition(stateNode, (int)MainMenuOption.Zhuangtai, 50f);
                _stateTransition.Init();
            }

            if (equipNode != null)
            {
                _equipCardView = new EquipCardView(equipNode);
                _equipTransition = new UIPanelSlideTransition(equipNode, (int)MainMenuOption.Zhuangtai, 50f, SlideMode.FromRight);
                _equipTransition.Init();
            }
        }

        void IEventHandler<SwitchAnimationEvent>.Handle(SwitchAnimationEvent e)
        {
            if (e.scene_id != Node.SceneID) return;
            if (e.option != MainMenuOption.Zhuangtai) return;

            if (e.mode == 0) // 进场
            {
                _stateTransition?.PlayEntrance();
                _equipTransition?.PlayEntrance();
            }
            else if (e.mode == 1) // 退场
            {
                _stateTransition?.PlayExit();
                _equipTransition?.PlayExit();
            }
        }

        public override void OnUpdate()
        {


            // 无论 Active 与否，驱动进出场动画插值
            _stateTransition?.Update();
            _equipTransition?.Update();

            if (!Active) return;

            Chara = GameCore.Instance.ui_opeartion_chara;

            var chara = GameCore.Instance.GetCharacter(Chara);
            if (chara == null) return;

            // 驱动展现层渲染更新
            _stateCardView?.Update(chara);
            _equipCardView?.Update(chara);
        }
    }
}