using System.Collections.Generic;
using UnityEngine;

namespace TLN.Editor.Tools.WorldAtlas
{
	// ======================================================================
	// World atlas design data. Everything the generator builds comes from
	// here: coordinates are world metres on the XZ plane (x = east, z = north).
	// To add a DLC region: extend the map (Width/Depth or a new atlas),
	// add a RegionSpec with its PackId, its POIs/paths, and point one of the
	// GateSpecs at it.
	// ======================================================================

	internal enum PathKind { Road, Trail, Rail, River }

	internal enum PoiKind
	{
		StartCamp, Farmstead, ForesterHut, HunterLodge, RailDepot,
		LoggingCamp, TrapperCabin, WolfCave,
		IceFishingCamp, LakeResort, FireTower, Dam,
		Town, GasStation,
		MineYard, Quarry,
		FishingVillage, Lighthouse, Cannery, Shipwreck,
		RadioStation, MountainHut,
		PlaneCrash, IceCave, WeatherStation,
		CollapsedTunnel, AvalancheGate,
		Signpost, AbandonedCar, HuntingBlind
	}

	internal sealed class Names
	{
		public readonly string En, Ru, Uk;
		public Names(string en, string ru, string uk) { En = en; Ru = ru; Uk = uk; }
	}

	internal sealed class RegionSpec
	{
		public string Id;
		public string PackId = "base";
		public Names Title;
		public Vector2 Center;
		public float TreeDensity;
		/// <summary>Weights for: Pine_1_Dark, Pine_3_Dark, Pine_1_Frost, Pine_3_Frost, DeadTree_Grey.</summary>
		public float[] TreeWeights;
		public float ScatterDensity = 0.15f;
		public float StreamRadius = 700f;
	}

	internal sealed class PoiSpec
	{
		public string Id;
		public string RegionId;
		public PoiKind Kind;
		public Vector2 Pos;
		public float Yaw;
		/// <summary>Terrain is flattened to a plateau of this radius (0 = untouched).</summary>
		public float FlatRadius;
		/// <summary>Null = no location title popup (minor props).</summary>
		public Names Title;
		public float TitleZoneSize = 60f;
		public string GateRegionId;
	}

	internal sealed class PathSpec
	{
		public string Id;
		public PathKind Kind;
		public float HalfWidth;
		public Vector2[] Points;
		public bool Poles;
	}

	internal sealed class LakeSpec
	{
		public string Id;
		public Vector2 Center;
		public float Radius;
	}

	internal sealed class RidgeSpec
	{
		public Vector2[] Points;
		/// <summary>Positive = ridge, negative = ravine.</summary>
		public float Height;
		public float Width;
	}

	internal static class WorldAtlasDesign
	{
		public const string AtlasId = "northreach";
		public const string RegionId = "base.northreach";
		public const string SceneName = "World_Northreach";
		public static readonly Names WorldTitle = new Names("NORTHREACH", "СЕВЕРНЫЙ ПРЕДЕЛ", "ПІВНІЧНА МЕЖА");

		public const int TilesX = 6;
		public const int TilesZ = 5;
		public const float TileSize = 512f;
		public const int TileRes = 512; // heightmap = TileRes + 1
		public const float MaxHeight = 600f;
		public const float SeaLevel = 12f;
		public const float Width = TilesX * TileSize;  // 3072
		public const float Depth = TilesZ * TileSize;  // 2560
		public const int Seed = 7610;

