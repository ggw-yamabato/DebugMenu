using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    public class Separator : DebugMenuPartsBase
    {
        public override IDebugMenuPartsView View => _separatorView;
        private readonly SeparatorView _separatorView;

        public Separator()
        {
            _separatorView = new SeparatorView();
        }
    }
}
