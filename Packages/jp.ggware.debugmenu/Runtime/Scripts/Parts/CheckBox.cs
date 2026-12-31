using System;

namespace ggw.DebugMenu
{
    public class CheckBox : DebugMenuPartsBase
    {
        public override IDebugMenuPartsView View => _checkBoxView;
        private readonly CheckBoxView _checkBoxView;

        public string Text
        {
            get => _checkBoxView.Text;
            set => _checkBoxView.Text = value;
        }

        public bool IsChecked
        {
            get => _checkBoxView.IsChecked;
            set => _checkBoxView.IsChecked = value;
        }

        public event Action<bool> OnValueChanged
        {
            add => _checkBoxView.OnValueChanged += value;
            remove => _checkBoxView.OnValueChanged -= value;
        }

        public CheckBox(string text, bool initialValue, Action<bool> onValueChanged = null)
        {
            _checkBoxView = new CheckBoxView(text, initialValue, onValueChanged);
        }
    }
}
