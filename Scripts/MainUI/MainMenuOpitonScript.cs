using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;
using System.Numerics;

namespace ExampleYCHJL
{
    [AutoSerialize]
    public partial class MainMenuOpitonScript : YScript
    {

        public MainMenuOpitonScript(NewObjectContext noc) : base(noc)
        {

        }

        [ColorEP]
        [NeedSerialize]
        public Vector4 NormalColor { get; set; } = Colors.White;

        [ColorEP]
        [NeedSerialize]
        public Vector4 PressedColor { get; set; } = Colors.White;

        [EP]
        [NeedSerialize]
        public MainMenuOption Option { get; set; }

        UIText label;


        protected override void Init()
        {
            Node.GetComponentInTree<UIButton>()?.OnClick += MainMenuOpitonScript_OnClick;
        }

        private void MainMenuOpitonScript_OnClick()
        {
            Publish(new SwitchOptionMenuEvent { option = Option, scene_id = Node.SceneID });
        }

        public override void OnUpdate()
        {
            label ??= Node.GetComponentInTree<UIText>();

            if (label != null)
            {
                label.Color = GameCore.Instance.curr_option == Option ? PressedColor : NormalColor;
            }
        }
    }

}
