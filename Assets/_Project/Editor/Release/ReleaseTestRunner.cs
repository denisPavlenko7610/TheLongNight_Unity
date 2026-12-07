using System;
using System.Text;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace TLN.Editor.Release
{
	/// <summary>
	/// Runs the EditMode suite from inside the open Editor and writes a plain-text result to
	/// Builds/Reports/tests-EditMode-latest.txt, so results can be read without the Test Runner window.
	/// From a shell with the Editor closed: Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode.
	/// PlayMode tests are not run from here: the callbacks would not survive the domain reload of entering Play mode,
	/// and in this project the root scope replaces the Test Runner's scene (see Docs/Builds/BuildPipeline.md).
	/// </summary>
	public static class ReleaseTestRunner
	{
		private static TestRunnerApi _api;

		[MenuItem("TLN/Tests/Run EditMode Tests (write report)")]
		public static void RunEditMode() => Run(TestMode.EditMode);

		private static void Run(TestMode mode)
		{
			_api = ScriptableObject.CreateInstance<TestRunnerApi>();
			_api.RegisterCallbacks(new ReportCallbacks { Mode = mode.ToString() });
			_api.Execute(new ExecutionSettings(new Filter { testMode = mode }));
		}

		[Serializable]
		private sealed class ReportCallbacks : ICallbacks
		{
			public string Mode;

			public void RunStarted(ITestAdaptor testsToRun) { }

			public void TestStarted(ITestAdaptor test) { }

			public void TestFinished(ITestResultAdaptor result) { }

			public void RunFinished(ITestResultAdaptor result)
			{
				StringBuilder builder = new();
				builder.AppendLine($"Tests {Mode}: {result.TestStatus}");
				builder.AppendLine(
					$"passed={result.PassCount} failed={result.FailCount} " +
					$"skipped={result.SkipCount} inconclusive={result.InconclusiveCount}"
				);
				AppendLeaves(builder, result);

				ReleaseBuildPipeline.WriteTextReport($"tests-{Mode}-latest.txt", builder.ToString());
				Debug.Log($"[TLN Tests] {Mode}: passed={result.PassCount} failed={result.FailCount} skipped={result.SkipCount}.");
			}

			private static void AppendLeaves(StringBuilder builder, ITestResultAdaptor node)
			{
				if (!node.HasChildren)
				{
					builder.AppendLine($"{node.TestStatus,-12} {node.FullName}");

					if (node.TestStatus == TestStatus.Failed)
					{
						builder.AppendLine("    " + (node.Message ?? string.Empty).Replace("\n", "\n    "));
					}

					return;
				}

				foreach (ITestResultAdaptor child in node.Children)
				{
					AppendLeaves(builder, child);
				}
			}
		}
	}
}
