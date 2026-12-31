using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ggw.DebugMenu.Tests
{
    public abstract class MenuTestFixture
    {
        private GameObject _host;
        protected MenuBar Menu { get; private set; }
        protected VisualElement Root { get; private set; }

        [SetUp]
        public void SetUpMenu()
        {
            _host = new GameObject("DebugMenu test host");
            _host.AddComponent<DebugMenuSystem>();
            // 導入先の起動設定にかかわらず、操作テストは表示状態から始める。
            DebugMenuSystem.Open();
            Menu = new MenuBar();
            DebugMenuSystem.SetContentMenu(Menu);
            Assert.That(DebugMenuSystem.TryGetRootVisualElement(out var root), Is.True);
            Root = root;
        }

        [UnityTearDown]
        public IEnumerator TearDownMenu()
        {
            DebugMenuSystem.ClearGlobalMenu();
            Object.Destroy(_host);
            yield return null;
        }

        protected Panel OpenPanel()
        {
            var panel = Menu.AddPanel(new Panel("Tools"));
            Menu.TogglePanel(panel);
            return panel;
        }

        // UI Toolkit を経由して実際のイベントハンドラーを呼び出す。
        protected static void Click(VisualElement element, int button = 0)
        {
            using var click = ClickEvent.GetPooled(new Event { type = EventType.MouseUp, button = button });
            Send(element, click);
        }

        protected static void Submit(VisualElement element)
        {
            using var submit = NavigationSubmitEvent.GetPooled();
            Send(element, submit);
        }

        protected static void Send(VisualElement element, EventBase evt)
        {
            evt.target = element;
            element.SendEvent(evt);
        }
    }
}
