using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ggw.DebugMenu.Tests
{
    public class ControlTests : MenuTestFixture
    {
        [Test]
        public void Button_OnlyPrimaryClickPassesButtonToCallback()
        {
            var clicks = new List<Button>();
            var button = Menu.AddButton("Run", clicks.Add);

            Click(button.VisualElement, 1);
            Assert.That(clicks, Is.Empty);
            Click(button.VisualElement);
            Assert.That(clicks, Is.EqualTo(new[] { button }));
        }

        [Test]
        public void CheckBox_NotifiesOncePerChangeAndSupportsUnsubscribe()
        {
            var callbacks = new List<bool>();
            var events = new List<bool>();
            var check = OpenPanel().AddCheckBox("Enabled", false, callbacks.Add);
            check.OnValueChanged += events.Add;

            ((Toggle)check.VisualElement).value = true;
            Assert.That(check.IsChecked, Is.True);
            check.IsChecked = true;
            check.OnValueChanged -= events.Add;
            check.IsChecked = false;

            Assert.That(callbacks, Is.EqualTo(new[] { true, false }));
            Assert.That(events, Is.EqualTo(new[] { true }));
        }

        [Test]
        public void GroupCheckBox_CanUnsubscribeTheOriginalBoolCallback()
        {
            var changes = new List<bool>();
            var group = OpenPanel().AddGroup("Options");
            var check = group.AddCheckBox("Enabled", false, changes.Add);

            check.IsChecked = true;
            check.OnValueChanged -= changes.Add;
            check.IsChecked = false;

            Assert.That(changes, Is.EqualTo(new[] { true }));
        }

        [Test]
        public void Group_ExpandsAndCollapsesWithoutLosingState()
        {
            DebugMenuSystem.BeginNavigation();
            var group = OpenPanel().AddGroup("Options");
            var check = group.AddCheckBox("Enabled", false);
            var toggle = group.VisualElement.Q(className: "group-toggle-button");
            var icon = group.VisualElement.Q(className: "group-toggle-icon");
            var content = check.VisualElement.parent;

            Submit(toggle);
            Assert.That(content.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(icon.ClassListContains("expanded"), Is.True);
            check.IsChecked = true;

            Submit(toggle);
            Assert.That(content.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(icon.ClassListContains("collapsed"), Is.True);
            Submit(toggle);
            Assert.That(check.IsChecked, Is.True);
        }

        [Test]
        public void FloatSlider_ReportsTheDisplayedValueOnlyWhenItChanges()
        {
            var changes = new List<float>();
            var group = OpenPanel().AddGroup("Options");
            group.AddValue("Speed", 0f, 1f, 0f, changes.Add);
            var slider = group.VisualElement.Q<Slider>();

            slider.value = 0.25f;
            slider.value = 0.25f;
            slider.value = 2f;

            Assert.That(changes, Is.EqualTo(new[] { 0.25f, 1f }));
        }

        [Test]
        public void IntegerSlider_ReportsOneRoundedValuePerChange()
        {
            var changes = new List<int>();
            var panel = OpenPanel();
            panel.AddValue("Count", 0, 10, 0, changes.Add);
            var slider = panel.VisualElement.Q<Slider>();

            slider.value = 3.7f;

            Assert.That(slider.value, Is.EqualTo(4f));
            slider.value = 4.2f;
            Assert.That(slider.value, Is.EqualTo(4f));
            Assert.That(changes, Is.EqualTo(new[] { 4 }));
        }

        [Test]
        public void IntegerSlider_NotifiesBothCallbackAndEventOnceWithTheRoundedValue()
        {
            var changes = new List<int>();
            var events = new List<float>();
            var value = new Value("Count", 0, 10, 0, changes.Add);
            value.OnValueChanged += events.Add;
            OpenPanel().AddItem(value);
            var slider = value.VisualElement.Q<Slider>();

            slider.value = 3.7f;
            slider.value = 4.2f;

            Assert.That(changes, Is.EqualTo(new[] { 4 }));
            Assert.That(events, Is.EqualTo(new[] { 4f }));
        }

        [Test]
        public void Slider_CallbackCorrectionKeepsFinalValueAndDisplayInSync()
        {
            var value = new Value("Speed", 0f, 10f, 0f);
            var changes = new List<float>();
            value.OnValueChanged += speed =>
            {
                changes.Add(speed);
                if (speed > 5f) value.CurrentValue = 5f;
            };
            OpenPanel().AddItem(value);

            value.CurrentValue = 9f;

            Assert.That(changes, Is.EqualTo(new[] { 9f, 5f }));
            Assert.That(value.CurrentValue, Is.EqualTo(5f));
            Assert.That(value.VisualElement.Q<UnityEngine.UIElements.Label>(className: "value-text").text, Is.EqualTo("5"));
        }

        [Test]
        public void LongSlider_TracksExactValuesEvenWhenThumbPositionDoesNotChange()
        {
            const long start = 9_007_199_254_740_992L;
            var changes = new List<long>();
            var events = new List<long>();
            var group = OpenPanel().AddGroup("Stats");
            Value<long> score = group.AddValue("Score", long.MinValue, long.MaxValue, start, changes.Add);
            score.OnValueChanged += events.Add;
            score.CurrentValue = start + 1;
            score.CurrentValue = start + 1;
            score.CurrentValue = start + 2;
            Assert.That(score.CurrentValue, Is.EqualTo(start + 2));
            CollectionAssert.AreEqual(new[] { start + 1, start + 2 }, changes);
            CollectionAssert.AreEqual(changes, events);
        }

        [Test]
        public void LongSlider_DragPositionMapsToExactValuesNearLongMax()
        {
            var changes = new List<long>();
            var score = OpenPanel().AddValue("Score", long.MaxValue - 10, long.MaxValue, long.MaxValue - 10, changes.Add);
            var slider = score.VisualElement.Q<Slider>();
            slider.value = (slider.lowValue + slider.highValue) / 2;
            slider.value = slider.highValue;
            slider.value = slider.lowValue;
            CollectionAssert.AreEqual(new[] { long.MaxValue - 5, long.MaxValue, long.MaxValue - 10 }, changes);
        }

        [Test]
        public void TypedFloatSlider_ReportsFractionalValuesWithoutRounding()
        {
            var changes = new List<float>();
            Value<float> speed = OpenPanel().AddValue("Speed", 0f, 2f, 1f, changes.Add);
            speed.CurrentValue = 1.25f;
            Assert.That(speed.CurrentValue, Is.EqualTo(1.25f));
            CollectionAssert.AreEqual(new[] { 1.25f }, changes);
        }

        [Test]
        public void CustomValidator_ReportsOnlyTheAcceptedValue()
        {
            var changes = new List<float>();
            var value = new Value("Speed", 0f, 10f, 0f, changes.Add, v => Mathf.Min(v, 5f));
            OpenPanel().AddItem(value);
            var slider = value.VisualElement.Q<Slider>();

            slider.value = 8f;
            Assert.That(value.CurrentValue, Is.EqualTo(5f));
            Assert.That(changes, Is.EqualTo(new[] { 5f }));
        }

        [UnityTest]
        public IEnumerator DragOverButton_IgnoresSmallMovementAndScrollsUntilRelease()
        {
            var panel = OpenPanel();
            var scroll = panel.VisualElement.Q<ScrollView>();
            scroll.style.height = 120;
            scroll.style.flexGrow = 0;
            scroll.style.flexShrink = 0;
            for (int i = 0; i < 20; i++)
                panel.AddButton($"Item {i}", null);
            yield return null;
            yield return null;

            var button = panel.VisualElement.Q("Item 3");
            var start = button.worldBound.center;
            Assert.That(scroll.verticalScroller.highValue, Is.GreaterThan(20f));
            using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = start }))
                Send(button, down);
            try
            {
                Drag(button, start + Vector2.down * 2);
                Assert.That(scroll.scrollOffset.y, Is.Zero);
                Drag(button, start + Vector2.down * 20);
                Assert.That(scroll.scrollOffset.y, Is.GreaterThan(0f));
            }
            finally
            {
                using var up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = start + Vector2.down * 20 });
                Send(scroll, up);
            }

            var offset = scroll.scrollOffset.y;
            Drag(scroll, start + Vector2.down * 40);
            Assert.That(scroll.scrollOffset.y, Is.EqualTo(offset));
        }

        private static void Drag(VisualElement target, Vector2 position)
        {
            using var move = PointerMoveEvent.GetPooled(new Event { type = EventType.MouseDrag, mousePosition = position });
            Send(target, move);
        }

        [UnityTest]
        public IEnumerator ValuePopup_ReturnAcceptsInput() => CheckPopup("7", KeyCode.Return, 7);

        [UnityTest]
        public IEnumerator ValuePopup_KeypadEnterClampsInput() => CheckPopup("99", KeyCode.KeypadEnter, 10);

        [UnityTest]
        public IEnumerator ValuePopup_InvalidInputKeepsPreviousValueAndAllowsCorrection()
        {
            DebugMenuSystem.BeginNavigation();
            var changes = new List<int>();
            var value = new Value("Count", 0, 10, 2, changes.Add);
            OpenPanel().AddItem(value);
            yield return null;
            Submit(value.VisualElement.Q(className: "value-display"));
            var field = Root.Q<TextField>(className: "value-input-popup-field");
            foreach (var input in new[] { "invalid", "", "NaN", "Infinity", "1e999" })
            {
                field.value = input;
                using var enter = KeyDownEvent.GetPooled('\0', KeyCode.Return, EventModifiers.None);
                Send(field, enter);
                Assert.That(DebugMenuSystem.IsPopupOpen, Is.True);
                Assert.That(Root.Q(className: "value-input-error").style.display.value, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(value.CurrentValue, Is.EqualTo(2));
                Assert.That(changes, Is.Empty);
            }
            field.value = "8";
            Submit(Root.Q(className: "popup-confirm"));
            Assert.That(DebugMenuSystem.IsPopupOpen, Is.False);
            Assert.That(changes, Is.EqualTo(new[] { 8 }));
        }

        [UnityTest]
        public IEnumerator ValuePopup_EscapeDiscardsInput() => CheckPopup("7", KeyCode.Escape, 2);

        private IEnumerator CheckPopup(string input, KeyCode key, int expected)
        {
            var changes = new List<int>();
            var value = new Value("Count", 0, 10, 2, changes.Add);
            OpenPanel().AddItem(value);
            var display = value.VisualElement.Q(className: "value-display");
            // Clickable が当たり判定に使うレイアウトの確定を待つ。
            yield return null;
            var center = display.worldBound.center;
            Assert.That(display.worldBound.Contains(center), Is.True);
            using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = center }))
                Send(display, down);
            using (var up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = center }))
                Send(display, up);

            var field = Root.Q<TextField>(className: "value-input-popup-field");
            Assert.That(field, Is.Not.Null);
            Assert.That(field.value, Is.EqualTo("2"));
            field.value = input;
            using (var keyDown = KeyDownEvent.GetPooled('\0', key, EventModifiers.None))
                Send(field, keyDown);

            Assert.That(Root.Q(className: "value-input-overlay"), Is.Null);
            Assert.That(value.CurrentValue, Is.EqualTo(expected));
            Assert.That(changes, Is.EqualTo(expected == 2 ? System.Array.Empty<int>() : new[] { expected }));
        }
    }
}
