using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;

namespace ExampleYCHJL
{
    [AutoSerialize]
    public partial class CloseMainMenuScript : YScript
    {
        public CloseMainMenuScript(NewObjectContext noc) : base(noc)
        {

        }

        protected override void Init()
        {
            base.Init();

            Node.GetComponentInTree<UIButton>()?.OnClick += CloseMainMenuScript_OnClick;
        }

        private void CloseMainMenuScript_OnClick()
        {
            Publish(new CloseMainMenuEvent { scene_id=Node.SceneID });
        }

        public override void OnUpdate()
        {

        }
    }

}
