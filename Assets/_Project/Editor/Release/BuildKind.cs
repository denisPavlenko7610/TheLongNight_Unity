using System.IO;
using TLN.Application.Editions;

namespace TLN.Editor.Release
{
	public enum BuildKind
	{
		Demo = 0,
		Full = 1,
		Development = 2
	}

	public static class BuildKindInfo
	{
		public const string BuildsRoot = "Builds/Windows";
		public const string ReportsRoot = "Builds/Reports";

		public static GameEdition GetEdition(BuildKind kind)
		{
			return kind == BuildKind.Demo ? GameEdition.Demo : GameEdition.Full;
		}

		/// <summary>Each kind has its own folder, so builds never overwrite each other.</summary>
		public static string GetOutputDirectory(BuildKind kind)
		{
			switch (kind)
			{
				case BuildKind.Demo: return BuildsRoot + "/Demo";
				case BuildKind.Full: return BuildsRoot + "/Full";
				default: return BuildsRoot + "/Development";
			}
		}

		public static string GetExecutableName(BuildKind kind)
		{
			switch (kind)
			{
				case BuildKind.Demo: return "TheLongNight_Demo.exe";
				case BuildKind.Full: return "TheLongNight.exe";
				default: return "TheLongNight_Dev.exe";
			}
		}

		public static string ProjectRoot =>
			Path.GetDirectoryName(UnityEngine.Application.dataPath).Replace('\\', '/');
	}
}
