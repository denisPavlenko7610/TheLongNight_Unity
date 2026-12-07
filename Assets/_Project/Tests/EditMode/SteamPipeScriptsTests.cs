using NUnit.Framework;
using TLN.Editor.Release;

namespace TLN.Tests.EditMode
{
	public sealed class SteamPipeScriptsTests
	{
		// Synthetic values used only by these tests. They are never written to any asset.
		private const uint TestAppId = 4200001;
		private const uint TestDepotId = 4200002;

		private static SteamPipeRequest Request(uint appId = TestAppId, uint depotId = TestDepotId)
		{
			return new SteamPipeRequest
			{
				AppId = appId,
				DepotId = depotId,
				Description = "The Long Night 0.1.0 (Demo)",
				ContentRoot = "../../Windows/Demo/",
				BuildOutput = "../Output/Demo/",
				ExecutableBaseName = "TheLongNight_Demo"
			};
		}

		private static SteamPipeFiles Generate(SteamPipeRequest request)
		{
			Assert.That(SteamPipeScripts.TryGenerate(request, out SteamPipeFiles files, out string error), Is.True, error);
			return files;
		}

		[Test]
		public void AppIdZero_IsRejected()
		{
			Assert.That(SteamPipeScripts.TryGenerate(Request(0), out SteamPipeFiles files, out string error), Is.False);
			Assert.That(files, Is.Null);
			Assert.That(error, Is.Not.Empty);
		}

		[Test]
		public void SteamTestAppId480_IsRejected()
		{
			Assert.That(SteamPipeScripts.TryGenerate(Request(480), out _, out string error), Is.False);
			Assert.That(error, Does.Contain("480"));
		}

		[Test]
		public void DepotIdZero_OrEqualToAppId_IsRejected()
		{
			Assert.That(SteamPipeScripts.TryGenerate(Request(TestAppId, 0), out _, out _), Is.False);
			Assert.That(SteamPipeScripts.TryGenerate(Request(TestAppId, TestAppId), out _, out _), Is.False);
		}

		[Test]
		public void MissingPathsOrExecutableName_AreRejected()
		{
			SteamPipeRequest request = Request();
			request.ContentRoot = " ";

			Assert.That(SteamPipeScripts.TryGenerate(request, out _, out _), Is.False);

			request = Request();
			request.ExecutableBaseName = string.Empty;

			Assert.That(SteamPipeScripts.TryGenerate(request, out _, out _), Is.False);
		}

		[Test]
		public void Paths_UseBackslashesAndEndWithOne()
		{
			Assert.That(SteamPipeScripts.SanitizePath("../../Windows/Demo"), Is.EqualTo("..\\..\\Windows\\Demo\\"));
			Assert.That(SteamPipeScripts.SanitizePath("a\\b\\"), Is.EqualTo("a\\b\\"));
			Assert.That(SteamPipeScripts.SanitizePath("a\"b"), Does.Not.Contain("\""));
		}

		[Test]
		public void ValidRequest_WritesIdsIntoAppAndDepotScripts()
		{
			SteamPipeFiles files = Generate(Request());

			Assert.That(files.UploadAppBuildName, Is.EqualTo("app_build_4200001.vdf"));
			Assert.That(files.PreviewAppBuildName, Is.EqualTo("app_build_4200001_preview.vdf"));
			Assert.That(files.DepotBuildName, Is.EqualTo("depot_build_4200002.vdf"));
			Assert.That(files.UploadAppBuild, Does.Contain("\"AppID\" \"4200001\""));
			Assert.That(files.UploadAppBuild, Does.Contain("\"4200002\" \"depot_build_4200002.vdf\""));
			Assert.That(files.DepotBuild, Does.Contain("\"DepotID\" \"4200002\""));
			Assert.That(files.UploadAppBuild, Does.Contain("\"ContentRoot\" \"..\\..\\Windows\\Demo\\\""));
			Assert.That(files.UploadAppBuild, Does.Contain("\"BuildOutput\" \"..\\Output\\Demo\\\""));
		}

		[Test]
		public void PreviewScript_OnlyPreviews_AndUploadScriptUploads()
		{
			SteamPipeFiles files = Generate(Request());

			Assert.That(files.PreviewAppBuild, Does.Contain("\"Preview\" \"1\""));
			Assert.That(files.UploadAppBuild, Does.Contain("\"Preview\" \"0\""));
		}

		[Test]
		public void Scripts_NeverSetABuildLive()
		{
			SteamPipeFiles files = Generate(Request());

			Assert.That(files.PreviewAppBuild.ToLowerInvariant(), Does.Not.Contain("setlive"));
			Assert.That(files.UploadAppBuild.ToLowerInvariant(), Does.Not.Contain("setlive"));
			Assert.That(files.UploadCommand.ToLowerInvariant(), Does.Not.Contain("setlive"));
		}

		[Test]
		public void DepotScript_ExcludesSteamAppIdFileAndDebugFolders()
		{
			SteamPipeFiles files = Generate(Request());

			Assert.That(files.DepotBuild, Does.Contain("\"FileExclusion\" \"steam_appid.txt\""));
			Assert.That(files.DepotBuild, Does.Contain("\"FileExclusion\" \"*.pdb\""));
			Assert.That(
				files.DepotBuild,
				Does.Contain("\"FileExclusion\" \"TheLongNight_Demo_BackUpThisFolder_ButDontShipItWithYourGame\\*\"")
			);
			Assert.That(
				files.DepotBuild,
				Does.Contain("\"FileExclusion\" \"TheLongNight_Demo_BurstDebugInformation_DoNotShip\\*\"")
			);
		}

		[Test]
		public void Description_CannotBreakOutOfTheVdfString()
		{
			SteamPipeRequest request = Request();
			request.Description = "bad \"quote\"\r\nnew\\line";

			string description = SteamPipeScripts.SanitizeValue(request.Description);
			SteamPipeFiles files = Generate(request);

			Assert.That(description, Does.Not.Contain("\""));
			Assert.That(description, Does.Not.Contain("\\"));
			Assert.That(description, Does.Not.Contain("\n"));
			Assert.That(files.UploadAppBuild, Does.Contain("\"Desc\" \"" + description + "\""));
		}

		[Test]
		public void UploadCommand_HoldsNoCredentials_AndNeedsAnAccountVariable()
		{
			SteamPipeFiles files = Generate(Request());

			Assert.That(files.UploadCommand, Does.Contain("%STEAM_BUILD_ACCOUNT%"));
			Assert.That(files.UploadCommand.ToLowerInvariant(), Does.Not.Contain("password:"));
			Assert.That(files.UploadCommand, Does.Contain("app_build_4200001_preview.vdf"));
			Assert.That(files.UploadCommand, Does.Contain("app_build_4200001.vdf"));
		}

		[Test]
		public void GeneratedFiles_UseWindowsLineEndings()
		{
			SteamPipeFiles files = Generate(Request());

			foreach (string content in new[] { files.PreviewAppBuild, files.UploadAppBuild, files.DepotBuild, files.UploadCommand })
			{
				Assert.That(content.Replace("\r\n", string.Empty), Does.Not.Contain("\n"));
				Assert.That(content, Does.EndWith("\r\n"));
			}
		}
	}
}
