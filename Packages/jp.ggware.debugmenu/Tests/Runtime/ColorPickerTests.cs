using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using UILabel = UnityEngine.UIElements.Label;

namespace ggw.DebugMenu.Tests
{
    public class ColorPickerTests : MenuTestFixture
    {
        private TextField Code => Root.Q<TextField>(className: "color-hex");
        private VisualElement Ok => Root.Q(className: "popup-confirm");
        private VisualElement Focused => Root.focusController.focusedElement as VisualElement;
        private Slider Channel(string name) => Root.Q<Slider>(name);
        private static VisualElement Trigger(ColorPicker item) => item.VisualElement.Q("ColorTrigger");

        [Test]
        public void ProgrammaticChange_ClampsAndUpdatesWithoutOpening()
        {
            var changes = new List<Color>();
            var item = new Group("Settings").AddColorPicker("Tint", Color.clear, changes.Add);
            Assert.That(changes, Is.Empty);
            item.Value = new Color(-1f, 0f, 2f, 1f);
            item.Value = Color.blue;
            Assert.That(item.Value, Is.EqualTo(Color.blue));
            Assert.That(Trigger(item).Q<UILabel>().text, Is.EqualTo("#0000FFFF"));
            CollectionAssert.AreEqual(new[] { Color.blue }, changes);
            Assert.That(DebugMenuSystem.IsPopupOpen, Is.False);
        }

