using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    public class LabelView : DebugMenuPartsViewBase
    {
        public override VisualElement RootVisualElement => _label;
        private UnityEngine.UIElements.Label _label;

        public string Text
        {
            get => _label.text;
            set => SetFilterText(_label, value);
        }

        public LabelView(string text)
        {
            _label = new UnityEngine.UIElements.Label
            {
                text = text
            };

            _label.AddToClassList("label");
        }
    }
}
