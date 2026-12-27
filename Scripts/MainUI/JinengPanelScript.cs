using ExampleYCHJL.Systems;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.Event;
using LazyCat.Core.UI;
using System;

namespace ExampleYCHJL.Scripts
{
    [AutoSerialize]
    public partial class JinengPanelScript : YScript
        , IEventHandler<SwitchAnimationEvent>
    {
        public JinengPanelScript(NewObjectContext noc) : base(noc)
        {
            UpdateOnInactive = true;
        }

        public MainMenuOption TargetOption => MainMenuOption.Jineng;

        #region 左右分块转场动效

        private UIPanelSlideTransition _transSettings;
        private UIPanelSlideTransition _transExitBtn;

        #endregion

        #region 音量刻度控制器

        private class VolumeBarUI
        {
            private readonly JinengPanelScript _panel;
            private readonly bool _isBgm;
            private readonly Node[] _segments = new Node[10];

            public int CurrentVolume { get; private set; } = 7;

            public VolumeBarUI(JinengPanelScript panel, Node barRoot, Node plusNode, Node minusNode, bool isBgm)
            {
                _panel = panel;
                _isBgm = isBgm;

                if (barRoot != null)
                {
                    for (int i = 0; i < 10; i++)
                    {
                        _segments[i] = barRoot.GetChild(i.ToString());
                    }
                }

                var plusBtn = plusNode?.GetComponentInTree<UIButton>();
                if (plusBtn != null) plusBtn.OnClick += () => SetVolume(CurrentVolume + 1);

                var minusBtn = minusNode?.GetComponentInTree<UIButton>();
                if (minusBtn != null) minusBtn.OnClick += () => SetVolume(CurrentVolume - 1);
            }

            public void SetVolume(int level)
            {
                int target = Math.Clamp(level, 0, 9);
                if (target == CurrentVolume && _segments[CurrentVolume]?.ActiveSelf == true) return;

                int oldVolume = CurrentVolume;
                CurrentVolume = target;

                if (_segments[CurrentVolume] != null) _segments[CurrentVolume].ActiveSelf = true;

                if (oldVolume >= 0 && oldVolume < 10 && oldVolume != CurrentVolume)
                {
                    if (_segments[oldVolume] != null) _segments[oldVolume].ActiveSelf = false;
                }

                if (_isBgm)
                {
                    _panel.ApplyMusicVolume(CurrentVolume / 9f);
                }
                else
                {
                    _panel.ApplySoundVolume(CurrentVolume / 9f);
                }
            }

            public void UpdateDisplay()
            {
                if (_segments[CurrentVolume] != null) _segments[CurrentVolume].ActiveSelf = true;

                for (int i = 0; i < 10; i++)
                {
                    if (i != CurrentVolume && _segments[i] != null)
                    {
                        _segments[i].ActiveSelf = false;
                    }
                }
            }
        }

        #endregion

        #region 内部字段与 UI 节点

        private Node _settingsNode;
        private Node _confirmDialogNode;
        private Node _exitNode;

        private VolumeBarUI _musicBar;
        private VolumeBarUI _soundBar;

        private Node _confirmImage;
        private Node _cancelImage;
        private Node _confirmBtnNode;
        private Node _cancelBtnNode;
        private UIButton _confirmBtn;
        private UIButton _cancelBtn;
        private UIButton _exitGameBtn;

        #endregion

        protected override void Init()
        {
            _settingsNode = Node.GetChild("设置");
            _confirmDialogNode = Node.GetChild("确定对话框");
            _exitNode = Node.GetChild("退出");

            InitTransitions();
            InitVolumeBars();
            InitConfirmDialog();

            if (_confirmDialogNode != null)
            {
                _confirmDialogNode.ActiveSelf = false;
            }
        }

        private void InitTransitions()
        {
            if (_settingsNode != null)
            {
                _transSettings = new UIPanelSlideTransition(_settingsNode, (int)TargetOption, 50, SlideMode.FromRight);
                _transSettings.Init();
            }

            if (_exitNode != null)
            {
                _transExitBtn = new UIPanelSlideTransition(_exitNode, (int)TargetOption, 50, SlideMode.FromRight);
                _transExitBtn.Init();
            }
        }

        private void InitVolumeBars()
        {
            if (_settingsNode == null) return;

            var musicRoot = _settingsNode.GetChild("音乐");
            var musicPlus = _settingsNode.GetChild("音乐+");
            var musicMinus = _settingsNode.GetChild("音乐-");
            _musicBar = new VolumeBarUI(this, musicRoot, musicPlus, musicMinus, isBgm: true);

            var soundRoot = _settingsNode.GetChild("音效");
            var soundPlus = _settingsNode.GetChild("音效+");
            var soundMinus = _settingsNode.GetChild("音效-");
            _soundBar = new VolumeBarUI(this, soundRoot, soundPlus, soundMinus, isBgm: false);

            _musicBar.UpdateDisplay();
            _soundBar.UpdateDisplay();
        }

        private void InitConfirmDialog()
        {
            _exitGameBtn = _exitNode?.GetComponentInTree<UIButton>();
            if (_exitGameBtn != null)
            {
                _exitGameBtn.OnClick += () =>
                {
                    if (_confirmDialogNode != null)
                    {
                        _confirmDialogNode.ActiveSelf = true;
                        ShowConfirmImage(true);
                    }
                };
            }

            if (_confirmDialogNode == null) return;

            _confirmImage = _confirmDialogNode.GetChild("确定图像");
            _cancelImage = _confirmDialogNode.GetChild("取消图像");
            _confirmBtnNode = _confirmDialogNode.GetChild("确定按钮");
            _cancelBtnNode = _confirmDialogNode.GetChild("取消按钮");

            _confirmBtn = _confirmBtnNode?.GetComponentInTree<UIButton>();
            _cancelBtn = _cancelBtnNode?.GetComponentInTree<UIButton>();

            if (_confirmBtn != null) _confirmBtn.OnClick += OnConfirmExitGame;
            if (_cancelBtn != null) _cancelBtn.OnClick += () => _confirmDialogNode.ActiveSelf = false;
        }

        void IEventHandler<SwitchAnimationEvent>.Handle(SwitchAnimationEvent e)
        {
            if (e.scene_id != Node.SceneID) return;

            if (e.option != TargetOption) return;

            if (e.mode == 0) // 进场
            {
                if (_confirmDialogNode != null)
                {
                    _confirmDialogNode.ActiveSelf = false;
                }

                _transSettings?.PlayEntrance();
                _transExitBtn?.PlayEntrance();
            }
            else if (e.mode == 1) // 退场
            {
                _transSettings?.PlayExit();
                _transExitBtn?.PlayExit();
            }
        }
        public override void OnUpdate()
        {
            _transSettings?.Update();
            _transExitBtn?.Update();

            if (!Active) return;

            UpdateConfirmDialogHover();
        }

        private void UpdateConfirmDialogHover()
        {
            if (_confirmDialogNode == null || !_confirmDialogNode.ActiveSelf) return;

            var hoverNode = Node.Scene.RaycastUI(Input.GetMousePos(), true, false);
            if (hoverNode == null) return;

            if (_confirmBtnNode != null && IsHitNode(hoverNode, _confirmBtnNode))
            {
                ShowConfirmImage(true);
            }
            else if (_cancelBtnNode != null && IsHitNode(hoverNode, _cancelBtnNode))
            {
                ShowConfirmImage(false);
            }
        }

        private static bool IsHitNode(Node hitNode, Node targetRoot)
        {
            var curr = hitNode;
            while (curr != null)
            {
                if (curr == targetRoot) return true;
                curr = curr.Parent;
            }
            return false;
        }

        private void ShowConfirmImage(bool isConfirm)
        {
            if (_confirmImage != null && _confirmImage.ActiveSelf != isConfirm) _confirmImage.ActiveSelf = isConfirm;
            if (_cancelImage != null && _cancelImage.ActiveSelf != !isConfirm) _cancelImage.ActiveSelf = !isConfirm;
        }

        #region 音量与退出

        private void ApplyMusicVolume(float normalizedVolume) { }
        private void ApplySoundVolume(float normalizedVolume) { }
        private void OnConfirmExitGame() { }

        #endregion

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
            }
        }

        #endregion
    }
}