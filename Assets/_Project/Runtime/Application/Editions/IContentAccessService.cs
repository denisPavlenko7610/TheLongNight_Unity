using TLN.Core.Lifetime;

namespace TLN.Application.Editions
{
	public interface IContentAccessService : IGameService
	{
		string DefaultRegionId { get; }

		bool TryGetRegion(string regionId, out RegionDefinition region);

		ContentAvailability GetRegionAvailability(string regionId);

		ContentAvailability GetAvailability(ContentKind kind, string contentId);
	}
}
