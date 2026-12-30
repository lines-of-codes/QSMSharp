using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.Windows.ApplicationModel.Resources;
using QSM.Core.JavaProvider;
using QSM.Windows.Utilities;
using Serilog;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Foundation.Collections;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace QSM.Windows.Pages.Dialogs;
/// <summary>
/// An empty page that can be used on its own or navigated to within a Frame.
/// </summary>
public sealed partial class JavaAutoListPage : Page
{
	ExtendedObservableCollection<JavaInstallation> JavaInstallations = [];
	public JavaInstallation SelectedInstallation => (JavaInstallation)JavaInstallationList.SelectedItem;

	public JavaAutoListPage()
	{
		InitializeComponent();

		var paths = JavaSearch.FindJavaPaths();
		paths.ExceptWith(ApplicationData.Configuration.JavaInstallations.ToHashSet());
		CheckJava(paths);
	}

	private void CheckJava(IEnumerable<string> paths)
	{
		foreach (var path in paths)
		{
			if (JavaCheck.CheckJavaInstallation(path, out var install))
			{
				JavaInstallations.Add(install);
			}
		}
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
			SecondaryButtonText = commonLoader.GetString("/Cancel"),
			IsSecondaryButtonEnabled = true,
			DefaultButton = ContentDialogButton.Primary,
			Content = this
		};

		return dialog;
	}
}
