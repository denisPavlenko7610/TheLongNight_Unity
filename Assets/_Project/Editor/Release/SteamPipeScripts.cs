using System;
using System.Collections.Generic;
using System.Text;

namespace TLN.Editor.Release
{
	/// <summary>Input of the SteamPipe script generator. Paths are relative to the scripts folder.</summary>
	public sealed class SteamPipeRequest
	{
		public uint AppId;
		public uint DepotId;
		public string Description = string.Empty;

		/// <summary>Folder with the build, relative to the folder the scripts are written to.</summary>
		public string ContentRoot = string.Empty;

		/// <summary>Folder for SteamPipe logs and caches, relative to the folder the scripts are written to.</summary>
		public string BuildOutput = string.Empty;

		/// <summary>Executable name without extension. Unity names its debug-symbol folders after it.</summary>
		public string ExecutableBaseName = string.Empty;
	}

	/// <summary>Generated SteamPipe files: names and contents (CRLF line endings, no BOM expected).</summary>
	public sealed class SteamPipeFiles
	{
		public string PreviewAppBuildName;
		public string PreviewAppBuild;
		public string UploadAppBuildName;
		public string UploadAppBuild;
		public string DepotBuildName;
		public string DepotBuild;
		public string UploadCommandName;
		public string UploadCommand;
	}

	/// <summary>
	/// Pure text generation of SteamPipe (steamcmd) build scripts. Knows nothing about Unity assets,
	/// so it is covered by EditMode tests. Never invents ids: zero and the Steam test id 480 are rejected.
	/// The scripts never set a build live; branches are switched by hand in Steamworks.
	/// </summary>
	public static class SteamPipeScripts
	{
		public const uint SteamTestAppId = 480;
		private const int MaxDescriptionLength = 200;
		private const string NewLine = "\r\n";

		/// <summary>
		/// Files that must never reach a depot. Folder patterns are relative to the content root and spelled
		/// like the Steamworks documentation example ("bin\tools*"); verify them with the preview build.
		/// </summary>
		public static string[] GetDepotExclusions(string executableBaseName)
		{
			return new[]
			{
				"*.pdb",
				"steam_appid.txt",
				executableBaseName + "_BackUpThisFolder_ButDontShipItWithYourGame\\*",
				executableBaseName + "_BurstDebugInformation_DoNotShip\\*"
			};
		}

		public static bool TryGenerate(SteamPipeRequest request, out SteamPipeFiles files, out string error)
		{
			files = null;

			if (request == null)
			{
				error = "Request is null.";
				return false;
			}

			if (request.AppId == 0)
			{
				error = "Steam App ID is not configured (0).";
				return false;
			}

			if (request.AppId == SteamTestAppId)
			{
				error = "Steam test App ID 480 must not be used.";
				return false;
			}

			if (request.DepotId == 0)
			{
				error = "Steam depot id is not configured (0).";
				return false;
			}

			if (request.DepotId == request.AppId)
			{
				error = "Steam depot id must differ from the App ID.";
				return false;
			}

			if (string.IsNullOrWhiteSpace(request.ContentRoot) || string.IsNullOrWhiteSpace(request.BuildOutput))
			{
				error = "ContentRoot and BuildOutput are required.";
				return false;
			}

			if (string.IsNullOrWhiteSpace(request.ExecutableBaseName))
			{
				error = "ExecutableBaseName is required (it names the debug folders excluded from the depot).";
				return false;
			}

			string depotName = $"depot_build_{request.DepotId}.vdf";

			files = new SteamPipeFiles
			{
				PreviewAppBuildName = $"app_build_{request.AppId}_preview.vdf",
				PreviewAppBuild = BuildAppScript(request, depotName, true),
				UploadAppBuildName = $"app_build_{request.AppId}.vdf",
				UploadAppBuild = BuildAppScript(request, depotName, false),
				DepotBuildName = depotName,
				DepotBuild = BuildDepotScript(request),
				UploadCommandName = "upload.cmd",
				UploadCommand = BuildUploadCommand(request)
			};

			error = null;
			return true;
		}

