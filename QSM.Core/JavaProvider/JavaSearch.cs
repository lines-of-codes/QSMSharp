using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace QSM.Core.JavaProvider;

// https://github.com/PrismLauncher/PrismLauncher/blob/develop/launcher/java/JavaUtils.cpp
// Thank you to Prism Launcher and MultiMC for inspiration on how to implement this 

public static partial class JavaSearch
{
	public static HashSet<string> FindJavaPaths()
	{
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
			return FindJavaPathsWindows();
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux) || RuntimeInformation.IsOSPlatform(OSPlatform.FreeBSD))
			return FindJavaPathsLinux();
		return [];
	}

	[SupportedOSPlatform("freebsd")]
	[SupportedOSPlatform("linux")]
	private static HashSet<string> FindJavaPathsLinux()
	{
		HashSet<string> javas = ["java"];
		string? snap = Environment.GetEnvironmentVariable("SNAP");

		if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
		{
			ScanJavaDir("/usr/java");
			ScanJavaDir("/usr/lib/jvm");
			ScanJavaDir("/usr/lib64/jvm");
			ScanJavaDir("/usr/lib32/jvm");

			static bool GentooFilter(string dir)
			{
				string name = Path.GetFileName(dir);
				return name.StartsWith("openjdk-") || name.StartsWith("openj9-");
			}

			static bool AoscFilter(string dir)
			{
				string name = Path.GetFileName(dir);
				return name == "java" || name.StartsWith("java-");
			}
			
			ScanJavaDir("/usr/lib64", GentooFilter);
			ScanJavaDir("/usr/lib", GentooFilter);
			ScanJavaDir("/opt", GentooFilter);
			ScanJavaDir("/usr/lib", AoscFilter);
			
			ScanJavaDir("/opt/jdk");
			ScanJavaDir("/opt/jdks");
			ScanJavaDir("/opt/ibm");
		} else if (RuntimeInformation.IsOSPlatform(OSPlatform.FreeBSD))
		{
			ScanJavaDir("/usr/local");
		}

		return javas;

		void ScanJavaDir(string dirPath, Func<string, bool>? filter = null)
		{
			if (!string.IsNullOrEmpty(snap)) dirPath = snap + dirPath;
			if (!Directory.Exists(dirPath)) return;

			javas.UnionWith(Directory.EnumerateDirectories(dirPath)
				.Where(entry => filter is null || filter(entry))
				.SelectMany(entry => new[] { Path.Join(entry, "jre/bin/java"), Path.Join(entry, "bin/java") } )
				.Where(File.Exists));
		}
	}
}