using ExampleYCHJL.Systems;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    /// <summary>
    /// 装备与诸能（战斗衍生属性）纯展现层
    /// </summary>
    public class EquipCardView
    {
        public Node RootNode { get; }

        #region UI 控件缓存
        private UIText Weapon;
        private UIText Armor;
        private UIText Accessory;

        private UIText Attack;
        private UIText Defense;
        private UIText HitRate;
        private UIText Evasion;
        #endregion

        public EquipCardView(Node rootNode)
        {
            RootNode = rootNode;
        }

        public void Update(CharacterAttributes ch)
        {
            if (ch == null || RootNode == null) return;

            // 1. 装备槽位更新
            UWeapon(ch);
            UArmor(ch);
            UAccessory(ch);

            // 2. 诸能（战斗衍生属性）更新
            UAttack(ch);
            UDefense(ch);
            UHitRate(ch);
            UEvasion(ch);
        }

        #region 装备与诸能更新逻辑

        private void UWeapon(CharacterAttributes ch)
        {
            Weapon ??= RootNode.GetChild("Weapon")?.GetComponentInTree<UIText>();
            if (Weapon != null)
            {
                Weapon.Text = GetEquipDisplayName(ch.Weapon);
            }
        }

        private void UArmor(CharacterAttributes ch)
        {
            Armor ??= RootNode.GetChild("Armor")?.GetComponentInTree<UIText>();
            if (Armor != null)
            {
                Armor.Text = GetEquipDisplayName(ch.Armor);
            }
        }

        private void UAccessory(CharacterAttributes ch)
        {
            Accessory ??= RootNode.GetChild("Accessory")?.GetComponentInTree<UIText>();
            if (Accessory != null)
            {
                Accessory.Text = GetEquipDisplayName(ch.Accessory);
            }
        }

        private void UAttack(CharacterAttributes ch)
        {
            Attack ??= RootNode.GetChild("Attack")?.GetComponentInTree<UIText>();
            if (Attack != null) Attack.Text = EM.ToCn(ch.Attack.Total);
        }

        private void UDefense(CharacterAttributes ch)
        {
            Defense ??= RootNode.GetChild("Defense")?.GetComponentInTree<UIText>();
            if (Defense != null) Defense.Text = EM.ToCn(ch.Defense.Total);
        }

        private void UHitRate(CharacterAttributes ch)
        {
            HitRate ??= RootNode.GetChild("HitRate")?.GetComponentInTree<UIText>();
            if (HitRate != null) HitRate.Text = EM.ToCn(ch.HitRate.Total);
        }

        private void UEvasion(CharacterAttributes ch)
        {
            Evasion ??= RootNode.GetChild("Evasion")?.GetComponentInTree<UIText>();
            if (Evasion != null) Evasion.Text = EM.ToCn(ch.Evasion.Total);
        }

        #endregion

        #region 辅助转换方法

        private static string GetEquipDisplayName(ItemID equipId)
        {
            if (equipId == ItemID.Null)
            {
                return "";
            }

            var equip = ItemSystem.Instance?.GetEquip(equipId);
            return equip?.Name ?? equipId.ToString();
        }

        #endregion
    }
}