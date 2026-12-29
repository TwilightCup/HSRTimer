using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace HSRTimer
{
    /// <summary>
    /// An IMGUI settings panel, organized into tabbed pages (About, General,
    /// Interface, Category, Subsegment, Markers, plus any tabs
    /// registered by other plugins via <see cref="ISettingsPanelTab"/>). Edits every user-tunable
    /// option and applies it live (the HUD/engine read from the shared models
    /// each frame, so changes take effect immediately). Changes are written to
    /// disk when the panel is closed or the game exits. Toggled by the
    /// configurable Menu key (default Home). Editing a keybind is done by
    /// focusing its field and pressing the desired key.
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        public static SettingsPanel Instance { get; private set; }

        private bool _visible;

        /// <summary>Whether the panel is currently shown on screen.</summary>
        public bool IsVisible => _visible;
        private Rect _rect = new Rect(60f, 60f, 640f, 580f);

        // Styles. _toggle (from GUI.skin.toggle) and _button (from GUI.skin.button)
        // are critical: passing a label-derived style to Toggle/SelectionGrid
        // makes the checkbox / radio indicator disappear, because the indicator
        // glyph is the style's background and label has none.
        private GUIStyle _label, _value, _section, _small, _toggle, _button, _textField;
        private Font _font;
        private bool _stylesReady;
        private Vector2 _scroll;

        // Active tab page. Defaults to General rather than the informational
        // About page at index 0, preserving the panel's previous landing tab.
        private const int GeneralTabIndex = 1;
        private int _tab = GeneralTabIndex;
        private string[] _tabDisplays;
        private static readonly string[] _tabKeys = { "PANEL_TAB_ABOUT", "PANEL_TAB_GENERAL", "PANEL_TAB_INTERFACE", "PANEL_TAB_CATEGORY", "PANEL_TAB_SUBSEGMENT", "PANEL_TAB_MARKERS" };

        // Keybind rebind state: which logical action is awaiting a keypress.
        private string _pendingRebind;

        // Per-color hex text buffers, keyed by an identity string ("A"/"B").
        // IMGUI text fields are stateless — we own the string each frame and
        // reconcile it with the live color so typing hex and dragging the
        // RGB sliders stay in sync both ways.
        private readonly Dictionary<string, string> _colorHexBuf = new Dictionary<string, string>();

        // Transient language/code lists.
        private string[] _langCodes;
        private string[] _langDisplays;
        private bool _langDropdownOpen;

        // Transient preset state (R11). The selected preset itself lives in
        // SettingsModel.CurrentPreset; these fields only back the IMGUI controls.
        private string[] _presetNames;
        private bool _presetDropdownOpen;
        private bool _presetCreating;
        private bool _presetDeleting;
        private string _presetNewName = "";
        private string _presetErrorKey;

        // Interface → Timer HUD sub-page state (marker-style drill-down):
        // whether the HUD sub-page is open, which column dropdown is expanded
        // (0 = none; columns are 1-based), and which column is awaiting a
        // delete confirmation (0 = none).
        private bool _timerHudOpen;
        private int _expandedColumn;
        private int _confirmDeleteColumn;

        // Interface → Leaderboard sub-page state (marker-style drill-down):
        // whether the shared leaderboard sub-page is open. Only one Interface
        // sub-page can be open at a time; all are closed when the tab changes.
        private bool _leaderboardOpen;

        // Interface → Custom Text sub-page state (marker-style drill-down):
        // whether the custom-text sub-page is open, which text dropdown is
        // expanded (-1 = none; texts are 0-based list indices), and which text
        // is awaiting a delete confirmation (-1 = none).
        private bool _customTextOpen;
        private int _expandedCustomText = -1;
        private int _confirmDeleteCustomText = -1;

        // Per-row position text buffers for the Timer HUD column editor, keyed
        // by "<column>:<row>". IMGUI text fields are stateless, so we own the
        // string and reconcile it with the live 1-based position (0 = hidden).
        private readonly Dictionary<string, string> _columnPosBuf = new Dictionary<string, string>();

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            // IMGUI does not consistently route side mouse buttons through
            // OnGUI MouseDown events, so also poll the raw mouse button state
            // while a rebind is active. This makes Mouse3–Mouse6 bindable even
            // when the engine only reports them through Input.GetMouseButtonDown.
            if (!_visible || _pendingRebind == null)
                return;

            for (int button = 3; button <= 6; button++)
            {
                if (InputUtil.IsBindableMouseButton(button)
                    && Input.GetMouseButtonDown(button))
                {
                    KeyCode pressed = InputUtil.MouseKeyCodeForButton(button);
                    if (pressed != KeyCode.None)
                    {
                        ApplyRebind(_pendingRebind, pressed);
                        _pendingRebind = null;
                    }
                    break;
                }
            }
        }

        private void OnDestroy()
        {
            // Game exit / plugin unload: persist any unsaved edits.
            if (ConfigService.Instance != null)
                ConfigService.Instance.SaveSettings();
        }

        private void OnApplicationQuit()
        {
            if (ConfigService.Instance != null)
                ConfigService.Instance.SaveSettings();
        }

        public void Toggle()
        {
            _visible = !_visible;
            if (!_visible && ConfigService.Instance != null)
                ConfigService.Instance.SaveSettings();
            if (_visible)
            {
                _langDropdownOpen = false;
                _presetDropdownOpen = false;
                _presetCreating = false;
                _presetDeleting = false;
                _presetNewName = "";
                _presetErrorKey = null;
                _timerHudOpen = false;
                _expandedColumn = 0;
                _confirmDeleteColumn = 0;
                _leaderboardOpen = false;
                _customTextOpen = false;
                _expandedCustomText = -1;
                _confirmDeleteCustomText = -1;
                _columnPosBuf.Clear();
                RefreshLanguageList();
                RefreshPresetList();
                RefreshTabDisplays();
            }
        }

        /// <summary>
        /// Show or hide the settings panel without toggling if it is already in
        /// the requested state. Used by the in-game dev console.
        /// </summary>
        public void SetVisible(bool visible)
        {
            if (_visible == visible)
                return;
            Toggle();
        }

        private void EnsureStyles()
        {
            if (_stylesReady) return;
            try
            {
                _font = Font.CreateDynamicFontFromOSFont(new[]
                {
                    "PingFang SC", "Microsoft YaHei", "Noto Sans CJK SC",
                    "Noto Sans CJK", "Heiti SC", "Arial Unicode MS", "Arial",
                }, 14);
            }
            catch { _font = null; }
            _label = new GUIStyle(GUI.skin.label) { font = _font, fontSize = 13, wordWrap = false };
            _value = new GUIStyle(GUI.skin.label) { font = _font, fontSize = 13 };
            _section = new GUIStyle(GUI.skin.label) { font = _font, fontSize = 14, fontStyle = FontStyle.Bold };
            _small = new GUIStyle(GUI.skin.label) { font = _font, fontSize = 11, wordWrap = true };
            // Toggle style carries the checkbox glyph; SelectionGrid/Button carry the
            // button (radio/selected) background. All get the CJK-capable font.
            _toggle = new GUIStyle(GUI.skin.toggle) { font = _font, fontSize = 13, wordWrap = false };
            _button = new GUIStyle(GUI.skin.button) { font = _font, fontSize = 13, wordWrap = false };
            _textField = new GUIStyle(GUI.skin.textField) { font = _font, fontSize = 13 };
            _stylesReady = true;
        }

        private void OnGUI()
        {
            if (!_visible) return;
            EnsureStyles();
            _rect = GUI.Window(GetInstanceID(), _rect, Draw, "HSRTimer - " + PluginInfo.PLUGIN_VERSION);
        }

        private void Draw(int id)
        {
            var cfg = ConfigService.Instance;
            if (cfg == null) { return; }
            var s = cfg.Settings;
            var loc = cfg.Localization;

            // R9.2: keep language-aware external tabs in sync with the active
            // language. Cheap: the registry only calls SetLanguage on change.
            var tabRegistry = SettingsPanelTabRegistry.Instance;
            if (tabRegistry != null)
                tabRegistry.NotifyLanguageChanged(loc.CurrentCode);

            // Capture a keypress for an in-progress rebind before any widget
            // consumes the event. Mouse side buttons arrive as MouseDown
            // rather than KeyDown, so handle both event types.
            if (_pendingRebind != null && Event.current.type == EventType.KeyDown)
            {
                KeyCode pressed = Event.current.keyCode;
                // Ignore pure modifier presses so the user can press e.g. "H".
                if (pressed != KeyCode.LeftShift && pressed != KeyCode.RightShift
                    && pressed != KeyCode.LeftControl && pressed != KeyCode.RightControl
                    && pressed != KeyCode.LeftAlt && pressed != KeyCode.RightAlt
                    && pressed != KeyCode.LeftCommand && pressed != KeyCode.RightCommand)
                {
                    ApplyRebind(_pendingRebind, pressed);
                    _pendingRebind = null;
                    Event.current.Use();
                }
            }
            else if (_pendingRebind != null && Event.current.type == EventType.MouseDown)
            {
                // Keep left/right mouse buttons un-bindable; allow side
                // buttons (button 3+) for speedrun keybinds.
                int button = Event.current.button;
                KeyCode pressed = InputUtil.MouseKeyCodeForButton(button);
                if (InputUtil.IsBindableMouseButton(button) && pressed != KeyCode.None)
                {
                    ApplyRebind(_pendingRebind, pressed);
                    _pendingRebind = null;
                    Event.current.Use();
                }
            }

            // Left-hand vertical category navigation, kept outside the scroll view.
            RefreshTabDisplays();
            if (_tab >= _tabDisplays.Length) _tab = Mathf.Max(0, _tabDisplays.Length - 1);
            if (_tab < 0) _tab = 0;
            GUILayout.BeginHorizontal();

            int nextTab = GUILayout.SelectionGrid(_tab, _tabDisplays, 1, _button, GUILayout.Width(120));
            if (nextTab != _tab)
            {
                _tab = nextTab;
                _presetDeleting = false;
                _timerHudOpen = false;
                _expandedColumn = 0;
                _confirmDeleteColumn = 0;
                _leaderboardOpen = false;
                _customTextOpen = false;
                _expandedCustomText = -1;
                _confirmDeleteCustomText = -1;
            }
            GUILayout.Space(4);

            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.ExpandWidth(true));

            switch (_tab)
            {
                case 0: DrawAbout(loc); break;
                case 1: DrawGeneral(cfg, s, loc); break;
                case 2: DrawInterface(cfg, loc); break;
                case 3: DrawCategory(cfg, loc); break;
                case 4: DrawSubsegment(cfg, s, loc); break;
                case 5: DrawMarkers(cfg, loc); break;
                default: DrawExternalTab(_tab - _tabKeys.Length); break;
            }

            GUILayout.Space(8);

            GUILayout.EndScrollView();

            GUILayout.EndHorizontal();

            GUI.DragWindow(new Rect(0, 0, _rect.width, 20));
        }

        // ── Page: About (R12: plugin name, version, license notice, repository link;
        //    R13: Check Update) ──
        private void DrawAbout(LocalizationService loc)
        {
            GUILayout.Space(6);
            // R12.2: top two lines = plugin name + version number.
            GUILayout.Label(PluginInfo.PLUGIN_NAME, _section);
            GUILayout.Label(PluginInfo.PLUGIN_VERSION, _value);

            // R12.3: next two lines = the first two non-empty lines of LICENSE
            // (MIT License / Copyright). Legal text, deliberately not localized.
            GUILayout.Space(6);
            GUILayout.Label(PluginInfo.LICENSE_LINE1, _label);
            GUILayout.Label(PluginInfo.LICENSE_LINE2, _label);

            // R12.4: open the project repository in the system browser.
            GUILayout.Space(10);
            if (GUILayout.Button(loc.Get("PANEL_ABOUT_GITHUB"), _button))
                OpenRepository();

            // R13: Check Update — query GitHub Releases, show the newest release,
            // and (on request) download + install it.
            DrawUpdater(loc);
        }

        // ── R13: plugin update widget on the About page ──
        private void DrawUpdater(LocalizationService loc)
        {
            var updater = UpdaterService.Instance;
            if (updater == null) return;

            GUILayout.Space(10);
            bool busy = updater.IsBusy;
            GUI.enabled = !busy;
            if (GUILayout.Button(loc.Get("PANEL_ABOUT_CHECK_UPDATE"), _button))
                updater.CheckForUpdate();
            GUI.enabled = true;

            switch (updater.Phase)
            {
                case UpdatePhase.Checking:
                    GUILayout.Label(loc.Get("PANEL_ABOUT_CHECKING"), _small);
                    break;
                case UpdatePhase.HasUpdate:
                    DrawPendingUpdate(loc, updater);
                    break;
                case UpdatePhase.Downloading:
                    GUILayout.Label(loc.Get("PANEL_ABOUT_DOWNLOADING", updater.ProgressPercent), _small);
                    break;
                case UpdatePhase.RestartRequired:
                    GUILayout.Label(loc.Get("PANEL_ABOUT_UPDATE_DONE"), _label);
                    break;
                default: // Idle
                    if (!string.IsNullOrEmpty(updater.ErrorText))
                        GUILayout.Label(loc.Get(
                            updater.ErrorFromCheck ? "PANEL_ABOUT_UPDATE_ERROR" : "PANEL_ABOUT_DOWNLOAD_ERROR",
                            updater.ErrorText), _small);
                    else if (updater.UpToDate)
                    {
                        // CheckedVersion holds the raw release tag (e.g. "v1.6.0"), but
                        // PANEL_ABOUT_UP_TO_DATE already adds the "v" prefix — strip the
                        // tag's own prefix so it doesn't render as "vv1.6.0".
                        string checkedVersion = (updater.CheckedVersion ?? string.Empty).TrimStart('v', 'V');
                        GUILayout.Label(loc.Get("PANEL_ABOUT_UP_TO_DATE", checkedVersion), _small);
                    }
                    break;
            }
        }

        private void DrawPendingUpdate(LocalizationService loc, UpdaterService updater)
        {
            var release = updater.PendingRelease;
            if (release == null) return;
            GUILayout.Label(loc.Get("PANEL_ABOUT_UPDATE_AVAILABLE"), _section);
            string title = !string.IsNullOrEmpty(release.Title) ? release.Title : release.Tag;
            GUILayout.Label(title, _label);
            if (!string.IsNullOrEmpty(release.Body))
            {
                GUILayout.Label(loc.Get("PANEL_ABOUT_RELEASE_NOTES"), _small);
                GUILayout.Label(release.Body, _small);
            }
            // R13.4: jump to the full release page (release notes shown here are
            // trimmed to the date + Highlights summary).
            if (!string.IsNullOrEmpty(release.Url)
                && GUILayout.Button(loc.Get("PANEL_ABOUT_OPEN_RELEASE"), _button))
                OpenUrl(release.Url);
            GUI.enabled = !updater.IsBusy;
            if (GUILayout.Button(loc.Get("PANEL_ABOUT_UPDATE"), _button))
                updater.ApplyUpdate();
            GUI.enabled = true;
        }

        private static void OpenRepository()
        {
            OpenUrl(PluginInfo.PLUGIN_REPOSITORY_URL);
        }

        /// <summary>Open a URL in the system browser; failures are logged, never thrown (R12.5/R13.4).</summary>
        private static void OpenUrl(string url)
        {
            if (string.IsNullOrEmpty(url))
                return;
            try
            {
                Application.OpenURL(url);
            }
            catch (System.Exception ex)
            {
                if (Plugin.Logger != null)
                    Plugin.Logger.LogWarning($"HSRTimer: failed to open '{url}': {ex.Message}");
            }
        }

        // ── Page: General (timing toggles, language, keybinds) ──
        private void DrawGeneral(ConfigService cfg, SettingsModel s, LocalizationService loc)
        {
            Section(loc.Get("PANEL_TIMING"));
            // Top of the timing section: the time-unit / pause-behavior option
            // (R1.12). It is registered as a locked setting (SettingsLocks,
            // R1.12.3), so the generic LockedToggle disables it and shows the
            // registry's hint for the whole run in progress.
            s.ForceFrameTiming = LockedToggle(
                nameof(SettingsModel.ForceFrameTiming),
                "SETTINGS_FORCE_FRAME_TIMING",
                s.ForceFrameTiming, loc);
            s.AutoReset = Toggle(loc.Get("SETTINGS_AUTO_RESET"), s.AutoReset);
            s.RestartClearsForgivable = Toggle(loc.Get("SETTINGS_RESTART_CLEARS_FORGIVABLE"), s.RestartClearsForgivable);
            // Free-form input (clamped ≥0 on apply); the slider's 5s cap was
            // artificial — RetryAction only needs Mathf.Max(0, dwell).
            s.RetryMinDwell = Mathf.Max(0f, FloatFieldRow(loc.Get("SETTINGS_RETRY_MIN_DWELL"), s.RetryMinDwell, "0.###"));

            // R6.5: optional fixed retry target. The text field only appears while
            // the option is enabled; disabling clears any pending HUD hint.
            s.RetryLevelOverrideEnable = Toggle(loc.Get("SETTINGS_RETRY_LEVEL_OVERRIDE_ENABLE"), s.RetryLevelOverrideEnable);
            if (s.RetryLevelOverrideEnable)
            {
                // Compact field: the label (a long "level name or Workshop ID"
                // description) sits beside it, so a 220px field would push the
                // row past the scroll view's right edge and spawn a horizontal
                // scrollbar. Keep it short enough that label + field always fit.
                s.RetryLevelOverride = TextFieldRow(loc.Get("SETTINGS_RETRY_LEVEL_OVERRIDE"), s.RetryLevelOverride, 130f);
            }
            else
            {
                s.RetryTargetInvalidHint = false;
            }

            Section(loc.Get("SETTINGS_LANGUAGE"));
            DrawLanguageSelector(cfg, loc);
            if (GUILayout.Button(loc.Get("PANEL_RELOAD_LANGUAGE"), _button))
            {
                cfg.ReloadLanguage();
                var registry = SettingsPanelTabRegistry.Instance;
                if (registry != null)
                    registry.NotifyLanguageChanged(cfg.Localization.CurrentCode);
                RefreshLanguageList();
                RefreshTabDisplays();
            }

            Section(loc.Get("SETTINGS_PRESET"));
            DrawPresetSelector(cfg, loc);

            Section(loc.Get("PANEL_KEYBINDS"));
            KeybindRow(loc, "SETTINGS_RESET_KEY", () => s.ResetKey, k => s.ResetKey = k);
            KeybindRow(loc, "SETTINGS_RETRY_KEY", () => s.RetryKey, k => s.RetryKey = k);
            KeybindRow(loc, "SETTINGS_MENU_KEY", () => s.MenuKey, k => s.MenuKey = k);
            KeybindRow(loc, "SETTINGS_HUD_TOGGLE_KEY", () => s.HudToggleKey, k => s.HudToggleKey = k);
            KeybindRow(loc, "SETTINGS_SUBSEGMENT_TOGGLE_KEY", () => s.SubsegmentToggleKey, k => s.SubsegmentToggleKey = k);
        }

        // ── Page: Interface (HUD appearance) ──
        // The root page holds Center Loading/Saving and three buttons that each
        // drill into a marker-style sub-page: "Timer HUD" (timer HUD general
        // settings + per-column row editor), "Leaderboard" (the shared
        // leaderboard HUD content mode, appearance, colors, and sources) and
        // "Custom Text" (per-text position/content/gradient editors).
        private void DrawInterface(ConfigService cfg, LocalizationService loc)
        {
            cfg.Settings.CenterLoadingSaving = Toggle(loc.Get("SETTINGS_CENTER_LOADING_SAVING"), cfg.Settings.CenterLoadingSaving);

            if (_timerHudOpen)
            {
                DrawTimerHudPage(cfg, loc);
                return;
            }
            if (_leaderboardOpen)
            {
                DrawLeaderboardPage(cfg, loc);
                return;
            }
            if (_customTextOpen)
            {
                DrawCustomTextPage(cfg, loc);
                return;
            }

            GUILayout.Space(6);
            if (GUILayout.Button(loc.Get("PANEL_TIMER_HUD"), _button))
            {
                _timerHudOpen = true;
                _expandedColumn = 0;
                _confirmDeleteColumn = 0;
            }
            if (GUILayout.Button(loc.Get("PANEL_LEADERBOARD"), _button))
                _leaderboardOpen = true;
            if (GUILayout.Button(loc.Get("PANEL_CUSTOM_TEXT"), _button))
            {
                _customTextOpen = true;
                _expandedCustomText = -1;
                _confirmDeleteCustomText = -1;
            }
        }

        // ── Interface → Timer HUD sub-page ──
        private void DrawTimerHudPage(ConfigService cfg, LocalizationService loc)
        {
            var s = cfg.Settings;
            var layout = cfg.Layout;
            GUILayout.Space(6);

            // Marker-style drill-down: the Back button at the top returns to
            // the root Interface page.
            if (GUILayout.Button(loc.Get("PANEL_BACK"), _button))
            {
                _timerHudOpen = false;
                _expandedColumn = 0;
                _confirmDeleteColumn = 0;
                return;
            }

            // HUD general settings: show/hide, position, font size, colors, and
            // the wake-up measurement option (visible while the WakeUpTime row
            // is placed in some column, mirroring its old display-gated rule).
            Section(loc.Get("PANEL_HUD_GENERAL"));
            s.ShowHud = Toggle(loc.Get("SETTINGS_SHOW_HUD"), s.ShowHud);
            layout.OffsetX = FloatFieldRow(loc.Get("PANEL_OFFSET_X"), layout.OffsetX);
            layout.OffsetY = FloatFieldRow(loc.Get("PANEL_OFFSET_Y"), layout.OffsetY);
            layout.FontSize = Mathf.RoundToInt(SliderRow(loc.Get("PANEL_FONT_SIZE"), layout.FontSize, 8, 72));
            ColorRow(loc, "PANEL_COLOR_A", layout.ColorA, c => layout.ColorA = c);
            ColorRow(loc, "PANEL_COLOR_B", layout.ColorB, c => layout.ColorB = c);
            s.OnlyRecordFirstWakeUpTime = Toggle(loc.Get("SETTINGS_ONLY_RECORD_FIRST_WAKE_UP_TIME"), s.OnlyRecordFirstWakeUpTime);

            // Columns: one collapsible dropdown per column (vertically
            // arranged); each lists every timer HUD row with a 1-based position
            // input and has a delete button. "New column" sits at the bottom,
            // like the marker page's New marker button.
            Section(loc.Get("PANEL_COLUMNS"));
            GUILayout.Label(loc.Get("COLUMN_ORDER_HINT"), _small);
            var colIndices = new List<int>(layout.Columns.Keys);
            colIndices.Sort();
            foreach (var col in colIndices)
                DrawColumnEditor(cfg, loc, col);

            if (GUILayout.Button(loc.Get("COLUMN_NEW"), _button))
                NewColumn(layout);
        }

        // ── Interface → Timer HUD → one column dropdown ──
        private void DrawColumnEditor(ConfigService cfg, LocalizationService loc, int col)
        {
            var layout = cfg.Layout;
            bool expanded = _expandedColumn == col;
            string title = (expanded ? "▾ " : "▸ ") + loc.Get("COLUMN_LABEL", col);
            if (GUILayout.Button(title, _button))
            {
                _expandedColumn = expanded ? 0 : col;
                _confirmDeleteColumn = 0;
            }
            if (!expanded)
                return;

            // One integer position input per row type: 0 = hidden, N > 0 =
            // shown at the N-th row of this column.
            foreach (var row in TimerHudRowOrder)
                ColumnPositionRow(cfg, loc, col, row);

            // Delete with confirmation (marker-style): the button expands into
            // a Confirm/Cancel pair; the confirm state is dropped when the
            // panel reopens, the tab changes, or another column is expanded.
            GUILayout.BeginHorizontal();
            bool confirming = _confirmDeleteColumn == col;
            if (GUILayout.Button(confirming ? loc.Get("COLUMN_DELETE_CONFIRM") : loc.Get("COLUMN_DELETE"), _button, GUILayout.Width(180)))
            {
                if (!confirming)
                    _confirmDeleteColumn = col;
                else
                    DeleteColumn(layout, col);
            }
            if (confirming && GUILayout.Button(loc.Get("COLUMN_DELETE_CANCEL"), _button, GUILayout.Width(120)))
                _confirmDeleteColumn = 0;
            GUILayout.EndHorizontal();
        }

        /// <summary>
        /// One row type's 1-based position field inside a column. The typed text
        /// is buffered (IMGUI fields are stateless) and reconciled with the live
        /// position so an edit made elsewhere (e.g. another row taking this
        /// position) is reflected.
        /// </summary>
        private void ColumnPositionRow(ConfigService cfg, LocalizationService loc, int col, RowType row)
        {
            var rows = cfg.Layout.Columns[col];
            int live = LayoutModel.PositionOf(rows, row);
            string key = col + ":" + row;
            string buf;
            if (!_columnPosBuf.TryGetValue(key, out buf))
                buf = live.ToString(CultureInfo.InvariantCulture);

            GUILayout.BeginHorizontal();
            string next = GUILayout.TextField(buf, _textField, GUILayout.Width(52));
            GUILayout.Label(TimerHudRowLabel(row, loc), _label);
            GUILayout.EndHorizontal();

            if (next != buf)
            {
                _columnPosBuf[key] = next;
                int parsed;
                if (int.TryParse(next.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
                    SetColumnPosition(rows, row, live, parsed);
            }
            else
            {
                // The user is not typing. If the buffer holds a valid value
                // that no longer matches the live position, the model changed
                // underneath us (another row took this position) — re-sync. A
                // non-numeric / empty buffer is left alone so the user can
                // clear the field and type a new value.
                int parsedBuf;
                if (int.TryParse(buf.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedBuf)
                    && parsedBuf != live)
                {
                    _columnPosBuf[key] = live.ToString(CultureInfo.InvariantCulture);
                }
            }
        }

        /// <summary>
        /// Apply a typed position: 0 removes the row from the column; N &gt; 0
        /// places it at the 1-based position N (displacing whatever row already
        /// occupied N).
        /// </summary>
        private static void SetColumnPosition(Dictionary<int, RowType> rows, RowType row, int oldPos, int newPos)
        {
            if (newPos <= 0)
            {
                if (oldPos > 0) rows.Remove(oldPos);
                return;
            }
            if (newPos == oldPos) return;
            if (oldPos > 0) rows.Remove(oldPos);
            rows.Remove(newPos);      // displace any other row already at N
            rows[newPos] = row;
        }

        /// <summary>The canonical order timer HUD items are listed in a column dropdown.</summary>
        private static readonly RowType[] TimerHudRowOrder =
        {
            RowType.GameTime,
            RowType.RealTime,
            RowType.PrevRt,
            RowType.CurrentSegment,
            RowType.TotalAtLastSegment,
            RowType.LastSegment,
            RowType.LastRun,
            RowType.WakeUpTime,
            RowType.CurrentState,
        };

        private static string TimerHudRowLabel(RowType row, LocalizationService loc)
        {
            switch (row)
            {
                case RowType.GameTime: return loc.Get("TIMER_GAME_TIME");
                case RowType.RealTime: return loc.Get("TIMER_REAL_TIME");
                case RowType.PrevRt: return loc.Get("TIMER_PREV_RT");
                case RowType.CurrentSegment: return loc.Get("TIMER_SEGMENT_TIME");
                case RowType.TotalAtLastSegment: return loc.Get("TIMER_LAST_TOTAL");
                case RowType.LastSegment: return loc.Get("TIMER_LAST_SEGMENT");
                case RowType.LastRun: return loc.Get("TIMER_LAST_RUN");
                case RowType.WakeUpTime: return loc.Get("TIMER_WAKE_UP_TIME");
                case RowType.CurrentState: return loc.Get("TIMER_CURRENT_STATE");
                default: return row.ToString();
            }
        }

        private void NewColumn(LayoutModel layout)
        {
            int max = 0;
            foreach (var k in layout.Columns.Keys)
                if (k > max) max = k;
            int next = max + 1;
            layout.Columns[next] = new Dictionary<int, RowType>();
            // Open the new column so the user can immediately set positions in
            // it (an empty column is valid but invisible on screen).
            _expandedColumn = next;
            _confirmDeleteColumn = 0;
        }

        private void DeleteColumn(LayoutModel layout, int col)
        {
            layout.Columns.Remove(col);
            if (_expandedColumn == col) _expandedColumn = 0;
            _confirmDeleteColumn = 0;
        }

        // ── Interface → Custom Text sub-page (R2.4) ──
        private void DrawCustomTextPage(ConfigService cfg, LocalizationService loc)
        {
            var layout = cfg.Layout;
            GUILayout.Space(6);

            // Marker-style drill-down: the Back button at the top returns to
            // the root Interface page.
            if (GUILayout.Button(loc.Get("PANEL_BACK"), _button))
            {
                _customTextOpen = false;
                _expandedCustomText = -1;
                _confirmDeleteCustomText = -1;
                return;
            }

            Section(loc.Get("PANEL_CUSTOM_TEXT"));
            GUILayout.Label(loc.Get("CUSTOM_TEXT_HINT"), _small);

            // One collapsible dropdown per custom text; expanding one reveals its
            // full configuration (content, position, gradient) plus a delete
            // button. "New text" sits at the bottom, like New column / New marker.
            int count = layout.CustomTexts.Count;
            for (int i = 0; i < count && i < layout.CustomTexts.Count; i++)
                DrawCustomTextEditor(cfg, loc, i);

            if (GUILayout.Button(loc.Get("CUSTOM_TEXT_NEW"), _button))
                NewCustomText(layout);
        }

        // ── Interface → Custom Text → one text dropdown ──
        private void DrawCustomTextEditor(ConfigService cfg, LocalizationService loc, int index)
        {
            var layout = cfg.Layout;
            var ct = layout.CustomTexts[index];
            bool expanded = _expandedCustomText == index;
            string title = (expanded ? "▾ " : "▸ ") + loc.Get("CUSTOM_TEXT_LABEL", index + 1);
            if (GUILayout.Button(title, _button))
            {
                _expandedCustomText = expanded ? -1 : index;
                _confirmDeleteCustomText = -1;
            }
            if (!expanded)
                return;

            // All per-text configuration: content (template vars allowed), font
            // size, screen position, and the two-color gradient (single color when
            // A == B).
            ct.Text = TextFieldRow(loc.Get("CUSTOM_TEXT_CONTENT"), ct.Text, 300f);
            ct.FontSize = Mathf.Clamp(Mathf.RoundToInt(SliderRow(loc.Get("PANEL_FONT_SIZE"), ct.FontSize, 8, 72)), 8, 72);
            ct.X = FloatFieldRow(loc.Get("PANEL_OFFSET_X"), ct.X);
            ct.Y = FloatFieldRow(loc.Get("PANEL_OFFSET_Y"), ct.Y);
            ColorRow(loc, "PANEL_COLOR_A", ct.ColorA, c => ct.ColorA = c);
            ColorRow(loc, "PANEL_COLOR_B", ct.ColorB, c => ct.ColorB = c);

            // Delete with confirmation (marker-style): the button expands into
            // a Confirm/Cancel pair; the confirm state is dropped when the
            // panel reopens, the tab changes, or another text is expanded.
            GUILayout.BeginHorizontal();
            bool confirming = _confirmDeleteCustomText == index;
            if (GUILayout.Button(confirming ? loc.Get("CUSTOM_TEXT_DELETE_CONFIRM") : loc.Get("CUSTOM_TEXT_DELETE"), _button, GUILayout.Width(180)))
            {
                if (!confirming)
                    _confirmDeleteCustomText = index;
                else
                    DeleteCustomText(layout, index);
            }
            if (confirming && GUILayout.Button(loc.Get("CUSTOM_TEXT_DELETE_CANCEL"), _button, GUILayout.Width(120)))
                _confirmDeleteCustomText = -1;
            GUILayout.EndHorizontal();
        }

        private void NewCustomText(LayoutModel layout)
        {
            layout.CustomTexts.Add(new CustomText());
            // Open the new text so the user can immediately edit its content.
            _expandedCustomText = layout.CustomTexts.Count - 1;
            _confirmDeleteCustomText = -1;
        }

        private void DeleteCustomText(LayoutModel layout, int index)
        {
            if (index < 0 || index >= layout.CustomTexts.Count) return;
            layout.CustomTexts.RemoveAt(index);
            // Indices shift after removal; drop the expanded/confirm state rather
            // than leaving it pointing at a different text.
            _expandedCustomText = -1;
            _confirmDeleteCustomText = -1;
        }

        // ── Page: Category (tag multi-select — no presets) ──
        private void DrawCategory(ConfigService cfg, LocalizationService loc)
        {
            Section(loc.Get("PANEL_TAG_DISPLAY"));
            cfg.Settings.UseShortTagNames = Toggle(loc.Get("SETTINGS_USE_SHORT_TAG_NAMES"), cfg.Settings.UseShortTagNames);
            Section(loc.Get("PANEL_TAGS"));
            DrawTagMultiSelect(cfg, loc);
        }

        // ── Page: Subsegment (R8) ──
        private void DrawSubsegment(ConfigService cfg, SettingsModel s, LocalizationService loc)
        {
            Section(loc.Get("PANEL_SUBSEGMENT"));
            s.SubsegmentEnable = Toggle(loc.Get("SETTINGS_SUBSEGMENT_ENABLE"), s.SubsegmentEnable);
            s.SubsegmentDebugLogging = Toggle(loc.Get("SETTINGS_SUBSEGMENT_DEBUG_LOGGING"), s.SubsegmentDebugLogging);

            s.SubsegmentPBPath = TextFieldRow(loc.Get("SETTINGS_SUBSEGMENT_PB_PATH"), s.SubsegmentPBPath);
            s.SubsegmentLoadPath = TextFieldRow(loc.Get("SETTINGS_SUBSEGMENT_LOAD_PATH"), s.SubsegmentLoadPath);

            Section(loc.Get("SETTINGS_SUBSEGMENT_MULTI_PROJECT"));
            string[] projects = { "Aztec%", "Dark%", "Steam%", "Any%" };
            int idx = System.Array.IndexOf(projects, s.SubsegmentMultiProject);
            if (idx < 0) idx = 3;
            int next = GUILayout.SelectionGrid(idx, projects, 2, _button);
            if (next != idx) s.SubsegmentMultiProject = projects[next];

            Section(loc.Get("SETTINGS_SUBSEGMENT_DETAILS"));
            s.SubsegmentPlaneRadius = Mathf.Max(0f, FloatFieldRow(loc.Get("SETTINGS_SUBSEGMENT_PLANE_RADIUS"), s.SubsegmentPlaneRadius, "0.###"));
            s.SubsegmentMinMove = Mathf.Max(0f, FloatFieldRow(loc.Get("SETTINGS_SUBSEGMENT_MIN_MOVE"), s.SubsegmentMinMove, "0.###"));
            s.SubsegmentSampleInterval = Mathf.Max(0.01f, FloatFieldRow(loc.Get("SETTINGS_SUBSEGMENT_SAMPLE_INTERVAL"), s.SubsegmentSampleInterval, "0.###"));
            s.SubsegmentQuietSettleSeconds = Mathf.Max(0f, FloatFieldRow(loc.Get("SETTINGS_SUBSEGMENT_QUIET_SETTLE_SECONDS"), s.SubsegmentQuietSettleSeconds, "0.###"));
            s.SubsegmentPlaneDebounceSeconds = Mathf.Max(0f, FloatFieldRow(loc.Get("SETTINGS_SUBSEGMENT_PLANE_DEBOUNCE_SECONDS"), s.SubsegmentPlaneDebounceSeconds, "0.###"));
            s.SubsegmentRespawnJumpMeters = Mathf.Max(0f, FloatFieldRow(loc.Get("SETTINGS_SUBSEGMENT_RESPAWN_JUMP_METERS"), s.SubsegmentRespawnJumpMeters, "0.###"));
            s.SubsegmentMaxSamplesPerLevel = Mathf.Max(1, Mathf.RoundToInt(FloatFieldRow(loc.Get("SETTINGS_SUBSEGMENT_MAX_SAMPLES_PER_LEVEL"), s.SubsegmentMaxSamplesPerLevel, "F0")));
            s.SubsegmentMaxLeaderboardEntries = Mathf.Max(1, Mathf.RoundToInt(FloatFieldRow(loc.Get("SETTINGS_SUBSEGMENT_MAX_LEADERBOARD_ENTRIES"), s.SubsegmentMaxLeaderboardEntries, "F0")));
        }

        // ── Interface → Leaderboard sub-page (R8.5 HUD appearance + entry
        //    state colors + content mode) ──
        private void DrawLeaderboardPage(ConfigService cfg, LocalizationService loc)
        {
            var s = cfg.Settings;
            var layout = cfg.Layout;
            GUILayout.Space(6);

            // Marker-style drill-down: the Back button at the top returns to
            // the root Interface page.
            if (GUILayout.Button(loc.Get("PANEL_BACK"), _button))
            {
                _leaderboardOpen = false;
                return;
            }

            // R10.7.1: the shared leaderboard shows either the subsegment
            // references or the current level's marker feed.
            Section(loc.Get("SETTINGS_LEADERBOARD_MODE"));
            string[] modes = { loc.Get("SETTINGS_LEADERBOARD_MODE_SUBSEGMENT"), loc.Get("SETTINGS_LEADERBOARD_MODE_MARKERS") };
            int mi = string.Equals(layout.LeaderboardMode, "Markers", System.StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            int nextMode = GUILayout.SelectionGrid(mi, modes, 2, _button);
            if (nextMode != mi)
                layout.LeaderboardMode = nextMode == 1 ? "Markers" : "Subsegment";
            bool markersMode = string.Equals(layout.LeaderboardMode, "Markers", System.StringComparison.OrdinalIgnoreCase);

            Section(loc.Get("PANEL_HUD"));
            layout.LeaderboardFontSize = Mathf.Clamp(Mathf.RoundToInt(SliderRow(loc.Get("SETTINGS_SUBSEGMENT_HUD_FONT_SIZE"), layout.LeaderboardFontSize, 8, 72)), 8, 72);
            layout.LeaderboardOffsetX = FloatFieldRow(loc.Get("SETTINGS_SUBSEGMENT_HUD_OFFSET_X"), layout.LeaderboardOffsetX, "0.##");
            layout.LeaderboardOffsetY = FloatFieldRow(loc.Get("SETTINGS_SUBSEGMENT_HUD_OFFSET_Y"), layout.LeaderboardOffsetY, "0.##");

            Section(loc.Get("SETTINGS_LEADERBOARD_COLORS"));
            ColorRow(loc, "SETTINGS_LEADERBOARD_COLOR_FASTER", layout.LeaderboardColorFaster, c => layout.LeaderboardColorFaster = c);
            ColorRow(loc, "SETTINGS_LEADERBOARD_COLOR_SLOWER", layout.LeaderboardColorSlower, c => layout.LeaderboardColorSlower = c);
            ColorRow(loc, "SETTINGS_LEADERBOARD_COLOR_TIE", layout.LeaderboardColorTie, c => layout.LeaderboardColorTie = c);

            if (markersMode)
            {
                // R10.7.3: marker feed time display (absolute segment time or
                // signed diff vs PB); the entry colors above apply to both.
                Section(loc.Get("SETTINGS_MARKERS_TIME_MODE"));
                string[] timeModes = { loc.Get("SETTINGS_MARKERS_TIME_MODE_RELATIVE"), loc.Get("SETTINGS_MARKERS_TIME_MODE_ABSOLUTE") };
                int ti = string.Equals(layout.LeaderboardMarkersTimeMode, "Absolute", System.StringComparison.OrdinalIgnoreCase) ? 1 : 0;
                int nextTime = GUILayout.SelectionGrid(ti, timeModes, 2, _button);
                if (nextTime != ti)
                    layout.LeaderboardMarkersTimeMode = nextTime == 1 ? "Absolute" : "Relative";
                GUILayout.Label(loc.Get("SETTINGS_LEADERBOARD_MARKERS_NOTE"), _small);
            }
            else
            {
                Section(loc.Get("SETTINGS_LEADERBOARD_SOURCES"));
                DrawSubsegmentSources(cfg, s, loc);
            }
        }

        // ── subsegment source visibility toggles (subsegment leaderboard mode only) ──
        private void DrawSubsegmentSources(ConfigService cfg, SettingsModel s, LocalizationService loc)
        {
            bool pbEnabled = s.IsSubsegmentSourceEnabled("PB");
            bool pbNext = Toggle(loc.Get("SETTINGS_LEADERBOARD_SOURCE_PB"), pbEnabled);
            if (pbNext != pbEnabled) s.SetSubsegmentSourceEnabled("PB", pbNext);

            string loadDir = SubsegmentFileStore.ResolvePath(
                string.IsNullOrEmpty(s.SubsegmentLoadPath) ? "subsegment/load" : s.SubsegmentLoadPath);
            if (!string.IsNullOrEmpty(loadDir) && Directory.Exists(loadDir))
            {
                try
                {
                    var dirs = Directory.GetDirectories(loadDir);
                    System.Array.Sort(dirs, System.StringComparer.Ordinal);
                    foreach (var dir in dirs)
                    {
                        string id = Path.GetFileName(dir);
                        if (string.IsNullOrEmpty(id)) continue;
                        bool enabled = s.IsSubsegmentSourceEnabled(id);
                        bool next = Toggle(id, enabled);
                        if (next != enabled) s.SetSubsegmentSourceEnabled(id, next);
                    }
                }
                catch (System.Exception ex)
                {
                    Plugin.Logger.LogWarning($"HSRTimer: failed to list subsegment load directory '{loadDir}': {ex.Message}");
                    GUILayout.Label(loc.Get("SETTINGS_LEADERBOARD_NO_LOAD_DIR"), _small);
                }
            }
            else if (!string.IsNullOrEmpty(loadDir))
            {
                GUILayout.Label(loc.Get("SETTINGS_LEADERBOARD_NO_LOAD_DIR"), _small);
            }
        }

        // ── Page: Markers (R10) ──
        private void DrawMarkers(ConfigService cfg, LocalizationService loc)
        {
            MarkersPanel.Draw(cfg, loc, _section, _label, _value, _small, _toggle, _button, _textField);
        }

        // ── Page: external plugin tab (ISettingsPanelTab) ──
        private void DrawExternalTab(int index)
        {
            var registry = SettingsPanelTabRegistry.Instance;
            if (registry == null) return;
            int i = 0;
            foreach (var tab in registry.Tabs)
            {
                if (i == index)
                {
                    tab.Draw();
                    return;
                }
                i++;
            }
        }

        // ── widgets ──

        private void Section(string title)
        {
            GUILayout.Space(6);
            GUILayout.Label(title, _section);
        }

        // Uses the _toggle style so the checkbox glyph renders.
        private bool Toggle(string label, bool value)
        {
            return GUILayout.Toggle(value, label, _toggle);
        }

        /// <summary>
        /// A toggle for a setting registered with <see cref="SettingsLocks"/>
        /// (R1.12.3): while the registry's predicate holds, the toggle is drawn
        /// disabled and the entry's localized hint is shown under it. Settings
        /// that are not registered behave exactly like <see cref="Toggle"/>.
        /// This is the single panel-side implementation for every locked
        /// option, so a future locked setting only needs a
        /// <c>SettingsLocks.Register</c> call and a <c>LockedToggle</c> call
        /// site.
        /// </summary>
        private bool LockedToggle(string fieldName, string labelKey, bool value, LocalizationService loc)
        {
            if (!SettingsLocks.TryGet(fieldName, out var entry))
                return Toggle(loc.Get(labelKey), value);

            bool locked = SettingsLocks.IsLocked(fieldName);
            bool prevEnabled = GUI.enabled;
            GUI.enabled = prevEnabled && !locked;
            bool next = Toggle(loc.Get(labelKey), value);
            GUI.enabled = prevEnabled;
            if (locked)
                GUILayout.Label(loc.Get(entry.HintKey), _small);
            return next;
        }

        private float SliderRow(string label, float value, float min, float max)
        {
            GUILayout.Label(label + ": " + value.ToString("0.##"), _value);
            return GUILayout.HorizontalSlider(value, min, max);
        }

        private float FloatFieldRow(string label, float value, string format = "F0")
        {
            GUILayout.BeginHorizontal();
            string newText = GUILayout.TextField(value.ToString(format), _textField, GUILayout.Width(70));
            GUILayout.Label(label, _label);
            GUILayout.EndHorizontal();
            float parsed;
            if (float.TryParse(newText, out parsed)) return parsed;
            return value;
        }

        private string TextFieldRow(string label, string value, float width = 220f)
        {
            GUILayout.BeginHorizontal();
            string newText = GUILayout.TextField(value, _textField, GUILayout.Width(width));
            GUILayout.Label(label, _label);
            GUILayout.EndHorizontal();
            return newText;
        }

        private void ColorRow(LocalizationService loc, string key, Color c, System.Action<Color> set)
        {
            // Two editors, one color:
            //  - Sliders are the source of truth for the box: whenever a slider
            //    moves we set() the color AND overwrite the buffer, so the box
            //    always reflects the current color (even if it held garbage).
            //  - The box is the source of truth only while the user is typing
            //    into it: it can hold a half-typed/invalid string, and we set()
            //    the color only once it parses.
            // Because each branch keys off "did THIS control change", they can't
            // fight: a slider move drives the box, typing drives the sliders.

            // ── Hex input ──
            GUILayout.BeginHorizontal();
            if (!_colorHexBuf.TryGetValue(key, out string buf))
                buf = GradientText.ToHex(c);
            string newText = GUILayout.TextField(buf, _textField, GUILayout.Width(90));
            _colorHexBuf[key] = newText;
            // Typing drives the color only when the text parses.
            if (newText != buf && GradientText.TryParseColor(newText, out Color fromText))
                set(fromText);
            GUILayout.Label(loc.Get(key), _label);
            GUILayout.Label(loc.Get("PANEL_COLOR_HEX"), _label);
            GUILayout.EndHorizontal();

            // ── RGB sliders ──
            GUILayout.BeginHorizontal();
            float r = LabeledSlider("R", c.r); GUILayout.Space(4);
            float g = LabeledSlider("G", c.g); GUILayout.Space(4);
            float b = LabeledSlider("B", c.b); GUILayout.Space(4);
            float a = LabeledSlider("A", c.a);
            GUILayout.EndHorizontal();
            // A slider move is the authority: push the color into the box too.
            if (r != c.r || g != c.g || b != c.b || a != c.a)
            {
                Color next = new Color(r, g, b, a);
                set(next);
                _colorHexBuf[key] = GradientText.ToHex(next);
            }
        }

        private float LabeledSlider(string label, float value)
        {
            GUILayout.Label(label, GUILayout.Width(14));
            return GUILayout.HorizontalSlider(value, 0f, 1f, GUILayout.Width(70));
        }

        private void KeybindRow(LocalizationService loc, string key,
            System.Func<KeyCode> get, System.Action<KeyCode> set)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(loc.Get(key), _label, GUILayout.Width(200));
            bool pending = _pendingRebind == key;
            string btn = pending ? loc.Get("PANEL_PRESS_KEY") : get().ToString();
            if (GUILayout.Button(btn, _button, GUILayout.Width(140)))
                _pendingRebind = pending ? null : key;
            GUILayout.EndHorizontal();
        }

        private void ApplyRebind(string key, KeyCode pressed)
        {
            // Left/right mouse buttons stay reserved for normal UI use; do not
            // let them become keybinds even if some event path reports them.
            if (pressed == KeyCode.Mouse0 || pressed == KeyCode.Mouse1)
                return;

            var s = ConfigService.Instance.Settings;
            if (key == "SETTINGS_RESET_KEY") s.ResetKey = pressed;
            else if (key == "SETTINGS_RETRY_KEY") s.RetryKey = pressed;
            else if (key == "SETTINGS_MENU_KEY") s.MenuKey = pressed;
            else if (key == "SETTINGS_HUD_TOGGLE_KEY") s.HudToggleKey = pressed;
            else if (key == "SETTINGS_SUBSEGMENT_TOGGLE_KEY") s.SubsegmentToggleKey = pressed;
        }

        // Multi-select of rule tags. There are no category presets — every
        // registered tag rule (built-in + any custom) is listed as a checkbox;
        // toggling adds/removes the tag from the enabled set, live.
        private void DrawTagMultiSelect(ConfigService cfg, LocalizationService loc)
        {
            var tags = cfg.EnabledTags;
            if (tags == null || TagRuleRegistry.Instance == null)
            {
                GUILayout.Label(loc.Get("PANEL_NO_TAGS"), _small);
                return;
            }

            foreach (var rule in TagRuleRegistry.Instance.All)
            {
                bool on = tags.HasTag(rule.Id);
                string display = string.IsNullOrEmpty(rule.DisplayNameKey)
                    ? rule.Id : loc.Get(rule.DisplayNameKey);
                string shortName = TagDisplay.ShortName(rule.Id);
                string suffix = !string.IsNullOrEmpty(shortName) && !string.Equals(shortName, rule.Id, System.StringComparison.Ordinal)
                    ? "  [" + rule.Id + " / " + shortName + "]"
                    : "  [" + rule.Id + "]";
                bool next = GUILayout.Toggle(on, display + suffix, _toggle);
                if (next != on)
                {
                    if (next) tags.Enable(rule.Id);
                    else tags.Disable(rule.Id);
                }
            }
        }

        // Single-select language picker shown as a dropdown. The displayed names
        // come directly from each language file's __LANG_NAME__ entry; the code
        // is not appended, so the picker shows exactly what translators defined.
        // Unity's IMGUI version in this game has no GUILayout.Popup, so the
        // dropdown is built from a button plus a collapsible list of buttons.
        private void DrawLanguageSelector(ConfigService cfg, LocalizationService loc)
        {
            if (_langCodes == null) RefreshLanguageList();
            if (_langCodes == null || _langCodes.Length == 0) return;

            int current = System.Array.IndexOf(_langCodes, cfg.Localization.CurrentCode);
            if (current < 0) current = 0;

            string selected = (_langDropdownOpen ? "▾ " : "▸ ") + _langDisplays[current] + "  " + loc.Get("PANEL_LANG_SELECT_HINT");
            if (GUILayout.Button(selected, _button))
                _langDropdownOpen = !_langDropdownOpen;

            if (_langDropdownOpen)
            {
                for (int i = 0; i < _langDisplays.Length; i++)
                {
                    string item = i == current ? "✓  " + _langDisplays[i] : _langDisplays[i];
                    if (GUILayout.Button(item, _button))
                    {
                        if (i != current)
                        {
                            cfg.Localization.SetLanguage(_langCodes[i]);
                            cfg.Settings.CurrentLang = cfg.Localization.CurrentCode;
                            var registry = SettingsPanelTabRegistry.Instance;
                            if (registry != null)
                                registry.NotifyLanguageChanged(cfg.Localization.CurrentCode);
                            RefreshTabDisplays();
                        }
                        _langDropdownOpen = false;
                    }
                }
            }
        }

        // Single-select preset picker (R11). Mirrors the language dropdown:
        // a button + collapsible list, with "New preset" at the bottom. The
        // selection is a real config item (SettingsModel.CurrentPreset) and is
        // persisted via the normal SaveSettings path.
        private void DrawPresetSelector(ConfigService cfg, LocalizationService loc)
        {
            if (_presetNames == null) RefreshPresetList();
            var s = cfg.Settings;
            if (_presetNames == null) return;

            string current = s.CurrentPreset;
            if (!PresetStore.Exists(current))
                current = PresetStore.DefaultPresetName;

            string selected = (_presetDropdownOpen ? "▾ " : "▸ ") + current + "  " + loc.Get("SETTINGS_PRESET_SELECT_HINT");
            if (GUILayout.Button(selected, _button))
                _presetDropdownOpen = !_presetDropdownOpen;

            if (_presetDropdownOpen)
            {
                foreach (var name in _presetNames)
                {
                    if (string.IsNullOrEmpty(name)) continue;
                    string item = string.Equals(name, s.CurrentPreset, System.StringComparison.Ordinal) ? "✓  " + name : name;
                    if (GUILayout.Button(item, _button))
                    {
                        if (!string.Equals(name, s.CurrentPreset, System.StringComparison.Ordinal))
                        {
                            s.CurrentPreset = name;
                            cfg.SaveSettings();
                            _presetErrorKey = null;
                            _presetCreating = false;
                            _presetDeleting = false;
                        }
                        _presetDropdownOpen = false;
                    }
                }

                // New-preset input row appears directly above the New preset button,
                // below all existing preset options.
                if (_presetCreating)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(loc.Get("SETTINGS_PRESET_NEW_NAME"), _label);
                    _presetNewName = GUILayout.TextField(_presetNewName, _textField, GUILayout.Width(160));
                    if (GUILayout.Button(loc.Get("SETTINGS_PRESET_CONFIRM"), _button, GUILayout.Width(80)))
                        ConfirmNewPreset(cfg);
                    if (GUILayout.Button(loc.Get("SETTINGS_PRESET_CANCEL"), _button, GUILayout.Width(80)))
                    {
                        _presetCreating = false;
                        _presetNewName = "";
                        _presetErrorKey = null;
                    }
                    GUILayout.EndHorizontal();
                    if (_presetErrorKey != null)
                        GUILayout.Label(loc.Get(_presetErrorKey), _small);
                }

                if (GUILayout.Button(loc.Get("SETTINGS_PRESET_NEW"), _button))
                {
                    _presetCreating = !_presetCreating;
                    _presetDeleting = false;
                    _presetNewName = "";
                    _presetErrorKey = null;
                }
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(loc.Get("SETTINGS_PRESET_LOAD"), _button))
            {
                if (PresetStore.LoadCurrent(cfg))
                    _presetErrorKey = null;
                else
                    _presetErrorKey = "SETTINGS_PRESET_LOAD_FAILED";
            }
            if (GUILayout.Button(loc.Get("SETTINGS_PRESET_SAVE"), _button))
            {
                if (PresetStore.SaveToCurrent(cfg))
                    _presetErrorKey = null;
                else
                    _presetErrorKey = "SETTINGS_PRESET_SAVE_FAILED";
            }
            GUILayout.EndHorizontal();

            bool isDefault = string.Equals(s.CurrentPreset, PresetStore.DefaultPresetName, System.StringComparison.OrdinalIgnoreCase);
            if (!isDefault)
            {
                // Delete with confirmation: the single button expands into a
                // "Confirm delete" / "Cancel" pair so an accidental click
                // cannot destroy a preset. The confirm state is dropped when
                // the tab changes, the panel closes/reopens, or the target
                // preset selection changes (see Toggle/Draw/selection branch).
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(_presetDeleting ? loc.Get("SETTINGS_PRESET_DELETE_CONFIRM") : loc.Get("SETTINGS_PRESET_DELETE"), _button))
                {
                    if (!_presetDeleting)
                    {
                        _presetDeleting = true;
                        _presetErrorKey = null;
                    }
                    else if (PresetStore.DeleteCurrent(cfg))
                    {
                        RefreshPresetList();
                        _presetDropdownOpen = false;
                        _presetCreating = false;
                        _presetDeleting = false;
                        _presetErrorKey = null;
                    }
                    else
                    {
                        _presetErrorKey = "SETTINGS_PRESET_DELETE_FAILED";
                    }
                }
                if (_presetDeleting && GUILayout.Button(loc.Get("SETTINGS_PRESET_CANCEL"), _button))
                {
                    _presetDeleting = false;
                    _presetErrorKey = null;
                }
                GUILayout.EndHorizontal();
            }

            if (_presetErrorKey != null)
                GUILayout.Label(loc.Get(_presetErrorKey), _small);
        }

        private void ConfirmNewPreset(ConfigService cfg)
        {
            string errorKey;
            if (PresetStore.TryCreate(_presetNewName, cfg, out errorKey))
            {
                RefreshPresetList();
                _presetCreating = false;
                _presetNewName = "";
                _presetErrorKey = null;
                // Keep the dropdown open so the new option is visible immediately.
                _presetDropdownOpen = true;
            }
            else
            {
                _presetErrorKey = errorKey;
            }
        }

        private void RefreshPresetList()
        {
            var cfg = ConfigService.Instance;
            if (cfg == null) return;
            _presetNames = PresetStore.ListPresets();
            if (System.Array.IndexOf(_presetNames, cfg.Settings.CurrentPreset) < 0)
                cfg.Settings.CurrentPreset = PresetStore.DefaultPresetName;
        }

        private void RefreshLanguageList()
        {
            var cfg = ConfigService.Instance;
            if (cfg == null) return;
            var codes = new List<string>();
            var displays = new List<string>();
            foreach (var lang in cfg.Localization.Languages)
            {
                codes.Add(lang.Code);
                displays.Add(lang.DisplayName ?? lang.Code);
            }
            _langCodes = codes.ToArray();
            _langDisplays = displays.ToArray();
        }

        private void RefreshTabDisplays()
        {
            var cfg = ConfigService.Instance;
            if (cfg == null) return;
            var registry = SettingsPanelTabRegistry.Instance;
            int count = _tabKeys.Length + (registry == null ? 0 : registry.Count);
            if (_tabDisplays == null || _tabDisplays.Length != count)
                _tabDisplays = new string[count];
            for (int i = 0; i < _tabKeys.Length; i++)
                _tabDisplays[i] = cfg.Localization.Get(_tabKeys[i]);
            if (registry == null) return;
            int ext = _tabKeys.Length;
            foreach (var tab in registry.Tabs)
            {
                string title = tab.Title;
                _tabDisplays[ext++] = string.IsNullOrEmpty(title) ? tab.GetType().Name : title;
            }
        }
    }
}
