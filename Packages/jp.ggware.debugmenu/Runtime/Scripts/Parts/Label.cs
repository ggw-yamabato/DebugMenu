using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    public class Label : DebugMenuPartsBase
    {
        public override IDebugMenuPartsView View => _labelView;
        private readonly LabelView _labelView;

        public string Text
        {
            get => _labelView.Text;
            set => _labelView.Text = value;
        }

        public Label(string text)
        {
            _labelView = new LabelView(text);
        }
    }
}
