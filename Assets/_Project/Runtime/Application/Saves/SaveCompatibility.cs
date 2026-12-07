using System;
using TLN.Application.Editions;

namespace TLN.Application.Saves
{
	public enum SaveCompatibilityStatus
	{
		Compatible = 0,

		/// <summary>A save written by the Full game must not be opened by the Demo.</summary>
		FullSaveInDemo = 1,

		/// <summary>The save's region is not available (not in edition, DLC missing, unknown...). The save file is not touched.</summary>
		RegionUnavailable = 2
	}

	public readonly struct SaveCompatibilityResult
	{
		public SaveCompatibilityStatus Status { get; }
		public ContentAvailability RegionAvailability { get; }
		public string RegionId { get; }

		public bool IsCompatible => Status == SaveCompatibilityStatus.Compatible;

		public SaveCompatibilityResult(
			SaveCompatibilityStatus status,
			ContentAvailability regionAvailability,
			string regionId
		)
		{
			Status = status;
			RegionAvailability = regionAvailability;
			RegionId = regionId ?? string.Empty;
		}
	}

	public static class SaveCompatibility
	{
		/// <summary>Region of a save; saves without one (legacy) belong to the default region.</summary>
		public static string ResolveRegionId(GameSaveData data, string defaultRegionId)
		{
			return data == null || string.IsNullOrWhiteSpace(data.regionId) ? defaultRegionId : data.regionId;
		}

		public static SaveCompatibilityResult Evaluate(
			GameSaveData data,
			IGameEditionService edition,
			IContentAccessService content
		)
		{
			if (data == null)
			{
				throw new ArgumentNullException(nameof(data));
			}

			string regionId = ResolveRegionId(data, content.DefaultRegionId);

			if (edition.IsDemo &&
				string.Equals(data.edition, GameEdition.Full.ToString(), StringComparison.Ordinal))
			{
				return new SaveCompatibilityResult(
					SaveCompatibilityStatus.FullSaveInDemo,
					ContentAvailability.NotInEdition,
					regionId
				);
			}

			ContentAvailability availability = content.GetRegionAvailability(regionId);

			return availability == ContentAvailability.Available
				? new SaveCompatibilityResult(SaveCompatibilityStatus.Compatible, availability, regionId)
				: new SaveCompatibilityResult(SaveCompatibilityStatus.RegionUnavailable, availability, regionId);
		}
	}
}
