using System.Collections.Generic;
using TLN.Gameplay.Saves;
using UnityEditor;
using UnityEngine;

namespace TLN.Editor.Tools.WorldAtlas
{
	/// <summary>
	/// Shared building kit: materials, unit meshes and primitive helpers.
	/// Everything is created in local space of a root transform so a whole
	/// structure can be yawed and dropped on the ground in one go.
	/// </summary>
	internal sealed class WorldAtlasKit
	{
		public const string Root = "Assets/_Project/Content/World/Atlas";
		public const string MaterialsDir = Root + "/Materials";
		public const string MeshesDir = Root + "/Meshes";

		private const string ContainersDir = "Assets/_Project/Prefabs/Containers/";
		private const string ItemsDir = "Assets/_Project/Prefabs/Items/";
		private const string PropsDir = "Assets/_Project/Prefabs/Environment/Props/";

		public Material WoodLight, WoodDark, WoodRoof, Metal, Glow;
		public Material PaintRed, PaintBlue, PaintGreen, PaintWhite, PaintYellow, PaintGrey;
		public Material Concrete, Brick, Glass, RoofTin, RoofRed, Rust, Snow, Coal, Ice, Canvas, RockMat, Trim, Bone;
		public Material[] HousePaints;

		public Mesh Prism;

		public GameObject Campfire, Bedroll, Crate, Cabinet, Toolbox;
		public GameObject[] Rocks;
		public GameObject Stump, Shrub, DeadTree;

		public readonly Dictionary<GameObject, int> Stats = new Dictionary<GameObject, int>();
		public int ContainerCount, FireCount;

		public static WorldAtlasKit Create()
		{
			var kit = new WorldAtlasKit();
			kit.Load();
			return kit;
		}

