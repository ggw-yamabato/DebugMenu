using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ggw.DebugMenu.Tests
{
    public class BuildModeRuntimeTests
    {
        private DebugMenuSetting _setting;
        private GameObject _host;

        [SetUp]
        public void SetUp()
        {
            _setting = ScriptableObject.CreateInstance<DebugMenuSetting>();
            _setting.BuildMode = DebugMenuBuildMode.Disabled;
            _host = new GameObject("Disabled debug menu");
            var system = _host.AddComponent<DebugMenuSystem>();
            typeof(DebugMenuSystem).GetField("_setting", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(system, _setting);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            DebugMenuSystem.ClearGlobalMenu();
            Object.Destroy(_host);
            Object.Destroy(_setting);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Disabled_IgnoresRegistrationNavigationAndPopups()
        {
            var content = new MenuBar();
            var panel = content.AddPanel(new Panel("Tools"));
            var global = new MenuBar();
            int events = 0;
            void Changed() => events++;
            void NavigationChanged(bool _) => events++;
            DebugMenuSystem.OnOpened += Changed;
            DebugMenuSystem.OnClosed += Changed;
            DebugMenuSystem.OnNavigationChanged += NavigationChanged;
            try
            {
                Assert.That(DebugMenuSystem.IsEnabled, Is.False);
                DebugMenuSystem.Initialize();
                DebugMenuSystem.SetContentMenu(content);
                DebugMenuSystem.SetGlobalMenu(global);
                DebugMenuSystem.ShowScreenMenu(content);
                DebugMenuSystem.ShowGlobalMenu(global);
                DebugMenuSystem.RegisterPanel(panel);
                DebugMenuSystem.SetContentMenuVisible(true);
                DebugMenuSystem.SetGlobalMenuVisible(true);
                DebugMenuSystem.ConfigureTrigger(TriggerGesture.DoubleTap);
                DebugMenuSystem.Open();
                DebugMenuSystem.Toggle();
                DebugMenuSystem.BeginNavigation();
                DebugMenuSystem.ShowPanel(panel);
                content.TogglePanel(panel);
                DebugMenuSystem.SetFont(null);
                Assert.That(DebugMenuSystem.TrySetSystemFont(), Is.False);
                Assert.That(DebugMenuSystem.ShowAlert("Alert", "Message", Changed), Is.False);
                Assert.That(DebugMenuSystem.ShowConfirm("Confirm", "Message", Changed, Changed), Is.False);
                yield return null;

                Assert.That(DebugMenuSystem.Setting, Is.Null);
                Assert.That(DebugMenuSystem.TryGetSetting(out _), Is.False);
                Assert.That(DebugMenuSystem.TryGetRootVisualElement(out _), Is.False);
                Assert.That(_host.GetComponent<UIDocument>(), Is.Null);
                Assert.That(DebugMenuSystem.IsOpen || DebugMenuSystem.IsNavigating || DebugMenuSystem.IsPopupOpen, Is.False);
                Assert.That(DebugMenuSystem.ContentMenu, Is.Null);
                Assert.That(DebugMenuSystem.GlobalMenu, Is.Null);
                Assert.That(panel.IsVisible, Is.False);
                Assert.That(panel.VisualElement.parent, Is.Null);
                Assert.That(content.VisualElement.parent, Is.Null);
                Assert.That(global.VisualElement.parent, Is.Null);
                DebugMenuSystem.EndNavigation();
                DebugMenuSystem.Close();
                Assert.That(events, Is.Zero);
            }
            finally
            {
                DebugMenuSystem.OnOpened -= Changed;
                DebugMenuSystem.OnClosed -= Changed;
                DebugMenuSystem.OnNavigationChanged -= NavigationChanged;
            }
        }

        [Test]
        public void Disabled_DoesNotCarryTriggerOrVisibilityIntoLaterInitialization()
        {
            DebugMenuSystem.Close();
            DebugMenuSystem.ConfigureTrigger(TriggerGesture.Disabled);
            DebugMenuSystem.SetGlobalMenu(new MenuBar());
            _setting.BuildMode = DebugMenuBuildMode.EditorAndDevelopment;
            Assert.That(DebugMenuSystem.IsEnabled, Is.True);
            Assert.That(_host.GetComponent<UIDocument>(), Is.Null);
            DebugMenuSystem.SetContentMenu(new MenuBar());
            Assert.That(DebugMenuSystem.IsOpen, Is.True);
            Assert.That(DebugMenuSystem.GlobalMenu, Is.Not.Null);
            Assert.That(DebugMenuSystem.GlobalMenu.VisualElement.childCount, Is.Zero);
            DebugMenuSystem.Close();
            Assert.That(DebugMenuSystem.TryGetRootVisualElement(out var root), Is.True);
            Assert.That(root.Q(className: "menu-trigger"), Is.Not.Null);
        }
    }
}
