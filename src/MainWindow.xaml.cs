using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using EasyWindowsTerminalControl;

namespace TapTerm;

/// <summary>
/// 多标签：每个标签 = 一个工作区 + 自己的 EasyTerminalControl（切换时保持存活）。
/// 菜单 / 快捷键 / 复制粘贴 / 技能，都跟「当前活跃标签」的 CLI 走。
/// </summary>
public partial class MainWindow : Window
{
    private const int WM_KEYDOWN = 0x0100;

    private List<Workspace> _workspaces = new();
    private bool _isLoaded = false;

    /// <summary>一个标签的状态：工作区 + profile + 执行器 + 它自己的终端。</summary>
    private sealed class TabState
    {
        public Workspace Ws { get; set; } = new();
        public CliProfile Profile { get; set; } = new();
        public ActionExecutor? Exec { get; set; }
        public EasyTerminalControl Term { get; set; } = null!;
        public DispatcherTimer ReadyTimer { get; } = new() { Interval = TimeSpan.FromMilliseconds(150) };
        public Button TabButton { get; set; } = null!;
    }

    private readonly List<TabState> _tabs = new();
    private int _active = -1;
    private TabState? Active => (_active >= 0 && _active < _tabs.Count) ? _tabs[_active] : null;

    public MainWindow()
    {
        InitializeComponent();

        ProfileService.EnsureSeeded();
        _workspaces = WorkspaceService.Load();
        if (_workspaces.Count == 0)
        {
            _workspaces.Add(new Workspace
            {
                Name = "默认",
                ProfileId = "pi",
                Folder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            });
            WorkspaceService.Save(_workspaces);
        }

        Loaded += (_, _) =>
        {
            _isLoaded = true;
            OpenWorkspaceInNewTab(_workspaces[0]); // 启动开第一个工作区为一个标签
        };
        ComponentDispatcher.ThreadFilterMessage += OnThreadFilterMessage;
    }

    // ===== 启动命令：智能 cmd /c 包装（profile 写 pi … 即可）=====
    private static string BuildLaunchCommand(CliProfile profile, bool autoResume)
    {
        var invoke = ActionExecutor.WrapInvoke(profile.Invoke?.Trim() ?? "");
        if (autoResume && !string.IsNullOrEmpty(profile.ResumeArg))
            invoke += " " + profile.ResumeArg;
        return invoke;
    }

    private static bool IsTermReady(EasyTerminalControl t) =>
        t.ConPTYTerm != null && t.ConPTYTerm.TermProcIsStarted;

    // ===== 标签：新建 / 切换 / 关闭 =====
    private void OpenWorkspaceInNewTab(Workspace ws)
    {
        var profile = ProfileService.Load(ws.ProfileId)
                      ?? new CliProfile { Id = ws.ProfileId, Invoke = "cmd.exe" };

        var term = new EasyTerminalControl
        {
            WorkingDirectory = ws.Folder,
            StartupCommandLine = BuildLaunchCommand(profile, ws.AutoResume),
            LogConPTYOutput = true,
            Win32InputMode = true,
            // InputCapture 默认即 TabKey|DirectionKeys（EWTC DP 注册的默认值），不必显式设
            FontFamilyWhenSettingTheme = new FontFamily("Cascadia Code"),
            Visibility = Visibility.Hidden, // 非活跃时隐藏（保活）
        };
        TerminalHost.Children.Add(term);

        var tab = new TabState
        {
            Ws = ws,
            Profile = profile,
            Term = term,
            Exec = new ActionExecutor(term, profile),
        };
        tab.ReadyTimer.Tick += (_, _) =>
        {
            if (IsTermReady(term) && _tabs.IndexOf(tab) == _active)
            {
                tab.ReadyTimer.Stop();
                Status("就绪");
            }
        };
        tab.TabButton = MakeTabButton(tab);

        _tabs.Add(tab);
        TabStrip.Children.Add(tab.TabButton);
        SwitchToTab(_tabs.Count - 1);
    }

