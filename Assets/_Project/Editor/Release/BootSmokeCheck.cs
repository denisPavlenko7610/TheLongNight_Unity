using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TLN.Application.Editions;
using TLN.Application.Scenes;
using TLN.Bootstrap;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer;

namespace TLN.Editor.Release
{
	/// <summary>
	/// Runtime smoke check of the edition and region wiring in a normal Play session (Boot -> main menu):
	/// the edition resolves, an unknown region is refused without side effects, the base region loads.
	/// Menu: TLN/Tests/Run Boot Smoke Check. The report goes to Builds/Reports/boot-smoke-latest.txt.
	///
	/// Why not a Test Runner test: the project's root scope starts the main menu in whatever scene Play mode
	/// begins with, so it replaces the Test Runner's own scene and the run never finishes. A normal Play session
	/// is exactly how the game starts for a player, so the check runs there and exits Play mode when done.
	/// </summary>
	[InitializeOnLoad]
	public static class BootSmokeCheck
	{
		private const string StateKey = "TLN.BootSmoke.State";
		private const string StartedAtKey = "TLN.BootSmoke.StartedAt";
		private const double TimeoutSeconds = 240;

		private const int Idle = 0;
		private const int Armed = 1;

		private static bool _checksStarted;

		static BootSmokeCheck()
		{
			EditorApplication.update -= Update;
			EditorApplication.update += Update;
		}

		[MenuItem("TLN/Tests/Run Boot Smoke Check (Play mode, write report)")]
		public static void Run()
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode)
			{
				Debug.LogError("[TLN Smoke] Exit Play mode before running the boot smoke check.");
				return;
			}

			SessionState.SetInt(StateKey, Armed);
			SessionState.SetString(StartedAtKey, EditorApplication.timeSinceStartup.ToString("R"));
			_checksStarted = false;
			EditorApplication.EnterPlaymode();
		}

		private static void Update()
		{
			if (SessionState.GetInt(StateKey, Idle) != Armed)
			{
				return;
			}

			double startedAt = double.TryParse(SessionState.GetString(StartedAtKey, "0"), out double parsed) ? parsed : 0;

			if (EditorApplication.timeSinceStartup - startedAt > TimeoutSeconds)
			{
				Finish(new List<string> { "FAIL  timed out after " + TimeoutSeconds + " s" });
				return;
			}

			if (!EditorApplication.isPlayingOrWillChangePlaymode)
			{
				Finish(new List<string> { "FAIL  Play mode ended before the checks finished" });
				return;
			}

			if (!EditorApplication.isPlaying || _checksStarted)
			{
				return;
			}

			if (SceneManager.GetActiveScene().name != SceneNames.MainMenu)
			{
				return;
			}

			ProjectLifetimeScope scope = UnityEngine.Object.FindFirstObjectByType<ProjectLifetimeScope>();

			if (scope == null || scope.Container == null)
			{
				return;
			}

			_checksStarted = true;
			RunChecks(scope);
		}

		private static async void RunChecks(ProjectLifetimeScope scope)
		{
			List<string> lines = new();

			try
			{
				IGameEditionService edition = scope.Container.Resolve<IGameEditionService>();
				ISceneLoader loader = scope.Container.Resolve<ISceneLoader>();

				Check(lines, edition.Edition == GameEditionResolver.Resolve(), "edition service matches the resolver", edition.Edition.ToString());
				Check(lines, SceneManager.GetActiveScene().name == SceneNames.MainMenu, "boot reached the main menu", SceneManager.GetActiveScene().name);
				lines.Add("INFO  active region at the main menu: '" + loader.ActiveRegionId + "'");

				// An unknown region is refused: no exception, no scene change, not stuck in loading.
				RegionLoadResult refused = await loader.LoadRegion("does.not.exist");

				Check(lines, refused.Status == RegionLoadStatus.UnknownRegion, "unknown region is refused", refused.ToString());
				Check(lines, SceneManager.GetActiveScene().name == SceneNames.MainMenu, "refusal keeps the main menu", SceneManager.GetActiveScene().name);
				Check(lines, !loader.IsLoading, "refusal leaves the loader idle", "IsLoading=" + loader.IsLoading);

				// The base region exists in every edition and loads.
				RegionLoadResult loaded = await loader.LoadRegion(RegionIds.DefaultWorld);

				Check(lines, loaded.Status == RegionLoadStatus.Loaded, "base region loads", loaded.ToString());
				Check(lines, SceneManager.GetActiveScene().name == SceneNames.World, "world scene is active", SceneManager.GetActiveScene().name);
				Check(lines, loader.ActiveRegionId == RegionIds.DefaultWorld, "active region is the base region", loader.ActiveRegionId);
			}
			catch (Exception exception)
			{
				lines.Add("FAIL  exception: " + exception);
			}

			Finish(lines);
		}

		private static void Check(List<string> lines, bool condition, string name, string detail)
		{
			lines.Add((condition ? "PASS  " : "FAIL  ") + name + " [" + detail + "]");
		}

		private static void Finish(List<string> lines)
		{
			SessionState.SetInt(StateKey, Idle);
			_checksStarted = false;

			bool passed = true;

			foreach (string line in lines)
			{
				passed &= !line.StartsWith("FAIL", StringComparison.Ordinal);
			}

			StringBuilder builder = new();
			builder.AppendLine("Boot smoke: " + (passed ? "Passed" : "Failed"));
			builder.AppendLine("Edition: " + GameEditionResolver.Resolve() + ", Unity " + UnityEngine.Application.unityVersion);

			foreach (string line in lines)
			{
				builder.AppendLine(line);
			}

			ReleaseBuildPipeline.WriteTextReport("boot-smoke-latest.txt", builder.ToString());
			Debug.Log("[TLN Smoke] Boot smoke " + (passed ? "passed" : "FAILED") + ". See Builds/Reports/boot-smoke-latest.txt.");

			if (EditorApplication.isPlayingOrWillChangePlaymode)
			{
				EditorApplication.ExitPlaymode();
			}
		}
	}
}
