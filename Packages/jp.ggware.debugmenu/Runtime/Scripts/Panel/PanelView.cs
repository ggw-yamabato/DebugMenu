using System;
using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    /// <summary>
    /// パネルの見出し、閉じる操作とスクロール可能な項目を表示する。
    /// </summary>
    public class PanelView : DebugMenuPartsViewBase, IPartsContainerView
    {
        public override VisualElement RootVisualElement => _panel;
        private VisualElement _panel;
        private VisualElement _header;
        private UnityEngine.UIElements.ScrollView _scrollView;
        private VisualElement _scrollViewContent;

        public event Action BackButtonClicked;
        public event Action CloseButtonClicked;

        public PanelView() : this("") { }

        public PanelView(string title)
        {
            _header = CreateHeader(title);
            _scrollView = CreateScrollView();

            _scrollViewContent = new VisualElement
            {
                name = "ScrollViewContent" // USS の ID を指定
            };
            _scrollViewContent.AddToClassList("panel-scroll-view-content");

            _scrollView.Add(_scrollViewContent);

            _panel = CreatePanelBase();
            // 幅の下限を計測に含める。画面自体が狭い場合は max-width を優先する。
            var guide = new VisualElement { pickingMode = PickingMode.Ignore };
            guide.AddToClassList("panel-width-guide");
            _panel.Add(guide);
            _panel.Add(_header);
            _panel.Add(_scrollView);
            _panel.Add(new PanelResizeHandle());
        }

        private VisualElement CreatePanelBase()
        {
            var panel = new VisualElement
            {
                name = "Panel"
            };

            panel.AddToClassList("panel");
            return panel;
        }

        private VisualElement CreateHeader(string title)
        {
            var header = new VisualElement
            {
                name = "Header"
            };
            header.AddToClassList("panel-header");

            var backButton = new UnityEngine.UIElements.Button(() => BackButtonClicked?.Invoke())
            {
                name = "BackButton"
            };
            backButton.AddToClassList("menu-control");
            backButton.AddToClassList("back-button");

            var titleLabel = new UnityEngine.UIElements.Label(title)
            {
                name = "Title"
            };
            titleLabel.AddToClassList("panel-title");

            var closeButton = new UnityEngine.UIElements.Button(() => CloseButtonClicked?.Invoke())
            {
                name = "CloseButton"
            };
            closeButton.AddToClassList("menu-control");
            closeButton.AddToClassList("close-button");

            header.Add(backButton);
            header.Add(titleLabel);
            header.Add(closeButton);

            return header;
        }

        private ScrollView CreateScrollView()
        {
            var scrollView = new ScrollView
            {
                name = "ScrollView"
            };

            scrollView.AddManipulator(new ScrollDragManipulator(scrollView));
            scrollView.AddToClassList("panel-scroll-view");
            return scrollView;
        }

        internal PanelFilter AddFilter(PartsContainer items)
        {
            var filter = new PanelFilter(_panel, _scrollView, items);
            _panel.Insert(_panel.IndexOf(_scrollView), filter);
            return filter;
        }

        internal void SetBackVisible(bool visible)
        {
            _header.Q("BackButton").style.visibility = visible ? Visibility.Visible : Visibility.Hidden;
        }

        void IPartsContainerView.AddElement(VisualElement element)
        {
            _scrollViewContent.Add(element);
        }

    }
}