    private Button MakeTabButton(TabState tab)
    {
        var btn = new Button
        {
            Content = tab.Ws.Name,
            Margin = new Thickness(0, 0, 4, 0),
            Padding = new Thickness(10, 2, 10, 2),
            Tag = tab,
        };
        btn.Click += (_, _) => SwitchToTab(_tabs.IndexOf(tab));
        return btn;
    }

    private void SwitchToTab(int index)
    {
        if (index < 0 || index >= _tabs.Count) return;
        foreach (var t in _tabs)
        {
            t.ReadyTimer.Stop();
            t.Term.Visibility = Visibility.Hidden;       // 隐藏但保活
            t.TabButton.Background = new SolidColorBrush(Color.FromRgb(0x3e, 0x3e, 0x42));
        }
        _active = index;
        var a = _tabs[index];
        a.Term.Visibility = Visibility.Visible;
        a.TabButton.Background = new SolidColorBrush(Color.FromRgb(0x0e, 0x63, 0x9c));
        a.ReadyTimer.Start();

        BuildMenu();
        BuildToolBar();

        var disp = string.IsNullOrEmpty(a.Profile.DisplayName) ? a.Profile.Id : a.Profile.DisplayName;
        profileName.Text = $"{a.Ws.Name}  ·  {disp}  ·  {a.Ws.Folder}";
        Status(IsTermReady(a.Term) ? "就绪" : "终端启动中…");

        a.Term.Focus();
        Keyboard.Focus(a.Term);
    }

    private void CloseTab(TabState tab)
    {
        int idx = _tabs.IndexOf(tab);
        if (idx < 0) return;
        tab.ReadyTimer.Stop();
        try { tab.Term.ConPTYTerm?.StopExternalTermOnly(); } catch { }
        TerminalHost.Children.Remove(tab.Term);
        TabStrip.Children.Remove(tab.TabButton);
        _tabs.RemoveAt(idx);

        if (_tabs.Count == 0)
        {
            _active = -1;
            BuildMenu(); BuildToolBar();
            profileName.Text = "";
            Status("无标签 — 点 ＋ 新标签");
            return;
        }
        SwitchToTab(Math.Min(idx, _tabs.Count - 1));
    }

    // ===== 菜单栏 =====
    private void BuildMenu()
    {
        MainMenu.Items.Clear();
        var a = Active;

        // 工作区
        var wsMenu = new MenuItem { Header = "工作区" };
        var miNew = new MenuItem { Header = "新建工作区…（新标签）" };
        miNew.Click += NewTab_Click;
        wsMenu.Items.Add(miNew);
        var miOpen = new MenuItem { Header = "在新标签打开 ▾" };
        foreach (var ws in _workspaces)
        {
            var mi = new MenuItem { Header = ws.Name, Tag = ws };
            mi.Click += OpenExisting_Click;
            miOpen.Items.Add(mi);
        }
        wsMenu.Items.Add(miOpen);
        var miEdit = new MenuItem { Header = "编辑当前标签的工作区…" };
        miEdit.Click += EditCurrent_Click;
        wsMenu.Items.Add(miEdit);
        var miClose = new MenuItem { Header = "关闭当前标签" };
        miClose.Click += (_, _) => { if (Active is { } t) CloseTab(t); };
        wsMenu.Items.Add(miClose);
        MainMenu.Items.Add(wsMenu);

        // 技能（目录随当前标签 CLI 变）
        var skillsMenu = new MenuItem { Header = "技能" };
        var miMgmt = new MenuItem { Header = "管理技能…（查看/搜索/添加/删除）" };
        miMgmt.Click += (_, _) =>
        {
            if (a == null) return;
            new SkillsWindow(a.Profile.SkillDirs ?? new(), a.Ws.Folder) { Owner = this }.Show();
        };
        skillsMenu.Items.Add(miMgmt);
        MainMenu.Items.Add(skillsMenu);

        // 类别（来自当前 profile）
        if (a != null)
        {
            foreach (var g in a.Profile.Actions.GroupBy(x => x.Category ?? "动作"))
            {
                var cat = new MenuItem { Header = g.Key };
                foreach (var action in g)
                {
                    var mi = new MenuItem { Header = action.Label, Tag = action };
                    mi.Click += OnActionClick;
                    cat.Items.Add(mi);
                }
                MainMenu.Items.Add(cat);
            }
        }

        // 工具
        var tools = new MenuItem { Header = "工具" };
        AddTool(tools, "复制选中 (鼠标拖选)", CopySelection_Click);
        AddTool(tools, "复制全部终端文本", CopyTerm_Click);
        AddTool(tools, "粘贴 (Ctrl+V)", Paste_Click);
        MainMenu.Items.Add(tools);
    }

