using System;

namespace TLN.Application.Editions
{
	/// <summary>
	/// Central answer to "can this content be used in this build, for this player".
	/// Pure logic over data: no scene or file system access. Whether a scene physically
	/// exists in the build is checked separately by the scene loader.
	/// </summary>
	public sealed class ContentAccessService : IContentAccessService
	{
		private readonly GameContentCatalog _catalog;
		private readonly IGameEditionService _edition;
		private readonly IContentEntitlementService _entitlements;

		public ContentAccessService(
			GameContentCatalog catalog,
			IGameEditionService edition,
			IContentEntitlementService entitlements
		)
		{
			_catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
			_edition = edition ?? throw new ArgumentNullException(nameof(edition));
			_entitlements = entitlements ?? throw new ArgumentNullException(nameof(entitlements));
		}

		public string DefaultRegionId => _catalog.DefaultRegionId;

		public bool TryGetRegion(string regionId, out RegionDefinition region)
		{
			return _catalog.TryGetRegion(regionId, out region);
		}

		public ContentAvailability GetAvailability(ContentKind kind, string contentId)
		{
			if (string.IsNullOrWhiteSpace(contentId))
			{
				return ContentAvailability.Unknown;
			}

			switch (kind)
			{
				case ContentKind.Region:
					return GetRegionAvailability(contentId);

				case ContentKind.Scenario:
					return _edition.Config.ContainsScenario(contentId)
						? ContentAvailability.Available
						: ContentAvailability.NotInEdition;

				case ContentKind.GameMode:
					return _edition.Config.ContainsGameMode(contentId)
						? ContentAvailability.Available
						: ContentAvailability.NotInEdition;

				default:
					return ContentAvailability.Unknown;
			}
		}

		public ContentAvailability GetRegionAvailability(string regionId)
		{
			if (!_catalog.TryGetRegion(regionId, out RegionDefinition region))
			{
				return ContentAvailability.Unknown;
			}

			GameEditionConfig edition = _edition.Config;

			if (ContentPackIds.IsBase(region.PackId))
			{
				return edition.ContainsRegion(region.RegionId)
					? ContentAvailability.Available
					: ContentAvailability.NotInEdition;
			}

			if (!edition.SupportsDlc)
			{
				return ContentAvailability.NotInEdition;
			}

			if (!_catalog.TryGetPack(region.PackId, out ContentPackDefinition pack))
			{
				return ContentAvailability.Unknown;
			}

			if (!_entitlements.IsPackOwned(pack))
			{
				return ContentAvailability.NotOwned;
			}

			if (pack.RequiredContentApi > GameContentApi.Version)
			{
				return ContentAvailability.Incompatible;
			}

			if (!_entitlements.IsPackInstalled(pack))
			{
				return ContentAvailability.NotInstalled;
			}

			return ContentAvailability.Available;
		}
	}
}
