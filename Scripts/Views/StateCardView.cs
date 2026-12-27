using ExampleYCHJL.Shaders;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    /// <summary>
    /// 状态面板 - 基础属性纯展现层
    /// </summary>
    public class StateCardView
    {
        public Node RootNode { get; }

        #region UI 控件缓存
        private UIText Level;
        private UIText Exp;
        private UIText MaxHP;
        private UIText HP;
        private UIText MP;
        private UIText MaxMP;
        private UIText Strength;
        private UIText Power;
        private UIText Physique;
        private UIText Agility;
        private UIText Luck;

        private UIImage HP_B;
        private UIImage MP_B;
        private UIImage Strength_B;
        private UIImage Power_B;
        private UIImage Physique_B;
        private UIImage Agility_B;
        private UIImage Luck_B;
        #endregion

        public StateCardView(Node rootNode)
        {
            RootNode = rootNode;
        }

        public void Update(CharacterAttributes ch)
        {
            if (ch == null || RootNode == null) return;

            ULevel(ch);
            UExp(ch);
            UMaxHP(ch);
            UHP(ch);
            UMP(ch);
            UMaxMP(ch);
            UStrength(ch);
            UPower(ch);
            UPhysique(ch);
            UAgility(ch);
            ULuck(ch);
        }

        #region 属性更新逻辑

        private void ULevel(CharacterAttributes ch)
        {
            Level ??= RootNode.GetChild("Level")?.GetComponentInTree<UIText>();
            if (Level != null) Level.Text = EM.ToCn(ch.Level);
        }

        private void UExp(CharacterAttributes ch)
        {
            Exp ??= RootNode.GetChild("Exp")?.GetComponentInTree<UIText>();
            if (Exp != null) Exp.Text = EM.ToCn(ch.Exp.Current);
        }

        private void UMaxHP(CharacterAttributes ch)
        {
            MaxHP ??= RootNode.GetChild("MaxHP")?.GetComponentInTree<UIText>();
            if (MaxHP != null) MaxHP.Text = EM.ToCn(ch.HP.Max);
        }

        private void UHP(CharacterAttributes ch)
        {
            HP ??= RootNode.GetChild("HP")?.GetComponentInTree<UIText>();
            if (HP != null) HP.Text = EM.ToCn(ch.HP.Current);

            HP_B ??= RootNode.GetChild("HP_B")?.GetChild("Inner")?.GetComponentInTree<UIImage>();
            HP_B?.SetInstanceData(nameof(UISS_ProgressBar.PROGRESS), ch.HP.Rate);
        }

        private void UMP(CharacterAttributes ch)
        {
            MP ??= RootNode.GetChild("MP")?.GetComponentInTree<UIText>();
            if (MP != null) MP.Text = EM.ToCn(ch.MP.Current);

            MP_B ??= RootNode.GetChild("MP_B")?.GetChild("Inner")?.GetComponentInTree<UIImage>();
            MP_B?.SetInstanceData(nameof(UISS_ProgressBar.PROGRESS), ch.MP.Rate);
        }

        private void UMaxMP(CharacterAttributes ch)
        {
            MaxMP ??= RootNode.GetChild("MaxMP")?.GetComponentInTree<UIText>();
            if (MaxMP != null) MaxMP.Text = EM.ToCn(ch.MP.Max);
        }

        private void UStrength(CharacterAttributes ch)
        {
            Strength ??= RootNode.GetChild("Strength")?.GetComponentInTree<UIText>();
            if (Strength != null) Strength.Text = EM.ToCn(ch.Strength.Total);

            Strength_B ??= RootNode.GetChild("Strength_B")?.GetChild("Inner")?.GetComponentInTree<UIImage>();
            Strength_B?.SetInstanceData(nameof(UISS_ProgressBar.PROGRESS), ch.Strength.Total / 100f);
        }

        private void UPower(CharacterAttributes ch)
        {
            Power ??= RootNode.GetChild("Power")?.GetComponentInTree<UIText>();
            if (Power != null) Power.Text = EM.ToCn(ch.Power.Total);

            Power_B ??= RootNode.GetChild("Power_B")?.GetChild("Inner")?.GetComponentInTree<UIImage>();
            Power_B?.SetInstanceData(nameof(UISS_ProgressBar.PROGRESS), ch.Power.Total / 100f);
        }

        private void Physique_Update(CharacterAttributes ch)
        {
            Physique ??= RootNode.GetChild("Physique")?.GetComponentInTree<UIText>();
            if (Physique != null) Physique.Text = EM.ToCn(ch.Physique.Total);

            Physique_B ??= RootNode.GetChild("Physique_B")?.GetChild("Inner")?.GetComponentInTree<UIImage>();
            Physique_B?.SetInstanceData(nameof(UISS_ProgressBar.PROGRESS), ch.Physique.Total / 100f);
        }

        private void UAgility(CharacterAttributes ch)
        {
            Agility ??= RootNode.GetChild("Agility")?.GetComponentInTree<UIText>();
            if (Agility != null) Agility.Text = EM.ToCn(ch.Agility.Total);

            Agility_B ??= RootNode.GetChild("Agility_B")?.GetChild("Inner")?.GetComponentInTree<UIImage>();
            Agility_B?.SetInstanceData(nameof(UISS_ProgressBar.PROGRESS), ch.Agility.Total / 100f);
        }

        private void ULuck(CharacterAttributes ch)
        {
            Luck ??= RootNode.GetChild("Luck")?.GetComponentInTree<UIText>();
            if (Luck != null) Luck.Text = EM.ToCn(ch.Luck.Total);

            Luck_B ??= RootNode.GetChild("Luck_B")?.GetChild("Inner")?.GetComponentInTree<UIImage>();
            Luck_B?.SetInstanceData(nameof(UISS_ProgressBar.PROGRESS), ch.Luck.Total / 100f);
        }

        private void UPhysique(CharacterAttributes ch) => Physique_Update(ch);

        #endregion
    }
}