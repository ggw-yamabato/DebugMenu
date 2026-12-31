using System;
using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    public class CheckBoxView : DebugMenuPartsViewBase
    {
        public override VisualElement RootVisualElement => _toggle;
        private Toggle _toggle;

        public string Text
        {
            get => _toggle.text;
            set
            {
                if (_toggle.text == value) return;
                _toggle.text = value;
                NotifyFilterTextChanged();
            }
        }

        public bool IsChecked
        {
            get => _toggle.value;
            set => _toggle.value = value;
        }

        public event Action<bool> OnValueChanged;

        public CheckBoxView(string text, bool initialValue, Action<bool> onValueChanged = null)
        {
            _toggle = new Toggle
            {
                name = text,
                text = text,
                value = initialValue
            };

            _toggle.RegisterValueChangedCallback(evt =>
            {
                OnValueChanged?.Invoke(evt.newValue);
            });

            OnValueChanged += onValueChanged;

            _toggle.AddToClassList("menu-control");
            _toggle.AddToClassList("checkbox");
        }
    }
}
