using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using TLN.Application.Editions;
using TLN.Gameplay.World;
using TLN.Gameplay.World.Streaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using D = TLN.Editor.Tools.WorldAtlas.WorldAtlasDesign;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace TLN.Editor.Tools.WorldAtlas
{
	/// <summary>
	/// Builds the Northreach open world from WorldAtlasDesign:
	///  - World_Northreach.unity: systems (copied from World.unity), terrain tiles,
	///    railway, bridges, power lines, horizon, wildlife zones, spawn.
	///  - World_Northreach_&lt;region&gt;.unity: every POI of a region, streamed by distance.
	///  - Region definition (base.northreach), localisation, build settings, map image.
	/// Re-running rebuilds everything that starts with "Atlas_" and the region scenes.
	/// </summary>
	public static class WorldAtlasBuilder
	{
		private const string SourceWorldScene = "Assets/_Project/Scenes/World/World.unity";
		private const string ScenesDir = "Assets/_Project/Scenes/World/Northreach";
		private const string DataDir = WorldAtlasKit.Root + "/" + D.AtlasId;
		private const string RegionAssetPath = "Assets/_Project/Config/Regions/Region_Northreach.asset";
		private const string CatalogPath = "Assets/_Project/Config/Editions/GameContentCatalog.asset";

		private static string MainScenePath => "Assets/_Project/Scenes/World/" + D.SceneName + ".unity";
		private static string RegionScenePath(string regionId) => ScenesDir + "/" + D.RegionSceneName(regionId) + ".unity";

		internal static string PoiKey(PoiSpec poi) => "location.nr." + poi.Id;
		private static string RegionKey(RegionSpec region) => "region.nr." + region.Id;

		[MenuItem("TLN/World Atlas/Build Northreach (full)")]
		public static void BuildAll()
		{
			if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

			var log = new List<string>();
			var watch = Stopwatch.StartNew();

			try
			{
				void Progress(string step, float t)
				{
					EditorUtility.DisplayProgressBar("World Atlas: " + D.AtlasId, step, t);
				}

				WorldAtlasKit.EnsureFolder(ScenesDir);
				WorldAtlasKit.EnsureFolder(DataDir);

				var field = new WorldAtlasField();
				field.Build(Progress);
				log.Add($"field built in {watch.Elapsed.TotalSeconds:0.0}s; lakes: {string.Join(", ", field.LakeLevels.Select(p => p.Key + "=" + p.Value.ToString("0.0")))}; bridges: {field.Bridges.Count}");

				WorldAtlasKit kit = WorldAtlasKit.Create();
				var pois = new WorldAtlasPois(kit, field);

				// ---------------- Main scene ----------------
				Progress("Main scene", 0.68f);
				Scene main = OpenMainScene(log);
				CleanMainScene(main, log);

				GameObject terrain = WorldAtlasTerrain.Build(field, DataDir + "/Terrain", Progress, out int trees);
				log.Add("terrain: " + D.TilesX + "x" + D.TilesZ + " tiles, " + D.Width + "x" + D.Depth + " m, scatter instances: " + trees);

				Progress("Railway and bridges", 0.91f);
				WorldAtlasInfra.BuildRail(field, kit, DataDir + "/MESH_" + D.AtlasId + "_Rail.asset");
				WorldAtlasInfra.BuildRoadside(field, kit, pois.Structures);
				WorldAtlasInfra.BuildHorizon(field, kit, DataDir + "/MESH_" + D.AtlasId + "_Horizon.asset");

				PlaceSpawnAndWildlife(main, field, log);
				ConfigureStreaming(main, field, log);
				MarkStatic(main);
				EditorSceneManager.MarkSceneDirty(main);
				EditorSceneManager.SaveScene(main);

				// ---------------- Region scenes ----------------
				var regionScenes = new List<string>();
				int r = 0;
				foreach (RegionSpec region in D.Regions)
				{
					Progress("Region " + region.Id, 0.93f + 0.05f * r++ / D.Regions.Length);
					regionScenes.Add(BuildRegionScene(region, pois, kit, log));
				}

				SceneManager.SetActiveScene(main);

				// ---------------- Data ----------------
				AddLocalisation(log);
				ConfigureRegionDefinition(regionScenes, log);
				ConfigureBuildSettings(regionScenes, log);
				string mapPath = DataDir + "/Map_" + D.AtlasId + ".png";
				WorldAtlasInfra.WriteMap(field, mapPath);
				AssetDatabase.ImportAsset(mapPath);

				log.Add($"containers: {kit.ContainerCount}, fires: {kit.FireCount}");
				log.Add($"done in {watch.Elapsed.TotalSeconds:0.0}s");
				AssetDatabase.SaveAssets();
				EditorSceneManager.SaveScene(main);
			}
			catch (Exception e)
			{
				log.Add("ERROR " + e);
				Debug.LogException(e);
			}
			finally
			{
				EditorUtility.ClearProgressBar();
				Debug.Log("[WorldAtlas] Build report:\n" + string.Join("\n", log));
			}
		}

		[MenuItem("TLN/World Atlas/Open Northreach (all regions)")]
		public static void OpenAll()
		{
			if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
			EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
			foreach (RegionSpec region in D.Regions)
			{
				string path = RegionScenePath(region.Id);
				if (System.IO.File.Exists(path)) EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
			}
		}

		// ------------------------------------------------------------------
		// Main scene
		// ------------------------------------------------------------------

		private static Scene OpenMainScene(List<string> log)
		{
			if (!System.IO.File.Exists(MainScenePath))
			{
				AssetDatabase.CopyAsset(SourceWorldScene, MainScenePath);
				log.Add("main scene created from " + SourceWorldScene);
			}

			return EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
		}

		private static void CleanMainScene(Scene scene, List<string> log)
		{
			foreach (GameObject root in scene.GetRootGameObjects())
			{
				if (root.name.StartsWith("Atlas_") || root.name == "RegionProps" || root.name == "SpawnCampTitleZone")
				{
					Object.DestroyImmediate(root);
				}
			}

			foreach (string legacy in new[] { "WorldRoot/Environment/TerrainContainer", "WorldRoot/Environment/BackdropTerrain", "WorldRoot/Environment/RailRoadSpline" })
			{
				GameObject go = Find(scene, legacy);
				if (go != null)
				{
					Object.DestroyImmediate(go);
					log.Add("removed legacy " + legacy);
				}
			}

			GameObject zones = Find(scene, "WorldRoot/Zones");
			if (zones != null) zones.SetActive(false);
		}

		private static void PlaceSpawnAndWildlife(Scene scene, WorldAtlasField f, List<string> log)
		{
			PoiSpec camp = D.Pois.First(p => p.Kind == PoiKind.StartCamp);
			Vector2 c = f.PoiPos(camp);
			Vector3 Ground(float x, float z, float up) => new Vector3(x, f.Sample(x, z) + up, z);

			GameObject spawns = Find(scene, "WorldRoot/PlayerSpawnPoints");
			if (spawns != null)
			{
				spawns.transform.position = Ground(c.x, c.y, 0f);
				for (int i = 0; i < spawns.transform.childCount; i++)
				{
					float a = i * Mathf.PI * 0.5f + 0.4f;
					Transform t = spawns.transform.GetChild(i);
					t.position = Ground(c.x + Mathf.Cos(a) * 4.5f, c.y + Mathf.Sin(a) * 4.5f, 0.15f);
					t.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Cos(a), 0f, -Mathf.Sin(a)));
				}

				log.Add("player spawn points moved to " + camp.Id);
			}

			GameObject spawner = Find(scene, "WorldRoot/Systems/RandomWorldSpawner");
			if (spawner != null)
			{
				spawner.transform.position = Ground(c.x, c.y, 0f);
				TuneSpawner(spawner);
			}

			GameObject items = Find(scene, "WorldRoot/Environment/Items") ?? Find(scene, "WorldRoot/Environment/StartCampItems");
			if (items != null)
			{
				bool first = items.name == "Items";
				Vector3 offset = first ? new Vector3(c.x - 8f, 0f, c.y - 12f) : Vector3.zero;
				foreach (Transform child in items.transform)
				{
					Vector3 p = child.position + offset;
					child.position = Ground(p.x, p.z, 0.35f);
				}

				items.name = "StartCampItems";
			}

			// Wildlife zones: clones of the original zone templates.
			GameObject zones = Find(scene, "WorldRoot/Zones");
			var wild = new GameObject("Atlas_Wildlife");
			if (zones != null)
			{
				GameObject wolf = zones.transform.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("Wolf"))?.gameObject;
				GameObject rabbit = zones.transform.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("Rabbit"))?.gameObject;
				GameObject stick = zones.transform.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("Stick"))?.gameObject;

				void Zone(GameObject template, string name, float x, float z)
				{
					if (template == null) return;
					GameObject clone = Object.Instantiate(template, wild.transform);
					clone.name = name;
					clone.SetActive(true);
					clone.transform.position = Ground(x, z, 0f);
					TuneSpawner(clone);
				}

				Zone(wolf, "Wolves_WolfHollow", 300f, 680f);
				Zone(wolf, "Wolves_WolfHollow_North", 230f, 960f);
				Zone(wolf, "Wolves_DeadmansRidge", 520f, 2120f);
				Zone(wolf, "Wolves_CoalCut", 2430f, 1720f);
				Zone(wolf, "Wolves_RadioPass", 1380f, 2040f);
				Zone(wolf, "Wolves_LakeEast", 1820f, 1300f);

				Zone(rabbit, "Rabbits_Valley", 640f, 1360f);
				Zone(rabbit, "Rabbits_Valley_North", 520f, 1780f);
				Zone(rabbit, "Rabbits_LakeWest", 1180f, 1560f);
				Zone(rabbit, "Rabbits_LakeNorth", 1760f, 1790f);
				Zone(rabbit, "Rabbits_Kedrovy", 1980f, 680f);
				Zone(rabbit, "Rabbits_Shore", 1200f, 380f);
				Zone(rabbit, "Rabbits_Shore_East", 2600f, 420f);

				foreach (RegionSpec region in D.Regions)
				{
					Zone(stick, "Sticks_" + region.Id, region.Center.x + 40f, region.Center.y - 30f);
				}

				Zone(stick, "Sticks_StartCamp", c.x + 25f, c.y + 10f);
				log.Add("wildlife zones: " + wild.transform.childCount);
			}
		}

		private static void TuneSpawner(GameObject go)
		{
			var spawner = go.GetComponent<RandomWorldSpawner>();
			if (spawner == null) return;
			var so = new SerializedObject(spawner);
			SerializedProperty start = so.FindProperty("_rayStartHeight");
			SerializedProperty dist = so.FindProperty("_rayDistance");
			if (start != null) start.floatValue = 150f;
			if (dist != null) dist.floatValue = 400f;
			so.ApplyModifiedPropertiesWithoutUndo();
		}

		private static void ConfigureStreaming(Scene scene, WorldAtlasField f, List<string> log)
		{
			WorldStreamingController controller = scene.GetRootGameObjects()
				.SelectMany(g => g.GetComponentsInChildren<WorldStreamingController>(true)).FirstOrDefault();
			if (controller == null)
			{
				log.Add("ERROR: WorldStreamingController not found");
				return;
			}

			var so = new SerializedObject(controller);
			SerializedProperty locations = so.FindProperty("_locations");
			locations.arraySize = D.Regions.Length;
			for (int i = 0; i < D.Regions.Length; i++)
			{
				RegionSpec region = D.Regions[i];
				List<PoiSpec> list = D.PoisOf(region.Id).ToList();
				Vector2 sum = Vector2.zero;
				float ySum = 0f;
				foreach (PoiSpec p in list)
				{
					sum += f.PoiPos(p);
					ySum += f.PoiGround[p.Id];
				}

				Vector2 center = sum / Mathf.Max(1, list.Count);
				float radius = 0f;
				foreach (PoiSpec p in list) radius = Mathf.Max(radius, Vector2.Distance(center, f.PoiPos(p)) + WorldAtlasTerrain.PoiClearRadius(p));
				radius += 320f;

				SerializedProperty e = locations.GetArrayElementAtIndex(i);
				e.FindPropertyRelative("_sceneName").stringValue = D.RegionSceneName(region.Id);
				e.FindPropertyRelative("_center").vector3Value = new Vector3(center.x, ySum / Mathf.Max(1, list.Count), center.y);
				e.FindPropertyRelative("_loadRadius").floatValue = radius;
				e.FindPropertyRelative("_unloadRadius").floatValue = radius + 140f;
				e.FindPropertyRelative("_keepLoaded").boolValue = false;
				log.Add($"stream {region.Id}: center {center}, load {radius:0}");
			}

			so.ApplyModifiedPropertiesWithoutUndo();
		}

		private static void MarkStatic(Scene scene)
		{
			foreach (GameObject root in scene.GetRootGameObjects())
			{
				if (root.name != "Atlas_Rail" && root.name != "Atlas_Roadside") continue;
				foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
				{
					GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ContributeGI);
				}
			}
		}

		// ------------------------------------------------------------------
		// Region scenes
		// ------------------------------------------------------------------

		private static string BuildRegionScene(RegionSpec region, WorldAtlasPois pois, WorldAtlasKit kit, List<string> log)
		{
			string path = RegionScenePath(region.Id);
			Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
			SceneManager.SetActiveScene(scene);

			var root = new GameObject("Region_" + region.Id);
			int count = 0;
			foreach (PoiSpec poi in D.PoisOf(region.Id))
			{
				pois.Build(poi, root.transform);
				count++;
			}

			int containers = 0;
			foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
			{
				GameObject go = t.gameObject;
				bool gameplay = go.GetComponent<MonoBehaviour>() != null && !(go.GetComponent<LocationTitleZone>() != null);
				if (PrefabUtility.IsPartOfPrefabInstance(go))
				{
					containers += PrefabUtility.IsOutermostPrefabInstanceRoot(go) ? 1 : 0;
					continue;
				}

				if (!gameplay && go.GetComponent<ContentGate>() == null && go.GetComponentInParent<ContentGate>() == null)
				{
					GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ContributeGI);
				}
			}

			EditorSceneManager.SaveScene(scene, path);
			EditorSceneManager.CloseScene(scene, true);
			log.Add($"region {region.Id}: {count} POIs, {containers} prefab instances -> {path}");
			return D.RegionSceneName(region.Id);
		}

		// ------------------------------------------------------------------
		// Data assets
		// ------------------------------------------------------------------

		private static void AddLocalisation(List<string> log)
		{
			const string dir = "Assets/_Project/Localization/StringTables/UI/";
			var shared = AssetDatabase.LoadAssetAtPath<SharedTableData>(dir + "UI Shared Data.asset");
			if (shared == null)
			{
				log.Add("WARNING: UI shared string table not found, titles not localised");
				return;
			}

			var tables = new Dictionary<int, StringTable>();
			string[] files = { "UI_en", "UI_ru", "UI_uk" };
			for (int i = 0; i < files.Length; i++)
			{
				var table = AssetDatabase.LoadAssetAtPath<StringTable>(dir + files[i] + ".asset");
				if (table != null) tables[i] = table;
			}

			var entries = new Dictionary<string, Names>();
			foreach (PoiSpec poi in D.Pois)
			{
				if (poi.Title != null) entries[PoiKey(poi)] = poi.Title;
			}

			foreach (RegionSpec region in D.Regions) entries[RegionKey(region)] = region.Title;
			foreach (var slot in D.DlcSlots) entries["region.nr." + slot.RegionId] = slot.Title;
			entries["region.nr.world"] = D.WorldTitle;

			foreach (KeyValuePair<string, Names> pair in entries)
			{
				SharedTableData.SharedTableEntry entry = shared.GetEntry(pair.Key) ?? shared.AddKey(pair.Key);
				string[] values = { pair.Value.En, pair.Value.Ru, pair.Value.Uk };
				foreach (KeyValuePair<int, StringTable> t in tables)
				{
					t.Value.AddEntry(entry.Id, values[t.Key]);
					EditorUtility.SetDirty(t.Value);
				}
			}

			EditorUtility.SetDirty(shared);
			log.Add("localisation keys: " + entries.Count);
		}

		private static void ConfigureRegionDefinition(List<string> regionScenes, List<string> log)
		{
			var def = AssetDatabase.LoadAssetAtPath<RegionDefinition>(RegionAssetPath);
			if (def == null)
			{
				def = ScriptableObject.CreateInstance<RegionDefinition>();
				AssetDatabase.CreateAsset(def, RegionAssetPath);
			}

			var so = new SerializedObject(def);
			so.FindProperty("_regionId").stringValue = D.RegionId;
			so.FindProperty("_packId").stringValue = ContentPackIds.Base;
			so.FindProperty("_sceneName").stringValue = D.SceneName;
			so.FindProperty("_fallbackDisplayName").stringValue = D.WorldTitle.En;
			SerializedProperty additive = so.FindProperty("_additiveSceneNames");
			additive.arraySize = regionScenes.Count;
			for (int i = 0; i < regionScenes.Count; i++) additive.GetArrayElementAtIndex(i).stringValue = regionScenes[i];
			so.ApplyModifiedPropertiesWithoutUndo();

			var catalog = AssetDatabase.LoadAssetAtPath<GameContentCatalog>(CatalogPath);
			if (catalog != null)
			{
				var cso = new SerializedObject(catalog);
				SerializedProperty regions = cso.FindProperty("_regions");
				bool present = false;
				for (int i = 0; i < regions.arraySize; i++)
				{
					if (regions.GetArrayElementAtIndex(i).objectReferenceValue == def) present = true;
				}

				if (!present)
				{
					regions.arraySize++;
					regions.GetArrayElementAtIndex(regions.arraySize - 1).objectReferenceValue = def;
				}

				cso.FindProperty("_defaultRegionId").stringValue = D.RegionId;
				cso.ApplyModifiedPropertiesWithoutUndo();
				EditorUtility.SetDirty(catalog);
				log.Add("catalog: region " + D.RegionId + " registered as default");
			}

			EditorUtility.SetDirty(def);
		}

		private static void ConfigureBuildSettings(List<string> regionScenes, List<string> log)
		{
			var scenes = EditorBuildSettings.scenes.ToList();
			void Ensure(string path)
			{
				if (scenes.Any(s => s.path == path)) return;
				scenes.Add(new EditorBuildSettingsScene(path, true));
			}

			Ensure(MainScenePath);
			foreach (RegionSpec region in D.Regions) Ensure(RegionScenePath(region.Id));
			EditorBuildSettings.scenes = scenes.ToArray();
			log.Add("build settings: " + scenes.Count + " scenes");
		}

		// ------------------------------------------------------------------
		// Helpers
		// ------------------------------------------------------------------

		private static GameObject Find(Scene scene, string path)
		{
			string[] parts = path.Split('/');
			GameObject root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == parts[0]);
			if (root == null) return null;
			Transform t = root.transform;
			for (int i = 1; i < parts.Length && t != null; i++) t = t.Find(parts[i]);
			return t != null ? t.gameObject : null;
		}
	}
}
