using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts.MainUI
{
    [AutoSerialize]
    public partial class TeamStatePanelScript : YScript
    {
        public TeamStatePanelScript(NewObjectContext noc) : base(noc)
        {
            
        }

        readonly static CharaCode[] charas = [CharaCode.Xiahouyi
            , CharaCode.Bingli
            , CharaCode.Fenglingsheng
            , CharaCode.Murongxuanji
            , CharaCode.Gulunde
            , CharaCode.Geyunyi
            , CharaCode.Huoyong ];

        Node[] nodes;

        protected override void Init()
        {
            if (ini) return;

            ini = true;

            nodes = new Node[7];

            nodes[0] = Node.GetChild("夏侯仪");
            nodes[1] = Node.GetChild("冰璃");
            nodes[2] = Node.GetChild("封铃笙");
            nodes[3] = Node.GetChild("慕容璇玑");
            nodes[4] = Node.GetChild("古伦德");
            nodes[5] = Node.GetChild("葛云衣");
            nodes[6] = Node.GetChild("霍雍");

            for (int i = 0; i < nodes.Length; i++)
            {
                var n = nodes[i];

                if (n == null) continue;

                var b = n.GetComponent<UIButton>();

                if (b == null) continue;

                CharaCode c = charas[i];

                b.OnClick += () => B_OnClick(c);
            }
        }

        bool ini = false;

        private void B_OnClick(CharaCode code)
        {
            GameCore.Instance.ui_opeartion_chara = code;
        }

        public override void OnUpdate()
        {
            nodes[0]?.ActiveSelf = GameCore.Instance.GetCharacter(CharaCode.Xiahouyi)?.InTeam==true;
            nodes[1]?.ActiveSelf = GameCore.Instance.GetCharacter(CharaCode.Bingli)?.InTeam == true;
            nodes[2]?.ActiveSelf = GameCore.Instance.GetCharacter(CharaCode.Fenglingsheng)?.InTeam == true;
            nodes[3]?.ActiveSelf = GameCore.Instance.GetCharacter(CharaCode.Murongxuanji)?.InTeam == true;
            nodes[4]?.ActiveSelf = GameCore.Instance.GetCharacter(CharaCode.Gulunde)?.InTeam == true; ;
            nodes[5]?.ActiveSelf = GameCore.Instance.GetCharacter(CharaCode.Geyunyi)?.InTeam == true;
            nodes[6]?.ActiveSelf = GameCore.Instance.GetCharacter(CharaCode.Huoyong)?.InTeam == true;
        }
    }
}
