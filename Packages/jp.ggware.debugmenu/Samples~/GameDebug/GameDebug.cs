using UnityEngine;
using UnityEngine.UIElements;
using UILabel = UnityEngine.UIElements.Label;

namespace ggw.DebugMenu.Samples
{
    public sealed class GameDebug : MonoBehaviour
    {
        private enum ScreenMode { Title, Field, Battle }
        private enum Difficulty { Easy, Normal, Hard }

        [SerializeField] private Camera _camera;
        [SerializeField] private Shader _shader;
        [SerializeField] private StyleSheet _hudStyle;

        private ValeWorld _world;
        private float _initialFov;
        private ScreenMode _screen;
        private MenuBar _global, _field, _battle;
        private Panel _player, _encounter;
        private CheckBox _invincible, _paused, _shield, _fog, _showHud;
        private Value<int> _hp;
        private Value<long> _gold;
        private Value<float> _speed, _hour, _size;
        private ColorPicker _cape, _light;
        private Selection<int> _weather, _enemy, _weapon;
        private Selection<Difficulty> _difficulty;

        private VisualElement _hud, _stats, _health, _title;
        private UILabel _area, _status, _coins;

        private void OnEnable()
        {
            if (!DebugMenuSystem.IsEnabled) return;

            _initialFov = _camera.fieldOfView;
            _world = new ValeWorld(transform, _shader);
            ResetGame();
            if (DebugMenuSystem.TryGetRootVisualElement(out var root)) CreateHud(root);
        }

        private void OnDisable()
        {
            if (_world == null) return;
            DebugMenuSystem.ClearContentMenu(_field);
            DebugMenuSystem.ClearContentMenu(_battle);
            if (DebugMenuSystem.GlobalMenu == _global) DebugMenuSystem.ClearGlobalMenu();
            _hud?.RemoveFromHierarchy();
            _hud = null;
            if (_camera != null) _camera.fieldOfView = _initialFov;
            _world.Dispose();
            _world = null;
        }

        private void ResetGame()
        {
            _world.Reset();
            _player = CreatePlayerPanel();
            _encounter = CreateBattlePanel();

            // The same Player panel keeps its values when the top bar changes.
            _field = new MenuBar();
            _field.AddPanel(_player);
            _field.AddPanel(CreateEnvironmentPanel());
            _field.AddButton("Collect Gold", _ => _gold.CurrentValue += 100);

            _battle = new MenuBar();
            _battle.AddPanel(_encounter);
            _battle.AddPanel(_player);
            _battle.AddButton("Return to Field", _ => SwitchTo(ScreenMode.Field));

            _global = new MenuBar();
            _global.VisualElement.styleSheets.Add(_hudStyle);
            _global.VisualElement.AddToClassList("vale-navigation");
            _global.AddButton("Title", _ => SwitchTo(ScreenMode.Title));
            _global.AddButton("Field", _ => SwitchTo(ScreenMode.Field));
            _global.AddButton("Battle", _ => SwitchTo(ScreenMode.Battle));
            var system = _global.AddPanel(new Panel("System"));
            _paused = system.AddCheckBox("Pause Simulation", false);
            _showHud = system.AddCheckBox("Show HUD", true);
            system.AddButton("About", _ => DebugMenuSystem.ShowAlert("Ember Vale",
                "Choose Field to edit the hero and weather, or Battle to spawn enemies."));
            _global.AddButton("Reload", _ => DebugMenuSystem.ShowConfirm("Reload",
                "Reset the hero, enemies and environment?", ResetGame));

            _hp.OnValueChanged += _ => RefreshHud();
            _gold.OnValueChanged += _ => RefreshHud();
            _invincible.OnValueChanged += _ => RefreshHud();
            _paused.OnValueChanged += _ => RefreshHud();
            _showHud.OnValueChanged += _ => RefreshHud();
            DebugMenuSystem.SetGlobalMenu(_global);
            SwitchTo(ScreenMode.Field);
        }

        private void SwitchTo(ScreenMode screen)
        {
            _screen = screen;
            switch (screen)
            {
                case ScreenMode.Title:
                    DebugMenuSystem.ClearContentMenu();
                    break;
                case ScreenMode.Field:
                    DebugMenuSystem.SetContentMenu(_field);
                    DebugMenuSystem.ShowPanel(_player);
                    break;
                case ScreenMode.Battle:
                    DebugMenuSystem.SetContentMenu(_battle);
                    DebugMenuSystem.ShowPanel(_encounter);
                    break;
            }
            RefreshHud();
        }

