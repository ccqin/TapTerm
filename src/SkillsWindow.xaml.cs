using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace TapTerm;

/// <summary>技能管理：目录下拉（随工作区 CLI 变）+ 查看 / 搜索 / 添加 / 删除 / 编辑。</summary>
public partial class SkillsWindow : Window
{
    private readonly List<SkillDir> _dirs;
    private readonly string _workspace;
    private string _currentDir = "";
    private List<SkillEntry> _all = new();

    public SkillsWindow(List<SkillDir> skillDirs, string workspaceFolder)
    {
        InitializeComponent();

        _workspace = workspaceFolder ?? "";
        _dirs = (skillDirs != null && skillDirs.Count > 0)
            ? skillDirs
            : new() { new() { Label = "用户 · AGENTS 共享", Path = "~/.agents/skills" } };

        DirBox.ItemsSource = _dirs;
        DirBox.SelectedIndex = 0; // 触发 SelectionChanged → 加载
    }

    private void DirBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DirBox.SelectedItem is SkillDir sd)
        {
            _currentDir = PathUtil.Expand(sd.Path, _workspace);
            DirPathText.Text = _currentDir;
            Refresh();
        }
    }

    private void Refresh()
    {
        try { _all = SkillService.List(_currentDir); }
        catch (Exception ex) { _all = new(); MessageBox.Show("读取失败：" + ex.Message); }
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var q = SearchBox.Text.Trim().ToLowerInvariant();
        var filtered = string.IsNullOrEmpty(q)
            ? _all
            : _all.Where(s => (s.Name + " " + s.Description).ToLowerInvariant().Contains(q)).ToList();
        SkillList.ItemsSource = filtered;
        CountText.Text = $"{filtered.Count} / {_all.Count} 项";
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();
    private void Refresh_Click(object sender, RoutedEventArgs e) => Refresh();

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new AddSkillDialog { Owner = this };
        if (dlg.ShowDialog() == true && dlg.Result is { } r)
        {
            try { SkillService.Add(_currentDir, r.Name, r.Description); Refresh(); }
            catch (Exception ex) { MessageBox.Show("添加失败：" + ex.Message); }
        }
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (SkillList.SelectedItem is not SkillEntry s) { MessageBox.Show("先选中一个技能。"); return; }
        if (MessageBox.Show($"删除技能「{s.Name}」？\n{s.Dir}", "确认删除",
            MessageBoxButton.OKCancel, MessageBoxImage.Warning) == MessageBoxResult.OK)
        {
            try { SkillService.Delete(s); Refresh(); }
            catch (Exception ex) { MessageBox.Show("删除失败：" + ex.Message); }
        }
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (SkillList.SelectedItem is not SkillEntry s) return;
        OpenInEditor(s.SkillFile);
    }

    private static void OpenInEditor(string file)
    {
        try { Process.Start(new ProcessStartInfo("code", "\"" + file + "\"") { UseShellExecute = false }); }
        catch { Process.Start(new ProcessStartInfo("notepad.exe", "\"" + file + "\"") { UseShellExecute = true }); }
    }
}
