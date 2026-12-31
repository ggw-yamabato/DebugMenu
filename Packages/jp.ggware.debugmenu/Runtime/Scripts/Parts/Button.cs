using System;

namespace ggw.DebugMenu
{
    public class Button : DebugMenuPartsBase
    {
        public override IDebugMenuPartsView View => _buttonView;
        private ButtonView _buttonView;

        public string Label => _buttonView.Text;

        public Button(string text, Action<Button> onClick)
        {
            _buttonView = new ButtonView(text);
            _buttonView.OnClicked += () => onClick?.Invoke(this);
        }
    }
}
