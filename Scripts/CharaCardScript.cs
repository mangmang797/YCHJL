using ExampleYCHJL.Shaders;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;
using System.Numerics;

namespace ExampleYCHJL.Scripts
{
    [AutoSerialize]
    public partial class CharaCardScript : YScript
    {
        public CharaCardScript(NewObjectContext noc) : base(noc)
        {
            UpdateOnInactive = true;
        }

        [NeedSerialize]
        [EP]
        public CharaCode Chara { get; set; }

        UIText Level;

        void ULevel(CharacterAttributes ch)
        {
            Level ??= Node.GetChild("Level")?.GetComponentInTree<UIText>();

            if (Level == null) return;

            Level.Text = $"{ch.Level}";
        }


        UIText HP;
        UIText MP;


        UIImage MP_B;
        UIImage HP_B;

        UIImage Image;


        void UHP(CharacterAttributes ch)
        {
            HP ??= Node.GetChild("HP")?.GetComponentInTree<UIText>();

            HP?.Text = $"{ch.HP.Current}/{ch.HP.Max}";

            HP_B= Node.GetChild("HP_B")?.GetComponentInTree<UIImage>();

            HP_B?.SetInstanceData(nameof(UISS_ProgressBar.PROGRESS), ch.HP.Rate);
        }


        void UMP(CharacterAttributes ch)
        {
            MP ??= Node.GetChild("MP")?.GetComponentInTree<UIText>();

            MP?.Text = $"{ch.MP.Current}/{ch.MP.Max}";

            MP_B = Node.GetChild("MP_B")?.GetComponentInTree<UIImage>();

            MP_B?.SetInstanceData(nameof(UISS_ProgressBar.PROGRESS), ch.MP.Rate);
        }

        public override void OnUpdate()
        {
            var chara = GameCore.Instance.GetCharacter(Chara);

            if (chara == null) return;

            Node.ActiveSelf = chara.InTeam;

            ULevel(chara);
            UHP(chara);
            UMP(chara);

            Image ??= Node.GetChild("Image")?.GetComponent<UIImage>();

            if (Image != null)
            {
                Image.Color = Chara == GameCore.Instance.ui_opeartion_chara ? Colors.White : new Vector4(0.7f);
            }

        }
    }
}
