using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using UIButton = UnityEngine.UIElements.Button;
using UILabel = UnityEngine.UIElements.Label;

namespace ggw.DebugMenu.Tests
{
    public class PopupTests : MenuTestFixture
    {
        private UIButton Ok => Root.Q<UIButton>(className: "popup-confirm");
        private UIButton Cancel => Root.Q<UIButton>(className: "popup-cancel");
        private TextField ValueField => Root.Q<TextField>(className: "value-input-popup-field");
        private UILabel Title => Root.Q<UILabel>(className: "popup-title");

        [UnityTest]
        public IEnumerator Alert_BlocksMenuAndRestoresFocusOnAcknowledgement()
        {
            int calls = 0;
            var button = Menu.AddButton("Alert", null).VisualElement;
            var global = new MenuBar();
            DebugMenuSystem.SetGlobalMenu(global);
            yield return null;
            button.Focus();
            Assert.That(DebugMenuSystem.ShowAlert("State", "Ready", () => calls++), Is.True);
            yield return null;
            Assert.That(Title.text, Is.EqualTo("State"));
            Assert.That(Root.Q<UILabel>(className: "popup-message").text, Is.EqualTo("Ready"));
            Assert.That(Cancel, Is.Null);
            Assert.That(Root.focusController.focusedElement, Is.SameAs(Ok));
            Assert.That(button.enabledInHierarchy, Is.False);
            Assert.That(global.VisualElement.enabledInHierarchy, Is.False);
            Assert.That(Root.panel.Pick(button.worldBound.center), Is.SameAs(Root.Q(className: "popup-overlay")));
            Assert.That(DebugMenuSystem.ShowConfirm("Other", "Replace?", () => calls++), Is.False);
            Assert.That(Title.text, Is.EqualTo("State"));

            Submit(Ok);
            yield return null;
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(DebugMenuSystem.IsPopupOpen, Is.False);
            Assert.That(button.enabledInHierarchy, Is.True);
            Assert.That(global.VisualElement.enabledInHierarchy, Is.True);
            Assert.That(Root.focusController.focusedElement, Is.SameAs(button));
        }

        [UnityTest]
        public IEnumerator Confirm_FocusesCancelAndCanOpenAnAlertFromCallback()
        {
            int accepted = 0, cancelled = 0;
            DebugMenuSystem.ShowConfirm("Reset", "Reset all?", () =>
            {
                accepted++;
                DebugMenuSystem.ShowAlert("Done", "Settings reset.");
            }, () => cancelled++, "Reset", "Keep");
            yield return null;
            Assert.That(Root.focusController.focusedElement, Is.SameAs(Cancel));
            Assert.That(Ok.text, Is.EqualTo("Reset"));
            Assert.That(Cancel.text, Is.EqualTo("Keep"));
            var original = Ok;
            Submit(original);
            Assert.That(Title.text, Is.EqualTo("Done"));
            Assert.That(Root.Query(className: "popup-overlay").ToList(), Has.Count.EqualTo(1));
            Submit(original);
            Assert.That(accepted, Is.EqualTo(1));
            Assert.That(cancelled, Is.Zero);
            Submit(Ok);
            Assert.That(DebugMenuSystem.IsPopupOpen, Is.False);
        }

        [Test]
        public void Confirm_CancelButtonEscapeAndNavigationNeverAccept()
        {
            int accepted = 0, cancelled = 0;
            void Show() => DebugMenuSystem.ShowConfirm("Reset", "Reset all?", () => accepted++, () => cancelled++);
            Show();
            Submit(Cancel);
            Show();
            using (var escape = KeyDownEvent.GetPooled('\0', KeyCode.Escape, EventModifiers.None))
                Send(Ok, escape);
            Show();
            using (var cancel = NavigationCancelEvent.GetPooled())
                Send(Ok, cancel);
            Assert.That(accepted, Is.Zero);
            Assert.That(cancelled, Is.EqualTo(3));
            Assert.That(DebugMenuSystem.IsPopupOpen, Is.False);
        }

        [Test]
        public void SwitchingScreenOrClosing_DismissesWithoutCallingOldScreen()
        {
            int calls = 0;
            void Show() => DebugMenuSystem.ShowConfirm("Reset", "Reset all?", () => calls++, () => calls++);
            Show();
            DebugMenuSystem.SetContentMenu(new MenuBar());
            Assert.That(DebugMenuSystem.IsPopupOpen, Is.False);
            Assert.That(DebugMenuSystem.ContentMenu.VisualElement.enabledInHierarchy, Is.True);
            Show();
            DebugMenuSystem.Close();
            Assert.That(DebugMenuSystem.IsPopupOpen, Is.False);
            Assert.That(DebugMenuSystem.ShowAlert("Closed", "Ignored"), Is.False);
            DebugMenuSystem.Open();
            Assert.That(Root.Q(className: "popup-overlay"), Is.Null);
            Assert.That(calls, Is.Zero);
        }

