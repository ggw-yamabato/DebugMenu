using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    public class SeparatorView : DebugMenuPartsViewBase
    {
        public override VisualElement RootVisualElement => _separator;
        private VisualElement _separator;

        public SeparatorView()
        {
            _separator = new VisualElement();
            _separator.AddToClassList("separator");
        }
    }
}
