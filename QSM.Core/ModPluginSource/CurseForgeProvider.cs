using JetBrains.Annotations;
using QSM.Core.ModPluginSource.CurseForge;
using QSM.Core.ServerSoftware;
using QSM.Core.Utilities;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Serialization;

namespace QSM.Core.ModPluginSource;

public partial class CurseForgeProvider(IHttpClientFactory httpClientFactory) : ModPluginProvider
{
	[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
	[JsonSerializable(typeof(GetCategoriesResponse))]
	[JsonSerializable(typeof(StringResponse))]
	[JsonSerializable(typeof(GetModFilesResponse))]
	[JsonSerializable(typeof(SearchModsResponse))]
	[JsonSerializable(typeof(GetModsResponse))]
	[JsonSerializable(typeof(GetModsByIdsListRequestBody))]
	[JsonSerializable(typeof(GetModFilesRequestBody))]
	[JsonSerializable(typeof(GetFilesResponse))]
	private sealed partial class CurseForgeContext : JsonSerializerContext { }

	public const string HttpClientName = "CurseForgeApi";
	public const string BaseAddress = "https://api.curseforge.com/v1/";

	private const ushort MinecraftId = 432;
	public async Task<CurseCategory[]> ListCategories()
	{
		using HttpClient client = httpClientFactory.CreateClient(HttpClientName);
		return (await client.GetFromJsonAsync($"categories?gameId={MinecraftId}", CurseForgeContext.Default.GetCategoriesResponse))!.Data;
	}

	public override Task<ModPluginDownloadInfo[]> CheckForUpdatesAsync(IEnumerable<string> modFiles)
	{
		throw new NotImplementedException();
	}

	public override async Task<ModPluginInfo> GetDetailedInfoAsync(ModPluginInfo modPlugin)
	{
		if (modPlugin.Id is null) throw new ArgumentNullException(nameof(modPlugin));

		using HttpClient client = httpClientFactory.CreateClient(HttpClientName);
		StringResponse desc = await client.GetFromJsonAsync(
								  $"mods/{(uint)modPlugin.Id}/description?raw=true",
								  CurseForgeContext.Default.StringResponse)
							  ?? throw new NetworkResourceUnavailableException();

		modPlugin.LongDescription = desc.Data;

		return modPlugin;
	}

	///  <summary>
	/// 	Fetch the list of files for a mod from CurseForge
	///  </summary>
	///  <param name="slug">String version of the Mod ID integer</param>
	///  <param name="serverMetadata"></param>
	///  <returns>List of files</returns>
	public override async Task<ModPluginDownloadInfo[]> GetVersionsAsync(string slug, ServerMetadata? serverMetadata = null)
	{
		string path = $"mods/{slug}/files";

		using HttpClient client = httpClientFactory.CreateClient(HttpClientName);
		GetModFilesResponse response = await client.GetFromJsonAsync(path, CurseForgeContext.Default.GetModFilesResponse)
									   ?? throw new NetworkResourceUnavailableException();

		return
		[
			.. response.Data.Select(file =>
			{
				StringBuilder name = new(file.DisplayName);

				if (file.ReleaseType == FileReleaseType.Alpha)
					name.Append(" (alpha)");
				else if (file.ReleaseType == FileReleaseType.Beta)
					name.Append(" (beta)");

				file.GameVersions.Sort();

				name.Append(" (");
				name.Append(string.Join(' ', file.GameVersions.Reverse()));
				name.Append(')');

				IEnumerable<ModPluginDownloadInfo.Dependency> dependencies =
					file.Dependencies
						.Where(dep =>
							dep.RelationType is FileRelationType.RequiredDependency
								or FileRelationType.OptionalDependency)
						.Select(dep => new ModPluginDownloadInfo.Dependency
						{
							Name = string.Empty,
							Required = dep.RelationType == FileRelationType.RequiredDependency,
							Slug = dep.ModId.ToString()
						});

				string? hash = file.Hashes.FirstOrDefault(data => data.Algo == CfHashAlgorithm.Sha1)?.Value;

				return new ModPluginDownloadInfo(file.Id.ToString())
				{
					DisplayName = name.ToString(),
					DownloadUri = file.DownloadUrl,
					FileName = file.FileName,
					Hash = hash,
					HashAlgorithm = hash == null ? HashAlgorithm.None : HashAlgorithm.Sha1,
					Dependencies = [.. dependencies],
					Size = file.FileLength
				};
			})
		];
	}

	public override Task<ModPluginDownloadInfo> ResolveDependenciesAsync(ModPluginDownloadInfo mod)
	{
		throw new NotImplementedException();
	}

	public override Task<ModPluginInfo[]> SearchAsync(string query = "", ServerMetadata? serverMetadata = null)
	{
		return SearchAsync(query);
	}

	// Class ID 6 is "mc-mods" Category
	public async Task<ModPluginInfo[]> SearchAsync(string searchFilter = "", uint? classId = 6, IEnumerable<uint>? categories = null, IEnumerable<ModLoaderType>? modLoaderTypes = null)
	{
		StringBuilder pathString = new($"mods/search?gameId={MinecraftId}&sortOrder=1");

		if (!string.IsNullOrWhiteSpace(searchFilter))
		{
			pathString.Append("&searchFilter=");
			pathString.Append(WebUtility.UrlEncode(searchFilter));
		}

		if (classId != null)
		{
			pathString.Append("&classId=")
					  .Append(classId);
		}

		if (categories != null)
		{
			pathString.Append("&categoryIds=");

			StringBuilder catList = new("[");
			catList.Append(string.Join(',', categories));
			catList.Append(']');

			pathString.Append(WebUtility.UrlEncode(catList.ToString()));
		}

		if (modLoaderTypes != null)
		{
			pathString.Append("&modLoaderTypes=");
			StringBuilder typeList = new("[");
			typeList.Append(string.Join(',', modLoaderTypes));
			typeList.Append(']');
			pathString.Append(WebUtility.UrlEncode(typeList.ToString()));
		}

		using HttpClient client = httpClientFactory.CreateClient(HttpClientName);
		SearchModsResponse response = await client.GetFromJsonAsync(pathString.ToString(), CurseForgeContext.Default.SearchModsResponse)
									  ?? throw new NetworkResourceUnavailableException();

		IEnumerable<ModPluginInfo> modPlugins = from mod in response.Data
												where mod.AllowModDistribution is not (null or false)
												select new ModPluginInfo
												{
													Id = mod.Id,
													Name = mod.Name,
													Description = mod.Summary,
													DownloadCount = mod.DownloadCount,
													License = string.Empty,
													Owner = string.Join(", ", mod.Authors.Select(author => author.Name)),
													Slug = mod.Slug,
													IconUrl = mod.Logo.Url,
													Url = mod.Links.WebsiteUrl
												};

		return modPlugins.ToArray();
	}

	private async Task<Mod[]> GetMods(IEnumerable<uint> modIds)
	{
		using HttpClient client = httpClientFactory.CreateClient(HttpClientName);
		HttpResponseMessage message = await client.PostAsJsonAsync("mods", new GetModsByIdsListRequestBody([.. modIds]), CurseForgeContext.Default.GetModsByIdsListRequestBody);

		return (await message.Content.ReadFromJsonAsync(CurseForgeContext.Default.GetModsResponse)
			?? throw new NetworkResourceUnavailableException()).Data;
	}

	public async Task<(Queue<FileDownloadRequest> Queue, CurseMissingMod[] Skipped)> GetDownloadQueueFromManifest(CursePackManifest manifest, string dest)
	{
		using HttpClient client = httpClientFactory.CreateClient(HttpClientName);

		HttpResponseMessage message = await client.PostAsJsonAsync(
			"mods/files",
			new GetModFilesRequestBody(
				[.. manifest.Files.Select(f => f.FileId)]),
			CurseForgeContext.Default.GetModFilesRequestBody);
		message.EnsureSuccessStatusCode();

		File[] response = (await message.Content.ReadFromJsonAsync(CurseForgeContext.Default.GetFilesResponse))?.Data ?? throw new NetworkResourceUnavailableException();
		string modsFolder = Path.Join(dest, "mods");

		File[] rawSkipped = response.Where(f => f.DownloadUrl == null).ToArray();
		CurseMissingMod[] skipped = new CurseMissingMod[rawSkipped.Length];

		if (rawSkipped.Length > 0)
		{
			Mod[] skippedMods = await GetMods(rawSkipped.Select(f => f.ModId));

			for (ushort i = 0; i < rawSkipped.Length; i++)
			{
				skipped[i] = new CurseMissingMod(skippedMods[i].Slug, $"{skippedMods[i].Name} - {rawSkipped[i].DisplayName}", rawSkipped[i].Id);
			}
		}

		Directory.CreateDirectory(modsFolder);

		return (new Queue<FileDownloadRequest>(response.Where(f => f.DownloadUrl != null).Select(file => new FileDownloadRequest()
		{
			Destination = Path.Join(modsFolder, file.FileName),
			DownloadLocations = [file.DownloadUrl!],
			Hash = file.Hashes.First(h => h.Algo == CfHashAlgorithm.Sha1).Value,
			HashAlgorithm = HashAlgorithm.Sha1
		})), skipped);
	}

	private sealed record GetModsByIdsListRequestBody(uint[] modIds, bool? filterPcOnly = null);

	private sealed record GetModFilesRequestBody([UsedImplicitly] List<uint> fileIds);

	private sealed record GetModsResponse(Mod[] Data);

	public enum ModLoaderType
	{
		Any,
		Forge,
		Cauldron,
		LiteLoader,
		Fabric,
		Quilt,
		NeoForge
	}

	private sealed record GetCategoriesResponse(
		CurseCategory[] Data);

	private sealed record Pagination(
		uint Index,
		uint PageSize,
		uint ResultCount,
		uint TotalCount);

	[UsedImplicitly]
	private sealed record ModAuthor(
		uint Id,
		string Name,
		string Url);

	[UsedImplicitly]
	private sealed record ModLinks(
		string WebsiteUrl,
		string? WikiUrl,
		string? IssuesUrl,
		string? SourceUrl);

	[UsedImplicitly]
	private sealed record ModAsset(
		uint Id,
		string Url);

	[UsedImplicitly]
	private sealed record Mod(
		uint Id,
		string Name,
		string Slug,
		ModLinks Links,
		string Summary,
		ulong DownloadCount,
		CurseCategory[] Categories,
		ModAuthor[] Authors,
		ModAsset Logo,
		bool? AllowModDistribution);

	public enum CfHashAlgorithm
	{
		Sha1 = 1,
		Md5
	}

	[UsedImplicitly]
	public sealed record FileHash(
		string Value,
		CfHashAlgorithm Algo);

	public enum FileReleaseType
	{
		Release = 1,
		Beta,
		Alpha
	}

	public enum FileRelationType
	{
		EmbeddedLibrary = 1,
		OptionalDependency,
		RequiredDependency,
		Tool,
		Incompatible,
		Include
	}

	[UsedImplicitly]
	private sealed record FileDependency(
		uint ModId,
		FileRelationType RelationType);

	[UsedImplicitly]
	private sealed record File(
		uint Id,
		uint ModId,
		string DisplayName,
		string FileName,
		FileReleaseType ReleaseType,
		FileHash[] Hashes,
		long FileLength,
		string? DownloadUrl,
		string[] GameVersions,
		FileDependency[] Dependencies);

	private sealed record GetFilesResponse(File[] Data);

	private sealed record GetModFilesResponse(
		File[] Data,
		Pagination Pagination);

	private sealed record SearchModsResponse(
		Mod[] Data,
		Pagination Pagination);

	private sealed record StringResponse(
		string Data);
}
