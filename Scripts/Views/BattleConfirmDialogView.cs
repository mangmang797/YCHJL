using System;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    /// <summary>
    /// 法宝面板 - 确定/取消 对话框纯展现层
    /// </summary>
    public class BattleConfirmDialogView
    {
        public Node RootNode { get; }

        private readonly Node _confirmBgNode;
        private readonly Node _cancelBgNode;
        private readonly Node _confirmBtnNode;
        private readonly Node _cancelBtnNode;

        public bool IsOpen { get; private set; } = false;
        public int CursorIndex { get; private set; } = 0; // 0: 确定, 1: 取消

        public event Action OnConfirm;
        public event Action OnCancel;

        public BattleConfirmDialogView(Node dialogNode)
        {
            RootNode = dialogNode;
            if (RootNode == null) return;

            var bgRoot = RootNode.GetChild("背景");
            _confirmBgNode = bgRoot?.GetChild("确定");
            _cancelBgNode = bgRoot?.GetChild("取消");

            var btnRoot = RootNode.GetChild("按钮");
            _confirmBtnNode = btnRoot?.GetChild("确定");
            _cancelBtnNode = btnRoot?.GetChild("取消");

            if (_confirmBtnNode != null)
            {
                var btn = _confirmBtnNode.GetComponentInTree<UIButton>();
                if (btn != null)
                {
                    btn.OnClick += () =>
                    {
                        if (!IsOpen) return;
                        OnConfirm?.Invoke();
                    };
                }
            }

            if (_cancelBtnNode != null)
            {
                var btn = _cancelBtnNode.GetComponentInTree<UIButton>();
                if (btn != null)
                {
                    btn.OnClick += () =>
                    {
                        if (!IsOpen) return;
                        Close();
                        OnCancel?.Invoke();
                    };
                }
            }

            Close();
        }

        public void Open()
        {
            IsOpen = true;
            CursorIndex = 0;
            if (RootNode != null)
            {
                RootNode.ActiveSelf = true;
            }
            UpdateVisuals();
        }

        public void Close()
        {
            IsOpen = false;
            if (RootNode != null)
            {
                RootNode.ActiveSelf = false;
            }
        }

        public void SelectConfirm()
        {
            CursorIndex = 0;
            UpdateVisuals();
        }

        public void SelectCancel()
        {
            CursorIndex = 1;
            UpdateVisuals();
        }

        public void Submit()
        {
            if (CursorIndex == 0)
            {
                OnConfirm?.Invoke();
            }
            else
            {
                Close();
                OnCancel?.Invoke();
            }
        }

        private void UpdateVisuals()
        {
            if (_confirmBgNode != null) _confirmBgNode.ActiveSelf = (CursorIndex == 0);
            if (_cancelBgNode != null) _cancelBgNode.ActiveSelf = (CursorIndex == 1);
        }
    }
}