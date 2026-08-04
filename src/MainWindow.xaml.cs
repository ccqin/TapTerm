using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using EasyWindowsTerminalControl;

namespace TapTerm;

/// <summary>
/// 工作区驱动：顶部菜单栏（工作区 / 类别 / 工具）+ 快捷键行（Pin）+ 嵌入终端 + 底部状态栏。
/// 切换/新建/编辑工作区 → 换 profile + 文件夹（+ autoResume 用 CLI 的 resume 参数）重启终端。
/// </summary>
public partial class MainWindow : Window
{
    private const int WM_KEYDOWN = 0x0100;

    private readonly DispatcherTimer _readyTimer;

    private CliProfile _profile = new();
    private ActionExecutor? _executor;
    private List<Workspace> _workspaces = new();
    private int _currentWs = 0;
    private bool _isLoaded = false;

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
        _currentWs = 0;
        ApplyWorkspace(_workspaces[0], loadProfile: true, relaunch: false);

        _readyTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
        _readyTimer.Tick += (_, _) =>
        {
            if (IsTermReady()) { _readyTimer.Stop(); Status("就绪"); }
        };
        Loaded += (_, _) => { _isLoaded = true; _readyTimer.Start(); };

        ComponentDispatcher.ThreadFilterMessage += OnThreadFilterMessage;
    }

    private bool IsTermReady() =>
        basicTerm.ConPTYTerm != null && basicTerm.ConPTYTerm.TermProcIsStarted;

    // ===== 应用工作区：换 profile + 文件夹 +（可选）重启终端 =====
    private void ApplyWorkspace(Workspace ws, bool loadProfile, bool relaunch)
    {
        if (loadProfile)
            _profile = ProfileService.Load(ws.ProfileId)
                       ?? new CliProfile { Id = ws.ProfileId, Invoke = "cmd.exe" };
        _executor = new ActionExecutor(basicTerm, _profile);

        basicTerm.WorkingDirectory = ws.Folder;
        basicTerm.StartupCommandLine = BuildLaunchCommand(_profile, ws.AutoResume);
        if (relaunch) basicTerm.RestartTerm();

        BuildMenu();
        BuildToolBar();
        var dispName = string.IsNullOrEmpty(_profile.DisplayName) ? _profile.Id : _profile.DisplayName;
        profileName.Text = ws.Name + "  ·  " + dispName + "  ·  " + ws.Folder;
    }

    private static string BuildLaunchCommand(CliProfile profile, bool autoResume)
    {
        var cmd = profile.Invoke ?? "cmd.exe";
        if (autoResume && !string.IsNullOrEmpty(profile.ResumeArg))
            cmd += " " + profile.ResumeArg;
        return cmd;
    }

    // ===== 菜单栏 =====
    private void BuildMenu()
    {
        MainMenu.Items.Clear();

        // 工作区菜单
        var wsMenu = new MenuItem { Header = "工作区" };
        var miNew = new MenuItem { Header = "新建工作区…" };
        miNew.Click += NewWorkspace_Click;
        wsMenu.Items.Add(miNew);
        var miEdit = new MenuItem { Header = "编辑当前工作区…" };
        miEdit.Click += EditWorkspace_Click;
        wsMenu.Items.Add(miEdit);
        wsMenu.Items.Add(new Separator());
        foreach (var ws in _workspaces)
        {
            var mi = new MenuItem
            {
                Header = ws.Name + (ws == _workspaces[_currentWs] ? "  ✓" : ""),
                Tag = ws,
            };
            mi.Click += SwitchWorkspace_Click;
            wsMenu.Items.Add(mi);
        }
        MainMenu.Items.Add(wsMenu);

        // 技能菜单（目录随当前工作区的 CLI 变）
        var skillsMenu = new MenuItem { Header = "技能" };
        var miMgmt = new MenuItem { Header = "管理技能…（查看/搜索/添加/删除）" };
        miMgmt.Click += (_, _) =>
        {
            var wsFolder = _workspaces.Count > 0 ? _workspaces[_currentWs].Folder : "";
            new SkillsWindow(_profile.SkillDirs ?? new(), wsFolder) { Owner = this }.Show();
        };
        skillsMenu.Items.Add(miMgmt);
        MainMenu.Items.Add(skillsMenu);

        // 类别菜单（来自 profile）
        foreach (var g in _profile.Actions.GroupBy(a => a.Category ?? "动作"))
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

        // 工具菜单（终端级）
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

    // ===== 快捷键行：Pin=true 的动作 =====
    private void BuildToolBar()
    {
        ToolBar.Children.Clear();
        foreach (var action in _profile.Actions.Where(a => a.Pin))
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

    // ===== 工作区：新建 / 编辑 / 切换 =====
    private void NewWorkspace_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new WorkspaceDialog(ProfileService.ListAll()) { Owner = this };
        if (dlg.ShowDialog() == true && dlg.Result != null)
        {
            _workspaces.Add(dlg.Result);
            WorkspaceService.Save(_workspaces);
            _currentWs = _workspaces.Count - 1;
            ApplyWorkspace(dlg.Result, loadProfile: true, relaunch: _isLoaded);
            Status("已新建工作区：" + dlg.Result.Name);
        }
    }

    private void EditWorkspace_Click(object sender, RoutedEventArgs e)
    {
        if (_workspaces.Count == 0) return;
        var cur = _workspaces[_currentWs];
        var dlg = new WorkspaceDialog(ProfileService.ListAll(), cur) { Owner = this };
        if (dlg.ShowDialog() == true && dlg.Result != null)
        {
            _workspaces[_currentWs] = dlg.Result;
            WorkspaceService.Save(_workspaces);
            ApplyWorkspace(dlg.Result, loadProfile: true, relaunch: _isLoaded);
            Status("已更新工作区：" + dlg.Result.Name);
        }
    }

    private void SwitchWorkspace_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem mi && mi.Tag is Workspace ws)
        {
            var idx = _workspaces.IndexOf(ws);
            if (idx >= 0 && idx != _currentWs)
            {
                _currentWs = idx;
                ApplyWorkspace(ws, loadProfile: true, relaunch: _isLoaded);
                Status("切换到：" + ws.Name);
            }
        }
    }

    // ===== 动作执行（菜单项 / 快捷键按钮共用）=====
    private void OnActionClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.Tag is not CliAction action || _executor == null) return;

        var values = new Dictionary<string, string>();
        if (action.Params is { Count: > 0 })
        {
            var dlg = new ParamPromptDialog(action.Label, action.Params) { Owner = this };
            if (dlg.ShowDialog() != true) return;
            foreach (var kv in dlg.Values) values[kv.Key] = kv.Value;
        }

        try { _executor.Execute(action, values); Status("已执行：" + action.Label); }
        catch (Exception ex) { Status("执行失败：" + ex.Message); }
        FocusTerm();
    }

    // ===== 键盘拦截：复制 / 粘贴 / 智能 Ctrl+C =====
    private void OnThreadFilterMessage(ref MSG msg, ref bool handled)
    {
        if (msg.message != WM_KEYDOWN) return;
        var key = KeyInterop.KeyFromVirtualKey((int)msg.wParam.ToInt64());
        var mods = Keyboard.Modifiers;
        bool ctrl = (mods & ModifierKeys.Control) != 0;
        bool shift = (mods & ModifierKeys.Shift) != 0;

        if (ctrl && shift && key == Key.C) { DoCopySelection(); handled = true; return; }
        if (ctrl && key == Key.V) { DoPaste(); handled = true; return; }
        if (ctrl && !shift && key == Key.C)
        {
            var sel = basicTerm.Terminal?.GetSelectedText();
            if (!string.IsNullOrEmpty(sel))
            {
                Clipboard.SetText(sel);
                Status("已复制选中（Ctrl+C）");
                handled = true;
                return;
            }
        }
    }

    // ===== 复制 / 粘贴 =====
    private void DoCopySelection()
    {
        try
        {
            var sel = basicTerm.Terminal?.GetSelectedText();
            if (!string.IsNullOrEmpty(sel)) { Clipboard.SetText(sel); Status("已复制选中"); }
            else Status("没有选中——先用鼠标拖选");
        }
        catch (Exception ex) { Status("复制失败：" + ex.Message); }
    }

    private void DoPaste()
    {
        try
        {
            var text = Clipboard.GetText();
            if (string.IsNullOrEmpty(text)) { Status("剪贴板为空"); return; }
            if (!IsTermReady()) { Status("终端未就绪"); return; }
            basicTerm.ConPTYTerm.WriteToTerm(text);
            Status("已粘贴");
        }
        catch (Exception ex) { Status("粘贴失败：" + ex.Message); }
    }

    private void CopySelection_Click(object sender, RoutedEventArgs e) { DoCopySelection(); FocusTerm(); }
    private void CopyTerm_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var text = basicTerm.ConPTYTerm?.GetConsoleText();
            if (!string.IsNullOrEmpty(text)) { Clipboard.SetText(text); Status("已复制全部终端文本"); }
            else Status("终端没有可复制的文本");
        }
        catch (Exception ex) { Status("复制失败：" + ex.Message); }
        FocusTerm();
    }
    private void Paste_Click(object sender, RoutedEventArgs e) { DoPaste(); FocusTerm(); }

    private void FocusTerm() { basicTerm.Focus(); Keyboard.Focus(basicTerm); }
    private void Status(string msg) => statusText.Text = msg;
}
