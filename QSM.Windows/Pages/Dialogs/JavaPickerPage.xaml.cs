using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Windows.ApplicationModel.Resources;
using QSM.Core.JavaProvider;
using QSM.Windows.Utilities;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace QSM.Windows.Pages.Dialogs;

/// <summary>
/// An empty page that can be used on its own or navigated to within a Frame.
/// </summary>
public sealed partial class JavaPickerPage : Page
{
	ExtendedObservableCollection<JavaInstallation> JavaInstallations = [];
	public JavaInstallation SelectedInstallation => (JavaInstallation)JavaInstallationList.SelectedItem;

	public JavaPickerPage()
	{
		this.InitializeComponent();
		foreach (string path in ApplicationData.Configuration.JavaInstallations)
		{
			if (JavaCheck.CheckJavaInstallation(path, out var install))
				JavaInstallations.Add(install);
		}
		JavaInstallationList.SelectedIndex = 0;
	}

	public ContentDialog CreateDialog(Page page)
	{
		var commonLoader = new ResourceLoader("QSM.Windows.pri", "Common");
		var javaLoader = new ResourceLoader("QSM.Windows.pri", "JavaManager");

		ContentDialog dialog = new()
		{
			XamlRoot = page.XamlRoot,
			Style = Application.Current.Resources["DefaultContentDialogStyle"] as Style,
			Title = javaLoader.GetString("/PickInstall"),
			PrimaryButtonText = commonLoader.GetString("/SelectLabel"),
			IsSecondaryButtonEnabled = false,
			DefaultButton = ContentDialogButton.Primary,
			Content = this
		};

		return dialog;
	}
}
