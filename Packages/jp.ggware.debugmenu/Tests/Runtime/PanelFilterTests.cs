using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ggw.DebugMenu.Tests
{
    public class PanelFilterTests : MenuTestFixture
    {
        private TextField Field => Root.Q<TextField>(className: "panel-filter-field");
        private VisualElement Empty => Root.Q(className: "panel-filter-empty");
        private VisualElement Focused => Root.focusController.focusedElement as VisualElement;
        private static bool Shown(VisualElement element) => element.resolvedStyle.display != DisplayStyle.None;

        [UnityTest]
        public IEnumerator Filter_StaysBetweenTitleAndScrollViewAtNarrowWidths()
        {
            Root.style.position = Position.Absolute;
            Root.style.width = 200;
            Root.style.height = 220;
            var panel = OpenPanel();
            for (int i = 0; i < 100; i++) panel.AddButton($"Button {i}", null);
            yield return null;
            yield return null;
            var scroll = panel.VisualElement.Q<ScrollView>();
            var header = panel.VisualElement.Q("Header");
            Assert.That(panel.FilterEnabled, Is.True);
            Assert.That(Field.worldBound.yMin, Is.GreaterThanOrEqualTo(header.worldBound.yMax));
            Assert.That(Field.worldBound.yMax, Is.LessThanOrEqualTo(scroll.worldBound.yMin));
            var bounds = Field.worldBound;
            scroll.scrollOffset = new Vector2(0, 500);
            yield return null;
            Assert.That(scroll.scrollOffset.y, Is.Positive);
            Assert.That(Field.worldBound, Is.EqualTo(bounds));

            Field.value = "Button 9";
            yield return null;
            Assert.That(scroll.scrollOffset.y, Is.Zero);
            Assert.That(Field.worldBound, Is.EqualTo(bounds));
            Assert.That(Field.parent.childCount, Is.EqualTo(1));
            var input = Field.Q(className: "unity-base-text-field__input");
            Assert.That(input.contentRect.width, Is.Positive);
            var iconCenter = new Vector2(bounds.xMin + 12, bounds.center.y);
            Assert.That(input.LocalToWorld(input.contentRect.min).x, Is.GreaterThan(iconCenter.x + 8));
            var target = Root.panel.Pick(iconCenter);
            Assert.That(target == Field || Field.Contains(target), Is.True);
        }

        [UnityTest]
        public IEnumerator MatchesLabels_NotChosenValues_AndPreservesControlState()
        {
            var panel = OpenPanel();
            int calls = 0;
            var button = panel.AddButton("ReLoad", _ => calls++);
            var check = panel.AddCheckBox("Load assets", true, _ => calls++);
            panel.AddLabel("Load time");
            panel.AddSeparator();
            panel.AddValue("Load count", 0, 10, 2, _ => calls++);
            var combo = panel.AddComboBox("Scene", new[] { "Loading", "Home" }, 0, _ => calls++);
            var tint = panel.AddColorPicker("Load tint", Color.green, _ => calls++);
            yield return null;
            Field.value = "  LoAd ";
            yield return null;
            Assert.That(Shown(button.VisualElement), Is.True);
            Assert.That(Shown(check.VisualElement), Is.True);
            Assert.That(Shown(Root.Q(className: "label")), Is.True);
            Assert.That(Shown(Root.Q(className: "value-container")), Is.True);
            Assert.That(Shown(tint.VisualElement), Is.True);
            Assert.That(Shown(combo.VisualElement), Is.False);
            Assert.That(Shown(Root.Q(className: "separator")), Is.False);
            Field.value = "scene";
            yield return null;
            Assert.That(Shown(combo.VisualElement), Is.True);
            Assert.That(Shown(button.VisualElement), Is.False);
            Field.value = "  ";
            yield return null;
            Assert.That(Shown(button.VisualElement), Is.True);
            Assert.That(Shown(Root.Q(className: "separator")), Is.True);
            Assert.That(check.IsChecked, Is.True);
            Assert.That(combo.SelectedIndex, Is.Zero);
            Assert.That(tint.Value, Is.EqualTo(Color.green));
            Assert.That(calls, Is.Zero);
        }

        [UnityTest]
        public IEnumerator NestedMatches_ExpandTemporarilyAndRestoreEachGroup()
        {
            var group = OpenPanel().AddGroup("Player");
            var nested = new Group("Graphics");
            group.AddItem(nested);
            var first = nested.AddButton("影の品質", null).VisualElement;
            var second = nested.AddButton("Lighting", null).VisualElement;
            var sibling = group.AddButton("Other", null).VisualElement;
            DebugMenuSystem.BeginNavigation();
            yield return null;
            Submit(group.VisualElement.Q(className: "group-toggle-button"));
            Field.value = "品質";
            yield return null;
            Assert.That(Shown(nested.VisualElement), Is.True);
            Assert.That(Shown(first.parent), Is.True);
            Assert.That(Shown(first), Is.True);
            Assert.That(Shown(second), Is.False);
            Assert.That(Shown(sibling), Is.False);
            Field.value = "player";
            yield return null;
            Assert.That(Shown(second), Is.True);
            Assert.That(Shown(sibling), Is.True);
            Field.value = "xyz";
            yield return null;
            Assert.That(Shown(group.VisualElement), Is.False);
            Assert.That(Shown(Empty), Is.True);
            Field.value = string.Empty;
            yield return null;
            Assert.That(Field.value, Is.Empty);
            Assert.That(Shown(sibling.parent), Is.True);
            Assert.That(Shown(first.parent), Is.False);
            Assert.That(Shown(Empty), Is.False);
        }

        [UnityTest]
        public IEnumerator AddingItemsDuringSearch_RefreshesResultsAndLeavesHiddenItemsAlone()
        {
            var panel = OpenPanel();
            var hidden = panel.AddButton("Network", null);
            hidden.View.Hide();
            var group = panel.AddGroup("Settings");
            yield return null;
            Field.value = "net";
            yield return null;
            Assert.That(Shown(Empty), Is.True);
            var unrelated = panel.AddButton("Input", null);
            var match = group.AddCheckBox("Network", false, null);
            yield return null;
            Assert.That(Shown(Empty), Is.False);
            Assert.That(Shown(group.VisualElement), Is.True);
            Assert.That(Shown(match.VisualElement.parent), Is.True);
            Assert.That(Shown(unrelated.VisualElement), Is.False);
            panel.FilterEnabled = false;
            yield return null;
            Assert.That(Shown(Field.parent), Is.False);
            Assert.That(Shown(unrelated.VisualElement), Is.True);
            Assert.That(Shown(match.VisualElement.parent), Is.False);
            Assert.That(Shown(hidden.VisualElement), Is.False);
            panel.FilterEnabled = true;
            yield return null;
            Assert.That(Field.value, Is.Empty);
            Assert.That(Shown(Field.parent), Is.True);
        }

        [UnityTest]
        public IEnumerator ChangingLabel_UpdatesMatchesAndEmptyMessageWithoutRetyping()
        {
            var counter = new Label("Hits 0");
            OpenPanel().AddItem(counter);
            Field.value = "hits 1";
            yield return null;
            Assert.That(Shown(Empty), Is.True);

            counter.Text = "Hits 1";
            yield return null;
            Assert.That(Shown(counter.VisualElement), Is.True);
            Assert.That(Shown(Empty), Is.False);

            counter.Text = "Hits 2";
            yield return null;
            Assert.That(Shown(counter.VisualElement), Is.False);
            Assert.That(Shown(Empty), Is.True);
            Assert.That(Field.value, Is.EqualTo("hits 1"));
        }

        [UnityTest]
        public IEnumerator RenamingGroupedItemWhileDetached_RefreshesGroupAndPreservesState()
        {
            var panel = OpenPanel();
            var group = panel.AddGroup("Settings");
            var check = group.AddCheckBox("Audio", true, _ => Assert.Fail("Unexpected value change"));
            Field.value = "sound";
            yield return null;
            Assert.That(Shown(group.VisualElement), Is.False);

            DebugMenuSystem.SetContentMenuVisible(false);
            check.Text = "Sound";
            DebugMenuSystem.SetContentMenuVisible(true);
            Menu.TogglePanel(panel);
            yield return null;
            Assert.That(Shown(group.VisualElement), Is.True);
            Assert.That(Shown(check.VisualElement.parent), Is.True);
            Assert.That(Shown(check.VisualElement), Is.True);
            Assert.That(Shown(Empty), Is.False);

            Field.value = string.Empty;
            yield return null;
            Assert.That(Shown(check.VisualElement.parent), Is.False);
            Assert.That(check.IsChecked, Is.True);
        }

        [UnityTest]
        public IEnumerator DisablingFilterWhileDetached_ClearsSearchBeforeReopening()
        {
            var panel = OpenPanel();
            var item = panel.AddButton("Audio", null);
            yield return null;
            Field.value = "other";
            yield return null;
            Assert.That(Shown(item.VisualElement), Is.False);
            DebugMenuSystem.SetContentMenuVisible(false);
            Assert.That(panel.VisualElement.panel, Is.Null);
            panel.FilterEnabled = false;
            DebugMenuSystem.SetContentMenuVisible(true);
            Menu.TogglePanel(panel);
            yield return null;
            Assert.That(Shown(item.VisualElement), Is.True);
            Assert.That(Shown(Empty), Is.False);
        }

        [UnityTest]
        public IEnumerator Navigation_SkipsHiddenRowsAndCancelsSearchBeforeLeavingPanel()
        {
            var panel = OpenPanel();
            var first = panel.AddButton("Debug", null).VisualElement;
            var last = panel.AddButton("Audio", null).VisualElement;
            DebugMenuSystem.BeginNavigation();
            yield return null;
            yield return null;
            Assert.That(Focused, Is.SameAs(first));
            using (var find = KeyDownEvent.GetPooled('f', KeyCode.F, EventModifiers.Control))
                Send(first, find);
            Assert.That(Focused, Is.SameAs(Field));
            Field.value = "audio";
            yield return null;
            using (var move = NavigationMoveEvent.GetPooled(Vector2.down)) Send(Focused, move);
            Assert.That(Focused, Is.SameAs(last));
            using (var cancel = NavigationCancelEvent.GetPooled()) Send(Focused, cancel);
            yield return null;
            Assert.That(panel.IsVisible, Is.True);
            Assert.That(Field.value, Is.Empty);
            Assert.That(Shown(first), Is.True);
            Assert.That(Focused, Is.SameAs(Field));
            using (var cancel = NavigationCancelEvent.GetPooled()) Send(Focused, cancel);
            Assert.That(panel.IsVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator PanelFilter_IsIndependentOfChildPanelAndComboSearch()
        {
            var panel = OpenPanel();
            var child = new Panel("Child");
            child.AddButton("Save", null);
            panel.AddChildPanel("Open", child);
            var combo = panel.AddComboBox("Stage", new[] { "Island", "Town" });
            yield return null;
            Field.value = "stage";
            yield return null;
            Click(combo.VisualElement.Q("ComboTrigger"));
            var search = Root.Q<TextField>(className: "combo-search");
            search.value = "town";
            Click(Root.Q(className: "popup-overlay"));
            Assert.That(Field.value, Is.EqualTo("stage"));
            Field.value = "open";
            yield return null;
            Click(panel.VisualElement.Q("Open"));
            yield return null;
            Assert.That(child.IsVisible, Is.True);
            Assert.That(child.VisualElement.Q<TextField>().value, Is.Empty);
            Assert.That(Shown(child.VisualElement.Q("Save")), Is.True);
            DebugMenuSystem.BeginNavigation();
            Submit(child.VisualElement.Q("BackButton"));
            yield return null;
            Assert.That(panel.IsVisible, Is.True);
            Assert.That(Field.value, Is.EqualTo("open"));
            Assert.That(Shown(combo.VisualElement), Is.False);
        }
    }
}
