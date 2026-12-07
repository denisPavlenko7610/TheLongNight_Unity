using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TLN.Editor.Release
{
	internal enum IssueSeverity
	{
		Info = 0,
		Warning = 1,
		Error = 2
	}

	internal readonly struct ValidationIssue
	{
		public IssueSeverity Severity { get; }
		public string Message { get; }
		public string AssetPath { get; }

		public ValidationIssue(IssueSeverity severity, string message, string assetPath)
		{
			Severity = severity;
			Message = message;
			AssetPath = assetPath;
		}
	}

	internal sealed class ValidationReport
	{
		private readonly List<ValidationIssue> _issues = new();

		public IReadOnlyList<ValidationIssue> Issues => _issues;

		public bool HasErrors
		{
			get
			{
				for (int i = 0; i < _issues.Count; i++)
				{
					if (_issues[i].Severity == IssueSeverity.Error)
					{
						return true;
					}
				}

				return false;
			}
		}

		public int Count(IssueSeverity severity)
		{
			int count = 0;

			for (int i = 0; i < _issues.Count; i++)
			{
				if (_issues[i].Severity == severity)
				{
					count++;
				}
			}

			return count;
		}

		public void Info(string message, string assetPath = null)
		{
			_issues.Add(new ValidationIssue(IssueSeverity.Info, message, assetPath));
		}

		public void Warning(string message, string assetPath = null)
		{
			_issues.Add(new ValidationIssue(IssueSeverity.Warning, message, assetPath));
		}

		public void Error(string message, string assetPath = null)
		{
			_issues.Add(new ValidationIssue(IssueSeverity.Error, message, assetPath));
		}

		public string ToText(string title)
		{
			StringBuilder builder = new();
			builder.AppendLine(title);
			builder.AppendLine(
				$"Errors: {Count(IssueSeverity.Error)}, warnings: {Count(IssueSeverity.Warning)}, info: {Count(IssueSeverity.Info)}"
			);

			for (int i = 0; i < _issues.Count; i++)
			{
				ValidationIssue issue = _issues[i];
				string location = string.IsNullOrEmpty(issue.AssetPath) ? string.Empty : $" [{issue.AssetPath}]";
				builder.AppendLine($"{issue.Severity.ToString().ToUpperInvariant()}: {issue.Message}{location}");
			}

			return builder.ToString();
		}

		/// <summary>Logs every issue to the Console; clicking an entry pings the asset it names.</summary>
		public void LogToConsole()
		{
			for (int i = 0; i < _issues.Count; i++)
			{
				ValidationIssue issue = _issues[i];
				Object context = string.IsNullOrEmpty(issue.AssetPath)
					? null
					: AssetDatabase.LoadMainAssetAtPath(issue.AssetPath);
				string text = $"[TLN Validation] {issue.Message}" +
					(string.IsNullOrEmpty(issue.AssetPath) ? string.Empty : $" ({issue.AssetPath})");

				switch (issue.Severity)
				{
					case IssueSeverity.Error:
						Debug.LogError(text, context);
						break;
					case IssueSeverity.Warning:
						Debug.LogWarning(text, context);
						break;
					default:
						Debug.Log(text, context);
						break;
				}
			}
		}
	}
}
