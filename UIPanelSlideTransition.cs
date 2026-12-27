using System;
using LazyCat.Core;
using LazyCat.Core.UI;

namespace ExampleYCHJL
{
    public enum SlideMode : byte
    {
        FromLeft = 0,
        FromRight = 1,
        FromTop = 2,
        FromBottom = 3
    }

    public class UIPanelSlideTransition
    {
        private enum AnimState
        {
            None,
            Entering,
            Exiting
        }

        private readonly Node _node;
        private LVector4 _designPos;
        private double _beginTime;
        private AnimState _state = AnimState.None;

        private readonly int _targetCode;

        public float Duration { get; set; } = 0.25f;
        public float Offset { get; set; } = 100f;
        public SlideMode Mode { get; set; } = SlideMode.FromLeft;

        /// <summary>
        /// 退场动画播完后是否隐藏节点（菜单栏设为 false，只位移不隐藏）
        /// </summary>
        public bool HideOnExited { get; set; } = true;

        /// <summary>
        /// 初始化时是否默认推到屏幕外（子面板为 true；同伴栏、菜单栏为 false）
        /// </summary>
        public bool InitOffscreen { get; set; } = true;

        public UIPanelSlideTransition(Node node, int targetCode, float offset = 100f, SlideMode mode = SlideMode.FromLeft)
        {
            _node = node;
            _targetCode = targetCode;
            Offset = offset;
            Mode = mode;
            Duration = 0.25f;
        }

        public void Init()
        {
            if (_node?.UIElement != null)
            {
                _designPos = _node.UIElement.Poistion;

                if (InitOffscreen)
                {
                    ResetToOffscreen();
                }
            }
        }

        public void HandleEvent(int code)
        {
            if (code == _targetCode)
            {
                PlayEntrance();
            }
            else
            {
                if (_node.ActiveSelf && _state != AnimState.Exiting)
                {
                    PlayExit();
                }
            }
        }

        public void PlayEntrance()
        {
            if (_node == null) return;

            _node.ActiveSelf = true;
            _beginTime = Time.RenderBegin;
            _state = AnimState.Entering;
        }

        public void PlayExit()
        {
            if (_node == null) return;

            _beginTime = Time.RenderBegin;
            _state = AnimState.Exiting;
        }

        public void HideImmediately()
        {
            if (_node == null) return;

            if (HideOnExited)
            {
                _node.ActiveSelf = false;
            }
            _state = AnimState.None;
            ResetToOffscreen();
        }

        public void Update()
        {
            if (_state == AnimState.None) return;

            var uie = _node?.UIElement;
            if (uie == null) return;

            float elapsed = (float)(Time.RenderBegin - _beginTime);
            float t = Math.Clamp(elapsed / Math.Max(0.001f, Duration), 0f, 1f);

            float progress;
            if (_state == AnimState.Entering)
            {
                progress = 1f - (1f - t) * (1f - t); // EaseOut
            }
            else
            {
                float easeIn = t * t;
                progress = 1f - easeIn;
            }

            var p = _designPos;

            switch (Mode)
            {
                case SlideMode.FromLeft:
                    if (Math.Abs(Offset) > 0.001f)
                        p.X.Value = (_designPos.X.Value - Offset) + (Offset * progress);
                    break;

                case SlideMode.FromRight:
                    if (Math.Abs(Offset) > 0.001f)
                        p.Z.Value = (_designPos.Z.Value - Offset) + (Offset * progress);
                    break;

                case SlideMode.FromTop:
                    if (Math.Abs(Offset) > 0.001f)
                        p.Y.Value = (_designPos.Y.Value - Offset) + (Offset * progress);
                    break;

                case SlideMode.FromBottom:
                    if (Math.Abs(Offset) > 0.001f)
                        p.W.Value = (_designPos.W.Value - Offset) + (Offset * progress);
                    break;
            }

            uie.Poistion = p;

            if (t >= 1f)
            {
                if (_state == AnimState.Entering)
                {
                    uie.Poistion = _designPos;
                    _state = AnimState.None;
                }
                else if (_state == AnimState.Exiting)
                {
                    if (HideOnExited)
                    {
                        _node?.ActiveSelf = false;
                    }

                    _state = AnimState.None;
                    ResetToOffscreen();
                }
            }
        }

        public void ResetToOffscreen()
        {
            if (_node?.UIElement == null) return;

            var p = _designPos;

            switch (Mode)
            {
                case SlideMode.FromLeft:
                    p.X.Value = _designPos.X.Value - Offset;
                    break;
                case SlideMode.FromRight:
                    p.Z.Value = _designPos.Z.Value - Offset;
                    break;
                case SlideMode.FromTop:
                    p.Y.Value = _designPos.Y.Value - Offset;
                    break;
                case SlideMode.FromBottom:
                    p.W.Value = _designPos.W.Value - Offset;
                    break;
            }

            _node.UIElement.Poistion = p;
        }
    }
}