using LazyCat.Base;
using LazyCat.Core;

namespace ExampleYCHJL.Scripts.MainUI
{
    [AutoSerialize]
    public partial class AddMainUI : YScript
    {
        public AddMainUI(NewObjectContext noc) : base(noc)
        {

        }

        const string UI_URL = "res://Resources/UI/MainUI.res";

        protected override void Init()
        {
            var ui_node = Node.Scene.GetNode("UI",false);

            if (ui_node == null)
            {
                Node.Scene.NewNode(ResourceManager.Instance.Load<Prefab>(UI_URL));
            }
        }

        public override void OnUpdate()
        {
            
        }
    }
}
