using TLN.Application.Editions;

namespace TLN.Infrastructure.Editions
{
	/// <summary>
	/// Entitlements without Steam: the base game is always owned; DLC packs count as owned only
	/// through the Editor/Development override list of the edition config. A Steam based
	/// implementation (SteamApps.BIsDlcInstalled) replaces this class when the SDK is added.
	/// </summary>
	public sealed class LocalContentEntitlementService : IContentEntitlementService
	{
		private readonly GameContentCatalog _catalog;
		private readonly IGameEditionService _edition;

		public LocalContentEntitlementService(GameContentCatalog catalog, IGameEditionService edition)
		{
			_catalog = catalog;
			_edition = edition;
		}

		private static bool AreDevelopmentOverridesAllowed =>
			UnityEngine.Application.isEditor || UnityEngine.Debug.isDebugBuild;

		public bool IsPackOwned(ContentPackDefinition pack)
		{
			if (pack == null)
			{
				return false;
			}

			if (ContentPackIds.IsBase(pack.PackId))
			{
				return true;
			}

			return AreDevelopmentOverridesAllowed && _edition.Config.IsDevelopmentOwned(pack.PackId);
		}

		public bool IsPackInstalled(ContentPackDefinition pack)
		{
			if (!IsPackOwned(pack))
			{
				return false;
			}

			if (ContentPackIds.IsBase(pack.PackId))
			{
				return true;
			}

			// Without Steam, "installed" means the scenes of every region of the pack are in this build.
			for (int i = 0; i < _catalog.Regions.Count; i++)
			{
				RegionDefinition region = _catalog.Regions[i];

				if (region == null || !string.Equals(region.PackId, pack.PackId, System.StringComparison.Ordinal))
				{
					continue;
				}

				if (!UnityEngine.Application.CanStreamedLevelBeLoaded(region.SceneName))
				{
					return false;
				}
			}

			return true;
		}
	}
}
