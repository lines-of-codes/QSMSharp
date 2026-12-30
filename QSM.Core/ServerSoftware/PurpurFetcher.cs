using JetBrains.Annotations;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace QSM.Core.ServerSoftware;

public partial class PurpurFetcher(IHttpClientFactory factory) : InfoFetcher
{
	[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
	[JsonSerializable(typeof(BuildInfoRequest))]
	[JsonSerializable(typeof(ProjectInfoRequest))]
	private sealed partial class PurpurContext : JsonSerializerContext { }

	public override string HttpClientName => "PurpurFetcher";
	public override string HttpBaseAddress => "https://api.purpurmc.org/v2/purpur/";

	public override async Task<string[]> FetchAvailableBuildsAsync(string minecraftVersion)
	{
		if (BuildInfoCache.TryGetValue(minecraftVersion, out string[]? buildInfo))
		{
			return buildInfo;
		}

		using HttpClient client = factory.CreateClient(HttpClientName);
		BuildInfoRequest? response = await client.GetFromJsonAsync(minecraftVersion, PurpurContext.Default.BuildInfoRequest);

		if (response is null)
		{
			throw new NetworkResourceUnavailableException();
		}

		string[] builds = response.Builds!.All!;

		Array.Sort(builds, (a, b) =>
		{
			// Ignore the result, as the output integer will be 0 if it failed anyway.
			_ = int.TryParse(a, out int aInt);
			_ = int.TryParse(b, out int bInt);

			return bInt - aInt;
		});

		BuildInfoCache[minecraftVersion] = builds;

		return builds;
	}

	public override async Task<string[]> FetchAvailableMinecraftVersionsAsync()
	{
		if (MinecraftVersionsCache.Length != 0)
		{
			return MinecraftVersionsCache;
		}

		using HttpClient client = factory.CreateClient(HttpClientName);
		ProjectInfoRequest? response = await client.GetFromJsonAsync("", PurpurContext.Default.ProjectInfoRequest);

		if (response is null)
		{
			throw new NetworkResourceUnavailableException();
		}

		MinecraftVersionsCache = response.Versions!;
		Array.Reverse(MinecraftVersionsCache);

		return MinecraftVersionsCache;
	}

	public override Task<string> GetDownloadUrlAsync(string minecraftVersion, string build)
	{
		return Task.FromResult($"https://api.purpurmc.org/v2/purpur/{minecraftVersion}/{build}/download");
	}

	[UsedImplicitly]
	internal sealed record BuildsInfo(
		string? Latest = null,
		string[]? All = null);

	internal sealed record BuildInfoRequest(
		string? Project = null,
		string? Version = null,
		BuildsInfo? Builds = null);

	internal sealed record ProjectInfoRequest(
		string? Project = null,
		string[]? Versions = null);
}