		public static readonly RegionSpec[] Regions =
		{
			new RegionSpec { Id = "valley", Title = new Names("QUIET VALLEY", "ТИХАЯ ДОЛИНА", "ТИХА ДОЛИНА"),
				Center = new Vector2(720, 1420), TreeDensity = 0.55f, TreeWeights = new[] { 3f, 3f, 2f, 2f, 0.3f }, StreamRadius = 760f },
			new RegionSpec { Id = "wolfhollow", Title = new Names("WOLF HOLLOW", "ВОЛЧЬЯ ПАДЬ", "ВОВЧА ПАДЬ"),
				Center = new Vector2(300, 700), TreeDensity = 0.9f, TreeWeights = new[] { 5f, 5f, 1f, 1f, 0.6f }, ScatterDensity = 0.25f, StreamRadius = 650f },
			new RegionSpec { Id = "gooselake", Title = new Names("GOOSE LAKE", "ГУСИНОЕ ОЗЕРО", "ГУСИНЕ ОЗЕРО"),
				Center = new Vector2(1500, 1450), TreeDensity = 0.5f, TreeWeights = new[] { 2f, 2f, 3f, 3f, 0.3f }, StreamRadius = 800f },
			new RegionSpec { Id = "frozenshore", Title = new Names("FROZEN SHORE", "ЛЕДЯНОЙ БЕРЕГ", "КРИЖАНИЙ БЕРЕГ"),
				Center = new Vector2(1650, 250), TreeDensity = 0.12f, TreeWeights = new[] { 0.5f, 0.5f, 1f, 1f, 3f }, ScatterDensity = 0.3f, StreamRadius = 1300f },
			new RegionSpec { Id = "kedrovy", Title = new Names("KEDROVY", "ПОСЁЛОК КЕДРОВЫЙ", "СЕЛИЩЕ КЕДРОВЕ"),
				Center = new Vector2(2200, 820), TreeDensity = 0.3f, TreeWeights = new[] { 2f, 2f, 1f, 1f, 1f }, StreamRadius = 700f },
			new RegionSpec { Id = "coalcut", Title = new Names("COAL CUT", "УГОЛЬНЫЙ РАЗРЕЗ", "ВУГІЛЬНИЙ РОЗРІЗ"),
				Center = new Vector2(2650, 1500), TreeDensity = 0.18f, TreeWeights = new[] { 1f, 1f, 1f, 1f, 4f }, ScatterDensity = 0.35f, StreamRadius = 800f },
			new RegionSpec { Id = "radiopass", Title = new Names("RADIO PASS", "РАДИОПЕРЕВАЛ", "РАДІОПЕРЕВАЛ"),
				Center = new Vector2(1550, 2250), TreeDensity = 0.3f, TreeWeights = new[] { 1f, 1f, 4f, 4f, 1f }, StreamRadius = 650f },
			new RegionSpec { Id = "deadridge", Title = new Names("DEADMAN'S RIDGE", "МЁРТВЫЙ ХРЕБЕТ", "МЕРТВИЙ ХРЕБЕТ"),
				Center = new Vector2(450, 2250), TreeDensity = 0.2f, TreeWeights = new[] { 0.5f, 0.5f, 3f, 3f, 3f }, ScatterDensity = 0.3f, StreamRadius = 650f },
		};

		/// <summary>Reserved DLC regions behind the gates. Not built yet; ids are referenced by ContentGate.</summary>
		public static readonly (string RegionId, string PackId, Names Title)[] DlcSlots =
		{
			("dlc1.fartaiga", "dlc1", new Names("FAR TAIGA", "ДАЛЬНЯЯ ТАЙГА", "ДАЛЕКА ТАЙГА")),
			("dlc2.icerange", "dlc2", new Names("ICE RANGE", "ЛЕДЯНОЙ КРЯЖ", "КРИЖАНИЙ КРЯЖ")),
			("dlc3.westwaste", "dlc3", new Names("WESTERN WASTES", "ЗАПАДНАЯ ПУСТОШЬ", "ЗАХІДНА ПУСТКА")),
		};

		public static readonly LakeSpec[] Lakes =
		{
			new LakeSpec { Id = "gooselake", Center = new Vector2(1500, 1450), Radius = 300 },
			new LakeSpec { Id = "quietpond", Center = new Vector2(520, 1520), Radius = 70 },
			new LakeSpec { Id = "tarn", Center = new Vector2(1240, 2215), Radius = 55 },
		};

