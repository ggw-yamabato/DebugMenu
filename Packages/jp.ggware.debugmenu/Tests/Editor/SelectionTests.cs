using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace ggw.DebugMenu.Tests
{
    public class SelectionTests
    {
        private enum Mode { None = 0, Slow = 10, Fast = 40, Turbo = Fast, Reverse = -2 }

        [Test]
        public void ListBox_CopiesOptionsAndNotifiesOnlyOnChanges()
        {
            var options = new List<string> { "A", "B", "A" };
            var changes = new List<int>();
            var item = new Panel().AddListBox("Slot", options, 1, changes.Add);
            options[1] = "Replaced";

            Assert.That(item.SelectedText, Is.EqualTo("B"));
            Assert.That(item.SelectedIndex, Is.EqualTo(1));
            Assert.That(changes, Is.Empty);
            item.SelectedValue = 1;
            item.SelectedIndex = 0;
            item.SelectedIndex = 2;
            Assert.That(item.SelectedValue, Is.EqualTo(2));
            Assert.That(item.SelectedText, Is.EqualTo("A"));
            CollectionAssert.AreEqual(new[] { 0, 2 }, changes);
            Assert.That(item.VisualElement.Q(className: "selection-option"), Is.Null);
        }

        [Test]
        public void Group_EnumControlsUseDeclaredValuesAndCollapseAliases()
        {
            var group = new Group("Settings");
            var changes = new List<Mode>();
            var list = group.AddEnumListBox("Mode", Mode.Reverse, changes.Add);
            var combo = group.AddEnumComboBox("Preview", Mode.Slow);
            Assert.That(list.SelectedText, Is.EqualTo("Reverse"));
            Assert.That(list.VisualElement.Q(className: "selection-option"), Is.Null);
            Assert.That(list.VisualElement.Q(className: "combo-trigger").Q<UnityEngine.UIElements.Label>().text,
                Is.EqualTo("Reverse"));
            Assert.Throws<ArgumentOutOfRangeException>(() => list.SelectedIndex = 4);
            list.SelectedValue = Mode.Slow;
            list.SelectedValue = Mode.Fast;
            list.SelectedValue = Mode.Turbo;
            CollectionAssert.AreEqual(new[] { Mode.Slow, Mode.Fast }, changes);
            combo.SelectedIndex = list.SelectedIndex;
            Assert.That(combo.SelectedValue, Is.EqualTo(Mode.Fast));
            Assert.That(combo.VisualElement.Q(className: "combo-trigger").Q<UnityEngine.UIElements.Label>().text,
                Is.EqualTo(combo.SelectedText));
            Assert.Throws<ArgumentOutOfRangeException>(() => list.SelectedValue = (Mode)2);
            Assert.That(list.SelectedValue, Is.EqualTo(Mode.Fast));
        }

        [Test]
        public void InvalidChoices_RejectBeforeAddingOrModifyingControls()
        {
            var panel = new Panel();
            Assert.Throws<ArgumentNullException>(() => panel.AddListBox("A", null));
            Assert.Throws<ArgumentException>(() => panel.AddComboBox("B", Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => panel.AddListBox("C", new[] { "A", " " }));
            Assert.Throws<ArgumentOutOfRangeException>(() => panel.AddListBox("D", new[] { "A" }, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => panel.AddEnumComboBox("E", (Mode)1));
            Assert.That(panel.VisualElement.Q("ScrollViewContent").childCount, Is.Zero);

            var item = panel.AddComboBox("Valid", new[] { "A" });
            Assert.Throws<ArgumentOutOfRangeException>(() => item.SelectedIndex = 1);
            Assert.That(item.SelectedIndex, Is.Zero);
        }
    }
}
