namespace TLN.Application.Editions
{
	public static class ContentPackIds
	{
		/// <summary>The base game pack. Always owned and installed.</summary>
		public const string Base = "base";

		public static bool IsBase(string packId)
		{
			return string.IsNullOrWhiteSpace(packId) ||
				string.Equals(packId, Base, System.StringComparison.Ordinal);
		}
	}

	public static class RegionIds
	{
		/// <summary>
		/// The only region that existed before the region system was introduced
		/// (scene "World"). Saves without a region id belong to it.
		/// </summary>
		public const string DefaultWorld = "base.world";
	}

	public static class GameContentApi
	{
		/// <summary>
		/// Version of the content contract understood by this build of the game.
		/// Bump it when a change would make existing content packs unusable;
		/// packs that require a higher value are reported as Incompatible.
		/// </summary>
		public const int Version = 1;
	}
}
