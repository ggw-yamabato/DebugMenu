using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ggw.DebugMenu.Tests
{
    public class NavigationTests : MenuTestFixture
    {
        private VisualElement Focused => Root.focusController.focusedElement as VisualElement;

        private void Move(Vector2 direction)
        {
            using var move = NavigationMoveEvent.GetPooled(direction);
            Send(Focused, move);
        }

        private void Cancel()
        {
            using var cancel = NavigationCancelEvent.GetPooled();
            Send(Focused, cancel);
        }

        [UnityTest]
        public IEnumerator Navigation_TracksOwnershipSeparatelyFromVisibility()
        {
            var button = Menu.AddButton("Home", null).VisualElement;
            var changes = new List<bool>();
            DebugMenuSystem.OnNavigationChanged += changes.Add;
            try
            {
                DebugMenuSystem.Close();
                DebugMenuSystem.Open();
                yield return null;
                Assert.That(DebugMenuSystem.IsNavigating, Is.False);
                Assert.That(Focused, Is.Not.SameAs(button));

                DebugMenuSystem.BeginNavigation();
                DebugMenuSystem.BeginNavigation();
                yield return null;
                yield return null;
                Assert.That(Focused, Is.SameAs(button));
                DebugMenuSystem.EndNavigation();
                DebugMenuSystem.EndNavigation();
                Assert.That(DebugMenuSystem.IsOpen, Is.True);
                Assert.That(Focused, Is.Not.SameAs(button));

                DebugMenuSystem.Close();
                DebugMenuSystem.BeginNavigation();
                Assert.That(DebugMenuSystem.IsOpen, Is.True);
                DebugMenuSystem.Close();
                Assert.That(DebugMenuSystem.IsNavigating, Is.False);
                CollectionAssert.AreEqual(new[] { true, false, true, false }, changes);
            }
            finally
            {
                DebugMenuSystem.OnNavigationChanged -= changes.Add;
            }
        }

        [UnityTest]
        public IEnumerator PointerMode_IgnoresGameNavigationButAcceptsClicks()
        {
            int calls = 0;
            var first = Menu.AddButton("First", _ => calls++).VisualElement;
            Menu.AddButton("Next", null);
            yield return null;
            first.Focus();
            Move(Vector2.right);
            Assert.That(Focused, Is.SameAs(first));
            Submit(first);
            Assert.That(calls, Is.Zero);
            Click(first);
            Assert.That(calls, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Bars_MoveSkipDisabledAndRecoverAfterReplacement()
        {
            int calls = 0;
            var first = Menu.AddButton("First", null).VisualElement;
            Menu.AddButton("Disabled", null).VisualElement.SetEnabled(false);
            var last = Menu.AddButton("Last", _ => calls++).VisualElement;
            var global = new MenuBar();
            var bottom = global.AddButton("Global", null).VisualElement;
            DebugMenuSystem.SetGlobalMenu(global);
            DebugMenuSystem.BeginNavigation();
            yield return null;
            yield return null;

            Assert.That(Focused, Is.SameAs(first));
            Move(Vector2.right);
            Assert.That(Focused, Is.SameAs(last));
            Submit(Focused);
            Assert.That(calls, Is.EqualTo(1));
            Move(Vector2.down);
            Assert.That(Focused, Is.SameAs(bottom));
            Move(Vector2.up);
            Assert.That(Focused, Is.SameAs(first));
            var replacement = new MenuBar();
            var next = replacement.AddButton("Battle", null).VisualElement;
            DebugMenuSystem.SetContentMenu(replacement);
            yield return null;
            yield return null;
            Assert.That(Focused, Is.SameAs(next));
            replacement.Hide();
            yield return null;
            yield return null;
            Assert.That(Focused, Is.SameAs(bottom));
            Cancel();
            Assert.That(DebugMenuSystem.IsOpen, Is.False);
        }

        [UnityTest]
        public IEnumerator Cancel_ReturnsToEachOpenerIncludingSharedGlobalPanel()
        {
            var panel = Menu.AddPanel(new Panel("Tools"));
            panel.AddButton("First", null);
            var child = new Panel("Details");
            panel.AddChildPanel("More", child);
            var inner = child.AddButton("Inner", null).VisualElement;
            var global = new MenuBar();
            global.AddPanel(panel);
            DebugMenuSystem.SetGlobalMenu(global);
            DebugMenuSystem.BeginNavigation();
            yield return null;
            yield return null;
            Move(Vector2.down);
            Submit(Focused);
            yield return null;
            yield return null;
            Assert.That(Focused, Is.SameAs(panel.VisualElement.Q("First")));
            Move(Vector2.down);
            Submit(Focused);
            yield return null;
            yield return null;
            Assert.That(Focused, Is.SameAs(inner));
            Cancel();
            yield return null;
            yield return null;
            Assert.That(Focused, Is.SameAs(panel.VisualElement.Q("More")));
            Cancel();
            yield return null;
            yield return null;
            Assert.That(Focused, Is.SameAs(global.FindItem("Tools").VisualElement));
            Assert.That(DebugMenuSystem.IsNavigating, Is.True);
        }

        [UnityTest]
        public IEnumerator Popup_CancelOnlyDismissesTopLayer()
        {
            var panel = OpenPanel();
            var button = panel.AddButton("Ask", _ => DebugMenuSystem.ShowConfirm("Title", "Message", null));
            panel.AddValue("Count", 0, 10, 2, null);
            DebugMenuSystem.BeginNavigation();
            yield return null;
            yield return null;
            Submit(Focused);
            yield return null;
            Assert.That(Focused.ClassListContains("popup-cancel"), Is.True);
            Cancel();
            Assert.That(Focused, Is.SameAs(button.VisualElement));
            Move(Vector2.down);
            Move(Vector2.down);
            var display = panel.VisualElement.Q(className: "value-display");
            Assert.That(Focused, Is.SameAs(display));
            Submit(Focused);
            yield return null;
            Assert.That(DebugMenuSystem.IsPopupOpen, Is.True);
            Cancel();
            Assert.That(DebugMenuSystem.IsPopupOpen, Is.False);
            Assert.That(panel.IsVisible, Is.True);
            Assert.That(Focused, Is.SameAs(display));
        }

        [UnityTest]
        public IEnumerator BottomBar_EntersOnGlobalItemAndMovesLeftToSystemHide()
        {
            var top = Menu.AddButton("Tools", null).VisualElement;
            var global = new MenuBar();
            var home = global.AddButton("Home", null).VisualElement;
            DebugMenuSystem.SetGlobalMenu(global);
            DebugMenuSystem.BeginNavigation();
            yield return null;
            yield return null;
            var hide = Root.Q(className: "menu-hide");
            Move(Vector2.down);
            Assert.That(Focused, Is.SameAs(home));
            Move(Vector2.left);
            Assert.That(Focused, Is.SameAs(hide));
            Move(Vector2.right);
            Assert.That(Focused, Is.SameAs(home));
            Move(Vector2.up);
            Assert.That(Focused, Is.SameAs(top));
            DebugMenuSystem.ClearGlobalMenu();
            yield return null;
            Move(Vector2.down);
            Assert.That(Focused, Is.SameAs(hide));
            Submit(Focused);
            yield return null;
            Assert.That(DebugMenuSystem.IsOpen, Is.False);
            Assert.That(DebugMenuSystem.IsNavigating, Is.False);
        }

        [UnityTest]
        public IEnumerator RemovingLastItem_FocusesCloseUntilCancelled()
        {
            Menu.AddButton("Only", null);
            DebugMenuSystem.BeginNavigation();
            yield return null;
            yield return null;
            DebugMenuSystem.ClearContentMenu();
            yield return null;
            yield return null;
            yield return null;
            var hide = Root.Q(className: "menu-hide");
            Assert.That(DebugMenuSystem.IsNavigating, Is.True);
            Assert.That(Focused, Is.SameAs(hide));
            Move(Vector2.up);
            Assert.That(Focused, Is.SameAs(hide));
            Cancel();
            Assert.That(DebugMenuSystem.IsOpen, Is.False);
            Assert.That(DebugMenuSystem.IsNavigating, Is.False);
        }

        [UnityTest]
        public IEnumerator IntegerSlider_StepsAcrossFloatPrecisionBoundary()
        {
            var changes = new List<int>();
            OpenPanel().AddValue("Score", 0, 20_000_000, 16_777_216, changes.Add);
            DebugMenuSystem.BeginNavigation();
            yield return null;
            yield return null;

            Move(Vector2.right);
            Move(Vector2.right);
            Move(Vector2.left);
            CollectionAssert.AreEqual(new[] { 16_777_217, 16_777_218, 16_777_217 }, changes);
        }

        [UnityTest]
        public IEnumerator LongSlider_StepsOneAtATimeWithoutWrappingAtEitherLimit()
        {
            var changes = new List<long>();
            var score = OpenPanel().AddValue("Score", long.MinValue, long.MaxValue, long.MaxValue - 1, changes.Add);
            DebugMenuSystem.BeginNavigation();
            yield return null;
            yield return null;

            Move(Vector2.right);
            Move(Vector2.right);
            Move(Vector2.left);
            score.CurrentValue = long.MinValue;
            Move(Vector2.left);
            Move(Vector2.right);
            CollectionAssert.AreEqual(new[] { long.MaxValue, long.MaxValue - 1, long.MinValue, long.MinValue + 1 }, changes);
        }

        [UnityTest]
        public IEnumerator IntegerSlider_StepsByOneEvenWithASmallRange()
        {
            var changes = new List<int>();
            var panel = OpenPanel();
            panel.AddValue("Lives", 0, 5, 4, changes.Add);
            DebugMenuSystem.BeginNavigation();
            yield return null;
            yield return null;
            Assert.That(Focused, Is.SameAs(panel.VisualElement.Q<Slider>()));
            Move(Vector2.right);
            Move(Vector2.right);
            Move(Vector2.left);
            CollectionAssert.AreEqual(new[] { 5, 4 }, changes);
        }

        [UnityTest]
        public IEnumerator Panel_SkipsCollapsedItemsAndScrollsIntoView()
        {
            var panel = OpenPanel();
            panel.AddGroup("Hidden").AddCheckBox("Child", false, null);
            VisualElement last = null;
            for (int i = 0; i < 80; i++) last = panel.AddButton($"Item {i}", null).VisualElement;
            DebugMenuSystem.BeginNavigation();
            yield return null;
            yield return null;
            Move(Vector2.down);
            Assert.That(Focused.name, Is.EqualTo("Item 0"));
            for (int i = 1; i < 80; i++) Move(Vector2.down);
            yield return null;
            yield return null;
            Assert.That(Focused, Is.SameAs(last));
            var scroll = panel.VisualElement.Q<ScrollView>();
            Assert.That(scroll.scrollOffset.y, Is.GreaterThan(0));
            Assert.That(scroll.contentViewport.worldBound.Contains(last.worldBound.center), Is.True);
        }
    }
}
