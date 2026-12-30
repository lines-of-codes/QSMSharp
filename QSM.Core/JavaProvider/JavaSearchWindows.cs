using Microsoft.Win32;
using System.Runtime.Versioning;
using System.Security.AccessControl;

namespace QSM.Core.JavaProvider;

public static partial class JavaSearch
{
	[SupportedOSPlatform("windows")]
	private static IEnumerable<string> FindJavaFromRegistryKey(string keyName, string keyJavaDir, string subkeySuffix = "")
	{
		RegistryKey[] baseRegistries = [Registry.CurrentUser, Registry.LocalMachine];
		HashSet<string> candidates = [];

		foreach (RegistryKey baseRegistry in baseRegistries)
		{
			using RegistryKey? jreKey = baseRegistry.OpenSubKey(keyName, RegistryRights.ReadKey | RegistryRights.EnumerateSubKeys);
			if (jreKey is null) continue;

			foreach (string key in jreKey.GetSubKeyNames())
			{
				if (jreKey.OpenSubKey(key + subkeySuffix)?.GetValue(keyJavaDir) is not string candidate) continue;

				candidates.Add(candidate);
			}
		}

		return candidates;
	}

	[SupportedOSPlatform("windows")]
	private static HashSet<string> FindJavaPathsWindows()
	{
		HashSet<string> javaCandidates =
		[
			// Oracle
			.. FindJavaFromRegistryKey(@"SOFTWARE\JavaSoft\Java Runtime Environment", "JavaHome"),
			.. FindJavaFromRegistryKey(@"SOFTWARE\JavaSoft\Java Development Kit", "JavaHome"),

			// Oracle for Java 9 and newer
			.. FindJavaFromRegistryKey(@"SOFTWARE\JavaSoft\JRE", "JavaHome"),
			.. FindJavaFromRegistryKey(@"SOFTWARE\JavaSoft\JDK", "JavaHome"),

			// AdoptOpenJDK
			.. FindJavaFromRegistryKey(@"SOFTWARE\AdoptOpenJDK\JRE", "Path", @"\hotspot\MSI"),
			.. FindJavaFromRegistryKey(@"SOFTWARE\AdoptOpenJDK\JDK", "Path", @"\hotspot\MSI"),

			// Eclipse Foundation
			.. FindJavaFromRegistryKey(@"SOFTWARE\Eclipse Foundation\JDK", "Path", @"\hotspot\MSI"),

			// Eclipse Adoptium
			.. FindJavaFromRegistryKey(@"SOFTWARE\Eclipse Adoptium\JRE", "Path", @"\hotspot\MSI"),
			.. FindJavaFromRegistryKey(@"SOFTWARE\Eclipse Adoptium\JDK", "Path", @"\hotspot\MSI"),

			// IBM Semeru
			.. FindJavaFromRegistryKey(@"SOFTWARE\Semeru\JRE", "Path", @"\openj9\MSI"),
			.. FindJavaFromRegistryKey(@"SOFTWARE\Semeru\JDK", "Path", @"\openj9\MSI"),

			// Microsoft
			.. FindJavaFromRegistryKey(@"SOFTWARE\Microsoft\JDK", "Path", @"\hotspot\MSI"),

			// Azul Zulu
			.. FindJavaFromRegistryKey(@"SOFTWARE\Azul Systems\Zulu", "InstallationPath"),

			// BellSoft Liberica
			.. FindJavaFromRegistryKey(@"SOFTWARE\BellSoft\Liberica", "InstallationPath"),
		];

		return javaCandidates;
	}
}