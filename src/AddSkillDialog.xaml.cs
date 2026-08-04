using System.Windows;

namespace TapTerm;

public partial class AddSkillDialog : Window
{
    public (string Name, string Description)? Result { get; private set; }

    public AddSkillDialog()
    {
        InitializeComponent();
    }

    private void OK_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        if (string.IsNullOrEmpty(name))
        {
            MessageBox.Show("请填名称。");
            return;
        }
        Result = (name, DescBox.Text.Trim());
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
