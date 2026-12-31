using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    public class MenuBarView : DebugMenuPartsViewBase
    {
        public override VisualElement RootVisualElement => _bar;
        private readonly ScrollView _bar;

        public MenuBarView()
        {
            _bar = new ScrollView(ScrollViewMode.Horizontal)
            {
                name = "MenuBar",
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                verticalScrollerVisibility = ScrollerVisibility.Hidden,
                touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped
            };
            _bar.AddToClassList("menu-bar");
            _bar.contentContainer.AddToClassList("menu-bar-items");
            _bar.AddManipulator(new ScrollDragManipulator(_bar));
        }
    }
}
