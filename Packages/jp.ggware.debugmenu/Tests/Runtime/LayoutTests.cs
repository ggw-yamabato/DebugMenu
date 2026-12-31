using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ggw.DebugMenu.Tests
{
    public class LayoutTests : MenuTestFixture
    {
        private void SetSize(int width, int height)
        {
            Root.style.position = Position.Absolute;
            Root.style.width = width;
            Root.style.height = height;
        }

        private static void AssertInside(VisualElement parent, VisualElement child)
        {
            var bounds = parent.worldBound;
            var rect = child.worldBound;
            Assert.That(rect.width, Is.Positive);
            Assert.That(rect.height, Is.Positive);
            Assert.That(rect.xMin, Is.GreaterThanOrEqualTo(bounds.xMin - 0.5f));
            Assert.That(rect.yMin, Is.GreaterThanOrEqualTo(bounds.yMin - 0.5f));
            Assert.That(rect.xMax, Is.LessThanOrEqualTo(bounds.xMax + 0.5f));
            Assert.That(rect.yMax, Is.LessThanOrEqualTo(bounds.yMax + 0.5f));
        }

        [UnityTest]
        public IEnumerator BothBars_KeepNaturalButtonWidthsAndClipToTheViewport()
        {
            SetSize(320, 360);
            var global = new MenuBar();
            DebugMenuSystem.SetGlobalMenu(global);
            foreach (var bar in new[] { Menu, global })
            {
                bar.AddButton("Home", null);
                bar.AddButton("Performance Settings and Profiling Options", null);
                bar.AddButton("Tools", null);
            }
            yield return null;
            yield return null;

            var hide = Root.Q(className: "menu-hide");
            var bottom = global.VisualElement;
            AssertInside(Root, hide);
            AssertInside(Root, bottom);
            Assert.That(hide.worldBound.xMax, Is.LessThanOrEqualTo(bottom.worldBound.xMin));
            Assert.That(hide.layout.width, Is.EqualTo(hide.layout.height).Within(1));
            Assert.That(bottom.layout.height, Is.EqualTo(hide.layout.height).Within(1));
            Assert.That(bottom.layout.height, Is.GreaterThan(Menu.VisualElement.layout.height));
            Assert.That(bottom[0].layout.height, Is.EqualTo(bottom.layout.height).Within(1));

            foreach (var bar in new[] { Menu, global })
            {
                var row = (ScrollView)bar.VisualElement;
                AssertInside(row.parent, row);
                Assert.That(row.horizontalScroller.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
                Assert.That(row.verticalScroller.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
                foreach (var button in row.Children())
                {
                    AssertInside(row.contentContainer, button);
                    var label = button.Q<UnityEngine.UIElements.Label>();
                    AssertInside(button, label);
                    Assert.That(label.isElided, Is.False);
                    var size = label.MeasureTextSize(label.text, 0, VisualElement.MeasureMode.Undefined,
                        0, VisualElement.MeasureMode.Undefined);
                    Assert.That(label.contentRect.height, Is.GreaterThanOrEqualTo(size.y - 1f));
                }
            }
        }

        [UnityTest]
        public IEnumerator PanelControls_AlignWithTheFilterAndShareItsHeight()
        {
            SetSize(320, 640);
            var panel = OpenPanel();
            var button = panel.AddButton("Open", null);
            var check = panel.AddCheckBox("Enabled", true, null);
            panel.AddValue("Count", 0, 10, 5, null);
            panel.AddListBox("Mode", new[] { "Default" });
            panel.AddColorPicker("Tint", Color.white);
            panel.AddGroup("Settings");
            yield return null;
            yield return null;
            var view = panel.VisualElement;
            var bounds = view.Q(className: "panel-filter-field").worldBound;
            Assert.That(bounds.height, Is.Positive);
            foreach (var control in new[] { button.VisualElement, check.VisualElement,
                         view.Q(className: "combo-trigger"), view.Q(className: "color-trigger") })
            {
                Assert.That(control.worldBound.xMin, Is.EqualTo(bounds.xMin).Within(1));
                Assert.That(control.worldBound.xMax, Is.EqualTo(bounds.xMax).Within(1));
                Assert.That(control.worldBound.height, Is.EqualTo(bounds.height).Within(1));
            }
            foreach (var css in new[] { "value-slider", "value-display", "group-toggle-button" })
                Assert.That(view.Q(className: css).worldBound.height, Is.EqualTo(bounds.height).Within(1), css);
        }

        [UnityTest]
        public IEnumerator LongPanel_KeepsHeaderControlsAndSliderUsableOnResize()
        {
            var parent = OpenPanel();
            var child = new Panel("Performance Settings and Profiling Options");
            parent.AddChildPanel("Settings", child);
            child.AddValue("Count", 0, 10, 5, null);
            for (int i = 0; i < 30; i++) child.AddButton($"Item {i}", null);
            DebugMenuSystem.ShowPanel(child);
            var panel = child.VisualElement;
            var header = panel.Q("Header");
            var title = header.Q("Title");
            var back = header.Q("BackButton");
            var close = header.Q("CloseButton");

            foreach (var (width, expected) in new[] { (1920, 240), (1280, 240), (640, 240), (375, 240), (320, 240), (200, 200) })
            {
                SetSize(width, 360);
                yield return null;
                yield return null;
                AssertInside(Root, panel);
                Assert.That(panel.layout.width, Is.EqualTo(expected).Within(1));
                AssertInside(panel, header);
                AssertInside(header, title);
                AssertInside(header, back);
                AssertInside(header, close);
                Assert.That(back.worldBound.xMax, Is.LessThanOrEqualTo(title.worldBound.xMin));
                Assert.That(title.worldBound.xMax, Is.LessThanOrEqualTo(close.worldBound.xMin));
                Assert.That(panel.Q<ScrollView>().verticalScroller.highValue, Is.Positive);
                Assert.That(panel.Q<Slider>().layout.width, Is.GreaterThan(80));
            }
        }

        [UnityTest]
        public IEnumerator ValuePopup_FitsAtBottomRightAndRepositionsOnResize()
        {
            SetSize(200, 200);
            var panel = OpenPanel();
            panel.AddButton("First", null);
            panel.AddButton("Second", null);
            panel.AddValue("Count", 0, 10, 5, null);
            var display = panel.VisualElement.Q(className: "value-display");
            yield return null;
            yield return null;
            // 下部のシステムボタンで一覧が短くなるため、右下の項目までスクロールする。
            var scroll = panel.VisualElement.Q<ScrollView>();
            scroll.ScrollTo(display);
            yield return null;
            yield return null;
            AssertInside(scroll.contentViewport, display);
            Assert.That(display.worldBound.yMax, Is.LessThanOrEqualTo(Root.Q(className: "menu-hide").worldBound.yMin));
            var frame = display.Q(className: "value-text");
            AssertInside(display, frame);
            Assert.That(frame.worldBound.height, Is.LessThan(display.worldBound.height));
            Assert.That(frame.worldBound.xMin, Is.GreaterThan(display.worldBound.xMin));
            Assert.That(Root.panel.Pick(frame.worldBound.center), Is.SameAs(display));
            // 枠の外側からも数値入力を開ける。
            var center = new Vector2(display.worldBound.center.x, display.worldBound.yMin + 1);
            Assert.That(frame.worldBound.Contains(center), Is.False);
            Assert.That(Root.panel.Pick(center), Is.SameAs(display));
            using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = center }))
                Send(display, down);
            using (var up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = center }))
                Send(display, up);
            yield return null;
            yield return null;
            var popup = Root.Q(className: "value-input-popup");
            Assert.That(popup, Is.Not.Null);
            AssertInside(Root, popup);
            Assert.That(popup.worldBound.yMax, Is.LessThanOrEqualTo(display.worldBound.yMin));

            SetSize(1280, 720);
            yield return null;
            yield return null;
            AssertInside(Root, popup);
            Assert.That(popup.worldBound.yMin, Is.GreaterThanOrEqualTo(display.worldBound.yMax));
            Assert.That(popup.worldBound.xMin, Is.EqualTo(display.worldBound.xMin).Within(1));
        }
    }
}
