using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Proj_OmniLink
{
    public sealed partial class MainWindow : Window
    {
        private string _currentPath = "";
        private List<OmniFile> _clipboardFiles = new(); // Naše "Schránka" pro kopírování
        private IOmniFileSystem? _clipboardService;
        public ObservableCollection<OmniFile> FilesCollection { get; } = new();

        private IOmniFileSystem? _currentService;

        public MainWindow()
        {
            this.InitializeComponent();

            FilesListView.ItemsSource = FilesCollection;
            LoadNodesToMenu();
        }

        private void LoadNodesToMenu()
        {
            MainNavigation.MenuItems.Clear();

            MainNavigation.MenuItems.Add(new NavigationViewItemHeader { Content = "TENTO POČÍTAČ" });

            DriveInfo[] allDrives = DriveInfo.GetDrives();
            foreach (DriveInfo d in allDrives)
            {
                if (d.IsReady)
                {
                    string label = string.IsNullOrEmpty(d.VolumeLabel) ? "Lokální disk" : d.VolumeLabel;
                    string content = $"{label} ({d.Name.TrimEnd('\\')})";

                    var driveItem = new NavigationViewItem
                    {
                        Content = content,
                        Tag = d.Name,
                        Icon = new FontIcon { Glyph = "\uEDA2" }
                    };
                    MainNavigation.MenuItems.Add(driveItem);
                }
            }

            MainNavigation.MenuItems.Add(new NavigationViewItemHeader { Content = "OMNI NODES" });

            var profiles = ProfileManager.LoadProfiles();
            foreach (var profile in profiles)
            {
                var item = new NavigationViewItem
                {
                    Content = profile.Name,
                    Tag = profile.Id,
                    Icon = new FontIcon { Glyph = "\uE753" }
                };
                MainNavigation.MenuItems.Add(item);
            }
        }

        private async void AddNodeBtn_Tapped(object sender, Microsoft.UI.Xaml.Input.TappedRoutedEventArgs e)
        {
            NodeEditorDialog.XamlRoot = this.Content.XamlRoot;

            InputNodeName.Text = "";
            InputHost.Text = "";
            InputUser.Text = "";
            InputPassword.Password = "";
            InputPort.Value = 21;

            var result = await NodeEditorDialog.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                var newProfile = new FtpProfile
                {
                    Name = string.IsNullOrWhiteSpace(InputNodeName.Text) ? "Nový Node" : InputNodeName.Text,
                    Host = InputHost.Text,
                    Username = InputUser.Text,
                    Password = InputPassword.Password,
                    Port = (int)(double.IsNaN(InputPort.Value) ? 21 : InputPort.Value)
                };

                var profiles = ProfileManager.LoadProfiles();
                profiles.Add(newProfile);
                ProfileManager.SaveProfiles(profiles);

                LoadNodesToMenu();

                _currentService = new FtpFileSystemService(newProfile);
                await LoadDirectoryAsync("/");
            }
        }

        private async void MainNavigation_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
        {
            if (args.SelectedItem is NavigationViewItem item)
            {
                string? tag = item.Tag?.ToString();
                if (string.IsNullOrEmpty(tag)) return;

                if (tag.Contains("\\"))
                {
                    _currentService = new LocalFileSystemService();
                    await LoadDirectoryAsync(tag);
                }
                else
                {
                    var profiles = ProfileManager.LoadProfiles();
                    var selectedProfile = profiles.Find(p => p.Id == tag);

                    if (selectedProfile != null)
                    {
                        _currentService = new FtpFileSystemService(selectedProfile);
                        await LoadDirectoryAsync("/");
                    }
                }
            }
        }

        private async void FilesListView_DoubleTapped(object sender, Microsoft.UI.Xaml.Input.DoubleTappedRoutedEventArgs e)
        {
            if (FilesListView.SelectedItem is OmniFile selectedFile)
            {
                if (selectedFile.IsDirectory)
                {
                    await LoadDirectoryAsync(selectedFile.Path);
                }
            }
        }

        private async void UpButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentService == null || string.IsNullOrEmpty(_currentPath)) return;

            string parentPath = "";

            if (_currentService is LocalFileSystemService)
            {
                var parent = Directory.GetParent(_currentPath);
                if (parent != null)
                {
                    parentPath = parent.FullName;
                }
            }
            else
            {
                if (_currentPath != "/")
                {
                    int lastSlash = _currentPath.LastIndexOf('/');
                    parentPath = lastSlash <= 0 ? "/" : _currentPath.Substring(0, lastSlash);
                }
            }

            if (!string.IsNullOrEmpty(parentPath))
            {
                await LoadDirectoryAsync(parentPath);
            }
        }

        private async Task LoadDirectoryAsync(string path)
        {
            if (_currentService == null) return;

            StatusText.Text = "Načítám...";
            StatusIndicator.Fill = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 0, 120, 215));

            try
            {
                FilesCollection.Clear();
                var files = await _currentService.GetDirectoryContentsAsync(path);

                foreach (var file in files)
                {
                    FilesCollection.Add(file);
                }

                _currentPath = path;
                if (CurrentPathText != null) CurrentPathText.Text = path;

                if (UpButton != null)
                {
                    UpButton.IsEnabled = (path != "/" && Directory.GetParent(path) != null);
                }

                StatusText.Text = "Připraveno";
                StatusIndicator.Fill = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 60, 179, 113));
            }
            catch (Exception ex)
            {
                StatusText.Text = $"Chyba: {ex.Message}";
                StatusIndicator.Fill = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 0, 0));
            }
        }

        // --- MANIPULACE SE SOUBORY A VÝBĚREM ---

        private List<OmniFile> GetSelectedFiles()
        {
            return FilesListView.SelectedItems.Cast<OmniFile>().ToList();
        }

        // Kliknutí do prázdného prostoru zruší výběr
        private void FilesListView_Tapped(object sender, Microsoft.UI.Xaml.Input.TappedRoutedEventArgs e)
        {
            if (e.OriginalSource is FrameworkElement element && element.DataContext is OmniFile)
            {
                return;
            }
            FilesListView.SelectedIndex = -1;
        }

        // Logika pravého tlačítka s CTRL vs. bez CTRL
        public void FileItem_RightTapped(object sender, Microsoft.UI.Xaml.Input.RightTappedRoutedEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is OmniFile clickedFile)
            {
                bool isCtrlPressed = InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Control).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);

                if (isCtrlPressed)
                {
                    if (!FilesListView.SelectedItems.Contains(clickedFile))
                    {
                        FilesListView.SelectedItems.Add(clickedFile);
                    }
                }
                else
                {
                    if (!FilesListView.SelectedItems.Contains(clickedFile))
                    {
                        FilesListView.SelectedItems.Clear();
                        FilesListView.SelectedItems.Add(clickedFile);
                    }
                }

                // Zablokujeme bublání, aby se neotevřelo i menu prázdné plochy
                e.Handled = true;

                var options = new Microsoft.UI.Xaml.Controls.Primitives.FlyoutShowOptions
                {
                    Position = e.GetPosition(element),
                    ShowMode = Microsoft.UI.Xaml.Controls.Primitives.FlyoutShowMode.Standard
                };

                element.ContextFlyout?.ShowAt(element, options);
            }
        }

        // KOPÍROVAT
        private void CopyMenuFlyoutItem_Click(object sender, RoutedEventArgs e)
        {
            _clipboardFiles = GetSelectedFiles();
            _clipboardService = _currentService; // ZAPAMATOVÁNO ODKUD KOPÍRUJEME!

            if (_clipboardFiles.Count > 0)
            {
                PasteMenuItem.IsEnabled = true;
                StatusText.Text = $"Zkopírováno: {_clipboardFiles.Count} položek.";
                StatusIndicator.Fill = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 60, 179, 113));
            }
        }

        // PŘEJMENOVAT
        private async void RenameMenuFlyoutItem_Click(object sender, RoutedEventArgs e)
        {
            var selectedFiles = GetSelectedFiles();
            if (selectedFiles.Count == 0 || _currentService == null) return;

            OmniFile fileToRename = selectedFiles.First();

            TextBox inputTextBox = new TextBox { Text = fileToRename.Name };
            ContentDialog renameDialog = new ContentDialog
            {
                Title = "Přejmenovat",
                Content = inputTextBox,
                PrimaryButtonText = "Uložit",
                CloseButtonText = "Zrušit",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.Content.XamlRoot
            };

            var result = await renameDialog.ShowAsync();

            if (result == ContentDialogResult.Primary && !string.IsNullOrWhiteSpace(inputTextBox.Text))
            {
                try
                {
                    await _currentService.RenameAsync(fileToRename.Path, inputTextBox.Text);
                    StatusText.Text = $"Přejmenováno na {inputTextBox.Text}";
                    await LoadDirectoryAsync(_currentPath);
                }
                catch (Exception ex)
                {
                    StatusText.Text = $"Chyba přejmenování: {ex.Message}";
                    StatusIndicator.Fill = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 0, 0));
                }
            }
        }

        // ODSTRANIT
        private async void DeleteMenuFlyoutItem_Click(object sender, RoutedEventArgs e)
        {
            var selectedFiles = GetSelectedFiles();
            if (selectedFiles.Count == 0 || _currentService == null) return;

            ContentDialog deleteDialog = new ContentDialog
            {
                Title = "Odstranit?",
                Content = $"Opravdu chcete smazat {selectedFiles.Count} položek?",
                PrimaryButtonText = "Smazat",
                CloseButtonText = "Zrušit",
                XamlRoot = this.Content.XamlRoot
            };

            var result = await deleteDialog.ShowAsync();
            if (result != ContentDialogResult.Primary) return;

            StatusText.Text = $"Mažu {selectedFiles.Count} položek...";
            StatusIndicator.Fill = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 165, 0));

            foreach (var file in selectedFiles)
            {
                try
                {
                    await _currentService.DeleteAsync(file.Path, file.IsDirectory);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Nelze smazat {file.Name}: {ex.Message}");
                }
            }

            StatusText.Text = "Připraveno";
            StatusIndicator.Fill = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 60, 179, 113));
            await LoadDirectoryAsync(_currentPath);
        }

        // VLOŽIT (Tlačítko na prázdné ploše)
        private async void PasteMenuFlyoutItem_Click(object sender, RoutedEventArgs e)
        {
            if (_clipboardFiles.Count == 0 || _currentService == null || _clipboardService == null) return;

            StatusText.Text = $"Přenáším {_clipboardFiles.Count} položek (může to chvíli trvat)...";
            StatusIndicator.Fill = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 165, 0)); // Oranžová - pracuji

            foreach (var file in _clipboardFiles)
            {
                try
                {
                    if (_clipboardService is LocalFileSystemService && _currentService is FtpFileSystemService ftpTarget)
                    {
                        // LOKÁL -> FTP (Provádíme Upload)
                        await ftpTarget.UploadFileOrFolderAsync(file.Path, _currentPath, file.IsDirectory);
                    }
                    else if (_clipboardService is FtpFileSystemService ftpSource && _currentService is LocalFileSystemService)
                    {
                        // FTP -> LOKÁL (Provádíme Download)
                        await ftpSource.DownloadFileOrFolderAsync(file.Path, _currentPath, file.IsDirectory);
                    }
                    else
                    {
                        // LOKÁL -> LOKÁL nebo FTP -> FTP (Klasická kopie)
                        await _currentService.CopyAsync(file, _currentPath);
                    }
                }
                catch (Exception ex)
                {
                    StatusText.Text = $"Chyba přenosu u {file.Name}: {ex.Message}";
                    StatusIndicator.Fill = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 0, 0)); // Červená
                    return; // Zastavíme zbytek fronty, pokud to spadlo
                }
            }

            StatusText.Text = "Úspěšně přeneseno.";
            StatusIndicator.Fill = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 60, 179, 113));

            // Obnovíme cílovou složku, aby se ukázaly nové soubory
            await LoadDirectoryAsync(_currentPath);
        }
        // NOVÁ SLOŽKA (Tlačítko na prázdné ploše)
        private async void NewFolderMenuFlyoutItem_Click(object sender, RoutedEventArgs e)
        {
            if (_currentService == null) return;

            // Rychlý dialog pro zadání jména nové složky
            TextBox inputTextBox = new TextBox { PlaceholderText = "Nová složka" };
            ContentDialog newFolderDialog = new ContentDialog
            {
                Title = "Vytvořit novou složku",
                Content = inputTextBox,
                PrimaryButtonText = "Vytvořit",
                CloseButtonText = "Zrušit",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.Content.XamlRoot
            };

            var result = await newFolderDialog.ShowAsync();

            if (result == ContentDialogResult.Primary && !string.IsNullOrWhiteSpace(inputTextBox.Text))
            {
                try
                {
                    string newPath = "";

                    // Rozlišení, jak se skládá cesta (Windows používá '\', FTP používá '/')
                    if (_currentService is LocalFileSystemService)
                    {
                        newPath = Path.Combine(_currentPath, inputTextBox.Text);
                    }
                    else
                    {
                        newPath = _currentPath.EndsWith("/") ? _currentPath + inputTextBox.Text : _currentPath + "/" + inputTextBox.Text;
                    }

                    // Vytvoření složky
                    await _currentService.CreateDirectoryAsync(newPath);

                    StatusText.Text = $"Složka '{inputTextBox.Text}' vytvořena.";
                    await LoadDirectoryAsync(_currentPath); // Obnovit UI
                }
                catch (Exception ex)
                {
                    StatusText.Text = $"Chyba: {ex.Message}";
                    StatusIndicator.Fill = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 0, 0));
                }
            }
        }
    }
}