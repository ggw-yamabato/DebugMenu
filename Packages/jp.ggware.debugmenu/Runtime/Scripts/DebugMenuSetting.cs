using UnityEngine;

namespace ggw.DebugMenu
{
    // 既存アセットで未設定の値 (0) も製品ビルドでは無効にする。
    public enum DebugMenuBuildMode
    {
        [InspectorName("Editor のみ")] EditorOnly = 1,
        [InspectorName("Editor・Development Build（標準）")] EditorAndDevelopment = 0,
        [InspectorName("すべてのビルド")] AllBuilds = 2,
        [InspectorName("完全無効")] Disabled = 3
    }

    public enum MenuFontSize
    {
        [InspectorName("10 px")] Size10 = 10,
        [InspectorName("12 px（標準）")] Size12 = 12,
        [InspectorName("14 px")] Size14 = 14,
        [InspectorName("16 px")] Size16 = 16,
        [InspectorName("18 px")] Size18 = 18,
        [InspectorName("20 px")] Size20 = 20
    }

    [CreateAssetMenu(fileName = "DebugMenuSetting", menuName = "GGW/DebugMenu/Settings")]
    public class DebugMenuSetting : ScriptableObject
    {
        // 旧アセットと公開フィールドの互換性を維持する。表示には Variables.uss を使用する。
        [HideInInspector] public Color BaseColor = new Color(0.0f, 0.0f, 0.0f, 0.5f);
        [HideInInspector] public Color FontColor = new Color(1.0f, 1.0f, 1.0f, 1.0f);
        [HideInInspector] public int FontSize = 20;

        private const string ResourceFolder = "ggw/DebugMenu/";
        public const string ResourcePath = ResourceFolder + "DebugMenuSetting";
        internal const string ThemeResourcePath = ResourceFolder + "DebugMenuTheme";

        [Header("Build")]
        [Tooltip("メニューを有効にする環境。プロジェクト設定の制限はシーン側から解除できません。")]
        public DebugMenuBuildMode BuildMode = DebugMenuBuildMode.EditorAndDevelopment;

        /// <summary>指定した環境でメニューを利用できるか判定する。不明な設定値は無効とする。</summary>
        public static bool IsEnabledForBuild(DebugMenuBuildMode mode, bool isEditor, bool isDevelopmentBuild) =>
            mode switch
            {
                DebugMenuBuildMode.EditorOnly => isEditor,
                DebugMenuBuildMode.EditorAndDevelopment => isEditor || isDevelopmentBuild,
                DebugMenuBuildMode.AllBuilds => true,
                _ => false
            };

        [Header("Menu")]
        public bool StartHidden;
        public TriggerGesture Gesture = TriggerGesture.TripleTap;
        public TriggerCorner Corner = TriggerCorner.TopLeft;
        public bool MobileOnly;
        [Range(24, 160)] public int TriggerSize = 64;
        [Range(0.15f, 1f)] public float TapInterval = 0.4f;
        [Range(0.3f, 2f)] public float LongPressSeconds = 0.6f;

        // 旧 FontSize には表示に使われていなかった 20 が保存されているため別に扱う。
        [Header("Display")]
        public MenuFontSize FontSizePreset = MenuFontSize.Size12;

        [Header("Cursor")]
        public Texture2D PointerCursorTexture;
        public Vector2 PointerCursorHotspot = Vector2.zero;
    }
}
