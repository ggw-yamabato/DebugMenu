using System.IO;
using UnityEditor;
using UnityEngine;

namespace ggw.DebugMenu.Editor
{
    internal sealed class DebugMenuSettingsWindow : EditorWindow
    {
        private const string AssetPath = "Assets/Resources/" + DebugMenuSetting.ResourcePath + ".asset";
        private SerializedObject _settings;
        private Vector2 _scroll;

        [MenuItem("Tools/Debug Menu/Settings")]
        private static void ShowWindow()
        {
            var window = GetWindow<DebugMenuSettingsWindow>("Debug Menu");
            window.minSize = new Vector2(350, 320);
        }

        private void OnEnable() => Reload();
        private void OnProjectChange() => Reload();
        private void OnDisable() => _settings?.Dispose();

        private void Reload()
        {
            _settings?.Dispose();
            var asset = AssetDatabase.LoadAssetAtPath<DebugMenuSetting>(AssetPath);
            _settings = asset == null ? null : new SerializedObject(asset);
            Repaint();
        }

        private void CreateSettings()
        {
            if (File.Exists(AssetPath))
            {
                Reload();
                return;
            }

            var parts = AssetPath.Split('/');
            var parent = parts[0];
            for (int i = 1; i < parts.Length - 1; i++)
            {
                var folder = parent + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(folder))
                    AssetDatabase.CreateFolder(parent, parts[i]);
                parent = folder;
            }

            var asset = CreateInstance<DebugMenuSetting>();
            asset.StartHidden = true;
            AssetDatabase.CreateAsset(asset, AssetPath);
            Reload();
        }

        private SerializedProperty Field(string name, string label)
        {
            var property = _settings.FindProperty(name);
            EditorGUILayout.PropertyField(property, new GUIContent(label));
            return property;
        }

        private void OnGUI()
        {
            using var scroll = new EditorGUILayout.ScrollViewScope(_scroll);
            _scroll = scroll.scrollPosition;
            EditorGUILayout.LabelField("Debug Menu", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(AssetPath, EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space();
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                EditorGUILayout.HelpBox("設定を変更するには再生を停止してください。", MessageType.Info);
            using var disabled = new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode);

            if (_settings == null || _settings.targetObject == null)
            {
                if (File.Exists(AssetPath))
                    EditorGUILayout.HelpBox("同じパスに別のアセットがあります。設定を作成できません。", MessageType.Error);
                else
                {
                    EditorGUILayout.HelpBox("標準では Editor と Development Build でのみ有効です。", MessageType.Info);
                    if (GUILayout.Button("プロジェクト設定を作成")) CreateSettings();
                }
                return;
            }

            _settings.Update();
            var mode = (DebugMenuBuildMode)Field(nameof(DebugMenuSetting.BuildMode), "有効範囲").intValue;
            if (mode == DebugMenuBuildMode.AllBuilds)
                EditorGUILayout.HelpBox("製品ビルドでもデバッグメニューを使用できます。", MessageType.Warning);
            else if (mode == DebugMenuBuildMode.Disabled)
                EditorGUILayout.HelpBox("Editor を含むすべての環境でメニューの表示と操作を無効にします。", MessageType.Info);

            EditorGUILayout.Space();
            var hidden = Field(nameof(DebugMenuSetting.StartHidden), "起動時に隠す");
            var gesture = (TriggerGesture)Field(nameof(DebugMenuSetting.Gesture), "呼び出し操作").intValue;
            if (gesture != TriggerGesture.Disabled)
            {
                Field(nameof(DebugMenuSetting.Corner), "画面の位置");
                Field(nameof(DebugMenuSetting.TriggerSize), "領域の一辺（UI 単位）");
                if (gesture == TriggerGesture.LongPress)
                    Field(nameof(DebugMenuSetting.LongPressSeconds), "長押し時間（秒）");
                else
                    Field(nameof(DebugMenuSetting.TapInterval), "タップ間隔（秒）");
                Field(nameof(DebugMenuSetting.MobileOnly), "モバイル端末のみ");
            }

            if (mode != DebugMenuBuildMode.Disabled && hidden.boolValue && (gesture == TriggerGesture.Disabled ||
                    _settings.FindProperty(nameof(DebugMenuSetting.MobileOnly)).boolValue))
                EditorGUILayout.HelpBox("画面操作が無効な環境では、ゲーム側で DebugMenuSystem.Open() を呼び出してください。", MessageType.Warning);

            EditorGUILayout.Space();
            Field(nameof(DebugMenuSetting.FontSizePreset), "フォントサイズ");
            Field(nameof(DebugMenuSetting.PointerCursorTexture), "カーソル画像");
            Field(nameof(DebugMenuSetting.PointerCursorHotspot), "ホットスポット");
            if (_settings.ApplyModifiedProperties())
                AssetDatabase.SaveAssetIfDirty(_settings.targetObject);

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("変更は自動保存され、次の初期化時に反映されます。シーン個別の設定では有効範囲を広げられません。ほかの項目はシーンの設定が優先されます。", MessageType.Info);
            if (GUILayout.Button("Project で設定を表示")) EditorGUIUtility.PingObject(_settings.targetObject);
        }
    }
}
