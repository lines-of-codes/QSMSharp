using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.Windows.ApplicationModel.Resources;
using Serilog;
using System;
using System.IO;
using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace QSM.Windows.Pages;

/// <summary>
/// An empty page that can be used on its own or navigated to within a Frame.
/// </summary>
public sealed partial class ModListPage : Page
{
	int _metadataIndex;
	string _modsFolderPath = string.Empty;
	System.Collections.Generic.List<string> _allMods = [];
	readonly ExtendedObservableCollection<string> _mods = [];

	public ModListPage()
	{
		this.InitializeComponent();
	}

	protected override void OnNavigatedTo(NavigationEventArgs e)
	{
		_metadataIndex = (int)e.Parameter;
		var metadata = ApplicationData.Configuration.Servers[_metadataIndex];

		if (ServerProcessManager.Instance.Processes.TryGetValue(metadata.Guid, out var process) && !process.HasExited)
		{
			RemoveButton.IsEnabled = false;
			TurnOffModWarning.Visibility = Microsoft.UI.Xaml.Visibility.Visible;
		}

		if (metadata.IsModSupported)
			_modsFolderPath = Path.Combine(metadata.ServerPath, "mods");
		if (metadata.IsPluginSupported)
			_modsFolderPath = Path.Combine(metadata.ServerPath, "plugins");

		if (string.IsNullOrEmpty(_modsFolderPath))
			return;

		Directory.CreateDirectory(_modsFolderPath);

		var fsEntries = Directory.EnumerateFiles(_modsFolderPath);

		foreach (var fsEntry in fsEntries)
		{
			_allMods.Add(Path.GetFileName(fsEntry));
		}

		_mods.AddRange(_allMods);

		Directory.CreateDirectory(_modsFolderPath);

		base.OnNavigatedTo(e);
	}

	private void RemoveButton_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
	{
		var selected = (string)ModList.SelectedItem;

		File.Delete(Path.Combine(_modsFolderPath, selected));

		_mods.Remove(selected);
		_allMods.Remove(selected);
	}

	private async void AddButton_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
	{
		var openPicker = new FileOpenPicker();
		var window = App.MainWindow;
		var hWnd = WindowNative.GetWindowHandle(window);
		InitializeWithWindow.Initialize(openPicker, hWnd);

		openPicker.SuggestedStartLocation = PickerLocationId.Downloads;
		openPicker.FileTypeFilter.Add(".jar");

		var files = await openPicker.PickMultipleFilesAsync();

		var targetFolder = await StorageFolder.GetFolderFromPathAsync(_modsFolderPath);

		Log.Information("Copying selected mods to target folder...");
		foreach (var file in files)
		{
			Log.Debug("Copying \"{FileName}\"...", file.Name);
			await file.CopyAsync(targetFolder);
			_mods.Add(file.Name);
			_allMods.Add(file.Name);
		}
	}

	private void SearchFileBox_TextChanged(object sender, TextChangedEventArgs e)
	{
		_mods.Clear();

		if (string.IsNullOrWhiteSpace(SearchFileBox.Text))
		{
			_mods.AddRange(_allMods);
			return;
		}

		_mods.AddRange(_allMods.FindAll(v => v.Contains(SearchFileBox.Text, StringComparison.OrdinalIgnoreCase)));
	}
}
