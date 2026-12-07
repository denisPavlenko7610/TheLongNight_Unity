using TLN.Application.Editions;
using UnityEditor;
using UnityEngine;

namespace TLN.Editor.Release
{
	/// <summary>
	/// Lets you play the Demo edition inside the Editor without changing scripting defines.
	/// The override only affects Play mode; player builds take their edition from the build kind.
	/// </summary>
	public static class ReleaseEditionMenu
	{
		private const string MenuRoot = "TLN/Edition/";

		[MenuItem(MenuRoot + "Play Editor as Full (default)")]
		public static void PlayAsFull()
		{
			EditorPrefs.DeleteKey(GameEditionResolver.EditorOverridePrefKey);
			Debug.Log("[TLN Edition] Editor edition: Full (no override).");
		}

		[MenuItem(MenuRoot + "Play Editor as Demo")]
		public static void PlayAsDemo()
		{
			EditorPrefs.SetString(GameEditionResolver.EditorOverridePrefKey, GameEdition.Demo.ToString());
			Debug.Log("[TLN Edition] Editor edition: Demo. Demo saves use their own folder.");
		}
	}
}