		private void Load()
		{
			EnsureFolder(MaterialsDir);
			EnsureFolder(MeshesDir);

			const string legacy = "Assets/_Project/Content/World/Building/Materials/";
			WoodLight = AssetDatabase.LoadAssetAtPath<Material>(legacy + "MAT_Wood_Plank_Light.mat") ?? Mat("Wood_Light", new Color(0.62f, 0.48f, 0.34f));
			WoodDark = AssetDatabase.LoadAssetAtPath<Material>(legacy + "MAT_Wood_Plank_Dark.mat") ?? Mat("Wood_Dark", new Color(0.42f, 0.30f, 0.20f));
			WoodRoof = AssetDatabase.LoadAssetAtPath<Material>(legacy + "MAT_Wood_Roof.mat") ?? Mat("Wood_Roof", new Color(0.24f, 0.17f, 0.12f));
			Metal = AssetDatabase.LoadAssetAtPath<Material>(legacy + "MAT_Metal_Dark.mat") ?? Mat("Metal", new Color(0.23f, 0.25f, 0.27f), 0.7f, 0.5f);
			Glow = AssetDatabase.LoadAssetAtPath<Material>(legacy + "M_Lantern_Glow.mat") ?? Mat("Glow", new Color(1f, 0.85f, 0.5f));

			PaintRed = Mat("Paint_BarnRed", new Color(0.42f, 0.13f, 0.10f));
			PaintBlue = Mat("Paint_FadedBlue", new Color(0.27f, 0.36f, 0.45f));
			PaintGreen = Mat("Paint_PineGreen", new Color(0.24f, 0.33f, 0.25f));
			PaintWhite = Mat("Paint_OldWhite", new Color(0.74f, 0.73f, 0.68f));
			PaintYellow = Mat("Paint_Ochre", new Color(0.66f, 0.52f, 0.26f));
			PaintGrey = Mat("Paint_Grey", new Color(0.45f, 0.46f, 0.46f));
			Concrete = Mat("Concrete", new Color(0.52f, 0.52f, 0.50f), 0f, 0.1f);
			Brick = Mat("Brick", new Color(0.43f, 0.21f, 0.16f), 0f, 0.1f);
			Glass = Mat("Glass_Dark", new Color(0.05f, 0.07f, 0.09f), 0.2f, 0.92f);
			RoofTin = Mat("Roof_Tin", new Color(0.33f, 0.34f, 0.35f), 0.55f, 0.45f);
			RoofRed = Mat("Roof_RedTin", new Color(0.38f, 0.14f, 0.11f), 0.4f, 0.4f);
			Rust = Mat("Rust", new Color(0.36f, 0.19f, 0.11f), 0.35f, 0.25f);
			Snow = Mat("Snow_Cap", new Color(0.90f, 0.93f, 0.97f), 0f, 0.35f);
			Coal = Mat("Coal", new Color(0.07f, 0.07f, 0.075f), 0f, 0.3f);
			Ice = Mat("Ice_Blue", new Color(0.62f, 0.78f, 0.88f), 0f, 0.85f);
			Canvas = Mat("Canvas", new Color(0.44f, 0.41f, 0.30f));
			RockMat = Mat("Rock_Grey", new Color(0.36f, 0.36f, 0.37f), 0f, 0.12f);
			Trim = Mat("Trim_White", new Color(0.82f, 0.81f, 0.78f));
			Bone = Mat("Bone", new Color(0.85f, 0.82f, 0.72f));
			HousePaints = new[] { PaintRed, PaintBlue, PaintGreen, PaintWhite, PaintYellow, PaintGrey, WoodLight };

			Prism = LoadOrCreateMesh("Prism", BuildPrism);

			Campfire = AssetDatabase.LoadAssetAtPath<GameObject>(ItemsDir + "PF_Campfire_Base.prefab");
			Bedroll = AssetDatabase.LoadAssetAtPath<GameObject>(ItemsDir + "PF_Placed_Bedroll.prefab");
			Crate = AssetDatabase.LoadAssetAtPath<GameObject>(ContainersDir + "PF_Container_Crate.prefab");
			Cabinet = AssetDatabase.LoadAssetAtPath<GameObject>(ContainersDir + "PF_Container_Cabinet.prefab");
			Toolbox = AssetDatabase.LoadAssetAtPath<GameObject>(ContainersDir + "PF_Container_Toolbox.prefab");
			Rocks = new[]
			{
				AssetDatabase.LoadAssetAtPath<GameObject>(PropsDir + "Detail_Rock_A.prefab"),
				AssetDatabase.LoadAssetAtPath<GameObject>(PropsDir + "Detail_Rock_B.prefab"),
				AssetDatabase.LoadAssetAtPath<GameObject>(PropsDir + "Detail_Rock_C.prefab"),
			};
			Stump = AssetDatabase.LoadAssetAtPath<GameObject>(PropsDir + "Detail_Stump.prefab");
			Shrub = AssetDatabase.LoadAssetAtPath<GameObject>(PropsDir + "Detail_Shrub_Dead.prefab");
			DeadTree = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Environment/Trees/DeadTree_Grey.prefab");
		}

		// ------------------------------------------------------------------
		// Primitives
		// ------------------------------------------------------------------

		public static GameObject Group(Transform parent, string name, Vector3 localPos, float yaw = 0f)
		{
			var go = new GameObject(name);
			go.transform.SetParent(parent, false);
			go.transform.localPosition = localPos;
			go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
			return go;
		}

		public GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, Vector3 euler = default, bool collider = true)
		{
			return Prim(PrimitiveType.Cube, parent, name, pos, size, mat, euler, collider);
		}

		public GameObject Cyl(Transform parent, string name, Vector3 pos, float diameter, float height, Material mat, Vector3 euler = default, bool collider = true)
		{
			// Unity cylinder is 2 units tall.
			return Prim(PrimitiveType.Cylinder, parent, name, pos, new Vector3(diameter, height * 0.5f, diameter), mat, euler, collider);
		}

		public GameObject Ball(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, Vector3 euler = default, bool collider = true)
		{
			return Prim(PrimitiveType.Sphere, parent, name, pos, size, mat, euler, collider);
		}