		public static readonly RidgeSpec[] Ridges =
		{
			// Valley | Goose Lake
			new RidgeSpec { Points = V(980, 1980, 960, 1600, 1000, 1320, 960, 1160), Height = 70, Width = 70 },
			// Goose Lake | Coal Cut (fire tower sits on it)
			new RidgeSpec { Points = V(2000, 1960, 2020, 1520, 1950, 1160), Height = 80, Width = 70 },
			// Valley | Wolf Hollow
			new RidgeSpec { Points = V(430, 1120, 470, 850, 440, 550), Height = 55, Width = 55 },
			// Kedrovy | Frozen Shore low hills
			new RidgeSpec { Points = V(1700, 520, 2050, 560, 2400, 560, 2900, 500), Height = 35, Width = 80 },
			// Lighthouse cape
			new RidgeSpec { Points = V(2300, 330, 2370, 170), Height = 22, Width = 45 },
			// Wolf Hollow creek ravine
			new RidgeSpec { Points = V(130, 1000, 250, 720, 300, 520, 360, 420), Height = -22, Width = 22 },
			// Quarry spoil heaps
			new RidgeSpec { Points = V(2420, 1450, 2440, 1700), Height = 18, Width = 30 },
		};

		public static readonly PathSpec[] Paths =
		{
			// ---------------- Rivers ----------------
			new PathSpec { Id = "river_quiet", Kind = PathKind.River, HalfWidth = 9,
				Points = V(380, 2330, 480, 2000, 600, 1750, 700, 1450, 720, 1200, 640, 950, 720, 700, 820, 450, 850, 300, 860, 120) },
			new PathSpec { Id = "river_goose", Kind = PathKind.River, HalfWidth = 11,
				Points = V(1510, 1150, 1520, 1060, 1560, 930, 1500, 720, 1420, 480, 1440, 260, 1450, 110) },

			// ---------------- Railway ----------------
			new PathSpec { Id = "rail_main", Kind = PathKind.Rail, HalfWidth = 2.2f,
				Points = V(135, 1080, 450, 1075, 700, 1060, 900, 1020, 1150, 990, 1400, 960, 1560, 940, 1750, 915, 1950, 885, 2150, 862,
					2350, 900, 2470, 990, 2580, 1170, 2700, 1230, 2880, 1200, 2960, 1182) },

			// ---------------- Roads ----------------
			new PathSpec { Id = "road_tract", Kind = PathKind.Road, HalfWidth = 3.5f, Poles = true,
				Points = V(950, 300, 900, 520, 830, 780, 870, 960, 905, 1062, 840, 1250, 840, 1400, 720, 1650, 665, 1930) },
			new PathSpec { Id = "road_east", Kind = PathKind.Road, HalfWidth = 3.5f, Poles = true,
				Points = V(905, 1062, 1100, 1045, 1300, 1030, 1450, 1010, 1640, 990, 1800, 950, 1950, 880, 2080, 800, 2330, 790,
					2450, 720, 2560, 980, 2570, 1300) },
			new PathSpec { Id = "road_shore", Kind = PathKind.Road, HalfWidth = 3.2f, Poles = true,
				Points = V(2200, 790, 2150, 600, 2000, 430, 1840, 320, 1760, 300, 2050, 250, 2250, 260, 2360, 215) },
			new PathSpec { Id = "road_lakewest", Kind = PathKind.Road, HalfWidth = 3.0f,
				Points = V(1300, 1030, 1120, 1250, 1110, 1450, 1150, 1680, 1300, 1840, 1540, 1880) },
			new PathSpec { Id = "road_radio", Kind = PathKind.Road, HalfWidth = 3.0f,
				Points = V(1540, 1880, 1650, 1960, 1470, 2040, 1660, 2125, 1480, 2215, 1625, 2295, 1560, 2370) },
			new PathSpec { Id = "road_logging", Kind = PathKind.Road, HalfWidth = 3.0f,
				Points = V(830, 780, 650, 800, 470, 810, 345, 820) },
			new PathSpec { Id = "road_hut", Kind = PathKind.Road, HalfWidth = 2.6f,
				Points = V(780, 1540, 600, 1600, 445, 1605) },
			new PathSpec { Id = "road_quarry", Kind = PathKind.Road, HalfWidth = 3.5f,
				Points = V(2570, 1300, 2610, 1420, 2640, 1480) },
			new PathSpec { Id = "road_avalanche", Kind = PathKind.Road, HalfWidth = 3.0f,
				Points = V(2570, 1300, 2500, 1500, 2480, 1800, 2600, 2000, 2700, 2120) },
			new PathSpec { Id = "road_westtunnel", Kind = PathKind.Road, HalfWidth = 2.8f,
				Points = V(560, 1260, 420, 1150, 260, 1110, 170, 1100) },

			// ---------------- Trails ----------------
			new PathSpec { Id = "trail_trapper", Kind = PathKind.Trail, HalfWidth = 1.6f,
				Points = V(345, 820, 330, 700, 285, 630, 262, 604) },
			new PathSpec { Id = "trail_cave", Kind = PathKind.Trail, HalfWidth = 1.6f,
				Points = V(345, 820, 420, 640, 430, 470, 390, 425) },
			new PathSpec { Id = "trail_crash", Kind = PathKind.Trail, HalfWidth = 1.6f,
				Points = V(665, 1930, 560, 2080, 430, 2170) },
			new PathSpec { Id = "trail_icecave", Kind = PathKind.Trail, HalfWidth = 1.5f,
				Points = V(430, 2170, 330, 2260, 255, 2335) },
			new PathSpec { Id = "trail_weather", Kind = PathKind.Trail, HalfWidth = 1.6f,
				Points = V(665, 1930, 760, 2150, 700, 2300, 720, 2410) },
			new PathSpec { Id = "trail_mountainhut", Kind = PathKind.Trail, HalfWidth = 1.6f,
				Points = V(1470, 2040, 1350, 2080, 1265, 2130) },
			new PathSpec { Id = "trail_firetower", Kind = PathKind.Trail, HalfWidth = 1.5f,
				Points = V(1800, 950, 1900, 1200, 1980, 1400, 2015, 1560) },
			new PathSpec { Id = "trail_village", Kind = PathKind.Trail, HalfWidth = 1.6f,
				Points = V(950, 300, 1200, 330, 1440, 300, 1760, 300) },
		};

