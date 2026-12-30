using Microsoft.Win32;
using System.Runtime.Versioning;
using System.Security.AccessControl;

namespace QSM.Core.JavaProvider;

public static partial class JavaSearch
{
	[SupportedOSPlatform("windows")]
	private static HashSet<string> FindJavaFromRegistryKey(string keyName, string keyJavaDir, string subkeySuffix = "")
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
		const string JavaHome = "JavaHome";
		const string HotspotMSI = @"\hotspot\MSI";

		return
		[
			// Oracle
			.. FindJavaFromRegistryKey(@"SOFTWARE\JavaSoft\Java Runtime Environment", JavaHome),
			.. FindJavaFromRegistryKey(@"SOFTWARE\JavaSoft\Java Development Kit", JavaHome),

			// Oracle for Java 9 and newer
			.. FindJavaFromRegistryKey(@"SOFTWARE\JavaSoft\JRE", JavaHome),
			.. FindJavaFromRegistryKey(@"SOFTWARE\JavaSoft\JDK", JavaHome),

			// AdoptOpenJDK
			.. FindJavaFromRegistryKey(@"SOFTWARE\AdoptOpenJDK\JRE", "Path", HotspotMSI),
			.. FindJavaFromRegistryKey(@"SOFTWARE\AdoptOpenJDK\JDK", "Path", HotspotMSI),

			// Eclipse Foundation
			.. FindJavaFromRegistryKey(@"SOFTWARE\Eclipse Foundation\JDK", "Path", HotspotMSI),

			// Eclipse Adoptium
			.. FindJavaFromRegistryKey(@"SOFTWARE\Eclipse Adoptium\JRE", "Path", HotspotMSI),
			.. FindJavaFromRegistryKey(@"SOFTWARE\Eclipse Adoptium\JDK", "Path", HotspotMSI),

			// IBM Semeru
			.. FindJavaFromRegistryKey(@"SOFTWARE\Semeru\JRE", "Path", @"\openj9\MSI"),
			.. FindJavaFromRegistryKey(@"SOFTWARE\Semeru\JDK", "Path", @"\openj9\MSI"),

			// Microsoft
			.. FindJavaFromRegistryKey(@"SOFTWARE\Microsoft\JDK", "Path", HotspotMSI),

			// Azul Zulu
			.. FindJavaFromRegistryKey(@"SOFTWARE\Azul Systems\Zulu", "InstallationPath"),

			// BellSoft Liberica
			.. FindJavaFromRegistryKey(@"SOFTWARE\BellSoft\Liberica", "InstallationPath"),
		];
	}
}