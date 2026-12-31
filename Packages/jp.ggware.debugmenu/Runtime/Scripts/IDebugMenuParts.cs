using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    public interface IDebugMenuParts
    {
        string Name { get; }
        IDebugMenuPartsView View { get; }
        VisualElement VisualElement { get; }
    }

    public abstract class DebugMenuPartsBase : IDebugMenuParts
    {
        public abstract IDebugMenuPartsView View { get; }

        public string Name
        {
            get => VisualElement.name;
            set => VisualElement.name = value;
        }

        public VisualElement VisualElement => View.RootVisualElement;
    }
}
