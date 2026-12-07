using System.Collections.Generic;
using NUnit.Framework;
using TLN.Application.Editions;
using TLN.Editor.Release;
using UnityEngine;

namespace TLN.Tests.EditMode
{
	public sealed class ReleaseBuildVerificationTests
	{
		[Test]
		public void Verifier_FlagsExcludedScenesAndOptionalContent()
		{
			List<string> violations = ReleaseContentVerifier.FindViolations(
				new[]
				{
					"Assets/_Project/Scenes/World.unity",
					"Assets/_Project/Scenes/Dlc_Region.unity",
					"Assets/_Project/Content/DLC/Pack/Item.asset",
					"Assets/_Project/Content/DLC/Pack/Item.asset"
				},
				new[] { "Assets/_Project/Scenes/Dlc_Region.unity" },
				ReleaseContentVerifier.OptionalContentPrefixes);

			Assert.That(violations, Has.Count.EqualTo(2), "Each offending path is reported once.");
			Assert.That(violations[0], Does.Contain("Dlc_Region.unity"));
			Assert.That(violations[1], Does.Contain("Content/DLC/Pack/Item.asset"));
		}

		[Test]
		public void Verifier_AcceptsBaseContent()
		{
			List<string> violations = ReleaseContentVerifier.FindViolations(
				new[] { "Assets/_Project/Scenes/World.unity", "Assets/_Project/Content/Items/Apple.asset" },
				new string[0],
				ReleaseContentVerifier.OptionalContentPrefixes);

			Assert.That(violations, Is.Empty);
		}

		[Test]
		public void Verifier_HandlesNullInput()
		{
			Assert.That(ReleaseContentVerifier.FindViolations(null, null, null), Is.Empty);
		}

		[Test]
		public void SceneList_ContainsBootMenuAndBaseRegionScenes_ButNeverDlcScenes()
		{
			EditionTestFactory.Fixture fixture = EditionTestFactory.CreateFixture();

			try
			{
				List<string> scenes = ReleaseScenes.GetIncludedSceneNames(fixture.Catalog, fixture.Full);

				Assert.That(scenes, Is.EquivalentTo(new[] { "Boot", "MainMenu", "World" }));
				Assert.That(scenes, Does.Not.Contain("DlcTestRegion"));

				List<string> excluded = ReleaseScenes.GetExcludedSceneNames(fixture.Catalog, scenes);

				Assert.That(excluded, Is.EquivalentTo(new[] { "DlcTestRegion" }));
			}
			finally
			{
				fixture.Destroy();
			}
		}

		[Test]
		public void BuildKinds_UseSeparateOutputFolders()
		{
			HashSet<string> directories = new();

			foreach (BuildKind kind in System.Enum.GetValues(typeof(BuildKind)))
			{
				Assert.That(directories.Add(BuildKindInfo.GetOutputDirectory(kind)), Is.True, kind.ToString());
			}

			Assert.That(BuildKindInfo.GetEdition(BuildKind.Demo), Is.EqualTo(GameEdition.Demo));
			Assert.That(BuildKindInfo.GetEdition(BuildKind.Full), Is.EqualTo(GameEdition.Full));
			Assert.That(BuildKindInfo.GetEdition(BuildKind.Development), Is.EqualTo(GameEdition.Full));
		}
	}
}