		/// <summary>A cylinder lying between two local points (logs, pipes, wires).</summary>
		public GameObject Beam(Transform parent, string name, Vector3 a, Vector3 b, float diameter, Material mat, bool collider = true)
		{
			Vector3 mid = (a + b) * 0.5f;
			Vector3 dir = b - a;
			GameObject go = Prim(PrimitiveType.Cylinder, parent, name, mid, new Vector3(diameter, dir.magnitude * 0.5f, diameter), mat, default, collider);
			go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
			return go;
		}

		/// <summary>A box spanning between two local points (ramps, braces, girders).</summary>
		public GameObject Span(Transform parent, string name, Vector3 a, Vector3 b, float width, float thickness, Material mat, bool collider = true)
		{
			Vector3 dir = b - a;
			GameObject go = Prim(PrimitiveType.Cube, parent, name, (a + b) * 0.5f, new Vector3(width, thickness, dir.magnitude), mat, default, collider);
			go.transform.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
			return go;
		}

		/// <summary>Triangular prism: base width x, apex height y, length z; pivot at base centre.</summary>
		public GameObject PrismPart(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, Vector3 euler = default, bool collider = true)
		{
			var go = new GameObject(name);
			go.transform.SetParent(parent, false);
			go.transform.localPosition = pos;
			go.transform.localRotation = Quaternion.Euler(euler);
			go.transform.localScale = size;
			go.AddComponent<MeshFilter>().sharedMesh = Prism;
			go.AddComponent<MeshRenderer>().sharedMaterial = mat;
			if (collider)
			{
				MeshCollider mc = go.AddComponent<MeshCollider>();
				mc.sharedMesh = Prism;
				mc.convex = true;
			}

			Count(parent);
			return go;
		}

		private GameObject Prim(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, Vector3 euler, bool collider)
		{
			GameObject go = GameObject.CreatePrimitive(type);
			go.name = name;
			go.transform.SetParent(parent, false);
			go.transform.localPosition = pos;
			go.transform.localRotation = Quaternion.Euler(euler);
			go.transform.localScale = scale;
			if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
			if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
			Count(parent);
			return go;
		}

		private void Count(Transform parent)
		{
			Transform root = parent.root;
			Stats.TryGetValue(root.gameObject, out int n);
			Stats[root.gameObject] = n + 1;
		}

		// ------------------------------------------------------------------
		// Gameplay prefabs
		// ------------------------------------------------------------------

		public GameObject Place(GameObject prefab, Transform parent, Vector3 localPos, float yaw, float scale = 1f)
		{
			if (prefab == null) return null;
			var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
			go.transform.localPosition = localPos;
			go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
			if (!Mathf.Approximately(scale, 1f)) go.transform.localScale = Vector3.one * scale;
			PersistentWorldEntity entity = go.GetComponent<PersistentWorldEntity>();
			if (entity != null) entity.EditorConfigureAsSceneObject();
			return go;
		}

		public GameObject Container(Transform parent, Vector3 localPos, float yaw, int kind)
		{
			ContainerCount++;
			GameObject prefab = (kind % 3) switch { 0 => Crate, 1 => Cabinet, _ => Toolbox };
			return Place(prefab, parent, localPos, yaw);
		}

		/// <summary>Iron stove with a working campfire inside.</summary>
		public void Stove(Transform parent, Vector3 localPos, float roofTop)
		{
			FireCount++;
			Box(parent, "Stove", localPos + new Vector3(0f, 0.32f, 0f), new Vector3(0.95f, 0.64f, 0.8f), Metal);
			Cyl(parent, "Stove_Pipe", new Vector3(localPos.x, (0.64f + roofTop + 0.9f) * 0.5f, localPos.z), 0.16f, roofTop + 0.9f - 0.64f, Metal, default, false);
			Place(Campfire, parent, localPos + new Vector3(0f, 0.65f, 0f), 0f, 0.45f);
		}

