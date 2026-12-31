using NUnit.Framework;
using UnityEngine.UIElements;
using TextLabel = UnityEngine.UIElements.Label;

namespace ggw.DebugMenu.Tests
{
    public class ValueTests
    {
        [Test]
        public void IntegerValue_DisplaysEveryDigitAboveFloatPrecision()
        {
            var value = new Value("Count", 0, 20_000_000, 16_777_217);
            var label = value.VisualElement.Q<TextLabel>(className: "value-text");
            Assert.That(label.text, Is.EqualTo("16777217"));
        }

        [Test]
        public void IntegerValue_ClampsInitialValueAndDisplayWithoutNotifying()
        {
            var value = new Value("Count", 0, 10, 99, _ => Assert.Fail("Unexpected initial change"));

            AssertValueAndDisplay(value, 10f);
        }

        [Test]
        public void TypedValues_KeepExactValuesAndApplyTypedValidators()
        {
            var count = new Value<int>("Count", int.MinValue, int.MaxValue, 16_777_217);
            Assert.That(count.CurrentValue, Is.EqualTo(16_777_217));
            count.CurrentValue = int.MinValue;
            Assert.That(count.CurrentValue, Is.EqualTo(int.MinValue));
            Assert.That(count.VisualElement.Q<TextLabel>(className: "value-text").text, Is.EqualTo(int.MinValue.ToString()));

            const long limit = 9_007_199_254_740_993L;
            var score = new Value<long>("Score", long.MinValue, long.MaxValue, long.MaxValue,
                validator: v => System.Math.Min(v, limit));
            Assert.That(score.CurrentValue, Is.EqualTo(limit));
            score.CurrentValue = long.MinValue;
            Assert.That(score.CurrentValue, Is.EqualTo(long.MinValue));

            var speed = new Value<float>("Speed", 0f, 10f, 0.25f, validator: v => UnityEngine.Mathf.Min(v, 5f));
            Assert.That(speed.CurrentValue, Is.EqualTo(0.25f));
            speed.CurrentValue = 8.5f;
            Assert.That(speed.CurrentValue, Is.EqualTo(5f));
        }

        [Test]
        public void FloatValue_ValidatesInitialValueBeforeDisplayingIt()
        {
            var value = new Value("Speed", 0f, 10f, 8f, validator: v => UnityEngine.Mathf.Min(v, 5f));

            AssertValueAndDisplay(value, 5f);
        }

        [TestCase(-2f, -1f)]
        [TestCase(-0.25f, -0.25f)]
        [TestCase(2f, 1f)]
        public void FloatValue_ClampsToRangeAndUpdatesDisplay(float input, float expected)
        {
            var value = new Value("Speed", -1f, 1f, 0f);
            value.CurrentValue = input;

            AssertValueAndDisplay(value, expected);
        }

        [TestCase(-10f, -5)]
        [TestCase(-1.7f, -2)]
        [TestCase(1.4f, 1)]
        [TestCase(1.6f, 2)]
        [TestCase(10f, 5)]
        public void IntegerValue_RoundsAndClamps(float input, int expected)
        {
            var value = new Value("Count", -5, 5, 0);
            value.CurrentValue = input;

            AssertValueAndDisplay(value, expected);
        }

        [Test]
        public void CurrentValue_AppliesCustomValidatorBeforeUpdatingDisplay()
        {
            var value = new Value("Speed", 0f, 10f, 0f, validator: v => v < 3f ? 0f : v);
            value.CurrentValue = 2.75f;
            AssertValueAndDisplay(value, 0f);
            value.CurrentValue = 3.25f;
            AssertValueAndDisplay(value, 3.25f);
        }

        private static void AssertValueAndDisplay(Value value, float expected)
        {
            Assert.That(value.CurrentValue, Is.EqualTo(expected));
            var display = value.VisualElement.Q<TextLabel>(className: "value-text");
            Assert.That(display.text, Is.EqualTo(expected.ToString()));
        }
    }
}
