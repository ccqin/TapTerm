using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TapTerm;

public partial class ParamPromptDialog : Window
{
    private readonly List<ActionParam> _parameters;
    private readonly string _workspace;
    private readonly Dictionary<string, Control> _inputs = new();
    private bool _blocked = false;   // 某个必选参数无可选项（如无历史会话）
    public Dictionary<string, string> Values { get; } = new();

    public ParamPromptDialog(string title, List<ActionParam> parameters, string workspaceFolder)
    {
        InitializeComponent();
        Title = title;
        _parameters = parameters;
        _workspace = workspaceFolder;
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
            var choices = GetChoices(p);
            if (p.Type == ParamType.Choice && choices.Count > 0)
            {
                var cb = new ComboBox { Margin = new Thickness(0, 0, 0, 2) };
                cb.DisplayMemberPath = "Label";
                foreach (var c in choices) cb.Items.Add(c);
                var def = choices.Find(x => x.Value == p.Default || x.Label == p.Default);
                cb.SelectedItem = def ?? choices[0];
                input = cb;
            }
            else if (p.Type == ParamType.Choice)
            {
                // 无可选项（如该工作区无历史会话）
                _blocked = true;
                input = new TextBox
                {
                    Margin = new Thickness(0, 0, 0, 2),
                    Text = "（无可用项）",
                    IsReadOnly = true,
                };
            }
            else
            {
                input = new TextBox { Margin = new Thickness(0, 0, 0, 2), Text = p.Default ?? "" };
            }

            _inputs[p.Name] = input;
            FormPanel.Children.Add(input);
        }
    }

    private List<ChoiceItem> GetChoices(ActionParam p)
    {
        if (p.Source == "session")
            return SessionService.ListSessions(_workspace);
        var list = new List<ChoiceItem>();
        if (p.Choices != null)
            foreach (var s in p.Choices) list.Add(new ChoiceItem { Label = s, Value = s });
        return list;
    }

    private void OK_Click(object sender, RoutedEventArgs e)
    {
        if (_blocked)
        {
            MessageBox.Show("有参数无可选项（例如该工作区暂无历史会话）。", "无法执行",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        foreach (var kv in _inputs)
        {
            Values[kv.Key] = kv.Value switch
            {
                ComboBox cb => (cb.SelectedItem as ChoiceItem)?.Value ?? "",
                TextBox tb => tb.Text,
                _ => "",
            };
        }
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