    private static void AddTool(MenuItem parent, string header, RoutedEventHandler handler)
    {
        var mi = new MenuItem { Header = header };
        mi.Click += handler;
        parent.Items.Add(mi);
    }

    // ===== 快捷键行：当前 profile 的 Pin 动作 =====
    private void BuildToolBar()
    {
        ToolBar.Children.Clear();
        var a = Active;
        if (a == null) return;
        foreach (var action in a.Profile.Actions.Where(x => x.Pin))
        {
            var btn = new Button
            {
                Content = action.Label,
                Tag = action,
                Margin = new Thickness(0, 0, 6, 0),
                Padding = new Thickness(10, 4, 10, 4),
            };
            btn.Click += OnActionClick;
            ToolBar.Children.Add(btn);
        }
    }

    // ===== 工作区操作 =====
    private void NewTab_Click(object sender, RoutedEventArgs e) => OpenNewWorkspaceTab();

    private void OpenNewWorkspaceTab()
    {
        var dlg = new WorkspaceDialog(ProfileService.ListAll()) { Owner = this };
        if (dlg.ShowDialog() == true && dlg.Result != null)
        {
            _workspaces.Add(dlg.Result);
            WorkspaceService.Save(_workspaces);
            OpenWorkspaceInNewTab(dlg.Result);
            Status("已新建标签：" + dlg.Result.Name);
        }
    }

