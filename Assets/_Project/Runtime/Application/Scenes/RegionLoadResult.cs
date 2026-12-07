using TLN.Application.Editions;

namespace TLN.Application.Scenes
{
	public enum RegionLoadStatus
	{
		Loaded = 0,
		Denied = 1,
		UnknownRegion = 2,
		SceneMissing = 3,
		Busy = 4,
		Failed = 5,
		SaveNotLoadable = 6
	}

	public readonly struct RegionLoadResult
	{
		public RegionLoadStatus Status { get; }
		public ContentAvailability Availability { get; }
		public string RegionId { get; }

		public bool IsSuccess => Status == RegionLoadStatus.Loaded;

		public RegionLoadResult(RegionLoadStatus status, ContentAvailability availability, string regionId)
		{
			Status = status;
			Availability = availability;
			RegionId = regionId ?? string.Empty;
		}

		public override string ToString()
		{
			return $"{Status} (region '{RegionId}', {Availability})";
		}
	}
}
