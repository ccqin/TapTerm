using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace TapTerm;

/// <summary>Ctrl+K 命令面板：模糊搜索 + 执行。调用方传 (标签, 动作) 列表，ShowDialog 后取 Selected。</summary>
public partial class CommandPalette : Window
{
    public sealed class Item
    {
        public string Label { get; set; } = "";
        public Action? Run { get; set; }
    }

    private readonly List<Item> _items;
    public Item? Selected { get; private set; }

    public CommandPalette(IEnumerable<Item> items)
    {
        InitializeComponent();
        _items = items.ToList();
        Loaded += (_, _) => SearchBox.Focus();
        ApplyFilter("");
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter(SearchBox.Text);

    private void ApplyFilter(string q)
    {
        q = (q ?? "").Trim().ToLowerInvariant();
        var filtered = string.IsNullOrEmpty(q)
            ? _items
            : _items.Where(i => i.Label.ToLowerInvariant().Contains(q)).ToList();
        Results.ItemsSource = filtered;
        if (filtered.Count > 0) Results.SelectedIndex = 0;
    }

    private void SearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape: Selected = null; DialogResult = false; Close(); break;
            case Key.Enter: RunSelected(); e.Handled = true; break;
            case Key.Down: MoveSelection(1); e.Handled = true; break;
            case Key.Up: MoveSelection(-1); e.Handled = true; break;
        }
    }

    private void MoveSelection(int delta)
    {
        if (Results.Items.Count == 0) return;
        int i = Math.Clamp(Results.SelectedIndex + delta, 0, Results.Items.Count - 1);
        Results.SelectedIndex = i;
        Results.ScrollIntoView(Results.SelectedItem!);
    }

    private void Results_MouseDoubleClick(object sender, MouseButtonEventArgs e) => RunSelected();

    private void RunSelected()
    {
        if (Results.SelectedItem is Item it) { Selected = it; DialogResult = true; Close(); }
        else if (Results.Items.Count > 0) { Selected = (Item)Results.Items[0]; DialogResult = true; Close(); }
    }
}