        [UnityTest]
        public IEnumerator Hex_UpdatesPreviewButOnlyNotifiesAfterConfirmation()
        {
            var changes = new List<Color>();
            var item = OpenPanel().AddColorPicker("Tint", Color.red, color =>
            {
                Assert.That(DebugMenuSystem.IsPopupOpen, Is.False);
                changes.Add(color);
            });
            yield return null;
            Click(Trigger(item));
            yield return null;
            Assert.That(Root.Q<UILabel>(className: "popup-title").text, Is.EqualTo("Tint"));
            Assert.That(Code.value, Is.EqualTo("#FF0000FF"));
            Code.value = "00ff0080";
            Assert.That(Channel("Hue").value, Is.EqualTo(1f / 3).Within(0.001f));
            Assert.That(Channel("Alpha").value, Is.EqualTo(128f / 255).Within(0.001f));
            Assert.That(item.Value, Is.EqualTo(Color.red));
            Assert.That(changes, Is.Empty);
            Submit(Ok);
            Assert.That(ColorUtility.ToHtmlStringRGBA(item.Value), Is.EqualTo("00FF0080"));
            Assert.That(changes, Has.Count.EqualTo(1));
            Assert.That(Focused, Is.SameAs(Trigger(item)));
            Click(Trigger(item));
            Submit(Ok);
            Assert.That(changes, Has.Count.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator InvalidHex_StaysOpenAndCorrectionPreservesAlpha()
        {
            var initial = new Color(0.2f, 0.1f, 0.9f, 0.357f);
            var item = OpenPanel().AddColorPicker("Tint", initial);
            yield return null;
            Click(Trigger(item));
            yield return null;
            foreach (var text in new[] { "", "red", "#12345", "#GG0011", "123456789" })
            {
                Code.value = text;
                Submit(Ok);
                Assert.That(DebugMenuSystem.IsPopupOpen, Is.True);
                Assert.That(Root.Q(className: "color-error").style.display.value, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(item.Value, Is.EqualTo(initial));
            }

            Code.value = "#00ff00";
            Assert.That(Root.Q(className: "color-error").style.display.value, Is.EqualTo(DisplayStyle.None));
            Submit(Code.Q(className: "unity-base-text-field__input").Q<TextElement>());
            Assert.That(item.Value, Is.EqualTo(new Color(0, 1, 0, initial.a)));
        }

        [UnityTest]
        public IEnumerator SliderEdit_PreservesHueAtZeroSaturationAndRollsBackOnCancel()
        {
            int calls = 0;
            var panel = OpenPanel();
            var item = panel.AddColorPicker("Tint", Color.blue, _ => calls++);
            yield return null;
            Click(Trigger(item));
            Channel("Saturation").value = 0;
            Assert.That(Code.value, Is.EqualTo("#FFFFFFFF"));
            Channel("Hue").value = 1f / 3;
            Channel("Saturation").value = 1;
            Assert.That(Code.value, Is.EqualTo("#00FF00FF"));
            Channel("Alpha").value = 0;
            Assert.That(Code.value, Is.EqualTo("#00FF0000"));
            Submit(Root.Q(className: "popup-cancel"));
            Click(Trigger(item));
            Assert.That(Code.value, Is.EqualTo("#0000FFFF"));
            Code.value = "#00FFFF44";
            Click(Root.Q(className: "popup-overlay"));
            Assert.That(DebugMenuSystem.IsPopupOpen, Is.False);
            Click(Trigger(item));
            Code.value = "#FFFFFFFF";
            DebugMenuSystem.HidePanel(panel);
            Assert.That(DebugMenuSystem.IsPopupOpen, Is.False);
            Assert.That(calls, Is.Zero);
            Assert.That(item.Value, Is.EqualTo(Color.blue));
        }

        [UnityTest]
        public IEnumerator Plane_DragClampsToEdgesAndRetainsTransparency()
        {
            var item = OpenPanel().AddColorPicker("Tint", new Color(1, 0, 0, 0.25f));
            yield return null;
            Click(Trigger(item));
            yield return null;
            yield return null;
            var plane = Root.Q(className: "color-plane");
            var center = plane.worldBound.center;
            using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = center }))
                Send(plane, down);
            Assert.That(Channel("Saturation").value, Is.EqualTo(0.5f).Within(0.01f));
            Assert.That(Channel("Brightness").value, Is.EqualTo(0.5f).Within(0.01f));
            var outside = plane.worldBound.min - Vector2.one * 20;
            using (var move = PointerMoveEvent.GetPooled(new Event { type = EventType.MouseDrag, mousePosition = outside }))
                Send(plane, move);
            using (var up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = outside }))
                Send(plane, up);
            Assert.That(Channel("Saturation").value, Is.Zero);
            Assert.That(Channel("Brightness").value, Is.EqualTo(1));
            Submit(Ok);
            Assert.That(item.Value, Is.EqualTo(new Color(1, 1, 1, 0.25f)));
        }

        [UnityTest]
        public IEnumerator Navigation_OperatesChannelsAndCancelsOnlyThePicker()
        {
            var panel = OpenPanel();
            var item = panel.AddColorPicker("Tint", Color.red);
            DebugMenuSystem.BeginNavigation();
            yield return null;
            yield return null;
            Assert.That(Focused, Is.SameAs(Trigger(item)));
            Submit(Focused);
            yield return null;
            Assert.That(Focused, Is.SameAs(Channel("Hue")));
            using (var move = NavigationMoveEvent.GetPooled(Vector2.down)) Send(Focused, move);
            Assert.That(Focused, Is.SameAs(Channel("Saturation")));
            using (var move = NavigationMoveEvent.GetPooled(Vector2.left)) Send(Focused, move);
            Assert.That(Channel("Saturation").value, Is.LessThan(1f));
            using (var cancel = NavigationCancelEvent.GetPooled()) Send(Focused, cancel);
            Assert.That(Focused, Is.SameAs(Trigger(item)));
            Assert.That(panel.IsVisible, Is.True);
            Assert.That(item.Value, Is.EqualTo(Color.red));
        }

        [UnityTest]
        public IEnumerator SmallViewport_KeepsActionsVisibleAndChannelsScrollable()
        {
            Root.style.position = Position.Absolute;
            Root.style.width = 200;
            Root.style.height = 200;
            var item = OpenPanel().AddColorPicker("A long title for the selected color", Color.white);
            yield return null;
            Click(Trigger(item));
            yield return null;
            yield return null;
            var card = Root.Q(className: "color-popup");
            var scroll = card.Q<ScrollView>();
            Assert.That(scroll.verticalScroller.highValue, Is.Positive);
            Assert.That(scroll.worldBound.yMax, Is.LessThanOrEqualTo(Ok.worldBound.yMin));
            Assert.That(Ok.worldBound.xMax, Is.LessThanOrEqualTo(Root.worldBound.xMax));
            Assert.That(Ok.worldBound.yMax, Is.LessThanOrEqualTo(Root.worldBound.yMax));
            Assert.That(Code.worldBound.xMax, Is.LessThanOrEqualTo(scroll.contentViewport.worldBound.xMax + 1));
        }
    }
}
