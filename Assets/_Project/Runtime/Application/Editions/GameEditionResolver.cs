using System;

namespace TLN.Application.Editions
{
	/// <summary>
	/// The only place in the project that uses conditional compilation to choose an edition.
	/// The build pipeline adds TLN_EDITION_DEMO for Demo builds. Everything else reads the
	/// result through IGameEditionService and ordinary data.
	/// </summary>
	public static class GameEditionResolver
	{
		public const string DemoDefineSymbol = "TLN_EDITION_DEMO";
		public const string EditorOverridePrefKey = "TLN.Edition.EditorOverride";

		/// <summary>Edition baked into this compilation, ignoring any Editor override.</summary>
		public static GameEdition CompiledEdition
		{
			get
			{
#if TLN_EDITION_DEMO
				return GameEdition.Demo;
#else
				return GameEdition.Full;
#endif
			}
		}

		public static GameEdition Resolve()
		{
#if UNITY_EDITOR
			string value = UnityEditor.EditorPrefs.GetString(EditorOverridePrefKey, string.Empty);

			if (Enum.TryParse(value, out GameEdition editorEdition) && Enum.IsDefined(typeof(GameEdition), editorEdition))
			{
				return editorEdition;
			}
#endif
			return CompiledEdition;
		}
	}
}
