using System;
using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    /// <summary>
    /// 主ボタンによるクリックとナビゲーションの決定を通知し、押下とフォーカスを表示する。
    /// </summary>
    public class ButtonView : DebugMenuPartsViewBase
    {
        public override VisualElement RootVisualElement => _root;
        private VisualElement _root;
        private UnityEngine.UIElements.Label _label;

        public string Text
        {
            get => _label.text;
            set => SetFilterText(_label, value);
        }

        public event Action OnClicked;

        public ButtonView(string text)
        {
            _root = new VisualElement
            {
                name = text,
                focusable = true, // フォーカス可能
                tabIndex = 0,
            };
            _root.AddToClassList("menu-control");
            _root.AddToClassList("button");

            _label = new UnityEngine.UIElements.Label(text);
            _root.Add(_label);

            _root.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button == 0 && evt.isPrimary)
                {
                    _root.AddToClassList("active");
                }
            });
            _root.RegisterCallback<PointerUpEvent>(ClearPress);
            _root.RegisterCallback<PointerLeaveEvent>(ClearPress);
            _root.RegisterCallback<PointerCancelEvent>(ClearPress);
            _root.RegisterCallback<FocusOutEvent>(ClearPress);
            _root.RegisterCallback<DetachFromPanelEvent>(ClearPress);

            _root.RegisterCallback<NavigationSubmitEvent>(evt =>
            {
                evt.StopPropagation();
                if (_root.enabledInHierarchy) OnClicked?.Invoke();
            });
            _root.RegisterCallback<ClickEvent>(evt =>
            {
                if (evt.button == 0 && evt.isPrimary)
                {
                    OnClicked?.Invoke();
                }
            });
        }

        private void ClearPress(EventBase evt) => _root.RemoveFromClassList("active");
    }
}
