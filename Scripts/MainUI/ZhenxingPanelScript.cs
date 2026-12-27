using ExampleYCHJL.Systems;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.Event;
using LazyCat.Core.UI;
using System;
using System.Collections.Generic;

namespace ExampleYCHJL.Scripts
{
    [AutoSerialize]
    public partial class ZhenxingPanelScript : YScript
        , IEventHandler<SwitchAnimationEvent>
    {
        public ZhenxingPanelScript(NewObjectContext noc) : base(noc)
        {
            UpdateOnInactive = true;
        }

        public MainMenuOption TargetOption => MainMenuOption.Zhenxing;

        #region 左右两块转场动效

        private UIPanelSlideTransition _transZhunei;
        private UIPanelSlideTransition _transDiban;

        #endregion

        #region 槽位与诸能

        private class FormationSlotUI
        {
            private readonly ZhenxingPanelScript _panel;
            public readonly int Index;
            public readonly Node RootNode;
            public readonly Node CharaContainer;
            public readonly Node HoverNode;
            public readonly Node SelectedNode;
            public readonly UIButton Button;

            public FormationSlotUI(ZhenxingPanelScript panel, Node root, int index)
            {
                _panel = panel;
                Index = index;
                RootNode = root;

                var stateNode = root.GetChild("状态");
                HoverNode = stateNode?.GetChild("Hover");
                SelectedNode = stateNode?.GetChild("Selected");
                CharaContainer = root.GetChild("人物");

                Button = root.GetComponentInTree<UIButton>();
                if (Button != null)
                {
                    Button.OnClick += () => _panel.OnSlotClicked(Index);
                }

                SetHover(false);
                SetSelected(false);
            }

            public void SetHover(bool isHover)
            {
                if (HoverNode != null && HoverNode.ActiveSelf != isHover) HoverNode.ActiveSelf = isHover;
            }

            public void SetSelected(bool isSelected)
            {
                if (SelectedNode != null && SelectedNode.ActiveSelf != isSelected) SelectedNode.ActiveSelf = isSelected;
            }
        }

        private class ZhuneiUI
        {
            public UIText AtkText;
            public UIText DefText;
            public UIText HitText;
            public UIText EvaText;

            public void Init(Node root)
            {
                if (root == null) return;
                AtkText = root.GetChild("攻击")?.GetComponentInTree<UIText>();
                DefText = root.GetChild("护御")?.GetComponentInTree<UIText>();
                HitText = root.GetChild("命中")?.GetComponentInTree<UIText>();
                EvaText = root.GetChild("闪避")?.GetComponentInTree<UIText>();
            }

            public void Update(CharacterAttributes chara)
            {
                if (chara == null)
                {
                    Clear();
                    return;
                }

                if (AtkText != null) AtkText.Text = EM.ToCn((int)chara.Attack.Total);
                if (DefText != null) DefText.Text = EM.ToCn((int)chara.Defense.Total);
                if (HitText != null) HitText.Text = EM.ToCn((int)chara.HitRate.Total);
                if (EvaText != null) EvaText.Text = EM.ToCn((int)chara.Evasion.Total);
            }

            public void Clear()
            {
                if (AtkText != null) AtkText.Text = "一";
                if (DefText != null) DefText.Text = "一";
                if (HitText != null) HitText.Text = "一";
                if (EvaText != null) EvaText.Text = "一";
            }
        }

        #endregion

        private Node _dibanNode;
        private Node _zhuneiNode;

        private readonly FormationSlotUI[] _slotUIs = new FormationSlotUI[8];
        private readonly ZhuneiUI _zhunei = new();
        private readonly Dictionary<CharaCode, Node> _charaNodes = new();

        private int _selectedSlotIndex = -1;
        private int _hoverSlotIndex = -1;
        private int _lastHoverSlotIndex = -1;
        private bool _isDirty = true;

        protected override void Init()
        {
            _dibanNode = Node.GetChild("地板");
            _zhuneiNode = Node.GetChild("诸能");

            InitTransitions();
            _zhunei.Init(_zhuneiNode);
            InitSlots();
            CacheAllCharacterNodes();

            _isDirty = true;
        }

        private void InitTransitions()
        {
            if (_zhuneiNode != null)
            {
                _transZhunei = new UIPanelSlideTransition(_zhuneiNode, (int)TargetOption, 50, SlideMode.FromLeft);
                _transZhunei.Init();
            }

            if (_dibanNode != null)
            {
                _transDiban = new UIPanelSlideTransition(_dibanNode, (int)TargetOption, 50, SlideMode.FromRight);
                _transDiban.Init();
            }
        }

        private void InitSlots()
        {
            if (_dibanNode == null) return;

            for (int i = 0; i < 8; i++)
            {
                var slotNode = _dibanNode.GetChild($"Slot{i}");
                if (slotNode != null)
                {
                    _slotUIs[i] = new FormationSlotUI(this, slotNode, i);
                }
            }
        }

        private void CacheAllCharacterNodes()
        {
            _charaNodes.Clear();

            var nameToCode = new Dictionary<string, CharaCode>
            {
                { "夏侯仪", CharaCode.Xiahouyi },
                { "冰璃",   CharaCode.Bingli },
                { "封铃笙", CharaCode.Fenglingsheng },
                { "慕容璇玑", CharaCode.Murongxuanji },
                { "古伦德", CharaCode.Gulunde },
                { "葛云衣", CharaCode.Geyunyi },
                { "霍雍",   CharaCode.Huoyong }
            };

            for (int i = 0; i < 8; i++)
            {
                var container = _slotUIs[i]?.CharaContainer;
                if (container == null || container.Children == null) continue;

                var children = new List<Node>(container.Children);
                foreach (var child in children)
                {
                    if (nameToCode.TryGetValue(child.Name, out var code))
                    {
                        _charaNodes[code] = child;
                    }
                    else if (Enum.TryParse<CharaCode>(child.Name, out var codeByEnum))
                    {
                        _charaNodes[codeByEnum] = child;
                    }
                }
            }
        }

        void IEventHandler<SwitchAnimationEvent>.Handle(SwitchAnimationEvent e)
        {
            if (e.scene_id != Node.SceneID) return;

            if (e.option != TargetOption) return;

            if (e.mode == 0) // 进场
            {
                _selectedSlotIndex = -1;
                _hoverSlotIndex = -1;
                MarkDirty();

                _transZhunei?.PlayEntrance();
                _transDiban?.PlayEntrance();
            }
            else if (e.mode == 1) // 退场
            {
                _transZhunei?.PlayExit();
                _transDiban?.PlayExit();
            }
        }

        public override void OnUpdate()
        {
            _transZhunei?.Update();
            _transDiban?.Update();

            if (!Active) return;

            var hoverNode = Node.Scene.RaycastUI(Input.GetMousePos(), true, false);
            _lastHoverSlotIndex = _hoverSlotIndex;
            _hoverSlotIndex = -1;

            if (hoverNode != null)
            {
                for (int i = 0; i < _slotUIs.Length; i++)
                {
                    if (hoverNode == _slotUIs[i].RootNode)
                    {
                        _hoverSlotIndex = i;
                        break;
                    }
                }
            }

            if (_lastHoverSlotIndex != _hoverSlotIndex)
            {
                _isDirty = true;
            }

            if (_isDirty)
            {
                _isDirty = false;
                SyncFormationDisplay();
            }

            UpdateZhuneiStats();
        }

        public void MarkDirty() => _isDirty = true;

        private void SyncFormationDisplay()
        {
            var slots = GameCore.Instance.slots;
            if (slots == null) return;

            foreach (var kv in _charaNodes)
            {
                if (kv.Value != null) kv.Value.ActiveSelf = false;
            }

            for (int i = 0; i < 8 && i < slots.Length; i++)
            {
                var slotUI = _slotUIs[i];
                if (slotUI == null) continue;

                var charaCode = slots[i];
                if (charaCode != CharaCode.None && _charaNodes.TryGetValue(charaCode, out var charaNode))
                {
                    if (charaNode.Parent != slotUI.CharaContainer)
                    {
                        charaNode.Parent = slotUI.CharaContainer;
                    }
                    charaNode.ActiveSelf = true;
                }

                slotUI.SetSelected(i == _selectedSlotIndex);
                slotUI.SetHover(i == _hoverSlotIndex && i != _selectedSlotIndex);
            }
        }

        public void OnSlotClicked(int clickedIndex)
        {
            if (clickedIndex < 0 || clickedIndex >= 8) return;
            var slots = GameCore.Instance.slots;
            if (slots == null) return;

            if (_selectedSlotIndex == -1)
            {
                _selectedSlotIndex = clickedIndex;
                RefreshHighlightStates();
                return;
            }

            if (_selectedSlotIndex == clickedIndex)
            {
                _selectedSlotIndex = -1;
                RefreshHighlightStates();
                return;
            }

            CharaCode temp = slots[_selectedSlotIndex];
            slots[_selectedSlotIndex] = slots[clickedIndex];
            slots[clickedIndex] = temp;

            _selectedSlotIndex = -1;
            MarkDirty();
        }

        private void RefreshHighlightStates()
        {
            for (int i = 0; i < 8; i++)
            {
                var slotUI = _slotUIs[i];
                if (slotUI == null) continue;

                slotUI.SetSelected(i == _selectedSlotIndex);
                slotUI.SetHover(i == _hoverSlotIndex && i != _selectedSlotIndex);
            }
        }

        private void UpdateZhuneiStats()
        {
            var slots = GameCore.Instance.slots;
            if (slots == null) return;

            CharaCode targetChara = CharaCode.None;

            if (_hoverSlotIndex >= 0 && _hoverSlotIndex < 8 && slots[_hoverSlotIndex] != CharaCode.None)
            {
                targetChara = slots[_hoverSlotIndex];
            }
            else if (_selectedSlotIndex >= 0 && _selectedSlotIndex < 8 && slots[_selectedSlotIndex] != CharaCode.None)
            {
                targetChara = slots[_selectedSlotIndex];
            }
            else
            {
                targetChara = GameCore.Instance.ui_opeartion_chara;
            }

            var chara = (targetChara != CharaCode.None) ? GameCore.Instance.GetCharacter(targetChara) : null;
            _zhunei.Update(chara);
        }

        #region 编辑器测试

        private bool _testIni;

        [FunCallEP]
        internal string Test
        {
            get => "Test";
            set
            {
                if (!_testIni)
                {
                    Init();
                    _testIni = true;
                }
                MarkDirty();
                OnUpdate();
            }
        }

        #endregion
    }
}