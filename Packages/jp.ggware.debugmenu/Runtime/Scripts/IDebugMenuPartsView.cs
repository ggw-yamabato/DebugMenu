using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    public interface IDebugMenuPartsView
    {
        VisualElement RootVisualElement { get; }
        string Name { get; }
        void Show();
        void Hide();
    }

    public abstract class DebugMenuPartsViewBase : IDebugMenuPartsView
    {
        public abstract VisualElement RootVisualElement { get; }

        internal event System.Action FilterTextChanged;

        internal void NotifyFilterTextChanged() => FilterTextChanged?.Invoke();

        internal void SetFilterText(TextElement label, string text)
        {
            if (label.text == text) return;
            label.text = text;
            NotifyFilterTextChanged();
        }

        public string Name
        {
            get => RootVisualElement.name;
            set => RootVisualElement.name = value;
        }

        public void Show()
        {
            RootVisualElement.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            RootVisualElement.style.display = DisplayStyle.None;
        }
    }
}
