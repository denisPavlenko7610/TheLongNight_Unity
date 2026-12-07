using System;
using System.Collections.Generic;
using UnityEngine;

namespace TLN.Application.Editions
{
	/// <summary>
	/// The single content manifest of the project: editions, regions and content packs.
	/// Wired once into ProjectLifetimeScope. Everything else asks IContentAccessService.
	/// </summary>
	[CreateAssetMenu(fileName = "GameContentCatalog", menuName = "TLN/Editions/Game Content Catalog")]
	public sealed class GameContentCatalog : ScriptableObject
	{
		[SerializeField] private GameEditionConfig[] _editions = Array.Empty<GameEditionConfig>();
		[SerializeField] private RegionDefinition[] _regions = Array.Empty<RegionDefinition>();
		[SerializeField] private ContentPackDefinition[] _packs = Array.Empty<ContentPackDefinition>();
		[SerializeField] private string _defaultRegionId = RegionIds.DefaultWorld;

		public IReadOnlyList<GameEditionConfig> Editions => _editions ?? Array.Empty<GameEditionConfig>();
		public IReadOnlyList<RegionDefinition> Regions => _regions ?? Array.Empty<RegionDefinition>();
		public IReadOnlyList<ContentPackDefinition> Packs => _packs ?? Array.Empty<ContentPackDefinition>();

		public string DefaultRegionId =>
			string.IsNullOrWhiteSpace(_defaultRegionId) ? RegionIds.DefaultWorld : _defaultRegionId;

		public bool TryGetEdition(GameEdition edition, out GameEditionConfig config)
		{
			IReadOnlyList<GameEditionConfig> editions = Editions;

			for (int i = 0; i < editions.Count; i++)
			{
				GameEditionConfig candidate = editions[i];

				if (candidate != null && candidate.Edition == edition)
				{
					config = candidate;
					return true;
				}
			}

			config = null;
			return false;
		}

		public bool TryGetRegion(string regionId, out RegionDefinition region)
		{
			IReadOnlyList<RegionDefinition> regions = Regions;

			if (!string.IsNullOrWhiteSpace(regionId))
			{
				for (int i = 0; i < regions.Count; i++)
				{
					RegionDefinition candidate = regions[i];

					if (candidate != null && string.Equals(candidate.RegionId, regionId, StringComparison.Ordinal))
					{
						region = candidate;
						return true;
					}
				}
			}

			region = null;
			return false;
		}

		public bool TryGetPack(string packId, out ContentPackDefinition pack)
		{
			IReadOnlyList<ContentPackDefinition> packs = Packs;

			if (!string.IsNullOrWhiteSpace(packId))
			{
				for (int i = 0; i < packs.Count; i++)
				{
					ContentPackDefinition candidate = packs[i];

					if (candidate != null && string.Equals(candidate.PackId, packId, StringComparison.Ordinal))
					{
						pack = candidate;
						return true;
					}
				}
			}

			pack = null;
			return false;
		}
	}
}