        private Panel CreatePlayerPanel()
        {
            var player = new Panel("Player");
            _invincible = player.AddCheckBox("Invincible", false);
            _hp = player.AddValue("HP", 0, 100, 75);
            _speed = player.AddValue("Move Speed", 0f, 10f, 3.5f);
            _gold = player.AddValue("Gold", 0L, 9999999999L, 1250L);
            player.AddButton("Restore HP", _ => _hp.CurrentValue = 100);
            player.AddButton("Take Damage", _ => Damage(25));

            var gear = new Panel("Equipment");
            _weapon = gear.AddListBox("Weapon", new[] { "Sword", "Staff", "None" });
            _shield = gear.AddCheckBox("Shield", true);
            _cape = gear.AddColorPicker("Cape Color", new Color32(231, 51, 55, 255));
            player.AddChildPanel("Equipment", gear);
            return player;
        }

        private void Damage(int amount)
        {
            if (!_invincible.IsChecked) _hp.CurrentValue = Mathf.Max(0, _hp.CurrentValue - amount);
        }

        private Panel CreateBattlePanel()
        {
            var battle = new Panel("Encounter");
            _enemy = battle.AddComboBox("Enemy Type", ValeWorld.EnemyNames);
            _difficulty = battle.AddEnumListBox("Difficulty", Difficulty.Normal);
            battle.AddButton("Spawn Enemy", _ =>
            {
                _world.Spawn(_enemy.SelectedValue);
                RefreshHud();
            });
            battle.AddButton("Clear Enemies", _ =>
            {
                _world.ClearEnemies();
                RefreshHud();
            });

            var settings = battle.AddGroup("Enemy Settings");
            _size = settings.AddValue("Size", .5f, 1.5f, 1f);
            settings.AddButton("Enemy Attack", _ =>
            {
                int damage = _difficulty.SelectedValue switch
                {
                    Difficulty.Easy => 5,
                    Difficulty.Normal => 10,
                    _ => 20
                };
                Damage(damage * _world.EnemyCount);
            });
            return battle;
        }

        private Panel CreateEnvironmentPanel()
        {
            var panel = new Panel("Environment");
            _hour = panel.AddValue("Time of Day", 0f, 24f, 14f);
            _light = panel.AddColorPicker("Light Color", Color.white);
            _weather = panel.AddListBox("Weather", new[] { "Clear", "Overcast", "Rain" });
            _fog = panel.AddCheckBox("Fog", false);
            return panel;
        }

        private void Update()
        {
            if (_world == null) return;
            float fov = Mathf.Max(_initialFov, 65f - _camera.aspect * 16);
            if (!Mathf.Approximately(fov, _camera.fieldOfView)) _camera.fieldOfView = fov;
            _world.SetEnvironment(_hour.CurrentValue, _light.Value, _weather.SelectedValue, _fog.IsChecked);
            _world.SetHero(_screen != ScreenMode.Title, _hp.CurrentValue > 0, _weapon.SelectedValue,
                _shield.IsChecked, _cape.Value, _invincible.IsChecked);
            _world.Animate(_paused.IsChecked ? 0 : Time.deltaTime, _speed.CurrentValue,
                _screen == ScreenMode.Battle, _size.CurrentValue);
        }

        private void CreateHud(VisualElement root)
        {
            _hud = new VisualElement { pickingMode = PickingMode.Ignore };
            _hud.styleSheets.Add(_hudStyle);
            _hud.AddToClassList("vale-hud");
            root.Insert(0, _hud);
            _stats = Add<VisualElement>(_hud, "vale-stats");
            _area = Add<UILabel>(_stats, "vale-area");
            var row = Add<VisualElement>(_stats, "vale-row");
            _status = Add<UILabel>(row, "vale-status");
            _coins = Add<UILabel>(row, "vale-coins");
            _health = Add<VisualElement>(Add<VisualElement>(_stats, "vale-track"), "vale-hp");
            _title = Add<VisualElement>(_hud, "vale-title");
            Add<UILabel>(_title, "vale-logo").text = "EMBER  VALE";
            Add<UILabel>(_title, "vale-help").text = "Choose Field or Battle below";
            RefreshHud();

            static T Add<T>(VisualElement parent, string style) where T : VisualElement, new()
            {
                var element = new T { pickingMode = PickingMode.Ignore };
                element.AddToClassList(style);
                parent.Add(element);
                return element;
            }
        }

        private void RefreshHud()
        {
            if (_hud == null) return;
            bool title = _screen == ScreenMode.Title;
            _title.style.display = title ? DisplayStyle.Flex : DisplayStyle.None;
            _stats.style.display = !title && _showHud.IsChecked ? DisplayStyle.Flex : DisplayStyle.None;
            string enemies = _world.EnemyCount == 1 ? "1 FOE" : $"{_world.EnemyCount} FOES";
            _area.text = _screen == ScreenMode.Battle ? $"BATTLE   /   {enemies}" : "EMBER VALE   /   FIELD";
            if (_paused.IsChecked) _area.text += "   II";
            _status.text = _invincible.IsChecked ? $"INV   {_hp.CurrentValue}" : $"HP   {_hp.CurrentValue} / 100";
            _coins.text = $"{_gold.CurrentValue:N0} G";
            _health.style.width = Length.Percent(_hp.CurrentValue);
        }
    }
}