		public void Rock(Transform parent, Vector3 localPos, float scale, float yaw, int variant)
		{
			GameObject prefab = Rocks[Mathf.Abs(variant) % Rocks.Length];
			if (prefab == null) return;
			var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
			go.transform.localPosition = localPos;
			go.transform.localRotation = Quaternion.Euler(variant * 17f % 30f - 15f, yaw, variant * 23f % 24f - 12f);
			go.transform.localScale = Vector3.one * scale;
		}

		// ------------------------------------------------------------------
		// Assets
		// ------------------------------------------------------------------

		private static Material Mat(string name, Color color, float metallic = 0f, float smoothness = 0.18f)
		{
			string path = MaterialsDir + "/MAT_Atlas_" + name + ".mat";
			Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
			if (m != null) return m;

			m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
			m.SetColor("_BaseColor", color);
			m.SetFloat("_Metallic", metallic);
			m.SetFloat("_Smoothness", smoothness);
			m.enableInstancing = true;
			AssetDatabase.CreateAsset(m, path);
			return m;
		}

		public static Material TerrainMaterial()
		{
			string path = MaterialsDir + "/MAT_Atlas_Terrain.mat";
			Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
			if (m != null) return m;
			m = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit"));
			m.enableInstancing = true;
			AssetDatabase.CreateAsset(m, path);
			return m;
		}

		public static Material TexturedMaterial(string name, string texturePath, Color tint, Vector2 tiling)
		{
			string path = MaterialsDir + "/MAT_Atlas_" + name + ".mat";
			Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
			if (m == null)
			{
				m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
				AssetDatabase.CreateAsset(m, path);
			}

			var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
			m.SetTexture("_BaseMap", tex);
			m.SetColor("_BaseColor", tint);
			m.SetTextureScale("_BaseMap", tiling);
			m.SetFloat("_Smoothness", 0.25f);
			EditorUtility.SetDirty(m);
			return m;
		}

		private static Mesh LoadOrCreateMesh(string name, System.Func<Mesh> build)
		{
			string path = MeshesDir + "/MESH_Atlas_" + name + ".asset";
			Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
			if (mesh != null) return mesh;
			mesh = build();
			mesh.name = name;
			AssetDatabase.CreateAsset(mesh, path);
			return mesh;
		}

		private static Mesh BuildPrism()
		{
			Vector3 l0 = new Vector3(-0.5f, 0f, -0.5f), r0 = new Vector3(0.5f, 0f, -0.5f), t0 = new Vector3(0f, 1f, -0.5f);
			Vector3 l1 = new Vector3(-0.5f, 0f, 0.5f), r1 = new Vector3(0.5f, 0f, 0.5f), t1 = new Vector3(0f, 1f, 0.5f);
			var v = new List<Vector3>();
			var uv = new List<Vector2>();
			var tris = new List<int>();

			void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
			{
				int i = v.Count;
				v.Add(a); v.Add(b); v.Add(c); v.Add(d);
				uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
				tris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
			}

			void Tri(Vector3 a, Vector3 b, Vector3 c)
			{
				int i = v.Count;
				v.Add(a); v.Add(b); v.Add(c);
				uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(0.5f, 1));
				tris.AddRange(new[] { i, i + 1, i + 2 });
			}

			Quad(l0, l1, t1, t0); // left slope
			Quad(r1, r0, t0, t1); // right slope
			Quad(l1, l0, r0, r1); // bottom
			Tri(l0, t0, r0);      // front gable (-z)
			Tri(r1, t1, l1);      // back gable (+z)

			var mesh = new Mesh();
			mesh.SetVertices(v);
			mesh.SetUVs(0, uv);
			mesh.SetTriangles(tris, 0);
			mesh.RecalculateNormals();
			mesh.RecalculateTangents();
			mesh.RecalculateBounds();
			return mesh;
		}

		public static void EnsureFolder(string folder)
		{
			string[] parts = folder.Split('/');
			string current = parts[0];
			for (int i = 1; i < parts.Length; i++)
			{
				string next = current + "/" + parts[i];
				if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
				current = next;
			}
		}
	}
}
