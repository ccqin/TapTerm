using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TapTerm;

public partial class ParamPromptDialog : Window
{
    private readonly List<ActionParam> _parameters;
    private readonly Dictionary<string, Control> _inputs = new();
    public Dictionary<string, string> Values { get; } = new();

    public ParamPromptDialog(string title, List<ActionParam> parameters)
    {
        InitializeComponent();
        Title = title;
        _parameters = parameters;
        BuildForm();
    }

    private void BuildForm()
    {
        foreach (var p in _parameters)
        {
            FormPanel.Children.Add(new TextBlock
            {
                Text = p.Label,
                Foreground = new SolidColorBrush(Color.FromRgb(0xcc, 0xcc, 0xcc)),
                Margin = new Thickness(0, 8, 0, 3),
            });

            Control input;
            if (p.Type == ParamType.Choice && p.Choices is { Count: > 0 })
            {
                var cb = new ComboBox { Margin = new Thickness(0, 0, 0, 2) };
                foreach (var c in p.Choices) cb.Items.Add(c);
                if (p.Default != null && cb.Items.Contains(p.Default)) cb.SelectedItem = p.Default;
                else if (cb.Items.Count > 0) cb.SelectedIndex = 0;
                input = cb;
            }
            else
            {
                input = new TextBox { Margin = new Thickness(0, 0, 0, 2), Text = p.Default ?? "" };
            }

            _inputs[p.Name] = input;
            FormPanel.Children.Add(input);
        }
    }

    private void OK_Click(object sender, RoutedEventArgs e)
    {
        foreach (var kv in _inputs)
        {
            Values[kv.Key] = kv.Value switch
            {
                ComboBox cb => cb.SelectedItem?.ToString() ?? "",
                TextBox tb => tb.Text,
                _ => "",
            };
        }
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
