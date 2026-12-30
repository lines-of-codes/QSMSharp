using System.Diagnostics;
using System.Net.Http.Json;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace QSM.Core.ServerSoftware;

public partial class NeoForgeFetcher(IHttpClientFactory factory) : InfoFetcher
{
	[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
	[JsonSerializable(typeof(NeoForgeVersions))]
	private sealed partial class NeoForgeContext : JsonSerializerContext { }

	private readonly Regex _majorMinorVersionMatch = MajorMinorVersionMatch();

	private string[] _availableVersionsCache = [];

	public override string FirstRunArgs => "--install-server";

	public override string HttpClientName => "NeoForgeFetcher";

	public override string HttpBaseAddress => "";

	private static string NeoForgeReleasesUrl => "https://maven.neoforged.net/api/maven/versions/releases/net/neoforged/neoforge";

	public override async Task<string[]> FetchAvailableMinecraftVersionsAsync()
	{
		if (MinecraftVersionsCache.Length != 0)
		{
			return MinecraftVersionsCache;
		}

		HttpClient client = factory.CreateClient(HttpClientName);
		NeoForgeVersions? response =
			await client.GetFromJsonAsync(NeoForgeReleasesUrl, NeoForgeContext.Default.NeoForgeVersions);

		_availableVersionsCache = response!.Versions!;

		List<string> supportedVersions = [];

		foreach (string version in _availableVersionsCache)
		{
			string matched = _majorMinorVersionMatch.Match(version).Value;
			string minecraftVersion = matched;

			if (int.TryParse(matched.Split('.')[0], out int major) && major < 26)
			{
				minecraftVersion = "1." + matched;
			}

			if (!supportedVersions.Contains(minecraftVersion))
			{
				supportedVersions.Add(minecraftVersion);
			}
		}

		MinecraftVersionsCache = supportedVersions.ToArray();
		Array.Reverse(MinecraftVersionsCache);

		return MinecraftVersionsCache;
	}

	public override Task<string[]> FetchAvailableBuildsAsync(string minecraftVersion)
	{
		if (BuildInfoCache.TryGetValue(minecraftVersion, out string[]? buildInfo))
		{
			return Task.FromResult(buildInfo);
		}

		string majorMinorVersion = minecraftVersion;

		if (minecraftVersion.StartsWith("1."))
		{
			majorMinorVersion = minecraftVersion[2..] + ".";
		}

		IEnumerable<string> versions = _availableVersionsCache.Where(version => version.StartsWith(majorMinorVersion)).Reverse();

		BuildInfoCache[minecraftVersion] = [.. versions];

		return Task.FromResult(BuildInfoCache[minecraftVersion]);
	}

	[GeneratedRegex(@"[\d]+\.[\d]+")]
	private static partial Regex MajorMinorVersionMatch();

	public override Task<string> GetDownloadUrlAsync(string minecraftVersion, string build)
	{
		return Task.FromResult(
			$"https://maven.neoforged.net/releases/net/neoforged/neoforge/{build}/neoforge-{build}-installer.jar");
	}

	public async Task InitializeOnFirstRun(ServerMetadata metadata, ServerSettings.ServerSettings settings,
		DataReceivedEventHandler outputReceived)
	{
		string serverJar = Path.Combine(metadata.ServerPath, "server.jar");
		string installerJar = Path.Combine(metadata.ServerPath, "installer.jar");

		// If installer jar doesn't exist, assume server.jar is the installer jar.
		if (!File.Exists(installerJar))
		{
			File.Move(serverJar, installerJar);
		}

		ProcessStartInfo startInfo = new()
		{
			CreateNoWindow = true,
			UseShellExecute = false,
			RedirectStandardError = true,
			RedirectStandardOutput = true,
			FileName = Path.Combine(settings.Java.JavaHome, "bin", RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "javaw.exe" : "java"),
			WindowStyle = ProcessWindowStyle.Hidden,
			Arguments =
				$"{settings.Java.JvmArgs} -jar \"{Path.Combine(metadata.ServerPath, "installer.jar")}\" {FirstRunArgs}",
			WorkingDirectory = metadata.ServerPath
		};

		Process process = new() { StartInfo = startInfo };

		process.OutputDataReceived += outputReceived;
		process.ErrorDataReceived += outputReceived;

		process.Start();
		process.BeginOutputReadLine();
		process.BeginErrorReadLine();

		await process.WaitForExitAsync();
	}

	internal record NeoForgeVersions(bool? IsSnapshot = null, string[]? Versions = null);
}