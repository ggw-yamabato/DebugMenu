using UnityEngine;

namespace ggw.DebugMenu.Samples
{
    public class BasicMenu : MonoBehaviour
    {
        private MenuBar _menu;

        private void Start()
        {
            if (!DebugMenuSystem.IsEnabled) return;
            _menu = new MenuBar();
            var tools = new Panel("Tools");
            tools.AddButton("Log message", _ => Debug.Log("Hello from DebugMenu!"));
            tools.AddCheckBox("Show details", false, value => Debug.Log($"Show details: {value}"));
            _menu.AddPanel(tools);
            DebugMenuSystem.SetContentMenu(_menu);
        }

        private void OnDestroy()
        {
            DebugMenuSystem.ClearContentMenu(_menu);
        }
    }
}
