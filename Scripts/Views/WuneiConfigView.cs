using System;
using ExampleYCHJL.Systems;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    /// <summary>
    /// 五内面板 - 加点配置纯展现层
    /// </summary>
    public class WuneiConfigView
    {
        public Node RootNode { get; }

        #region 内部五内条目包装

        public class WuneiSlotUI
        {
            private readonly WuneiConfigView _view;
            public Node Node { get; }
            public UIText ValueText { get; }
            public UIButton IncrBtn { get; }
            public UIButton DecrBtn { get; }

            public int BaseValue { get; private set; }
            public int CurrentValue { get; set; }

            public WuneiSlotUI(WuneiConfigView view, Node node)
            {
                _view = view;
                Node = node;

                ValueText = node.GetChild("Label")?.GetComponentInTree<UIText>()
                            ?? node.GetComponentInTree<UIText>();

                IncrBtn = node.GetChild("Incr")?.GetComponentInTree<UIButton>();
                DecrBtn = node.GetChild("Decr")?.GetComponentInTree<UIButton>();

                if (IncrBtn != null) IncrBtn.OnClick += OnIncrClicked;
                if (DecrBtn != null) DecrBtn.OnClick += OnDecrClicked;
            }

            public void Reset(int initialVal)
            {
                BaseValue = initialVal;
                CurrentValue = initialVal;
                UpdateDisplay();
            }

            public void UpdateDisplay()
            {
                if (ValueText != null) ValueText.Text = EM.ToCn(CurrentValue);
            }

            public bool TryIncrease()
            {
                if (_view.RemainingYunhun > 0)
                {
                    _view.RemainingYunhun--;
                    CurrentValue++;
                    UpdateDisplay();
                    _view.UpdateYunhunDisplay();
                    _view.NotifyPointChanged();
                    return true;
                }
                return false;
            }

            public bool TryDecrease()
            {
                if (CurrentValue > BaseValue)
                {
                    CurrentValue--;
                    _view.RemainingYunhun++;
                    UpdateDisplay();
                    _view.UpdateYunhunDisplay();
                    _view.NotifyPointChanged();
                    return true;
                }
                return false;
            }

            private void OnIncrClicked() => TryIncrease();
            private void OnDecrClicked() => TryDecrease();
        }

        #endregion

        public int RemainingYunhun { get; set; }
        private readonly UIText _yunhunText;

        public WuneiSlotUI LieSlot { get; }
        public WuneiSlotUI ShenSlot { get; }
        public WuneiSlotUI MoSlot { get; }
        public WuneiSlotUI HunSlot { get; }
        public WuneiSlotUI XunSlot { get; }

        public UIButton SubmitButton { get; }

        public event Action OnPointChanged;
        public event Action OnSubmitted;

        public WuneiConfigView(Node configNode)
        {
            RootNode = configNode;
            if (RootNode == null) return;

            var yunhunNode = RootNode.GetChild("蕴魂");
            _yunhunText = yunhunNode?.GetChild("Label")?.GetComponentInTree<UIText>()
                          ?? yunhunNode?.GetComponentInTree<UIText>();

            var lieNode = RootNode.GetChild("烈");
            if (lieNode != null) LieSlot = new WuneiSlotUI(this, lieNode);

            var shenNode = RootNode.GetChild("神");
            if (shenNode != null) ShenSlot = new WuneiSlotUI(this, shenNode);

            var moNode = RootNode.GetChild("魔");
            if (moNode != null) MoSlot = new WuneiSlotUI(this, moNode);

            var hunNode = RootNode.GetChild("魂");
            if (hunNode != null) HunSlot = new WuneiSlotUI(this, hunNode);

            var xunNode = RootNode.GetChild("迅") ?? RootNode.GetChild("讯");
            if (xunNode != null) XunSlot = new WuneiSlotUI(this, xunNode);

            var submitNode = RootNode.GetChild("提交");
            SubmitButton = submitNode?.GetComponentInTree<UIButton>()
                           ?? submitNode?.GetChild("Background")?.GetComponentInTree<UIButton>();

            if (SubmitButton != null)
            {
                SubmitButton.OnClick += () => OnSubmitted?.Invoke();
            }
        }

        public void Refresh(CharacterAttributes chara)
        {
            if (chara == null || RootNode == null) return;

            RemainingYunhun = chara.Yunhun;

            int lieVal = (int)chara.Strength.BaseValue;
            int shenVal = (int)chara.Power.BaseValue;
            int moVal = (int)chara.Physique.BaseValue;
            int hunVal = (int)chara.Luck.BaseValue;
            int xunVal = (int)chara.Agility.BaseValue;

            LieSlot?.Reset(lieVal > 0 ? lieVal : 15);
            ShenSlot?.Reset(shenVal > 0 ? shenVal : 15);
            MoSlot?.Reset(moVal > 0 ? moVal : 15);
            HunSlot?.Reset(hunVal > 0 ? hunVal : 15);
            XunSlot?.Reset(xunVal > 0 ? xunVal : 15);

            UpdateYunhunDisplay();
        }

        public void UpdateYunhunDisplay()
        {
            if (_yunhunText != null)
            {
                _yunhunText.Text = EM.ToCn(RemainingYunhun);
            }
        }

        internal void NotifyPointChanged()
        {
            OnPointChanged?.Invoke();
        }

        /// <summary>
        /// 确认加点并应用到角色属性
        /// </summary>
        public void ApplyToCharacter(CharacterAttributes chara)
        {
            if (chara == null) return;

            int lieAdd = LieSlot != null ? (LieSlot.CurrentValue - LieSlot.BaseValue) : 0;
            int shenAdd = ShenSlot != null ? (ShenSlot.CurrentValue - ShenSlot.BaseValue) : 0;
            int moAdd = MoSlot != null ? (MoSlot.CurrentValue - MoSlot.BaseValue) : 0;
            int hunAdd = HunSlot != null ? (HunSlot.CurrentValue - HunSlot.BaseValue) : 0;
            int xunAdd = XunSlot != null ? (XunSlot.CurrentValue - XunSlot.BaseValue) : 0;

            if (lieAdd > 0) chara.Strength.BaseValue += lieAdd;
            if (shenAdd > 0) chara.Power.BaseValue += shenAdd;
            if (moAdd > 0) chara.Physique.BaseValue += moAdd;
            if (hunAdd > 0) chara.Luck.BaseValue += hunAdd;
            if (xunAdd > 0) chara.Agility.BaseValue += xunAdd;

            chara.Yunhun = (ushort)RemainingYunhun;
            CharacterStatModule.RefreshEquipmentStats(chara);

            LieSlot?.Reset(LieSlot.CurrentValue);
            ShenSlot?.Reset(ShenSlot.CurrentValue);
            MoSlot?.Reset(MoSlot.CurrentValue);
            HunSlot?.Reset(HunSlot.CurrentValue);
            XunSlot?.Reset(XunSlot.CurrentValue);

            UpdateYunhunDisplay();
        }
    }
}