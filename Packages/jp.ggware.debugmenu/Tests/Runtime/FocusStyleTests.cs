using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ggw.DebugMenu.Tests
{
    public class FocusStyleTests : MenuTestFixture
    {
        [UnityTest]
        public IEnumerator MenuBar_RendersLabelAfterReopening()
        {
            var button = Menu.AddButton("Home Tools", null).VisualElement;
            var label = button.Q<UnityEngine.UIElements.Label>();
            var settings = Object.FindAnyObjectByType<DebugMenuSystem>().GetComponent<UIDocument>().panelSettings;
            var previous = settings.targetTexture;
            var clear = settings.clearColor;
            var color = settings.colorClearValue;
            var target = new RenderTexture(512, 256, 24);
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                settings.targetTexture = target;
                settings.clearColor = true;
                settings.colorClearValue = Color.black;
                yield return null;
                DebugMenuSystem.Close();
                yield return null;
                DebugMenuSystem.Open();
                yield return null;
                yield return null;

                Assert.That(label.resolvedStyle.unityTextGenerator, Is.EqualTo(TextGeneratorType.Standard));
                // ボタンの寸法や色が正しくても、文字だけが描画されない場合を検出する。
                var active = RenderTexture.active;
                try
                {
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                }
                finally
                {
                    RenderTexture.active = active;
                }
                int bright = 0;
                foreach (var pixel in image.GetPixels32())
                    if (pixel.r > 160 && pixel.g > 160 && pixel.b > 160) bright++;
                Assert.That(bright, Is.GreaterThan(10), "No text drawn on the menu bar");
            }
            finally
            {
                settings.targetTexture = previous;
                settings.clearColor = clear;
                settings.colorClearValue = color;
                Object.Destroy(image);
                Object.Destroy(target);
            }
        }

        [UnityTest]
        public IEnumerator Focus_MovesBetweenControlsWithoutChangingLayout()
        {
            var global = new MenuBar();
            var home = global.AddButton("Home", null);
            DebugMenuSystem.SetGlobalMenu(global);
            var panel = OpenPanel();
            var button = panel.AddButton("Run", null);
            var check = panel.AddCheckBox("Enabled", true, null);
            panel.AddValue("Count", 0, 10, 5, null);
            panel.AddListBox("Mode", new[] { "Default" });
            panel.AddColorPicker("Tint", Color.white);
            var group = panel.AddGroup("Options");
            var controls = new[]
            {
                Menu.FindItem("Tools").VisualElement,
                button.VisualElement,
                check.VisualElement,
                panel.VisualElement.Q<Slider>(),
                group.VisualElement.Q(className: "group-toggle-button"),
                panel.VisualElement.Q("CloseButton"),
                home.VisualElement
            };
            yield return null;
            yield return null;

            var normalFill = button.VisualElement.resolvedStyle.backgroundColor;
            Assert.That(normalFill.a, Is.Positive);
            Assert.That(normalFill, Is.Not.EqualTo(home.VisualElement.resolvedStyle.backgroundColor));
            foreach (var trigger in new[] { "combo-trigger", "color-trigger" })
                Assert.That(panel.VisualElement.Q(className: trigger).resolvedStyle.backgroundColor, Is.Not.EqualTo(normalFill));
            VisualElement previous = null;
            foreach (var control in controls)
            {
                var rect = control.layout;
                control.Focus();
                yield return null;
                Assert.That(control.resolvedStyle.borderLeftWidth, Is.Positive, control.name);
                Assert.That(control.resolvedStyle.borderLeftColor.a, Is.Positive, control.name);
                Assert.That(control.resolvedStyle.backgroundColor.a, Is.Positive, control.name);
                if (control == button.VisualElement)
                    Assert.That(control.resolvedStyle.backgroundColor, Is.Not.EqualTo(normalFill));
                Assert.That(control.layout, Is.EqualTo(rect), control.name);
                if (previous != null)
                    Assert.That(previous.resolvedStyle.borderLeftColor.a, Is.Zero, previous.name);
                previous = control;
            }
        }

        [UnityTest]
        public IEnumerator ValueDisplay_MatchesPickerFieldsAndRestoresColorsAfterFocus()
        {
            var panel = OpenPanel();
            panel.AddValue("Speed", 0f, 1f, 0.5f, null);
            panel.AddListBox("Mode", new[] { "Default" });
            panel.AddColorPicker("Tint", Color.white);
            var view = panel.VisualElement;
            var display = view.Q(className: "value-display");
            var value = display.Q(className: "value-text");
            yield return null;
            yield return null;

            var fill = value.resolvedStyle.backgroundColor;
            var border = value.resolvedStyle.borderLeftColor;
            Assert.That(fill.a, Is.Positive);
            Assert.That(border.a, Is.Positive);
            foreach (var name in new[] { "combo-trigger", "color-trigger" })
            {
                var field = view.Q(className: name);
                Assert.That(field.resolvedStyle.backgroundColor, Is.EqualTo(fill), name);
                Assert.That(field.resolvedStyle.borderLeftColor, Is.EqualTo(border), name);
            }

            display.Focus();
            yield return null;
            Assert.That(value.resolvedStyle.backgroundColor, Is.Not.EqualTo(fill));
            Assert.That(value.resolvedStyle.borderLeftColor, Is.Not.EqualTo(border));
            view.Q<Slider>().Focus();
            yield return null;
            Assert.That(value.resolvedStyle.backgroundColor, Is.EqualTo(fill));
            Assert.That(value.resolvedStyle.borderLeftColor, Is.EqualTo(border));
        }

        [UnityTest]
        public IEnumerator PrimaryPress_ChangesFillWithoutHidingFocusRing()
        {
            var button = Menu.AddButton("Run", null).VisualElement;
            yield return null;
            button.Focus();
            yield return null;
            var ring = button.resolvedStyle.borderLeftColor;
            var fill = button.resolvedStyle.backgroundColor;
            var center = button.worldBound.center;
            using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = center }))
                Send(button, down);
            yield return null;
            var pressed = button.resolvedStyle.backgroundColor;
            Assert.That(pressed, Is.Not.EqualTo(fill));
            Assert.That(button.resolvedStyle.borderLeftColor, Is.EqualTo(ring));

            using (var up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = center }))
                Send(button, up);
            yield return null;
            Assert.That(button.resolvedStyle.backgroundColor, Is.Not.EqualTo(pressed));
        }
    }
}
