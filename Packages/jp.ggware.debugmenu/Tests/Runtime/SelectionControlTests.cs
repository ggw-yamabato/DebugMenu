using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using UILabel = UnityEngine.UIElements.Label;

namespace ggw.DebugMenu.Tests
{
    public class SelectionControlTests : MenuTestFixture
    {
        private enum Mode { Normal = 10, Expert = 50 }

        private VisualElement Focused => Root.focusController.focusedElement as VisualElement;
        private VisualElement Popup => Root.Q(className: "combo-popup");

        private void MoveDown()
        {
            using var evt = NavigationMoveEvent.GetPooled(Vector2.down);
            Send(Focused, evt);
        }

        [UnityTest]
        public IEnumerator ListBox_ShowsOnlyCurrentValueUntilOpenedAndPreservesGroupState()
        {
            var group = OpenPanel().AddGroup("Settings");
            var changes = new List<int>();
            var list = group.AddListBox("Mode", new[] { "A", "<b>B</b>" }, 0, changes.Add);
            var toggle = group.VisualElement.Q(className: "group-toggle-button");
            var anchor = list.VisualElement.Q(className: "combo-trigger");
            DebugMenuSystem.BeginNavigation();
            yield return null;
            yield return null;
            Submit(toggle);
            yield return null;
            Assert.That(anchor.Q<UILabel>().text, Is.EqualTo("A"));
            Assert.That(list.VisualElement.Q(className: "selection-option"), Is.Null);
            Click(anchor);
            Assert.That(Popup.Q<TextField>(), Is.Null);
            var rows = Popup.Query(className: "selection-option").ToList();
            Assert.That(rows[1].Q<UILabel>().enableRichText, Is.False);
            Click(rows[1]);
            Assert.That(Popup, Is.Null);
            Assert.That(anchor.Q<UILabel>().text, Is.EqualTo("<b>B</b>"));
            Submit(toggle);
            Submit(toggle);
            Assert.That(list.SelectedText, Is.EqualTo("<b>B</b>"));
            Submit(anchor);
            Assert.That(Popup.Q(className: "selected").Q<UILabel>().text, Is.EqualTo("<b>B</b>"));
            Submit(Popup.Q(className: "selection-option"));
            CollectionAssert.AreEqual(new[] { 1, 0 }, changes);
        }

        [UnityTest]
        public IEnumerator ComboBox_ClickClosesBeforeNotificationAndCanShowNextDialog()
        {
            var group = OpenPanel().AddGroup("Settings");
            var changes = new List<int>();
            var options = new List<string> { "A", "B" };
            var combo = group.AddComboBox("Item", options, 0, index =>
            {
                changes.Add(index);
                DebugMenuSystem.ShowAlert("Changed", "Saved");
            });
            options.Clear();
            DebugMenuSystem.BeginNavigation();
            Submit(group.VisualElement.Q(className: "group-toggle-button"));
            yield return null;
            yield return null;
            var anchor = combo.VisualElement.Q(className: "combo-trigger");
            Click(anchor);
            Assert.That(Popup, Is.Not.Null);
            Assert.That(anchor.enabledInHierarchy, Is.False);
            Click(Popup.Q(className: "selected"));
            Assert.That(DebugMenuSystem.IsPopupOpen, Is.False);
            Assert.That(changes, Is.Empty);
            Click(anchor);
            Click(Popup.Query(className: "selection-option").ToList()[1]);
            Assert.That(combo.SelectedText, Is.EqualTo("B"));
            Assert.That(anchor.Q<UILabel>().text, Is.EqualTo("B"));
            Assert.That(Root.Q<UILabel>(className: "popup-title").text, Is.EqualTo("Changed"));
            CollectionAssert.AreEqual(new[] { 1 }, changes);
        }

        [UnityTest]
        public IEnumerator EnumComboBox_FocusMovementPreviewsAndCancelKeepsValue()
        {
            var panel = OpenPanel();
            var changes = new List<Mode>();
            var combo = panel.AddEnumComboBox("Mode", Mode.Normal, changes.Add);
            var anchor = combo.VisualElement.Q(className: "combo-trigger");
            DebugMenuSystem.BeginNavigation();
            yield return null;
            yield return null;
            Assert.That(Focused, Is.SameAs(anchor));
            Submit(Focused);
            yield return null;
            Assert.That(Focused, Is.SameAs(Popup.Q(className: "selected")));
            MoveDown();
            Assert.That(Focused.Q<UILabel>().text, Is.EqualTo("Expert"));
            Assert.That(combo.SelectedValue, Is.EqualTo(Mode.Normal));
            using (var cancel = NavigationCancelEvent.GetPooled()) Send(Focused, cancel);
            Assert.That(panel.IsVisible, Is.True);
            Assert.That(Focused, Is.SameAs(anchor));
            Assert.That(changes, Is.Empty);

            Submit(Focused);
            yield return null;
            MoveDown();
            Submit(Focused);
            Assert.That(Focused, Is.SameAs(anchor));
            Assert.That(combo.SelectedValue, Is.EqualTo(Mode.Expert));
            CollectionAssert.AreEqual(new[] { Mode.Expert }, changes);
        }

