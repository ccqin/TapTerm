using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace TapTerm;

public partial class WorkspaceDialog : Window
{
    public Workspace? Result { get; private set; }
    private readonly List<CliProfile> _profiles;

    public WorkspaceDialog(List<CliProfile> profiles, Workspace? initial = null)
    {
        InitializeComponent();
        _profiles = profiles;
        ProfileBox.ItemsSource = profiles;

        if (initial != null)
        {
            NameBox.Text = initial.Name;
            FolderBox.Text = initial.Folder;
            AutoResumeBox.IsChecked = initial.AutoResume;
            var p = _profiles.Find(x => x.Id == initial.ProfileId);
            if (p != null) ProfileBox.SelectedItem = p;
            else if (_profiles.Count > 0) ProfileBox.SelectedIndex = 0;
        }
        else if (_profiles.Count > 0) ProfileBox.SelectedIndex = 0;
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog();
        if (dlg.ShowDialog() == true)
            FolderBox.Text = dlg.FolderName;
    }

    private void OK_Click(object sender, RoutedEventArgs e)
    {
        var prof = ProfileBox.SelectedItem as CliProfile;
        Result = new Workspace
        {
            Name = string.IsNullOrWhiteSpace(NameBox.Text) ? "未命名" : NameBox.Text.Trim(),
            ProfileId = prof?.Id ?? "",
            Folder = FolderBox.Text.Trim(),
            AutoResume = AutoResumeBox.IsChecked == true,
        };
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
