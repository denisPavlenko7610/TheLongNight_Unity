using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using TLN.Application.Editions;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TLN.Editor.Release
{
	/// <summary>
	/// Reproducible Windows builds for Demo, Full and Development.
	/// Menu: TLN/Build/*. Batchmode:
	///   Unity.exe -batchmode -quit -projectPath . -executeMethod TLN.Editor.Release.ReleaseBuildPipeline.BuildWindowsDemo
	/// (also BuildWindowsFull, BuildWindowsDevelopment; add -tlnSteamRelease to require Steam App IDs).
	/// Each build validates first, writes to its own folder and writes Builds/Reports/&lt;kind&gt;-latest.json.
	/// </summary>
	public static class ReleaseBuildPipeline
	{
		private const string SteamReleaseArgument = "-tlnSteamRelease";

		[MenuItem("TLN/Build/Windows Demo")]
		public static void BuildWindowsDemoMenu() => RunBuild(BuildKind.Demo, false);

		[MenuItem("TLN/Build/Windows Full")]
		public static void BuildWindowsFullMenu() => RunBuild(BuildKind.Full, false);

		[MenuItem("TLN/Build/Windows Development")]
		public static void BuildWindowsDevelopmentMenu() => RunBuild(BuildKind.Development, false);

		[MenuItem("TLN/Build/Validate Demo")]
		public static void ValidateDemoMenu() => RunValidation(BuildKind.Demo);

		[MenuItem("TLN/Build/Validate Full")]
		public static void ValidateFullMenu() => RunValidation(BuildKind.Full);

		// ---- batchmode entry points ----

		public static void BuildWindowsDemo() => RunBatch(BuildKind.Demo);

		public static void BuildWindowsFull() => RunBatch(BuildKind.Full);

		public static void BuildWindowsDevelopment() => RunBatch(BuildKind.Development);

		private static void RunBatch(BuildKind kind)
		{
			bool requireSteam = Array.IndexOf(Environment.GetCommandLineArgs(), SteamReleaseArgument) >= 0;
			bool success = Build(kind, requireSteam);

			if (UnityEngine.Application.isBatchMode)
			{
				EditorApplication.Exit(success ? 0 : 1);
			}
		}

		private static void RunBuild(BuildKind kind, bool requireSteam)
		{
			Build(kind, requireSteam);
		}

		private static void RunValidation(BuildKind kind)
		{
			ValidationReport report = ReleaseValidator.Validate(kind, false);

			report.LogToConsole();
			WriteTextReport($"validation-{kind}.txt", report.ToText($"Validation: {kind}"));
		}

		private static bool Build(BuildKind kind, bool requireSteamIds)
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode)
			{
				Debug.LogError("[TLN Build] Exit Play mode before building.");
				return false;
			}

			ValidationReport validation = ReleaseValidator.Validate(kind, requireSteamIds);

			validation.LogToConsole();
			WriteTextReport($"validation-{kind}.txt", validation.ToText($"Validation: {kind}"));

			if (validation.HasErrors)
			{
				Debug.LogError($"[TLN Build] {kind} build cancelled: validation failed. See Builds/Reports/validation-{kind}.txt.");
				return false;
			}

			GameContentCatalog catalog = FindCatalog();
			catalog.TryGetEdition(BuildKindInfo.GetEdition(kind), out GameEditionConfig edition);

			List<string> sceneNames = ReleaseScenes.GetIncludedSceneNames(catalog, edition);
			List<string> scenePaths = new();

			foreach (string sceneName in sceneNames)
			{
				ReleaseScenes.TryFindScenePath(sceneName, out string path);
				scenePaths.Add(path);
			}

			List<string> excludedScenePaths = new();

			foreach (string sceneName in ReleaseScenes.GetExcludedSceneNames(catalog, sceneNames))
			{
				if (ReleaseScenes.TryFindScenePath(sceneName, out string path))
				{
					excludedScenePaths.Add(path);
				}
			}

			string outputDirectory = BuildKindInfo.ProjectRoot + "/" + BuildKindInfo.GetOutputDirectory(kind);
			string outputPath = outputDirectory + "/" + BuildKindInfo.GetExecutableName(kind);
			Directory.CreateDirectory(outputDirectory);

			NamedBuildTarget buildTarget = NamedBuildTarget.Standalone;
			ScriptingImplementation previousBackend = PlayerSettings.GetScriptingBackend(buildTarget);
			bool backendChanged = false;
			DateTime startedAt = DateTime.UtcNow;

			try
			{
				// Development builds trade player-backend fidelity for iteration speed.
				if (kind == BuildKind.Development && previousBackend != ScriptingImplementation.Mono2x)
				{
					PlayerSettings.SetScriptingBackend(buildTarget, ScriptingImplementation.Mono2x);
					backendChanged = true;
				}

				if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
				{
					EditorUserBuildSettings.SwitchActiveBuildTarget(buildTarget, BuildTarget.StandaloneWindows64);
				}

				if (!BuildAddressableContent(out string addressablesError))
				{
					Debug.LogError($"[TLN Build] Addressables content build failed: {addressablesError}");
					return false;
				}

				BuildPlayerOptions options = new()
				{
					scenes = scenePaths.ToArray(),
					locationPathName = outputPath,
					target = BuildTarget.StandaloneWindows64,
					options = kind == BuildKind.Development
						? BuildOptions.Development | BuildOptions.AllowDebugging
						: BuildOptions.None,
					extraScriptingDefines = kind == BuildKind.Demo
						? new[] { GameEditionResolver.DemoDefineSymbol }
						: Array.Empty<string>()
				};

				BuildReport report = BuildPipeline.BuildPlayer(options);

				return FinishBuild(
					kind,
					report,
					scenePaths,
					excludedScenePaths,
					outputDirectory,
					PlayerSettings.GetScriptingBackend(buildTarget),
					options.extraScriptingDefines,
					startedAt
				);
			}
			catch (Exception exception)
			{
				Debug.LogError($"[TLN Build] {kind} build threw an exception: {exception}");
				return false;
			}
			finally
			{
				if (backendChanged)
				{
					PlayerSettings.SetScriptingBackend(buildTarget, previousBackend);
				}
			}
		}

		private static bool FinishBuild(
			BuildKind kind,
			BuildReport report,
			List<string> scenePaths,
			List<string> excludedScenePaths,
			string outputDirectory,
			ScriptingImplementation backend,
			string[] extraDefines,
			DateTime startedAt
		)
		{
			BuildSummary summary = report.summary;
			bool succeeded = summary.result == BuildResult.Succeeded;

			List<string> includedAssets = new();
			List<string> violations = new();

			if (succeeded)
			{
#pragma warning disable CS0618
				foreach (PackedAssets packed in report.packedAssets)
				{
					foreach (PackedAssetInfo info in packed.contents)
					{
						includedAssets.Add(info.sourceAssetPath);
					}
				}
#pragma warning restore CS0618

				// The build is checked as built: the scene list passed to Unity and the assets that really ended up in it.
				List<string> shipped = new(includedAssets);
				shipped.AddRange(scenePaths);

				violations = ReleaseContentVerifier.FindViolations(
					shipped,
					excludedScenePaths,
					ReleaseContentVerifier.OptionalContentPrefixes
				);

				foreach (string violation in violations)
				{
					Debug.LogError($"[TLN Build] Content separation violated: {violation}");
				}
			}

			long outputBytes = succeeded ? GetDirectorySize(outputDirectory) : 0;

			uint steamAppId = 0;
			uint steamDepotId = 0;

			if (kind != BuildKind.Development &&
				FindCatalog().TryGetEdition(BuildKindInfo.GetEdition(kind), out GameEditionConfig builtEdition))
			{
				steamAppId = builtEdition.SteamAppId;
				steamDepotId = builtEdition.SteamWindowsDepotId;
			}

			var data = new
			{
				kind = kind.ToString(),
				edition = BuildKindInfo.GetEdition(kind).ToString(),
				result = summary.result.ToString(),
				timestampUtc = startedAt.ToString("O"),
				durationSeconds = summary.totalTime.TotalSeconds,
				unityVersion = UnityEngine.Application.unityVersion,
				appVersion = PlayerSettings.bundleVersion,
				steamAppId,
				steamWindowsDepotId = steamDepotId,
				scriptingBackend = backend.ToString(),
				extraScriptingDefines = extraDefines,
				outputDirectory = BuildKindInfo.GetOutputDirectory(kind),
				reportedTotalSizeBytes = summary.totalSize,
				outputDirectorySizeBytes = outputBytes,
				errors = summary.totalErrors,
				warnings = summary.totalWarnings,
				scenes = scenePaths,
				excludedScenes = excludedScenePaths,
				packedAssetCount = includedAssets.Count,
				contentSeparationViolations = violations
			};

			WriteTextReport($"{kind}-latest.json", JsonConvert.SerializeObject(data, Formatting.Indented));

			if (!succeeded)
			{
				Debug.LogError($"[TLN Build] {kind} build {summary.result}: {summary.totalErrors} errors. See the Console.");
				return false;
			}

			Debug.Log(
				$"[TLN Build] {kind} build succeeded in {summary.totalTime.TotalSeconds:F0}s, " +
				$"{outputBytes / (1024.0 * 1024.0):F1} MB at {BuildKindInfo.GetOutputDirectory(kind)}."
			);

			return violations.Count == 0;
		}

		private static bool BuildAddressableContent(out string error)
		{
			error = null;

			if (AddressableAssetSettingsDefaultObject.Settings == null)
			{
				return true;
			}

			AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult result);

			if (!string.IsNullOrEmpty(result.Error))
			{
				error = result.Error;
				return false;
			}

			return true;
		}

		private static GameContentCatalog FindCatalog()
		{
			string[] guids = AssetDatabase.FindAssets("t:GameContentCatalog");
			return AssetDatabase.LoadAssetAtPath<GameContentCatalog>(AssetDatabase.GUIDToAssetPath(guids[0]));
		}

		private static long GetDirectorySize(string directory)
		{
			long size = 0;

			if (!Directory.Exists(directory))
			{
				return 0;
			}

			foreach (FileInfo file in new DirectoryInfo(directory).EnumerateFiles("*", SearchOption.AllDirectories))
			{
				size += file.Length;
			}

			return size;
		}

		internal static void WriteTextReport(string fileName, string content)
		{
			string directory = BuildKindInfo.ProjectRoot + "/" + BuildKindInfo.ReportsRoot;
			Directory.CreateDirectory(directory);
			File.WriteAllText(directory + "/" + fileName, content, new UTF8Encoding(false));
		}
	}
}
