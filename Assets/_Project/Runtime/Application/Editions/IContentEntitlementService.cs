using TLN.Core.Lifetime;

namespace TLN.Application.Editions
{
	/// <summary>
	/// Answers "does the player own this pack" and "is it installed".
	/// Compatibility is not part of this contract: it comes from the pack manifest.
	/// The default implementation works without Steam; a Steam implementation can replace it
	/// without touching gameplay code (see Docs/Builds/SteamIntegration.md).
	/// </summary>
	public interface IContentEntitlementService : IGameService
	{
		bool IsPackOwned(ContentPackDefinition pack);
		bool IsPackInstalled(ContentPackDefinition pack);
	}
}
