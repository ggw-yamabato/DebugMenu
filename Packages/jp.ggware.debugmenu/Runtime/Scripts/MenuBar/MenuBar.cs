using System;
using System.Collections.Generic;

namespace ggw.DebugMenu
{
    /// <summary>
    /// コンテンツまたはグローバルのメニューバー
    /// </summary>
    public class MenuBar : MenuBase
    {
        private readonly Dictionary<Panel, Button> _buttons = new();

        internal override IEnumerable<Panel> Panels => _buttons.Keys;

        public MenuBar() : base(new MenuBarView())
        {
        }

        /// <summary>親のないパネルを登録する。同じパネルを複数のバーで共有できる。</summary>
        public Panel AddPanel(Panel panel)
        {
            if (panel == null) throw new ArgumentNullException(nameof(panel));
            if (panel.ParentPanel != null)
                throw new InvalidOperationException("A child panel cannot be added to a menu bar.");

            if (_buttons.ContainsKey(panel) == false)
            {
                if (IsActive) DebugMenuSystem.RegisterPanel(panel);
                _buttons.Add(panel, AddButton(panel.Name, _ => TogglePanel(panel)));
                panel.MenuBarCount++;
            }
            return panel;
        }

        public void TogglePanel(Panel panel)
        {
            if (!IsActive || !_buttons.TryGetValue(panel, out var button))
            {
                return;
            }
            if (panel.IsVisible)
            {
                DebugMenuSystem.HidePanel(panel);
            }
            else
            {
                DebugMenuSystem.ShowPanel(panel, button.VisualElement);
            }
        }

        public void RemovePanel(Panel panel)
        {
            if (_buttons.Remove(panel, out var button))
            {
                panel.MenuBarCount--;
                RemoveItem(button);
                if (IsActive) DebugMenuSystem.ReleaseMenuPanel(panel);
            }
        }
    }
}
