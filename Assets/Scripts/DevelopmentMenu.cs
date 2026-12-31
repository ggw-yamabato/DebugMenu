using System.Collections.Generic;
using ggw.DebugMenu;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class DevelopmentMenu : MonoBehaviour
{
#if ENABLE_INPUT_SYSTEM
    private InputAction _shortcut;

    private void OnEnable()
    {
        if (!DebugMenuSystem.IsEnabled) return;
        _shortcut = new InputAction("Debug Menu", InputActionType.Button, "<Keyboard>/f1");
        _shortcut.AddBinding("<Gamepad>/select");
        _shortcut.performed += _ =>
        {
            if (DebugMenuSystem.IsNavigating) DebugMenuSystem.Close();
            else DebugMenuSystem.BeginNavigation();
        };
        _shortcut.Enable();
    }

    private void OnDisable()
    {
        if (_shortcut == null) return;
        _shortcut.Dispose();
        _shortcut = null;
        DebugMenuSystem.EndNavigation();
    }
#endif

    private void Start()
    {
        if (!DebugMenuSystem.IsEnabled) return;
        var global = new MenuBar { Name = "Global" };
        global.AddButton("Home", _ => ShowContent("Home"));
        global.AddButton("Battle", _ => ShowContent("Battle"));
        global.AddButton("Clear", _ => DebugMenuSystem.ClearContentMenu());
        global.AddPanel(CreatePanel("Global Tools"));
        DebugMenuSystem.SetGlobalMenu(global);
        ShowContent("Home");
    }

    private static void ShowContent(string screen)
    {
        var menu = new MenuBar { Name = screen };
        menu.AddPanel(CreatePanel(screen + " Tools"));
        menu.AddButton("Log " + screen, _ => Debug.Log(screen));
        menu.AddButton("Alert", _ => DebugMenuSystem.ShowAlert("Current screen", $"You are on the {screen} screen."));
        menu.AddButton("Confirm", _ => DebugMenuSystem.ShowConfirm(
            $"Reset {screen} settings?", "All values on this screen will return to their defaults.",
            () =>
            {
                ShowContent(screen);
                DebugMenuSystem.ShowAlert("Settings reset", $"{screen} defaults restored.");
            }, confirmText: "Reset"));
        DebugMenuSystem.SetContentMenu(menu);
    }

    private enum Difficulty { Easy = 10, Normal = 20, Hard = 50 }

    private static Panel CreatePanel(string title)
    {
        var panel = new Panel(title);

        var subPanel = CreateSubPanel();
        panel.AddChildPanel("Open SubPanel", subPanel);

        panel.AddCheckBox("CheckBox1", true, isChecked =>
        {
            Debug.Log($"CheckBox1 is now {isChecked}");
        });

        panel.AddColorPicker("Tint", new Color32(52, 164, 236, 210),
            color => Debug.Log($"Tint: #{ColorUtility.ToHtmlStringRGBA(color)}"));

        panel.AddSeparator();
        panel.AddLabel("Adjust Value:");
        panel.AddValue("Float Value:", 0f, 1f, 0f, newValue =>
        {
            Debug.Log($"Value adjusted to {newValue}");
        });

        panel.AddValue("Integer Value:", 0, 100, 50, newValue =>
        {
            Debug.Log($"Integer value adjusted to {newValue}");
        });

        panel.AddSeparator();
        var cameras = new List<string> { "Follow", "Free", "Fixed" };
        panel.AddListBox("Camera", cameras, 0, index => Debug.Log($"Camera: {cameras[index]}"));
        var stages = new List<string> { "Town", "Forest", "Lake", "Desert", "Caves", "Ruins", "Tower", "Castle" };
        panel.AddComboBox("Stage", stages, 1, index => Debug.Log($"Stage: {stages[index]}"));
        panel.AddEnumListBox("Difficulty", Difficulty.Normal, value => Debug.Log($"Difficulty: {value}"));

        var group = panel.AddGroup("Sample Group");
        group.AddEnumComboBox("Preview difficulty", Difficulty.Easy, value => Debug.Log($"Preview: {value}"));
        group.AddLabel("Group Label");
        group.AddCheckBox("Group CheckBox", false, isChecked =>
        {
            Debug.Log($"Group CheckBox is now {isChecked}");
        });
        group.AddValue("Group Value:", 0, 10, 5, newValue =>
        {
            Debug.Log($"Group Value adjusted to {newValue}");
        });

        for (int i = 0; i < 100; i++)
        {
            if (i % 10 == 0)
            {
                panel.AddSeparator();
                panel.AddLabel($"Label {i + 1}");
            }
            panel.AddButton($"Button {i + 1}", button =>
            {
                Debug.Log($"{button.Label} Clicked");
            });
        }

        return panel;
    }

    private static Panel CreateSubPanel()
    {
        var panel = new Panel();
        panel.AddButton("SubItem1", _ =>
        {
            Debug.Log("SubItem1 Clicked");
        });
        panel.AddButton("SubItem2", _ =>
        {
            Debug.Log("SubItem2 Clicked");
        });

        return panel;
    }
}