		public static readonly PoiSpec[] Pois =
		{
			// ---------------- Quiet Valley (start) ----------------
			new PoiSpec { Id = "spawn_camp", RegionId = "valley", Kind = PoiKind.StartCamp, Pos = new Vector2(560, 1260), Yaw = 40, FlatRadius = 22,
				Title = new Names("ZERO POINT", "ТОЧКА ОТСЧЁТА", "ТОЧКА ВІДЛІКУ"), TitleZoneSize = 40 },
			new PoiSpec { Id = "farmstead", RegionId = "valley", Kind = PoiKind.Farmstead, Pos = new Vector2(870, 1440), Yaw = -85, FlatRadius = 60,
				Title = new Names("ALDER FARMSTEAD", "ХУТОР ОЛЬХОВЫЙ", "ХУТІР ВІЛЬХОВИЙ"), TitleZoneSize = 110 },
			new PoiSpec { Id = "forester_hut", RegionId = "valley", Kind = PoiKind.ForesterHut, Pos = new Vector2(420, 1610), Yaw = 80, FlatRadius = 30,
				Title = new Names("FORESTER'S HUT", "ИЗБА ЛЕСНИКА", "ХАТА ЛІСНИКА") },
			new PoiSpec { Id = "hunter_lodge", RegionId = "valley", Kind = PoiKind.HunterLodge, Pos = new Vector2(665, 1955), Yaw = 200, FlatRadius = 35,
				Title = new Names("HUNTER'S LODGE", "ОХОТНИЧЬЯ ЗАИМКА", "МИСЛИВСЬКА ЗАЇМКА") },
			new PoiSpec { Id = "rail_depot", RegionId = "valley", Kind = PoiKind.RailDepot, Pos = new Vector2(905, 1045), Yaw = -7, FlatRadius = 55,
				Title = new Names("ABANDONED DEPOT", "ЗАБРОШЕННОЕ ДЕПО", "ЗАБУТЄ ДЕПО"), TitleZoneSize = 100 },
			new PoiSpec { Id = "blind_valley", RegionId = "valley", Kind = PoiKind.HuntingBlind, Pos = new Vector2(610, 1420), Yaw = 120, FlatRadius = 6 },
			new PoiSpec { Id = "sign_depot", RegionId = "valley", Kind = PoiKind.Signpost, Pos = new Vector2(918, 1075), Yaw = 0 },
			new PoiSpec { Id = "sign_logging", RegionId = "valley", Kind = PoiKind.Signpost, Pos = new Vector2(842, 790), Yaw = 90 },
			new PoiSpec { Id = "car_tract", RegionId = "valley", Kind = PoiKind.AbandonedCar, Pos = new Vector2(845, 1320), Yaw = 175 },

			// ---------------- Wolf Hollow ----------------
			new PoiSpec { Id = "logging_camp", RegionId = "wolfhollow", Kind = PoiKind.LoggingCamp, Pos = new Vector2(340, 830), Yaw = 100, FlatRadius = 55,
				Title = new Names("LOGGING SITE No.7", "ЛЕСОУЧАСТОК №7", "ЛІСОДІЛЯНКА №7"), TitleZoneSize = 110 },
			new PoiSpec { Id = "trapper_cabin", RegionId = "wolfhollow", Kind = PoiKind.TrapperCabin, Pos = new Vector2(255, 590), Yaw = 60, FlatRadius = 22,
				Title = new Names("TRAPPER'S SHACK", "СТОРОЖКА ТРАППЕРА", "СТОРОЖКА ТРАПЕРА") },
			new PoiSpec { Id = "wolf_den", RegionId = "wolfhollow", Kind = PoiKind.WolfCave, Pos = new Vector2(385, 420), Yaw = 200, FlatRadius = 14,
				Title = new Names("THE DEN", "ВОЛЧЬЕ ЛОГОВО", "ВОВЧЕ ЛІГВО") },
			new PoiSpec { Id = "west_tunnel", RegionId = "wolfhollow", Kind = PoiKind.CollapsedTunnel, Pos = new Vector2(150, 1092), Yaw = 270, FlatRadius = 18,
				Title = new Names("WEST TUNNEL", "ЗАПАДНЫЙ ТОННЕЛЬ", "ЗАХІДНИЙ ТУНЕЛЬ"), GateRegionId = "dlc3.westwaste" },
			new PoiSpec { Id = "blind_wolf", RegionId = "wolfhollow", Kind = PoiKind.HuntingBlind, Pos = new Vector2(250, 950), Yaw = 160, FlatRadius = 6 },

			// ---------------- Goose Lake ----------------
			new PoiSpec { Id = "fisherman_camp", RegionId = "gooselake", Kind = PoiKind.IceFishingCamp, Pos = new Vector2(1440, 1490), Yaw = 15,
				Title = new Names("ICE FISHING SPOT", "РЫБНЫЕ ЛУНКИ", "РИБНІ ЛУНКИ"), TitleZoneSize = 80 },
			new PoiSpec { Id = "lake_resort", RegionId = "gooselake", Kind = PoiKind.LakeResort, Pos = new Vector2(1540, 1885), Yaw = 180, FlatRadius = 62,
				Title = new Names("GOOSE CAMP RESORT", "БАЗА «ГУСИНАЯ»", "БАЗА «ГУСЯЧА»"), TitleZoneSize = 120 },
			new PoiSpec { Id = "fire_tower", RegionId = "gooselake", Kind = PoiKind.FireTower, Pos = new Vector2(2015, 1565), Yaw = 250, FlatRadius = 14,
				Title = new Names("FIRE LOOKOUT", "ПОЖАРНАЯ ВЫШКА", "ПОЖЕЖНА ВИШКА") },
			new PoiSpec { Id = "old_dam", RegionId = "gooselake", Kind = PoiKind.Dam, Pos = new Vector2(1519, 1075), Yaw = 0,
				Title = new Names("OLD DAM", "СТАРАЯ ПЛОТИНА", "СТАРА ГРЕБЛЯ"), TitleZoneSize = 120 },
			new PoiSpec { Id = "sign_lake", RegionId = "gooselake", Kind = PoiKind.Signpost, Pos = new Vector2(1312, 1050), Yaw = 0 },
			new PoiSpec { Id = "car_lake", RegionId = "gooselake", Kind = PoiKind.AbandonedCar, Pos = new Vector2(1118, 1380), Yaw = 5 },

			// ---------------- Kedrovy ----------------
			new PoiSpec { Id = "kedrovy_town", RegionId = "kedrovy", Kind = PoiKind.Town, Pos = new Vector2(2210, 805), Yaw = 0, FlatRadius = 165,
				Title = new Names("KEDROVY", "ПОСЁЛОК КЕДРОВЫЙ", "СЕЛИЩЕ КЕДРОВЕ"), TitleZoneSize = 260 },
			new PoiSpec { Id = "gas_station", RegionId = "kedrovy", Kind = PoiKind.GasStation, Pos = new Vector2(2470, 740), Yaw = 70, FlatRadius = 35,
				Title = new Names("ROADSIDE FUEL STOP", "ЗАПРАВКА У ТРАССЫ", "ЗАПРАВКА БІЛЯ ТРАСИ") },
			new PoiSpec { Id = "car_town", RegionId = "kedrovy", Kind = PoiKind.AbandonedCar, Pos = new Vector2(1960, 892), Yaw = 120 },
			new PoiSpec { Id = "car_town2", RegionId = "kedrovy", Kind = PoiKind.AbandonedCar, Pos = new Vector2(2140, 590), Yaw = 15 },

			// ---------------- Coal Cut ----------------
			new PoiSpec { Id = "mine_yard", RegionId = "coalcut", Kind = PoiKind.MineYard, Pos = new Vector2(2580, 1320), Yaw = 15, FlatRadius = 75,
				Title = new Names("DEEP SHAFT MINE", "ШАХТА «ГЛУБОКАЯ»", "ШАХТА «ГЛИБОКА»"), TitleZoneSize = 140 },
			new PoiSpec { Id = "quarry_pit", RegionId = "coalcut", Kind = PoiKind.Quarry, Pos = new Vector2(2720, 1650), Yaw = 0,
				Title = new Names("OPEN PIT", "КАРЬЕР", "КАР'ЄР"), TitleZoneSize = 280 },
			new PoiSpec { Id = "east_tunnel", RegionId = "coalcut", Kind = PoiKind.CollapsedTunnel, Pos = new Vector2(2962, 1182), Yaw = 98, FlatRadius = 18,
				Title = new Names("EAST TUNNEL", "ВОСТОЧНЫЙ ТОННЕЛЬ", "СХІДНИЙ ТУНЕЛЬ"), GateRegionId = "dlc1.fartaiga" },
			new PoiSpec { Id = "avalanche_pass", RegionId = "coalcut", Kind = PoiKind.AvalancheGate, Pos = new Vector2(2705, 2125), Yaw = 40, FlatRadius = 24,
				Title = new Names("AVALANCHE PASS", "ЛАВИННЫЙ ПЕРЕВАЛ", "ЛАВИННИЙ ПЕРЕВАЛ"), GateRegionId = "dlc2.icerange" },

			// ---------------- Frozen Shore ----------------
			new PoiSpec { Id = "fishing_village", RegionId = "frozenshore", Kind = PoiKind.FishingVillage, Pos = new Vector2(960, 285), Yaw = 180, FlatRadius = 70,
				Title = new Names("FISHERS' STAND", "РЫБАЦКИЙ СТАН", "РИБАЦЬКИЙ СТАН"), TitleZoneSize = 140 },
			new PoiSpec { Id = "lighthouse", RegionId = "frozenshore", Kind = PoiKind.Lighthouse, Pos = new Vector2(2365, 215), Yaw = 200, FlatRadius = 22,
				Title = new Names("NORTHERN LIGHT", "МАЯК «СЕВЕРНЫЙ»", "МАЯК «ПІВНІЧНИЙ»") },
			new PoiSpec { Id = "cannery", RegionId = "frozenshore", Kind = PoiKind.Cannery, Pos = new Vector2(1760, 315), Yaw = 180, FlatRadius = 55,
				Title = new Names("OLD CANNERY", "КОНСЕРВНЫЙ ЗАВОД", "КОНСЕРВНИЙ ЗАВОД"), TitleZoneSize = 110 },
			new PoiSpec { Id = "shipwreck", RegionId = "frozenshore", Kind = PoiKind.Shipwreck, Pos = new Vector2(2690, 110), Yaw = 35,
				Title = new Names("ICEBOUND TRAWLER", "ВМЁРЗШИЙ ТРАУЛЕР", "ВМЕРЗЛИЙ ТРАУЛЕР") },

			// ---------------- Radio Pass ----------------
			new PoiSpec { Id = "radio_station", RegionId = "radiopass", Kind = PoiKind.RadioStation, Pos = new Vector2(1560, 2385), Yaw = 180, FlatRadius = 32,
				Title = new Names("PASS RADIO STATION", "РАДИОСТАНЦИЯ «ПЕРЕВАЛ»", "РАДІОСТАНЦІЯ «ПЕРЕВАЛ»") },
			new PoiSpec { Id = "mountain_hut", RegionId = "radiopass", Kind = PoiKind.MountainHut, Pos = new Vector2(1262, 2135), Yaw = 160, FlatRadius = 20,
				Title = new Names("CLIMBERS' REFUGE", "ПРИЮТ АЛЬПИНИСТА", "ПРИТУЛОК АЛЬПІНІСТА") },

			// ---------------- Deadman's Ridge ----------------
			new PoiSpec { Id = "plane_crash", RegionId = "deadridge", Kind = PoiKind.PlaneCrash, Pos = new Vector2(430, 2172), Yaw = 65, FlatRadius = 30,
				Title = new Names("CRASH SITE", "МЕСТО КРУШЕНИЯ", "МІСЦЕ КАТАСТРОФИ") },
			new PoiSpec { Id = "ice_cave", RegionId = "deadridge", Kind = PoiKind.IceCave, Pos = new Vector2(255, 2340), Yaw = 160, FlatRadius = 16,
				Title = new Names("ICE GROTTO", "ЛЕДЯНОЙ ГРОТ", "КРИЖАНИЙ ГРОТ") },
			new PoiSpec { Id = "weather_station", RegionId = "deadridge", Kind = PoiKind.WeatherStation, Pos = new Vector2(720, 2415), Yaw = 180, FlatRadius = 20,
				Title = new Names("WEATHER STATION", "МЕТЕОСТАНЦИЯ", "МЕТЕОСТАНЦІЯ") },
		};

		public static RegionSpec GetRegion(string id)
		{
			foreach (RegionSpec r in Regions)
			{
				if (r.Id == id) return r;
			}

			return null;
		}

		public static IEnumerable<PoiSpec> PoisOf(string regionId)
		{
			foreach (PoiSpec p in Pois)
			{
				if (p.RegionId == regionId) yield return p;
			}
		}

		public static string RegionSceneName(string regionId) => SceneName + "_" + regionId;

		private static Vector2[] V(params float[] xz)
		{
			var points = new Vector2[xz.Length / 2];
			for (int i = 0; i < points.Length; i++) points[i] = new Vector2(xz[i * 2], xz[i * 2 + 1]);
			return points;
		}
	}
}
