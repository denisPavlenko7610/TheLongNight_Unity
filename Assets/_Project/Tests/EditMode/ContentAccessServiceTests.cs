using NUnit.Framework;
using TLN.Application.Editions;

namespace TLN.Tests.EditMode
{
	public sealed class ContentAccessServiceTests
	{
		private EditionTestFactory.Fixture _fixture;

		[SetUp]
		public void SetUp()
		{
			_fixture = EditionTestFactory.CreateFixture();
		}

		[TearDown]
		public void TearDown()
		{
			_fixture.Destroy();
		}

		[Test]
		public void BaseRegion_IsAvailableInDemoAndFull()
		{
			Assert.That(_fixture.CreateAccess(_fixture.Demo).GetRegionAvailability(RegionIds.DefaultWorld),
				Is.EqualTo(ContentAvailability.Available));
			Assert.That(_fixture.CreateAccess(_fixture.Full).GetRegionAvailability(RegionIds.DefaultWorld),
				Is.EqualTo(ContentAvailability.Available));
		}

		[Test]
		public void BaseRegion_NotListedInEdition_IsNotInEdition()
		{
			GameEditionConfig fullWithoutWorld = EditionTestFactory.CreateEdition(
				GameEdition.Full, new string[0], true, "Saves");
			GameContentCatalog catalog = EditionTestFactory.CreateCatalog(
				new[] { fullWithoutWorld },
				new[] { EditionTestFactory.CreateRegion(RegionIds.DefaultWorld, ContentPackIds.Base, "World") },
				new ContentPackDefinition[0],
				RegionIds.DefaultWorld);
			ContentAccessService access = new(catalog, new GameEditionService(fullWithoutWorld), new EditionTestFactory.FakeEntitlements());

			Assert.That(access.GetRegionAvailability(RegionIds.DefaultWorld), Is.EqualTo(ContentAvailability.NotInEdition));
		}

		[Test]
		public void DlcRegion_InDemo_IsNotInEdition_EvenIfOwned()
		{
			_fixture.Entitlements.Owned.Add(EditionTestFactory.DlcPackId);
			_fixture.Entitlements.Installed.Add(EditionTestFactory.DlcPackId);

			Assert.That(_fixture.CreateAccess(_fixture.Demo).GetRegionAvailability(EditionTestFactory.DlcRegionId),
				Is.EqualTo(ContentAvailability.NotInEdition));
		}

		[Test]
		public void DlcRegion_InFull_NotOwned_IsNotOwned()
		{
			Assert.That(_fixture.CreateAccess(_fixture.Full).GetRegionAvailability(EditionTestFactory.DlcRegionId),
				Is.EqualTo(ContentAvailability.NotOwned));
		}

		[Test]
		public void DlcRegion_InFull_OwnedButNotInstalled_IsNotInstalled()
		{
			_fixture.Entitlements.Owned.Add(EditionTestFactory.DlcPackId);

			Assert.That(_fixture.CreateAccess(_fixture.Full).GetRegionAvailability(EditionTestFactory.DlcRegionId),
				Is.EqualTo(ContentAvailability.NotInstalled));
		}

		[Test]
		public void DlcRegion_InFull_OwnedAndInstalled_IsAvailable()
		{
			_fixture.Entitlements.Owned.Add(EditionTestFactory.DlcPackId);
			_fixture.Entitlements.Installed.Add(EditionTestFactory.DlcPackId);

			Assert.That(_fixture.CreateAccess(_fixture.Full).GetRegionAvailability(EditionTestFactory.DlcRegionId),
				Is.EqualTo(ContentAvailability.Available));
		}

		[Test]
		public void DlcRegion_RequiringNewerContentApi_IsIncompatible()
		{
			_fixture.Destroy();
			_fixture = EditionTestFactory.CreateFixture(packRequiredContentApi: GameContentApi.Version + 1);
			_fixture.Entitlements.Owned.Add(EditionTestFactory.DlcPackId);
			_fixture.Entitlements.Installed.Add(EditionTestFactory.DlcPackId);

			Assert.That(_fixture.CreateAccess(_fixture.Full).GetRegionAvailability(EditionTestFactory.DlcRegionId),
				Is.EqualTo(ContentAvailability.Incompatible));
		}

		[Test]
		public void UnknownOrEmptyRegionId_IsUnknown()
		{
			ContentAccessService access = _fixture.CreateAccess(_fixture.Full);

			Assert.That(access.GetRegionAvailability("does.not.exist"), Is.EqualTo(ContentAvailability.Unknown));
			Assert.That(access.GetRegionAvailability(null), Is.EqualTo(ContentAvailability.Unknown));
			Assert.That(access.GetRegionAvailability(""), Is.EqualTo(ContentAvailability.Unknown));
		}

		[Test]
		public void RegionWhosePackIsMissingFromCatalog_IsUnknown()
		{
			GameContentCatalog catalog = EditionTestFactory.CreateCatalog(
				new[] { _fixture.Full },
				new[] { EditionTestFactory.CreateRegion("orphan", "pack.missing", "Orphan") },
				new ContentPackDefinition[0],
				"orphan");
			ContentAccessService access = new(catalog, new GameEditionService(_fixture.Full), _fixture.Entitlements);

			Assert.That(access.GetRegionAvailability("orphan"), Is.EqualTo(ContentAvailability.Unknown));
		}

		[Test]
		public void ScenarioAndGameMode_FollowEditionLists()
		{
			GameEditionConfig edition = EditionTestFactory.CreateEdition(GameEdition.Full, new[] { RegionIds.DefaultWorld }, true, "Saves");
			TestAssetFactory.SetPrivateField(edition, "_scenarioIds", new[] { "sandbox" });
			TestAssetFactory.SetPrivateField(edition, "_gameModeIds", new[] { "survival" });
			ContentAccessService access = new(_fixture.Catalog, new GameEditionService(edition), _fixture.Entitlements);

			Assert.That(access.GetAvailability(ContentKind.Scenario, "sandbox"), Is.EqualTo(ContentAvailability.Available));
			Assert.That(access.GetAvailability(ContentKind.Scenario, "campaign"), Is.EqualTo(ContentAvailability.NotInEdition));
			Assert.That(access.GetAvailability(ContentKind.GameMode, "survival"), Is.EqualTo(ContentAvailability.Available));
			Assert.That(access.GetAvailability(ContentKind.GameMode, "hardcore"), Is.EqualTo(ContentAvailability.NotInEdition));
			Assert.That(access.GetAvailability(ContentKind.Scenario, ""), Is.EqualTo(ContentAvailability.Unknown));

			UnityEngine.Object.DestroyImmediate(edition);
		}
	}
}