        [UnityTest]
        public IEnumerator ValueEditor_ShowsLabelAndOnlyAppliesOnConfirmation()
        {
            DebugMenuSystem.BeginNavigation();
            var changes = new List<int>();
            var value = new Value("Lives", 0, 10, 2, changes.Add);
            var panel = OpenPanel();
            panel.AddItem(value);
            yield return null;
            var display = value.VisualElement.Q(className: "value-display");
            Submit(display);
            Assert.That(Title.text, Is.EqualTo("Lives"));
            var field = ValueField;
            field.value = "9";
            Cancel.Focus();
            yield return null;
            Assert.That(changes, Is.Empty);
            Submit(Cancel);
            Assert.That(value.CurrentValue, Is.EqualTo(2));
            Assert.That(Root.focusController.focusedElement, Is.SameAs(display));

            Submit(display);
            ValueField.value = "7";
            Submit(Ok);
            Assert.That(changes, Is.EqualTo(new[] { 7 }));
            Submit(display);
            ValueField.value = "5";
            DebugMenuSystem.HidePanel(panel);
            Assert.That(DebugMenuSystem.IsPopupOpen, Is.False);
            Assert.That(changes, Is.EqualTo(new[] { 7 }));
        }

        [UnityTest]
        public IEnumerator IntegerPopup_AcceptsAdjacentLargeValuesAndClampsAtIntMax()
        {
            DebugMenuSystem.BeginNavigation();
            var changes = new List<int>();
            var panel = OpenPanel();
            panel.AddValue("Score", int.MinValue, int.MaxValue, 16_777_216, changes.Add);
            yield return null;
            var display = panel.VisualElement.Q(className: "value-display");
            Submit(display);
            ValueField.value = "16777217";
            Submit(Ok);
            Assert.That(changes, Is.EqualTo(new[] { 16_777_217 }));

            Submit(display);
            Assert.That(ValueField.value, Is.EqualTo("16777217"));
            ValueField.value = "2147483648";
            Submit(Ok);
            Assert.That(changes, Is.EqualTo(new[] { 16_777_217, int.MaxValue }));
        }

        [UnityTest]
        public IEnumerator LongPopup_PreservesAllDigitsRoundsFractionsAndClampsBothLimits()
        {
            DebugMenuSystem.BeginNavigation();
            var changes = new List<long>();
            var score = OpenPanel().AddValue("Score", long.MinValue, long.MaxValue, long.MinValue, changes.Add);
            yield return null;
            yield return null;
            var display = score.VisualElement.Q(className: "value-display");
            var label = display.Q<UILabel>(className: "value-text");
            Assert.That(label.text, Is.EqualTo(long.MinValue.ToString()));
            Assert.That(score.VisualElement.Q<Slider>().layout.width, Is.GreaterThanOrEqualTo(60f));
            var size = label.MeasureTextSize(label.text, 0, VisualElement.MeasureMode.Undefined,
                0, VisualElement.MeasureMode.Undefined);
            Assert.That(label.contentRect.width, Is.GreaterThanOrEqualTo(size.x - 1));
            Submit(display);
            Assert.That(ValueField.value, Is.EqualTo(long.MinValue.ToString()));
            ValueField.value = "9007199254740993";
            Submit(Ok);
            Assert.That(score.CurrentValue, Is.EqualTo(9_007_199_254_740_993L));
            Submit(display);
            Assert.That(ValueField.value, Is.EqualTo("9007199254740993"));
            ValueField.value = 9007199254740993.5m.ToString();
            Submit(Ok);
            Submit(display);
            ValueField.value = "9223372036854775808";
            Submit(Ok);
            Submit(display);
            ValueField.value = "-9223372036854775809";
            Submit(Ok);
            CollectionAssert.AreEqual(new[] { 9_007_199_254_740_993L, 9_007_199_254_740_994L, long.MaxValue, long.MinValue }, changes);
        }

        [UnityTest]
        public IEnumerator ValueEditor_HandlesNavigationFromInnerTextElement()
        {
            DebugMenuSystem.BeginNavigation();
            var changes = new List<int>();
            var value = new Value("Count", 0, 10, 2, changes.Add);
            OpenPanel().AddItem(value);
            yield return null;
            var display = value.VisualElement.Q(className: "value-display");
            Submit(display);
            var field = ValueField;
            field.value = "5";
            // 実際の UI アクションの送信先は TextField 内部の文字要素。
            Submit(field.Q(className: "unity-base-text-field__input").Q<TextElement>());
            Assert.That(DebugMenuSystem.IsPopupOpen, Is.False);
            Assert.That(changes, Is.EqualTo(new[] { 5 }));

            Submit(display);
            field = ValueField;
            field.value = "9";
            using var cancel = NavigationCancelEvent.GetPooled();
            Send(field.Q(className: "unity-base-text-field__input").Q<TextElement>(), cancel);
            Assert.That(DebugMenuSystem.IsPopupOpen, Is.False);
            Assert.That(changes, Is.EqualTo(new[] { 5 }));
        }

        [UnityTest]
        public IEnumerator LongMessage_ScrollsWithoutMovingActionsOffScreen()
        {
            Root.style.position = Position.Absolute;
            Root.style.width = 240;
            Root.style.height = 200;
            DebugMenuSystem.ShowConfirm("Long message", string.Join("\n", System.Linq.Enumerable.Repeat("Message line", 60)), () => { });
            yield return null;
            yield return null;
            var scroll = Root.Q<ScrollView>(className: "popup-scroll");
            Assert.That(scroll.verticalScroller.highValue, Is.Positive);
            Assert.That(scroll.worldBound.yMax, Is.LessThanOrEqualTo(Ok.worldBound.yMin));
            Assert.That(Ok.worldBound.yMax, Is.LessThanOrEqualTo(Root.worldBound.yMax));
            Assert.That(Cancel.worldBound.xMin, Is.GreaterThanOrEqualTo(Root.worldBound.xMin));
        }
    }
}