		/// <summary>
		/// A folder path for a VDF value: backslashes as in the Steamworks examples, a trailing backslash,
		/// no quotes or control characters.
		/// </summary>
		public static string SanitizePath(string value)
		{
			if (string.IsNullOrWhiteSpace(value))
			{
				return string.Empty;
			}

			StringBuilder builder = new(value.Length + 1);

			foreach (char symbol in value.Trim())
			{
				if (symbol == '/')
				{
					builder.Append('\\');
				}
				else if (symbol == '"' || char.IsControl(symbol))
				{
					builder.Append('_');
				}
				else
				{
					builder.Append(symbol);
				}
			}

			if (builder[builder.Length - 1] != '\\')
			{
				builder.Append('\\');
			}

			return builder.ToString();
		}

		/// <summary>Keeps the text inside one VDF string: no quotes, backslashes or control characters.</summary>
		public static string SanitizeValue(string value)
		{
			if (string.IsNullOrEmpty(value))
			{
				return string.Empty;
			}

			StringBuilder builder = new(value.Length);

			foreach (char symbol in value)
			{
				if (symbol == '"')
				{
					builder.Append('\'');
				}
				else if (symbol == '\\')
				{
					builder.Append('/');
				}
				else if (char.IsControl(symbol))
				{
					builder.Append(' ');
				}
				else
				{
					builder.Append(symbol);
				}
			}

			string text = builder.ToString().Trim();

			return text.Length > MaxDescriptionLength ? text.Substring(0, MaxDescriptionLength) : text;
		}

		private static string BuildAppScript(SteamPipeRequest request, string depotScriptName, bool preview)
		{
			List<string> lines = new()
			{
				"\"AppBuild\"",
				"{",
				$"\t\"AppID\" \"{request.AppId}\"",
				$"\t\"Desc\" \"{SanitizeValue(request.Description)}\"",
				$"\t\"Preview\" \"{(preview ? 1 : 0)}\"",
				$"\t\"ContentRoot\" \"{SanitizePath(request.ContentRoot)}\"",
				$"\t\"BuildOutput\" \"{SanitizePath(request.BuildOutput)}\"",
				"\t\"Depots\"",
				"\t{",
				$"\t\t\"{request.DepotId}\" \"{depotScriptName}\"",
				"\t}",
				"}"
			};

			return string.Join(NewLine, lines) + NewLine;
		}

		private static string BuildDepotScript(SteamPipeRequest request)
		{
			List<string> lines = new()
			{
				"\"DepotBuildConfig\"",
				"{",
				$"\t\"DepotID\" \"{request.DepotId}\"",
				"\t\"FileMapping\"",
				"\t{",
				"\t\t\"LocalPath\" \"*\"",
				"\t\t\"DepotPath\" \".\"",
				"\t\t\"recursive\" \"1\"",
				"\t}"
			};

			foreach (string pattern in GetDepotExclusions(SanitizeValue(request.ExecutableBaseName)))
			{
				lines.Add($"\t\"FileExclusion\" \"{pattern}\"");
			}

			lines.Add("}");

			return string.Join(NewLine, lines) + NewLine;
		}

		private static string BuildUploadCommand(SteamPipeRequest request)
		{
			List<string> lines = new()
			{
				"@echo off",
				"setlocal",
				"rem Generated by TLN > Build > Steam. Never put a password into this file.",
				"rem   upload.cmd          preview only: nothing is uploaded",
				"rem   upload.cmd upload   uploads the build to Steamworks; it is NOT set live",
				"if \"%STEAMCMD%\"==\"\" set \"STEAMCMD=steamcmd\"",
				"if \"%STEAM_BUILD_ACCOUNT%\"==\"\" (",
				"  echo Set STEAM_BUILD_ACCOUNT to the Steamworks build account name. steamcmd asks for the password.",
				"  exit /b 1",
				")",
				$"set \"SCRIPT=%~dp0app_build_{request.AppId}_preview.vdf\"",
				$"if /i \"%~1\"==\"upload\" set \"SCRIPT=%~dp0app_build_{request.AppId}.vdf\"",
				"echo Using %SCRIPT%",
				"\"%STEAMCMD%\" +login \"%STEAM_BUILD_ACCOUNT%\" +run_app_build \"%SCRIPT%\" +quit",
				"exit /b %ERRORLEVEL%"
			};

			return string.Join(NewLine, lines) + NewLine;
		}
	}
}
