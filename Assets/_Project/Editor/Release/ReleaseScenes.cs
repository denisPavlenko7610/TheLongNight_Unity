using System;
using System.Collections.Generic;
using System.IO;
using TLN.Application.Editions;
using TLN.Application.Scenes;
using UnityEditor;

namespace TLN.Editor.Release
{
	/// <summary>
	/// Derives the scene list of a build from the content catalog, so that the catalog is the
	/// single source of truth for what an edition contains.
	/// </summary>
	public static class ReleaseScenes
	{
		/// <summary>Boot, MainMenu and every scene of the base-pack regions the edition includes.</summary>
		public static List<string> GetIncludedSceneNames(GameContentCatalog catalog, GameEditionConfig edition)
		{
			List<string> names = new() { SceneNames.Boot, SceneNames.MainMenu };

			for (int i = 0; i < catalog.Regions.Count; i++)
			{
				RegionDefinition region = catalog.Regions[i];

				// DLC packs ship as separate content, never inside the base builds.
				if (region == null || !ContentPackIds.IsBase(region.PackId) || !edition.ContainsRegion(region.RegionId))
				{
					continue;
				}

				AddUnique(names, region.SceneName);

				for (int s = 0; s < region.AdditiveSceneNames.Count; s++)
				{
					AddUnique(names, region.AdditiveSceneNames[s]);
				}
			}

			return names;
		}

		/// <summary>Scenes that exist in the catalog but are not part of this edition.</summary>
		public static List<string> GetExcludedSceneNames(GameContentCatalog catalog, IReadOnlyCollection<string> included)
		{
			List<string> names = new();

			for (int i = 0; i < catalog.Regions.Count; i++)
			{
				RegionDefinition region = catalog.Regions[i];

				if (region == null)
				{
					continue;
				}

				AddIfNotIncluded(names, region.SceneName, included);

				for (int s = 0; s < region.AdditiveSceneNames.Count; s++)
				{
					AddIfNotIncluded(names, region.AdditiveSceneNames[s], included);
				}
			}

			return names;
		}

		public static bool TryFindScenePath(string sceneName, out string path)
		{
			path = null;

			if (string.IsNullOrWhiteSpace(sceneName))
			{
				return false;
			}

			string[] guids = AssetDatabase.FindAssets("t:Scene " + sceneName);

			for (int i = 0; i < guids.Length; i++)
			{
				string candidate = AssetDatabase.GUIDToAssetPath(guids[i]);

				if (candidate.StartsWith("Assets/", StringComparison.Ordinal) &&
					string.Equals(Path.GetFileNameWithoutExtension(candidate), sceneName, StringComparison.Ordinal))
				{
					path = candidate;
					return true;
				}
			}

			return false;
		}

		private static void AddUnique(List<string> names, string sceneName)
		{
			if (!string.IsNullOrWhiteSpace(sceneName) && !names.Contains(sceneName))
			{
				names.Add(sceneName);
			}
		}

		private static void AddIfNotIncluded(List<string> names, string sceneName, IReadOnlyCollection<string> included)
		{
			if (!string.IsNullOrWhiteSpace(sceneName) && !names.Contains(sceneName) && !Contains(included, sceneName))
			{
				names.Add(sceneName);
			}
		}

		private static bool Contains(IReadOnlyCollection<string> values, string value)
		{
			foreach (string candidate in values)
			{
				if (string.Equals(candidate, value, StringComparison.Ordinal))
				{
					return true;
				}
			}

			return false;
		}
	}
}
