using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using UILabel = UnityEngine.UIElements.Label;

namespace ggw.DebugMenu.Tests
{
    public class FontSizeTests
    {
        private GameObject _host;
        private DebugMenuSetting _settings;
        private static readonly MenuFontSize[] Sizes = (MenuFontSize[])Enum.GetValues(typeof(MenuFontSize));

        private VisualElement Initialize(MenuFontSize size)
        {
            _settings = ScriptableObject.CreateInstance<DebugMenuSetting>();
            _settings.FontSizePreset = size;
            _host = new GameObject("Font size test");
            var system = _host.AddComponent<DebugMenuSystem>();
            // プロジェクトの設定アセットを書き換えず、シーン固有の設定として初期化する。
            typeof(DebugMenuSystem).GetField("_setting", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(system, _settings);
            DebugMenuSystem.Open();
            Assert.That(DebugMenuSystem.Setting, Is.SameAs(_settings));
            Assert.That(DebugMenuSystem.TryGetRootVisualElement(out var root), Is.True);
            root.style.position = Position.Absolute;
            root.style.width = 420;
            root.style.height = 640;
            return root;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            DebugMenuSystem.ClearGlobalMenu();
            Object.Destroy(_host);
            Object.Destroy(_settings);
            yield return null;
        }

        [Test]
        public void LegacyFontSize_DoesNotChangeDefault()
        {
            _settings = ScriptableObject.CreateInstance<DebugMenuSetting>();
            JsonUtility.FromJsonOverwrite("{\"FontSize\":20}", _settings);
            Assert.That(_settings.FontSizePreset, Is.EqualTo(MenuFontSize.Size12));
        }

        [UnityTest]
        public IEnumerator LargestPreset_KeepsNumberEditorAboveValueOnSmallScreen()
        {
            var root = Initialize(MenuFontSize.Size20);
            root.style.width = 200;
            root.style.height = 200;
            var menu = new MenuBar();
            var panel = menu.AddPanel(new Panel("Tools"));
            panel.AddButton("First", null);
            panel.AddValue("Count", 0, 10, 5, null);
            DebugMenuSystem.SetContentMenu(menu);
            menu.TogglePanel(panel);
            DebugMenuSystem.BeginNavigation();
            yield return null;
            yield return null;
            var value = root.Q(className: "value-display");
            panel.VisualElement.Q<ScrollView>().ScrollTo(value);
            yield return null;
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = value;
                value.SendEvent(submit);
            }
            yield return null;
            yield return null;
            var popup = root.Q(className: "value-input-popup");
            Assert.That(popup.worldBound.yMin, Is.GreaterThanOrEqualTo(root.worldBound.yMin));
            Assert.That(popup.worldBound.yMax, Is.LessThanOrEqualTo(value.worldBound.yMin));
            Assert.That(popup.Q<TextField>().resolvedStyle.fontSize, Is.EqualTo(26));
            Assert.That(popup.Q(className: "popup-confirm").worldBound.xMax, Is.LessThanOrEqualTo(root.worldBound.xMax));
        }

        [UnityTest]
        public IEnumerator Preset_AppliesToBarsPanelAndPopup([ValueSource(nameof(Sizes))] MenuFontSize size)
        {
            var root = Initialize(size);
            var menu = new MenuBar();
            var global = new MenuBar();
            var home = global.AddButton("Home", null).VisualElement;
            var panel = menu.AddPanel(new Panel("Tools"));
            panel.AddLabel("Actions");
            var run = panel.AddButton("Run", null).VisualElement;
            var check = panel.AddCheckBox("Enabled", true, null);
            panel.AddValue("Count", 0, 10, 3, null);
            DebugMenuSystem.SetGlobalMenu(global);
            DebugMenuSystem.SetContentMenu(menu);
            menu.TogglePanel(panel);
            yield return null;
            yield return null;
            float px = (int)size;
            foreach (var item in new VisualElement[] { menu.VisualElement.Q<UILabel>(), home.Q<UILabel>(),
                         run.Q<UILabel>(), check.VisualElement, root.Q<TextField>(), root.Q(className: "value-label"),
                         root.Q(className: "value-text") })
                Assert.That(item.resolvedStyle.fontSize, Is.EqualTo(px), item.name);
            var heading = panel.VisualElement.Q<UILabel>(className: "label");
            Assert.That(heading.resolvedStyle.fontSize, Is.EqualTo(Mathf.Max(10, px - 1)));
            Assert.That(heading.resolvedStyle.unityFontStyleAndWeight, Is.EqualTo(FontStyle.Bold));
            Assert.That(home.layout.height, Is.GreaterThan(menu.VisualElement.layout.height));
            Assert.That(root.Q<TextField>().layout.height, Is.EqualTo(menu.VisualElement.layout.height).Within(1));
            var label = home.Q<UILabel>();
            var text = label.MeasureTextSize(label.text, 0, VisualElement.MeasureMode.Undefined,
                0, VisualElement.MeasureMode.Undefined);
            Assert.That(label.contentRect.height, Is.GreaterThanOrEqualTo(text.y - 1));

            DebugMenuSystem.Close();
            DebugMenuSystem.Open();
            DebugMenuSystem.ShowAlert("Notice", "Message");
            yield return null;
            yield return null;
            Assert.That(root.Q(className: "popup-confirm").resolvedStyle.fontSize, Is.EqualTo(px));
            Assert.That(root.Q(className: "popup-message").resolvedStyle.fontSize, Is.EqualTo(px + 2));
            Assert.That(root.Q(className: "popup-title").resolvedStyle.fontSize, Is.EqualTo(px + 3));
        }
    }
}
