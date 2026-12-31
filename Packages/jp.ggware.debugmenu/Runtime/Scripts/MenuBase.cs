using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    /// <summary>
    /// メニューの項目と表示ツリーへの登録を管理する。
    /// </summary>
    public abstract class MenuBase : DebugMenuPartsBase
    {
        public override IDebugMenuPartsView View => _view;
        private readonly List<IDebugMenuParts> _items = new();
        protected IDebugMenuPartsView _view;
        private VisualElement _container;
        private bool _visible = true;

        internal bool IsActive => _container != null && _visible && DebugMenuSystem.IsOpen;
        internal virtual IEnumerable<Panel> Panels => Array.Empty<Panel>();

        // 引数なしのコンストラクタを隠蔽
        private MenuBase()
        {
        }

        protected MenuBase(IDebugMenuPartsView menuView)
        {
            if (menuView == null)
            {
                throw new ArgumentNullException(nameof(menuView));
            }

            _view = menuView;
        }

        protected void AddItem(IDebugMenuParts item)
        {
            _items.Add(item);
            _view.RootVisualElement.Add(item.View.RootVisualElement);
            if (_items.Count == 1) UpdateBarDisplay();
        }

        protected void RemoveItem(IDebugMenuParts item)
        {
            if (_items.Remove(item))
            {
                item.VisualElement.RemoveFromHierarchy();
                if (_items.Count == 0) UpdateBarDisplay();
            }
        }

        public IDebugMenuParts FindItem(string name)
        {
            return _items.FirstOrDefault(item => item.Name == name);
        }

        public Button AddButton(string name, Action<Button> onClick)
        {
            var button = new Button(name, onClick);
            AddItem(button);
            return button;
        }

        internal void Attach(VisualElement container)
        {
            _container = container;
            container.Add(VisualElement);
            UpdateVisibility();
        }

        internal void Detach()
        {
            if (_container == null) return;
            _container.style.display = DisplayStyle.None;
            _container = null;
            VisualElement.RemoveFromHierarchy();
            foreach (var panel in Panels)
                DebugMenuSystem.ReleaseMenuPanel(panel);
        }

        public void Show()
        {
            _visible = true;
            _view.Show();
            UpdateVisibility();
        }

        public void Hide()
        {
            _visible = false;
            _view.Hide();
            UpdateVisibility();
        }

        private void UpdateBarDisplay()
        {
            if (_container == null) return;
            // 下部は項目を隠してもバーを残す。上部は項目があるときだけ高さを確保する。
            bool visible = this == DebugMenuSystem.GlobalMenu
                ? DebugMenuSystem.IsOpen
                : IsActive && _items.Count > 0;
            _container.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        internal void UpdateVisibility()
        {
            if (_container == null) return;
            UpdateBarDisplay();
            foreach (var panel in Panels)
            {
                if (IsActive) DebugMenuSystem.RegisterPanel(panel);
                else DebugMenuSystem.ReleaseMenuPanel(panel);
            }
        }
    }
}
