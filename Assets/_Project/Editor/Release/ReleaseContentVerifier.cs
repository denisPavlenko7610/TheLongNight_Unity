using System;
using System.Collections.Generic;

namespace TLN.Editor.Release
{
	/// <summary>
	/// Pure check used both before a build (dependency scan) and after it (BuildReport):
	/// nothing from the forbidden set may be part of the build.
	/// </summary>
	public static class ReleaseContentVerifier
	{
		/// <summary>Content that only exists as optional (DLC) content. Never allowed in a base build.</summary>
		public static readonly string[] OptionalContentPrefixes =
		{
			"Assets/_Project/Content/DLC/",
			"Assets/_Project/Scenes/DLC/"
		};

		public static List<string> FindViolations(
			IEnumerable<string> includedAssetPaths,
			IReadOnlyCollection<string> forbiddenPaths,
			IReadOnlyCollection<string> forbiddenPrefixes
		)
		{
			List<string> violations = new();

			if (includedAssetPaths == null)
			{
				return violations;
			}

			HashSet<string> forbidden = new(forbiddenPaths ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
			HashSet<string> reported = new(StringComparer.OrdinalIgnoreCase);

			foreach (string path in includedAssetPaths)
			{
				if (string.IsNullOrWhiteSpace(path) || !reported.Add(path))
				{
					continue;
				}

				string normalized = path.Replace('\\', '/');

				if (forbidden.Contains(normalized))
				{
					violations.Add($"'{normalized}' belongs to content that is not part of this edition.");
					continue;
				}

				if (forbiddenPrefixes == null)
				{
					continue;
				}

				foreach (string prefix in forbiddenPrefixes)
				{
					if (normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
					{
						violations.Add($"'{normalized}' is optional (DLC) content and must not be in a base build.");
						break;
					}
				}
			}

			return violations;
		}
	}
}
