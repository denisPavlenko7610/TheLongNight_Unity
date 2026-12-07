using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TLN.Editor.Tools.WorldAtlas
{
	internal static class WorldAtlasProbe
	{
		private static float Ground(Vector3 p)
		{
			Terrain t = null;
			foreach (Terrain c in Terrain.activeTerrains)
			{
				Vector3 o = c.transform.position, s = c.terrainData.size;
				if (p.x >= o.x && p.x <= o.x + s.x && p.z >= o.z && p.z <= o.z + s.z) { t = c; break; }
			}
			return t == null ? float.NaN : t.SampleHeight(p) + t.transform.position.y;
		}

		[MenuItem("TLN/World Atlas/Debug/Audit POIs")]
		private static void Audit()
		{
			var sb = new StringBuilder("AUDIT\n");
			for (int si = 0; si < SceneManager.sceneCount; si++)
			{
				Scene sc = SceneManager.GetSceneAt(si);
				foreach (GameObject root in sc.GetRootGameObjects())
				foreach (Transform poi in root.GetComponentsInChildren<Transform>(true))
				{
					if (!poi.name.StartsWith("POI_")) continue;
					var lines = new List<string>();
					foreach (Renderer r in poi.GetComponentsInChildren<Renderer>(true))
					{
						if (r is ParticleSystemRenderer) continue;
						Bounds b = r.bounds;
						float g = Ground(b.center);
						float big = Mathf.Max(b.size.x, b.size.y, b.size.z);
						string path = r.transform.parent != null ? r.transform.parent.name + "/" + r.name : r.name;
						if (big > 16f) lines.Add($"  BIG {path} size={b.size:F1}");
						if (!float.IsNaN(g) && b.max.y < g - 0.05f) lines.Add($"  BURIED {path} top={b.max.y:F1} ground={g:F1}");
						if (!float.IsNaN(g) && b.min.y > g + 3f && !r.name.Contains("Roof") && !r.name.Contains("Wire")) lines.Add($"  FLOAT {path} bottom={b.min.y:F1} ground={g:F1}");
					}
					if (lines.Count > 0)
					{
						sb.AppendLine(poi.name + " (" + lines.Count + ")");
						for (int i = 0; i < Mathf.Min(lines.Count, 25); i++) sb.AppendLine(lines[i]);
					}
				}
			}
			System.IO.File.WriteAllText("Temp/atlas_audit.txt", sb.ToString());
			Debug.Log("AUDIT written");
		}

		[MenuItem("TLN/World Atlas/Debug/Probe Terrain")]
		private static void ProbeTerrain()
		{
			var sb = new StringBuilder("TERRAINS\n");
			foreach (Terrain t in Terrain.activeTerrains) sb.AppendLine($"{t.name} pos={t.transform.position} size={t.terrainData.size} scene={t.gameObject.scene.name}");
			foreach (Vector2 c in new[] { new Vector2(135, 560), new Vector2(665, 1955), new Vector2(1519, 1075) })
			{
				sb.AppendLine("around " + c);
				for (int dz = -20; dz <= 20; dz += 5)
				{
					for (int dx = -20; dx <= 20; dx += 5) sb.Append(Ground(new Vector3(c.x + dx, 0, c.y + dz)).ToString("F0").PadLeft(5));
					sb.AppendLine();
				}
			}
			System.IO.File.WriteAllText("Temp/atlas_terrain.txt", sb.ToString());
		}
	}
}
