using UnityEngine;
using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    public class GroupView : DebugMenuPartsViewBase, IPartsContainerView
    {
        public override VisualElement RootVisualElement => _container;
        private readonly VisualElement _container;
        private readonly VisualElement _contentContainer;
        private readonly UnityEngine.UIElements.Button _toggleButton;
        private readonly VisualElement _toggleIcon;
        private bool _isExpanded;
        private bool? _expandedBeforeFilter;
        internal string Title => _toggleButton.text;

        public GroupView(string groupName)
        {
            _container = new VisualElement();
            _container.AddToClassList("group-container");

            var toggleContainer = new VisualElement();
            toggleContainer.AddToClassList("group-toggle-container");
            BindPointerCursor(toggleContainer);

            _toggleIcon = new VisualElement();
            _toggleIcon.AddToClassList("group-toggle-icon");
            _toggleIcon.AddToClassList("collapsed"); // 初期状態は閉じている

            _toggleButton = new UnityEngine.UIElements.Button(() => SetExpanded(!_isExpanded))
            {
                text = groupName
            };
            _toggleButton.AddToClassList("menu-control");
            _toggleButton.AddToClassList("group-toggle-button");
            BindPointerCursor(_toggleButton);

            toggleContainer.Add(_toggleIcon); // アイコンをコンテナに追加
            toggleContainer.Add(_toggleButton); // ボタンをコンテナに追加

            _contentContainer = new VisualElement();
            _contentContainer.AddToClassList("group-content-container");
            _contentContainer.style.display = DisplayStyle.None;

            _container.Add(toggleContainer); // トグルコンテナを追加
            _container.Add(_contentContainer);
        }

        internal void SetFiltering(bool filtering)
        {
            if (filtering)
            {
                _expandedBeforeFilter ??= _isExpanded;
                SetExpanded(true);
            }
            else if (_expandedBeforeFilter.HasValue)
            {
                SetExpanded(_expandedBeforeFilter.Value);
                _expandedBeforeFilter = null;
            }
        }

        private void SetExpanded(bool expanded)
        {
            _isExpanded = expanded;
            _contentContainer.style.display = expanded ? DisplayStyle.Flex : DisplayStyle.None;
            _toggleIcon.EnableInClassList("expanded", expanded);
            _toggleIcon.EnableInClassList("collapsed", !expanded);
        }

        public void AddElement(VisualElement element)
        {
            _contentContainer.Add(element);
        }

        private static void BindPointerCursor(VisualElement element)
        {
            // メニュー登録前に作ったグループにも、表示先の設定を適用する。
            StyleCursor? previous = null;
            element.RegisterCallback<AttachToPanelEvent>(_ =>
            {
                if (!DebugMenuSystem.TryGetSetting(out var setting) || setting.PointerCursorTexture == null) return;

                previous = element.style.cursor;
                element.style.cursor = new StyleCursor(new UnityEngine.UIElements.Cursor
                {
                    texture = setting.PointerCursorTexture,
                    hotspot = setting.PointerCursorHotspot
                });
            });
            element.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                if (!previous.HasValue) return;
                element.style.cursor = previous.Value;
                previous = null;
            });
        }
    }
}
