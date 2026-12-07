using System;
using System.Collections.Generic;
using System.IO;
using TLN.Application.Editions;
using TLN.Gameplay.Items;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace TLN.Editor.Release
{
	/// <summary>
	/// Pre-build checks. Runs on demand (menu or build), never on import, so editing
	/// assets stays fast. Every message names the asset or file that needs attention.
	/// </summary>
	internal static class ReleaseValidator
	{
		private const uint SteamTestAppId = 480;

		public static ValidationReport Validate(BuildKind kind, bool requireSteamIds)
		{
			ValidationReport report = new();

			if (!TryFindCatalog(report, out GameContentCatalog catalog, out string catalogPath))
			{
				return report;
			}

			GameEdition editionId = BuildKindInfo.GetEdition(kind);

			if (!catalog.TryGetEdition(editionId, out GameEditionConfig edition))
			{
				report.Error($"The content catalog has no config for edition {editionId}.", catalogPath);
				return report;
			}

			CheckEditions(report, catalog, catalogPath, requireSteamIds);
			CheckRegionsAndPacks(report, catalog, catalogPath);
			CheckProjectWiring(report, catalog);

			List<string> scenePaths = CheckScenes(report, catalog, edition, catalogPath);

			CheckIdentifiers(report);
			CheckSceneFiles(report, scenePaths);
			CheckDependencies(report, catalog, edition, scenePaths);
			CheckReleaseSettings(report, kind, requireSteamIds);

			return report;
		}

		private static bool TryFindCatalog(ValidationReport report, out GameContentCatalog catalog, out string path)
		{
			catalog = null;
			path = null;

			string[] guids = AssetDatabase.FindAssets("t:GameContentCatalog");

			if (guids.Length == 0)
			{
				report.Error("No GameContentCatalog asset found. Create one via Assets > Create > TLN > Editions.");
				return false;
			}

			if (guids.Length > 1)
			{
				report.Error(
					"More than one GameContentCatalog asset exists. Keep exactly one: " +
					string.Join(", ", Array.ConvertAll(guids, AssetDatabase.GUIDToAssetPath)),
					AssetDatabase.GUIDToAssetPath(guids[1])
				);
			}

			path = AssetDatabase.GUIDToAssetPath(guids[0]);
			catalog = AssetDatabase.LoadAssetAtPath<GameContentCatalog>(path);

			return catalog != null;
		}

		private static void CheckEditions(
			ValidationReport report,
			GameContentCatalog catalog,
			string catalogPath,
			bool requireSteamIds
		)
		{
			foreach (GameEdition edition in new[] { GameEdition.Demo, GameEdition.Full })
			{
				int count = 0;

				for (int i = 0; i < catalog.Editions.Count; i++)
				{
					if (catalog.Editions[i] != null && catalog.Editions[i].Edition == edition)
					{
						count++;
					}
				}

				if (count != 1)
				{
					report.Error($"The catalog must contain exactly one {edition} edition config, found {count}.", catalogPath);
				}
			}

			if (!catalog.TryGetEdition(GameEdition.Demo, out GameEditionConfig demo) ||
				!catalog.TryGetEdition(GameEdition.Full, out GameEditionConfig full))
			{
				return;
			}

			string demoPath = AssetDatabase.GetAssetPath(demo);
			string fullPath = AssetDatabase.GetAssetPath(full);

			if (demo.SupportsDlc)
			{
				report.Error("The Demo edition must not support DLC.", demoPath);
			}

			if (string.Equals(demo.SaveFolderName, full.SaveFolderName, StringComparison.Ordinal))
			{
				report.Error(
					"Demo and Full use the same save folder. The Demo could overwrite Full game saves.",
					demoPath
				);
			}

			if (full.CanImportDemoSaves &&
				!string.Equals(full.ImportableDemoSaveFolderName, demo.SaveFolderName, StringComparison.Ordinal))
			{
				report.Error(
					$"Full imports Demo saves from '{full.ImportableDemoSaveFolderName}', " +
					$"but the Demo writes to '{demo.SaveFolderName}'.",
					fullPath
				);
			}

			CheckSteamId(report, demo, demoPath, requireSteamIds, "Demo");
			CheckSteamId(report, full, fullPath, requireSteamIds, "Full");

			if (demo.SteamWindowsDepotId != 0 && demo.SteamWindowsDepotId == full.SteamWindowsDepotId)
			{
				report.Error("Demo and Full share one Steam depot id. Each app has its own depot.", demoPath);
			}

			if (demo.SteamAppId != 0 && demo.SteamAppId == full.SteamAppId)
			{
				report.Error("Demo and Full share one Steam App ID. The Demo needs its own app.", demoPath);
			}

			if (demo.FullGameSteamAppId == 0)
			{
				(requireSteamIds ? (Action<string, string>)report.Error : report.Warning)(
					"Demo 'Full Game Steam App Id' is not set: the Demo cannot open the store page.",
					demoPath
				);
			}
			else if (demo.FullGameSteamAppId == SteamTestAppId)
			{
				report.Error("Steam test App ID 480 must not be used as the full game id.", demoPath);
			}
			else if (full.SteamAppId != 0 && demo.FullGameSteamAppId != full.SteamAppId)
			{
				report.Error("Demo 'Full Game Steam App Id' differs from the Full edition's Steam App ID.", demoPath);
			}
		}

		private static void CheckSteamId(
			ValidationReport report,
			GameEditionConfig config,
			string path,
			bool requireSteamIds,
			string label
		)
		{
			if (config.SteamAppId == SteamTestAppId)
			{
				report.Error($"{label}: Steam test App ID 480 must not be used in a release configuration.", path);
			}
			else if (config.SteamAppId == 0)
			{
				string message = $"{label}: Steam App ID is not configured (required for a Steam release).";

				if (requireSteamIds)
				{
					report.Error(message, path);
				}
				else
				{
					report.Warning(message, path);
				}
			}

			if (config.SteamWindowsDepotId == 0)
			{
				string message = $"{label}: Steam depot id is not configured (needed to generate SteamPipe scripts).";

				if (requireSteamIds)
				{
					report.Error(message, path);
				}
				else
				{
					report.Warning(message, path);
				}
			}
			else if (config.SteamWindowsDepotId == config.SteamAppId)
			{
				report.Error($"{label}: Steam depot id equals the App ID. They are different identifiers.", path);
			}
		}

		private static void CheckRegionsAndPacks(ValidationReport report, GameContentCatalog catalog, string catalogPath)
		{
			HashSet<string> regionIds = new(StringComparer.Ordinal);

			for (int i = 0; i < catalog.Regions.Count; i++)
			{
				RegionDefinition region = catalog.Regions[i];

				if (region == null)
				{
					report.Error($"The catalog has an empty region entry at index {i}.", catalogPath);
					continue;
				}

				string regionPath = AssetDatabase.GetAssetPath(region);

				if (string.IsNullOrWhiteSpace(region.RegionId))
				{
					report.Error("Region has an empty id.", regionPath);
				}
				else if (!regionIds.Add(region.RegionId))
				{
					report.Error($"Duplicate region id '{region.RegionId}'.", regionPath);
				}

				if (!ReleaseScenes.TryFindScenePath(region.SceneName, out _))
				{
					report.Error($"Region '{region.RegionId}': scene '{region.SceneName}' was not found.", regionPath);
				}

				for (int s = 0; s < region.AdditiveSceneNames.Count; s++)
				{
					if (!ReleaseScenes.TryFindScenePath(region.AdditiveSceneNames[s], out _))
					{
						report.Error(
							$"Region '{region.RegionId}': streamed scene '{region.AdditiveSceneNames[s]}' was not found.",
							regionPath
						);
					}
				}

				if (!ContentPackIds.IsBase(region.PackId) && !catalog.TryGetPack(region.PackId, out _))
				{
					report.Error($"Region '{region.RegionId}' needs pack '{region.PackId}', which is not in the catalog.", regionPath);
				}
			}

			if (!regionIds.Contains(catalog.DefaultRegionId))
			{
				report.Error($"Default region '{catalog.DefaultRegionId}' does not exist.", catalogPath);
			}

			HashSet<string> packIds = new(StringComparer.Ordinal);

			for (int i = 0; i < catalog.Packs.Count; i++)
			{
				ContentPackDefinition pack = catalog.Packs[i];

				if (pack == null)
				{
					report.Error($"The catalog has an empty pack entry at index {i}.", catalogPath);
					continue;
				}

				string packPath = AssetDatabase.GetAssetPath(pack);

				if (string.IsNullOrWhiteSpace(pack.PackId) || ContentPackIds.IsBase(pack.PackId))
				{
					report.Error("Content pack has an empty or reserved ('base') id.", packPath);
				}
				else if (!packIds.Add(pack.PackId))
				{
					report.Error($"Duplicate content pack id '{pack.PackId}'.", packPath);
				}

				if (pack.DlcAppId == 0)
				{
					report.Warning($"Pack '{pack.PackId}' has no DLC App ID yet.", packPath);
				}
			}

			for (int e = 0; e < catalog.Editions.Count; e++)
			{
				GameEditionConfig edition = catalog.Editions[e];

				if (edition == null)
				{
					continue;
				}

				string editionPath = AssetDatabase.GetAssetPath(edition);

				for (int i = 0; i < edition.RegionIds.Count; i++)
				{
					string regionId = edition.RegionIds[i];

					if (!catalog.TryGetRegion(regionId, out RegionDefinition region))
					{
						report.Error($"{edition.Edition}: region '{regionId}' is not in the catalog.", editionPath);
					}
					else if (!ContentPackIds.IsBase(region.PackId))
					{
						report.Error(
							$"{edition.Edition}: region '{regionId}' belongs to DLC pack '{region.PackId}' " +
							"and must not be listed in an edition. DLC regions are unlocked by ownership.",
							editionPath
						);
					}
				}

				if (!edition.ContainsRegion(catalog.DefaultRegionId))
				{
					report.Error($"{edition.Edition}: the default region '{catalog.DefaultRegionId}' is not available.", editionPath);
				}
			}
		}

		/// <summary>ProjectLifetimeScope must point at the catalog, otherwise the game fails at startup.</summary>
		private static void CheckProjectWiring(ValidationReport report, GameContentCatalog catalog)
		{
			string[] guids = AssetDatabase.FindAssets("ProjectLifetimeScope t:Prefab");

			if (guids.Length == 0)
			{
				report.Error("ProjectLifetimeScope prefab was not found.");
				return;
			}

			string path = AssetDatabase.GUIDToAssetPath(guids[0]);
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
			MonoBehaviour scope = prefab != null ? prefab.GetComponent<MonoBehaviour>() : null;

			if (scope == null)
			{
				report.Error("ProjectLifetimeScope prefab has no scope component.", path);
				return;
			}

			SerializedProperty property = new SerializedObject(scope).FindProperty("_contentCatalog");

			if (property == null)
			{
				report.Error("ProjectLifetimeScope has no _contentCatalog field.", path);
			}
			else if (property.objectReferenceValue == null)
			{
				report.Error("ProjectLifetimeScope has no GameContentCatalog assigned.", path);
			}
			else if (property.objectReferenceValue != catalog)
			{
				report.Error("ProjectLifetimeScope points at a different GameContentCatalog.", path);
			}
		}

		private static List<string> CheckScenes(
			ValidationReport report,
			GameContentCatalog catalog,
			GameEditionConfig edition,
			string catalogPath
		)
		{
			List<string> names = ReleaseScenes.GetIncludedSceneNames(catalog, edition);
			List<string> paths = new();

			HashSet<string> enabledInEditor = new(StringComparer.OrdinalIgnoreCase);

			foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
			{
				if (scene.enabled)
				{
					enabledInEditor.Add(scene.path);
				}
			}

			for (int i = 0; i < names.Count; i++)
			{
				if (!ReleaseScenes.TryFindScenePath(names[i], out string path))
				{
					report.Error($"Required scene '{names[i]}' was not found.", catalogPath);
					continue;
				}

				paths.Add(path);

				if (!enabledInEditor.Contains(path))
				{
					report.Warning(
						$"Scene '{names[i]}' is not enabled in File > Build Profiles scene list. " +
						"Release builds pass their own list, but Play mode in the Editor needs it enabled.",
						path
					);
				}
			}

			return paths;
		}

		private static void CheckIdentifiers(ValidationReport report)
		{
			Dictionary<string, string> itemIds = new(StringComparer.Ordinal);

			foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition"))
			{
				string path = AssetDatabase.GUIDToAssetPath(guid);
				ItemDefinition item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);

				if (item == null)
				{
					continue;
				}

				if (string.IsNullOrWhiteSpace(item.Id))
				{
					report.Error("Item has an empty id. Saves identify items by id.", path);
				}
				else if (itemIds.TryGetValue(item.Id, out string otherPath))
				{
					report.Error($"Duplicate item id '{item.Id}' (also used by {otherPath}).", path);
				}
				else
				{
					itemIds.Add(item.Id, path);
				}
			}

			foreach (string guid in AssetDatabase.FindAssets("t:WorldPrefabCatalog"))
			{
				string path = AssetDatabase.GUIDToAssetPath(guid);
				UnityEngine.Object asset = AssetDatabase.LoadMainAssetAtPath(path);
				SerializedProperty entries = new SerializedObject(asset).FindProperty("_entries");

				if (entries == null || !entries.isArray)
				{
					continue;
				}

				HashSet<string> prefabIds = new(StringComparer.Ordinal);

				for (int i = 0; i < entries.arraySize; i++)
				{
					SerializedProperty entry = entries.GetArrayElementAtIndex(i);
					string prefabId = entry.FindPropertyRelative("_prefabId").stringValue;
					UnityEngine.Object prefab = entry.FindPropertyRelative("_prefab").objectReferenceValue;

					if (string.IsNullOrWhiteSpace(prefabId) || prefab == null)
					{
						report.Warning($"World prefab catalog entry {i} is incomplete (missing id or prefab).", path);
					}
					else if (!prefabIds.Add(prefabId))
					{
						report.Error($"Duplicate world prefab id '{prefabId}'.", path);
					}
				}
			}
		}

		/// <summary>
		/// Text scan of the included scene files: duplicate persistent entity ids and missing scripts.
		/// Does not open the scenes.
		/// </summary>
		private static void CheckSceneFiles(ValidationReport report, List<string> scenePaths)
		{
			string[] scriptGuids = AssetDatabase.FindAssets("PersistentWorldEntity t:MonoScript");
			string persistentGuid = scriptGuids.Length > 0 ? scriptGuids[0] : null;
			Dictionary<string, string> sceneEntityIds = new(StringComparer.Ordinal);

			for (int i = 0; i < scenePaths.Count; i++)
			{
				ScanSceneFile(report, scenePaths[i], persistentGuid, sceneEntityIds);
			}
		}

		private static void ScanSceneFile(
			ValidationReport report,
			string scenePath,
			string persistentGuid,
			Dictionary<string, string> sceneEntityIds
		)
		{
			string[] lines;

			try
			{
				lines = File.ReadAllLines(scenePath);
			}
			catch (Exception exception)
			{
				report.Error($"Scene file could not be read: {exception.Message}", scenePath);
				return;
			}

			bool inBehaviour = false;
			bool isPersistent = false;
			bool missingScript = false;
			string id = null;
			string prefabId = null;
			int documentLine = 0;

			for (int i = 0; i <= lines.Length; i++)
			{
				string line = i < lines.Length ? lines[i] : "--- !u!0 &0";

				if (line.StartsWith("--- !u!", StringComparison.Ordinal))
				{
					if (missingScript)
					{
						report.Error($"A component has a missing script (document at line {documentLine}).", scenePath);
					}

					if (isPersistent && string.IsNullOrEmpty(prefabId))
					{
						CheckSceneEntityId(report, scenePath, documentLine, id, sceneEntityIds);
					}

					inBehaviour = line.StartsWith("--- !u!114 ", StringComparison.Ordinal);
					isPersistent = false;
					missingScript = false;
					id = null;
					prefabId = null;
					documentLine = i + 1;
					continue;
				}

				if (!inBehaviour)
				{
					continue;
				}

				string trimmed = line.Trim();

				if (trimmed.StartsWith("m_Script:", StringComparison.Ordinal))
				{
					if (trimmed.Contains("{fileID: 0}"))
					{
						missingScript = true;
					}
					else if (persistentGuid != null && trimmed.Contains(persistentGuid))
					{
						isPersistent = true;
					}
				}
				else if (trimmed.StartsWith("_id:", StringComparison.Ordinal))
				{
					id = trimmed.Substring(4).Trim();
				}
				else if (trimmed.StartsWith("_prefabId:", StringComparison.Ordinal))
				{
					prefabId = trimmed.Substring(10).Trim();
				}
			}
		}

		private static void CheckSceneEntityId(
			ValidationReport report,
			string scenePath,
			int line,
			string id,
			Dictionary<string, string> sceneEntityIds
		)
		{
			if (string.IsNullOrWhiteSpace(id))
			{
				report.Warning($"A scene persistent entity has an empty id (line {line}). It will not be saved.", scenePath);
			}
			else if (sceneEntityIds.TryGetValue(id, out string otherScene))
			{
				report.Error(
					$"Duplicate persistent entity id '{id}' (line {line}); first used in {otherScene}.",
					scenePath
				);
			}
			else
			{
				sceneEntityIds.Add(id, scenePath);
			}
		}

		/// <summary>
		/// Follows every dependency, direct and indirect, of everything a build ships
		/// (scenes, Resources, Addressables, the root scope) and fails if optional content is reachable.
		/// </summary>
		private static void CheckDependencies(
			ValidationReport report,
			GameContentCatalog catalog,
			GameEditionConfig edition,
			List<string> scenePaths
		)
		{
			List<string> includedNames = ReleaseScenes.GetIncludedSceneNames(catalog, edition);
			List<string> forbiddenPaths = new();

			foreach (string name in ReleaseScenes.GetExcludedSceneNames(catalog, includedNames))
			{
				if (ReleaseScenes.TryFindScenePath(name, out string path))
				{
					forbiddenPaths.Add(path);
				}
			}

			List<string> roots = CollectBuildRoots(scenePaths);
			int checkedRoots = 0;

			foreach (string root in roots)
			{
				checkedRoots++;
				string[] dependencies = AssetDatabase.GetDependencies(root, true);
				List<string> violations = ReleaseContentVerifier.FindViolations(
					dependencies,
					forbiddenPaths,
					ReleaseContentVerifier.OptionalContentPrefixes
				);

				for (int i = 0; i < violations.Count; i++)
				{
					report.Error($"Reachable from build root: {violations[i]}", root);
				}
			}

			report.Info($"Dependency scan covered {checkedRoots} build roots (scenes, Resources, Addressables, root scope).");
		}

		private static List<string> CollectBuildRoots(List<string> scenePaths)
		{
			HashSet<string> roots = new(scenePaths, StringComparer.OrdinalIgnoreCase);

			foreach (string path in AssetDatabase.GetAllAssetPaths())
			{
				if (path.StartsWith("Assets/", StringComparison.Ordinal) &&
					path.Contains("/Resources/") &&
					!AssetDatabase.IsValidFolder(path))
				{
					roots.Add(path);
				}
			}

			string[] scopeGuids = AssetDatabase.FindAssets("ProjectLifetimeScope t:Prefab");

			foreach (string guid in scopeGuids)
			{
				roots.Add(AssetDatabase.GUIDToAssetPath(guid));
			}

			AddressableAssetSettings addressables = AddressableAssetSettingsDefaultObject.Settings;

			if (addressables != null)
			{
				foreach (AddressableAssetGroup group in addressables.groups)
				{
					if (group == null)
					{
						continue;
					}

					foreach (AddressableAssetEntry entry in group.entries)
					{
						string entryPath = entry.AssetPath;

						if (string.IsNullOrEmpty(entryPath))
						{
							continue;
						}

						if (AssetDatabase.IsValidFolder(entryPath))
						{
							foreach (string guid in AssetDatabase.FindAssets(string.Empty, new[] { entryPath }))
							{
								roots.Add(AssetDatabase.GUIDToAssetPath(guid));
							}
						}
						else
						{
							roots.Add(entryPath);
						}
					}
				}
			}

			return new List<string>(roots);
		}

		private static void CheckReleaseSettings(ValidationReport report, BuildKind kind, bool requireSteamIds)
		{
			if (string.IsNullOrWhiteSpace(PlayerSettings.bundleVersion))
			{
				report.Error("Player Settings: Version is empty.");
			}

			if (string.IsNullOrWhiteSpace(PlayerSettings.productName))
			{
				report.Error("Player Settings: Product Name is empty.");
			}

			if (string.Equals(PlayerSettings.companyName, "DefaultCompany", StringComparison.Ordinal))
			{
				// companyName is part of persistentDataPath: changing it after release orphans every player's saves
				// and breaks Steam Auto-Cloud paths.
				string message =
					"Player Settings: Company Name is still 'DefaultCompany'. It is part of the save path " +
					"(persistentDataPath); set the final name before the first public build.";

				if (requireSteamIds)
				{
					report.Error(message);
				}
				else
				{
					report.Warning(message);
				}
			}

			string editorOverride = EditorPrefs.GetString(GameEditionResolver.EditorOverridePrefKey, string.Empty);

			if (!string.IsNullOrEmpty(editorOverride))
			{
				report.Warning(
					$"Editor edition override '{editorOverride}' is active (TLN > Edition menu). " +
					"It affects Play mode only; player builds ignore it."
				);
			}

			foreach (string guid in AssetDatabase.FindAssets("CheatSettings t:ScriptableObject"))
			{
				string path = AssetDatabase.GUIDToAssetPath(guid);
				UnityEngine.Object asset = AssetDatabase.LoadMainAssetAtPath(path);
				SerializedProperty allowed = new SerializedObject(asset).FindProperty("_allowInPlayerBuilds");

				if (allowed != null && allowed.boolValue && kind != BuildKind.Development)
				{
					report.Info(
						"CheatSettings allows cheats in player builds. Release builds still run without them: " +
						"the runtime requires an Editor/Development build or the edition flag 'Allow Cheats In Release Builds'.",
						path
					);
				}
			}
		}
	}
}