    private void OpenExisting_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem mi && mi.Tag is Workspace ws)
            OpenWorkspaceInNewTab(ws);
    }

    private void EditCurrent_Click(object sender, RoutedEventArgs e)
    {
        if (Active is not { } a) return;
        var dlg = new WorkspaceDialog(ProfileService.ListAll(), a.Ws) { Owner = this };
        if (dlg.ShowDialog() == true && dlg.Result != null)
        {
            // 同步回 workspaces 列表里同名的项
            var idx = _workspaces.FindIndex(w => w == a.Ws);
            a.Ws = dlg.Result;
            if (idx >= 0) { _workspaces[idx] = dlg.Result; WorkspaceService.Save(_workspaces); }
            // 重新应用到这个标签（换 profile/文件夹/重启）
            var profile = ProfileService.Load(a.Ws.ProfileId) ?? a.Profile;
            a.Profile = profile;
            a.Exec = new ActionExecutor(a.Term, profile);
            a.Term.WorkingDirectory = a.Ws.Folder;
            a.Term.StartupCommandLine = BuildLaunchCommand(profile, a.Ws.AutoResume);
            a.Term.RestartTerm();
            a.TabButton.Content = a.Ws.Name;
            SwitchToTab(_active);
        }
    }

    // ===== 动作执行（菜单项 / 快捷键按钮共用）=====
    private void OnActionClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is CliAction action)
            ExecuteAction(action);
    }

    private void ExecuteAction(CliAction action)
    {
        if (Active is not { } a || a.Exec == null) return;
        var values = new Dictionary<string, string>();
        if (action.Params is { Count: > 0 })
        {
            var dlg = new ParamPromptDialog(action.Label, action.Params, a.Ws.Folder) { Owner = this };
            if (dlg.ShowDialog() != true) return;
            foreach (var kv in dlg.Values) values[kv.Key] = kv.Value;
        }
        try
        {
            a.Exec.Execute(action, values);
            if (action.Type == ActionType.Relaunch)
            {
                // 重启后新 PTY 异步启动，重新等就绪
                a.ReadyTimer.Stop();
                a.ReadyTimer.Start();
                Status("切换中…（等待就绪）");
            }
            else Status("已执行：" + action.Label);
        }
        catch (Exception ex) { Status("执行失败：" + ex.Message); }
        a.Term.Focus(); Keyboard.Focus(a.Term);
    }

    // Ctrl+K 命令面板
    private void OpenPalette()
    {
        var a = Active; if (a == null) return;
        var items = new List<CommandPalette.Item>();
        foreach (var action in a.Profile.Actions)
            items.Add(new CommandPalette.Item { Label = $"{action.Category ?? "动作"} · {action.Label}", Run = () => ExecuteAction(action) });
        items.Add(new CommandPalette.Item { Label = "工具 · 复制选中",       Run = () => { if (Active is { } t) DoCopySelection(t.Term); } });
        items.Add(new CommandPalette.Item { Label = "工具 · 粘贴",           Run = () => { if (Active is { } t) DoPaste(t.Term); } });
        items.Add(new CommandPalette.Item { Label = "工作区 · 新建标签",     Run = OpenNewWorkspaceTab });
        items.Add(new CommandPalette.Item { Label = "工作区 · 关闭当前标签", Run = () => { if (Active is { } t) CloseTab(t); } });

        var palette = new CommandPalette(items) { Owner = this };
        if (palette.ShowDialog() == true && palette.Selected is { } chosen)
            chosen.Run?.Invoke();
    }

    // ===== 键盘拦截：复制 / 粘贴 / 智能 Ctrl+C（作用于活跃标签）=====
    private void OnThreadFilterMessage(ref MSG msg, ref bool handled)
    {
        if (!IsActive) return;            // 对话框/面板打开时不拦截，输入框正常用 Ctrl+C/V
        var a = Active; if (a == null) return;
        if (msg.message != WM_KEYDOWN) return;
        var key = KeyInterop.KeyFromVirtualKey((int)msg.wParam.ToInt64());
        var mods = Keyboard.Modifiers;
        bool ctrl = (mods & ModifierKeys.Control) != 0;
        bool shift = (mods & ModifierKeys.Shift) != 0;

        if (ctrl && key == Key.K) { OpenPalette(); handled = true; return; }
        if (ctrl && shift && key == Key.C) { DoCopySelection(a.Term); handled = true; return; }
        if (ctrl && key == Key.V) { DoPaste(a.Term); handled = true; return; }
        if (ctrl && !shift && key == Key.C)
        {
            var sel = a.Term.Terminal?.GetSelectedText();
            if (!string.IsNullOrEmpty(sel))
            {
                Clipboard.SetText(sel);
                Status("已复制选中（Ctrl+C）");
                handled = true;
                return;
            }
        }
    }

    // ===== 复制 / 粘贴（针对给定终端）=====
    private void DoCopySelection(EasyTerminalControl t)
    {
        try
        {
            var sel = t.Terminal?.GetSelectedText();
            if (!string.IsNullOrEmpty(sel)) { Clipboard.SetText(sel); Status("已复制选中"); }
            else Status("没有选中——先用鼠标拖选");
        }
        catch (Exception ex) { Status("复制失败：" + ex.Message); }
    }

    private void DoPaste(EasyTerminalControl t)
    {
        try
        {
            var text = Clipboard.GetText();
            if (string.IsNullOrEmpty(text)) { Status("剪贴板为空"); return; }
            if (!IsTermReady(t)) { Status("终端未就绪"); return; }
            t.ConPTYTerm.WriteToTerm(text);
            Status("已粘贴");
        }
        catch (Exception ex) { Status("粘贴失败：" + ex.Message); }
    }

    private void CopySelection_Click(object sender, RoutedEventArgs e) { if (Active is { } a) DoCopySelection(a.Term); }
    private void CopyTerm_Click(object sender, RoutedEventArgs e)
    {
        if (Active is not { } a) return;
        try
        {
            var text = a.Term.ConPTYTerm?.GetConsoleText();
            if (!string.IsNullOrEmpty(text)) { Clipboard.SetText(text); Status("已复制全部终端文本"); }
            else Status("终端没有可复制的文本");
        }
        catch (Exception ex) { Status("复制失败：" + ex.Message); }
    }
    private void Paste_Click(object sender, RoutedEventArgs e) { if (Active is { } a) DoPaste(a.Term); }

    private void Status(string msg) => statusText.Text = msg;
}