        [UnityTest]
        public IEnumerator ComboBox_FiltersWithoutChangingSelectionAndReturnsOriginalIndex()
        {
            var changes = new List<int>();
            var options = new List<string> { "Town", "Lake", "Old Town", "Castle" };
            var combo = OpenPanel().AddComboBox("Stage", options, 1, changes.Add);
            DebugMenuSystem.BeginNavigation();
            yield return null;
            yield return null;
            Submit(Focused);
            yield return null;
            var field = Popup.Q<TextField>();
            field.Focus();
            field.value = " TOW ";
            yield return null;
            var matches = Popup.Query(className: "selection-option").ToList()
                .Where(row => row.resolvedStyle.display != DisplayStyle.None).ToList();
            Assert.That(matches, Has.Count.EqualTo(2));
            Assert.That(combo.SelectedText, Is.EqualTo("Lake"));
            Assert.That(changes, Is.Empty);
            MoveDown();
            Assert.That(Focused, Is.SameAs(matches[0]));
            MoveDown();
            Assert.That(Focused, Is.SameAs(matches[1]));
            Submit(Focused);
            Assert.That(Popup, Is.Null);
            Assert.That(combo.SelectedText, Is.EqualTo("Old Town"));
            CollectionAssert.AreEqual(new[] { 2 }, changes);
        }

        [UnityTest]
        public IEnumerator ComboBox_TypingFromAChoiceKeepsTheFirstCharacter()
        {
            var combo = OpenPanel().AddComboBox("Stage", new List<string> { "Cake", "Lake" });
            DebugMenuSystem.BeginNavigation();
            yield return null;
            yield return null;
            Submit(Focused);
            yield return null;
            var search = Popup.Q<TextField>();
            using (var key = KeyDownEvent.GetPooled('l', KeyCode.None, EventModifiers.None))
                Send(Focused, key);
            yield return null;
            var input = search.Q(className: "unity-base-text-field__input").Q<TextElement>();
            using (var key = KeyDownEvent.GetPooled('a', KeyCode.None, EventModifiers.None))
                Send(input, key);
            yield return null;
            Assert.That(search.value, Is.EqualTo("la"));
            Submit(input);
            Assert.That(combo.SelectedText, Is.EqualTo("Lake"));
        }

        [UnityTest]
        public IEnumerator ComboBox_NoMatchesCannotCommitAndReopeningClearsFilter()
        {
            var combo = OpenPanel().AddEnumComboBox("Mode", Mode.Normal);
            var anchor = combo.VisualElement.Q(className: "combo-trigger");
            yield return null;
            Click(anchor);
            var field = Popup.Q<TextField>();
            field.value = "missing";
            Submit(field);
            Assert.That(Popup.Q(className: "combo-empty").style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(combo.SelectedValue, Is.EqualTo(Mode.Normal));
            field.value = "xpe";
            Assert.That(Popup.Q(className: "combo-empty").style.display.value, Is.EqualTo(DisplayStyle.None));
            Click(Root.Q(className: "popup-overlay"));
            Assert.That(combo.SelectedValue, Is.EqualTo(Mode.Normal));
            Click(anchor);
            field = Popup.Q<TextField>();
            Assert.That(field.value, Is.Empty);
            Assert.That(Popup.Q(className: "selected").Q<UILabel>().text, Is.EqualTo("Normal"));
            field.value = "Xpe";
            Submit(field);
            Assert.That(Popup, Is.Null);
            Assert.That(combo.SelectedValue, Is.EqualTo(Mode.Expert));
        }

        [UnityTest]
        public IEnumerator ComboBox_BackdropAndPanelRemovalDiscardWithoutCallbacks()
        {
            var panel = OpenPanel();
            int calls = 0;
            var combo = panel.AddComboBox("Stage", new[] { "A", "B" }, 1, _ => calls++);
            var anchor = combo.VisualElement.Q(className: "combo-trigger");
            yield return null;
            Click(anchor);
            Click(Root.Q(className: "popup-overlay"));
            Assert.That(DebugMenuSystem.IsPopupOpen, Is.False);
            Click(anchor);
            DebugMenuSystem.HidePanel(panel);
            Assert.That(DebugMenuSystem.IsPopupOpen, Is.False);
            Menu.TogglePanel(panel);
            Click(anchor);
            Assert.That(Popup, Is.Not.Null);
            DebugMenuSystem.ClearContentMenu();
            Assert.That(DebugMenuSystem.IsPopupOpen, Is.False);
            Assert.That(calls, Is.Zero);
            Assert.That(combo.SelectedIndex, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator LongCombo_NarrowViewportShowsCurrentChoiceAndScrollsWithFocus()
        {
            Root.style.position = Position.Absolute;
            Root.style.width = 200;
            Root.style.height = 200;
            var options = Enumerable.Range(1, 60).Select(i => $"Long label for candidate number {i}").ToArray();
            var combo = OpenPanel().AddComboBox("Stage", options, 58);
            DebugMenuSystem.BeginNavigation();
            yield return null;
            yield return null;
            Submit(combo.VisualElement.Q(className: "combo-trigger"));
            yield return null;
            yield return null;
            yield return null;

            var scroll = Popup.Q<ScrollView>();
            Assert.That(scroll.verticalScroller.highValue, Is.Positive);
            Assert.That(Root.worldBound.Contains(Popup.worldBound.min + Vector2.one), Is.True);
            Assert.That(Root.worldBound.Contains(Popup.worldBound.max - Vector2.one), Is.True);
            Assert.That(Popup.worldBound.Contains(Popup.Q(className: "popup-cancel").worldBound.center), Is.True);
            Assert.That(scroll.contentViewport.worldBound.Contains(Focused.worldBound.center), Is.True);
            MoveDown();
            yield return null;
            Assert.That(Focused.Q<UILabel>().text, Is.EqualTo(options[59]));
            Assert.That(scroll.contentViewport.worldBound.Contains(Focused.worldBound.center), Is.True);
            MoveDown();
            Assert.That(Focused, Is.SameAs(Popup.Q(className: "popup-cancel")));
            Submit(Focused);
            Assert.That(combo.SelectedIndex, Is.EqualTo(58));
        }
    }
}
