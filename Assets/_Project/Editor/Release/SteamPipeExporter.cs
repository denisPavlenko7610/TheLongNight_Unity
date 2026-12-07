using System;
using System.IO;
using System.Text;
using Newtonsoft.Json.Linq;
using TLN.Application.Editions;
using UnityEditor;
using UnityEngine;

namespace TLN.Editor.Release
{
	/// <summary>
	/// Writes SteamPipe scripts for an existing Demo or Full build into Builds/Steam/&lt;kind&gt;.
	/// Menu: TLN/Build/Steam/*. Batchmode methods: GenerateSteamScriptsDemo, GenerateSteamScriptsFull.
	/// Needs real Steam ids in the edition assets and a successful build with no content violations.
	/// It does not run steamcmd, does not store credentials and never sets a build live.
	/// </summary>
	public static class SteamPipeExporter
	{
		public const string SteamScriptsRoot = "Builds/Steam";

		[MenuItem("TLN/Build/Steam/Generate SteamPipe Scripts (Demo)")]
		public static void GenerateDemoMenu() => Generate(BuildKind.Demo);

		[MenuItem("TLN/Build/Steam/Generate SteamPipe Scripts (Full)")]
		public static void GenerateFullMenu() => Generate(BuildKind.Full);

		public static void GenerateSteamScriptsDemo() => RunBatch(BuildKind.Demo);

		public static void GenerateSteamScriptsFull() => RunBatch(BuildKind.Full);

		private static void RunBatch(BuildKind kind)
		{
			bool success = Generate(kind);

			if (UnityEngine.Application.isBatchMode)
			{
				EditorApplication.Exit(success ? 0 : 1);
			}
		}

		public static bool Generate(BuildKind kind)
		{
			if (kind == BuildKind.Development)
			{
				Debug.LogError("[TLN Steam] Development builds are never uploaded to Steam.");
				return false;
			}

			string[] guids = AssetDatabase.FindAssets("t:GameContentCatalog");

			if (guids.Length != 1)
			{
				Debug.LogError($"[TLN Steam] Expected exactly one GameContentCatalog, found {guids.Length}.");
				return false;
			}

			GameContentCatalog catalog =
				AssetDatabase.LoadAssetAtPath<GameContentCatalog>(AssetDatabase.GUIDToAssetPath(guids[0]));

			if (!catalog.TryGetEdition(BuildKindInfo.GetEdition(kind), out GameEditionConfig edition))
			{
				Debug.LogError($"[TLN Steam] The catalog has no {kind} edition.");
				return false;
			}

			string root = BuildKindInfo.ProjectRoot;
			string buildDirectory = root + "/" + BuildKindInfo.GetOutputDirectory(kind);
			string executable = buildDirectory + "/" + BuildKindInfo.GetExecutableName(kind);
			string reportPath = root + "/" + BuildKindInfo.ReportsRoot + "/" + kind + "-latest.json";

			if (!File.Exists(executable) || !File.Exists(reportPath))
			{
				Debug.LogError(
					$"[TLN Steam] No {kind} build found. Build it first (TLN > Build > Windows {kind}): " +
					$"expected {BuildKindInfo.GetOutputDirectory(kind)}/{BuildKindInfo.GetExecutableName(kind)} " +
					$"and {BuildKindInfo.ReportsRoot}/{kind}-latest.json."
				);
				return false;
			}

			JObject build;

			try
			{
				build = JObject.Parse(File.ReadAllText(reportPath));
			}
			catch (Exception exception)
			{
				Debug.LogError($"[TLN Steam] Cannot read {reportPath}: {exception.Message}");
				return false;
			}

			if (!string.Equals((string)build["result"], "Succeeded", StringComparison.Ordinal))
			{
				Debug.LogError($"[TLN Steam] The last {kind} build did not succeed ({(string)build["result"]}).");
				return false;
			}

			if (build["contentSeparationViolations"] is JArray violations && violations.Count > 0)
			{
				Debug.LogError($"[TLN Steam] The last {kind} build violates content separation; it must not be uploaded.");
				return false;
			}

			uint builtAppId = (uint?)build["steamAppId"] ?? 0;

			if (builtAppId != edition.SteamAppId)
			{
				Debug.LogWarning(
					$"[TLN Steam] Steam App ID changed since the last {kind} build ({builtAppId} -> {edition.SteamAppId}). " +
					"The player does not embed it yet, but rebuild before uploading to keep the report accurate."
				);
			}

			string version = (string)build["appVersion"] ?? PlayerSettingsVersion();

			SteamPipeRequest request = new()
			{
				AppId = edition.SteamAppId,
				DepotId = edition.SteamWindowsDepotId,
				Description = $"{edition.DisplayName} {version} ({kind}) {DateTime.UtcNow:yyyy-MM-dd HH:mm}Z",
				ContentRoot = "../../Windows/" + kind + "/",
				BuildOutput = "../Output/" + kind + "/",
				ExecutableBaseName = Path.GetFileNameWithoutExtension(BuildKindInfo.GetExecutableName(kind))
			};

			if (!SteamPipeScripts.TryGenerate(request, out SteamPipeFiles files, out string error))
			{
				Debug.LogError($"[TLN Steam] {kind}: {error} Set the ids in {AssetDatabase.GetAssetPath(edition)}.");
				return false;
			}

			if (File.Exists(buildDirectory + "/steam_appid.txt"))
			{
				Debug.LogWarning(
					$"[TLN Steam] {BuildKindInfo.GetOutputDirectory(kind)}/steam_appid.txt exists. " +
					"It is excluded from the depot, but remove it before running the build locally for testing."
				);
			}

			string outputDirectory = root + "/" + SteamScriptsRoot + "/" + kind;
			Directory.CreateDirectory(outputDirectory);
			Directory.CreateDirectory(root + "/" + SteamScriptsRoot + "/Output/" + kind);

			Write(outputDirectory, files.PreviewAppBuildName, files.PreviewAppBuild);
			Write(outputDirectory, files.UploadAppBuildName, files.UploadAppBuild);
			Write(outputDirectory, files.DepotBuildName, files.DepotBuild);
			Write(outputDirectory, files.UploadCommandName, files.UploadCommand);

			Debug.Log(
				$"[TLN Steam] {kind} scripts written to {SteamScriptsRoot}/{kind}. " +
				"Run upload.cmd for a preview first; 'upload.cmd upload' uploads without setting the build live."
			);

			return true;
		}

		private static string PlayerSettingsVersion()
		{
			return PlayerSettings.bundleVersion;
		}

		private static void Write(string directory, string fileName, string content)
		{
			File.WriteAllText(directory + "/" + fileName, content, new UTF8Encoding(false));
		}
	}
}
