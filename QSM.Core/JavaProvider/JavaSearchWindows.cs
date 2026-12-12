using Microsoft.Win32;
using System.Runtime.Versioning;
using System.Security.AccessControl;

namespace QSM.Core.JavaProvider;

public static partial class JavaSearch
{
	[SupportedOSPlatform("windows")]
	private static List<string> FindJavaFromRegistryKey(string keyName, string keyJavaDir, string subkeySuffix = "")
	{
		RegistryKey[] baseRegistries = [Registry.CurrentUser, Registry.LocalMachine];

		foreach (RegistryKey baseRegistry in baseRegistries)
		{
			using RegistryKey? jreKey = baseRegistry.OpenSubKey(keyName, RegistryRights.ReadKey | RegistryRights.EnumerateSubKeys);
			if (jreKey is null) continue;

			foreach (string key in jreKey.GetSubKeyNames())
			{
				// TODO: Finish implementing this
			}
		}

		return [];
	}

	[SupportedOSPlatform("windows")]
	private static HashSet<string> FindJavaPathsWindows()
	{
		HashSet<string> javaCandidates =
		[
			.. FindJavaFromRegistryKey(@"SOFTWARE\\JavaSoft\\Java Runtime Environment", "JavaHome"),
			.. FindJavaFromRegistryKey(@"SOFTWARE\\JavaSoft\\Java Development Kit", "JavaHome"),
		];

		return [];
	}
}