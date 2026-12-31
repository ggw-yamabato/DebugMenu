using NUnit.Framework;
using UnityEngine;

namespace ggw.DebugMenu.Tests
{
    public class BuildModeTests
    {
        [TestCase(DebugMenuBuildMode.EditorOnly, true, false, false)]
        [TestCase(DebugMenuBuildMode.EditorAndDevelopment, true, true, false)]
        [TestCase(DebugMenuBuildMode.AllBuilds, true, true, true)]
        [TestCase(DebugMenuBuildMode.Disabled, false, false, false)]
        [TestCase((DebugMenuBuildMode)99, false, false, false)]
        public void Mode_ControlsEditorDevelopmentAndRelease(DebugMenuBuildMode mode,
            bool editor, bool development, bool release)
        {
            Assert.That(DebugMenuSetting.IsEnabledForBuild(mode, true, true), Is.EqualTo(editor));
            Assert.That(DebugMenuSetting.IsEnabledForBuild(mode, true, false), Is.EqualTo(editor));
            Assert.That(DebugMenuSetting.IsEnabledForBuild(mode, false, true), Is.EqualTo(development));
            Assert.That(DebugMenuSetting.IsEnabledForBuild(mode, false, false), Is.EqualTo(release));
        }

        [Test]
        public void NewAndLegacySettings_DefaultToEditorAndDevelopment()
        {
            var setting = ScriptableObject.CreateInstance<DebugMenuSetting>();
            try
            {
                Assert.That(setting.BuildMode, Is.EqualTo(DebugMenuBuildMode.EditorAndDevelopment));
                JsonUtility.FromJsonOverwrite("{\"StartHidden\":true}", setting);
                Assert.That(setting.StartHidden, Is.True);
                Assert.That(setting.BuildMode, Is.EqualTo(DebugMenuBuildMode.EditorAndDevelopment));
                Assert.That(default(DebugMenuBuildMode), Is.EqualTo(DebugMenuBuildMode.EditorAndDevelopment));
            }
            finally
            {
                Object.DestroyImmediate(setting);
            }
        }
    }
}
