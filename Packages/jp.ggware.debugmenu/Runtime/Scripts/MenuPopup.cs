using System;
using UnityEngine;
using UnityEngine.UIElements;
using UIButton = UnityEngine.UIElements.Button;
using UILabel = UnityEngine.UIElements.Label;

namespace ggw.DebugMenu
{
    /// <summary>メニュー内で一つだけ表示するポップアップ。アンカーを省略すると中央に配置する。</summary>
    internal sealed class MenuPopup : VisualElement
    {
        internal VisualElement Card { get; } = new VisualElement();
        private readonly VisualElement _anchor;
        private readonly VisualElement _initialFocus;
        private readonly Action _confirm;
        private readonly Action _cancel;
        private readonly Func<bool> _validate;
        private VisualElement _previousFocus;
        private Action _release;

        internal MenuPopup(string title, VisualElement body, Action confirm, Action cancel = null,
            string confirmText = "OK", string cancelText = null, VisualElement anchor = null,
            VisualElement initialFocus = null, Func<bool> validate = null, bool showConfirmButton = true)
        {
            _anchor = anchor;
            _confirm = confirm;
            _cancel = cancel;
            _validate = validate;

            AddToClassList("popup-overlay");
            Card.AddToClassList("popup-card");
            var heading = new UILabel(title) { enableRichText = false };
            heading.AddToClassList("popup-title");
            Card.Add(heading);
            Card.Add(body);

            var actions = new VisualElement();
            actions.AddToClassList("popup-actions");
            var back = cancelText == null ? null : AddButton(actions, "popup-cancel", cancelText, Cancel);
            var ok = showConfirmButton ? AddButton(actions, "popup-confirm", confirmText, Confirm) : null;
            _initialFocus = initialFocus ?? back ?? ok;
            Card.Add(actions);
            Add(Card);

            RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode != KeyCode.Escape) return;
                evt.StopPropagation();
                Cancel();
            }, TrickleDown.TrickleDown);
            RegisterCallback<NavigationCancelEvent>(evt =>
            {
                evt.StopPropagation();
                Cancel();
            }, TrickleDown.TrickleDown);
            RegisterCallback<DetachFromPanelEvent>(_ => Dismiss(false, false));

            if (anchor != null)
            {
                RegisterCallback<GeometryChangedEvent>(Reposition);
                Card.RegisterCallback<GeometryChangedEvent>(Reposition);
                RegisterCallback<ClickEvent>(evt =>
                {
                    if (evt.target == this && evt.button == 0) Cancel();
                });
            }
        }

        internal static MenuPopup Message(string title, string message, Action confirm, Action cancel,
            string confirmText, string cancelText)
        {
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("popup-scroll");
            var label = new UILabel(message) { enableRichText = false };
            label.AddToClassList("popup-message");
            scroll.Add(label);
            return new MenuPopup(title, scroll, confirm, cancel, confirmText, cancelText);
        }

        private static UIButton AddButton(VisualElement row, string className, string text, Action clicked)
        {
            var button = new UIButton(clicked) { text = text, enableRichText = false };
            button.AddToClassList("menu-control");
            button.AddToClassList(className);
            row.Add(button);
            return button;
        }

        internal void Present(VisualElement root, Action release, params VisualElement[] background)
        {
            _previousFocus = _anchor ?? root.focusController?.focusedElement as VisualElement;
            _release = release;
            foreach (var element in background)
            {
                if (!element.enabledSelf) continue;
                element.SetEnabled(false);
                _release += () => element.SetEnabled(true);
            }
            // スクロールバーが消えると、画面サイズの確定後にも起点の位置が変わる。
            _anchor?.RegisterCallback<GeometryChangedEvent>(Reposition);
            _anchor?.RegisterCallback<DetachFromPanelEvent>(AnchorRemoved);
            root.Add(this);
            _initialFocus.Focus();
        }

        private void AnchorRemoved(DetachFromPanelEvent evt) => Dismiss(false);

        internal void Confirm()
        {
            if (_release == null || (_validate != null && !_validate())) return;
            Dismiss();
            _confirm?.Invoke();
        }

        private void Cancel()
        {
            if (_release == null) return;
            Dismiss();
            _cancel?.Invoke();
        }

        // 画面の終了・差し替えでは操作のコールバックを実行しない。
        internal void Dismiss(bool restoreFocus = true, bool remove = true)
        {
            if (_release == null) return;
            var release = _release;
            _release = null;
            _anchor?.UnregisterCallback<GeometryChangedEvent>(Reposition);
            _anchor?.UnregisterCallback<DetachFromPanelEvent>(AnchorRemoved);
            if (remove) RemoveFromHierarchy();
            release();
            if (restoreFocus && _previousFocus?.panel != null && _previousFocus.canGrabFocus)
                _previousFocus.Focus();
        }

        internal void DismissIfAnchoredIn(VisualElement owner)
        {
            if (_anchor != null && owner.Contains(_anchor)) Dismiss(false);
        }

        private void Reposition(GeometryChangedEvent evt)
        {
            if (_release == null || (evt.target != _anchor && evt.oldRect.size == evt.newRect.size)) return;
            var size = Card.layout.size;
            if (!(size.x > 0 && size.y > 0)) return;
            var anchor = this.WorldToLocal(_anchor.worldBound);
            var bounds = contentRect;
            const float gap = 2f;
            float top = anchor.yMax + gap;
            if (top + size.y > bounds.yMax) top = anchor.yMin - gap - size.y;
            Card.style.left = Mathf.Clamp(anchor.xMin, bounds.xMin, Mathf.Max(bounds.xMin, bounds.xMax - size.x));
            Card.style.top = Mathf.Clamp(top, bounds.yMin, Mathf.Max(bounds.yMin, bounds.yMax - size.y));
        }
    }
}
