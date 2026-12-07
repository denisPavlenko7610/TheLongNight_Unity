using System;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using TLN.Application.Saves;
using TLN.Core.Logging;

namespace TLN.Infrastructure.Saves
{
	public sealed class JsonSaveRepository : ISaveRepository
	{
		private const int DefaultSlotCount = 3;
		private const string SaveFolderName = "Saves";
		private const string SaveFileFormat = "slot_{0}.json";

		private readonly object _ioLock = new();
		private readonly string _injectedSaveDirectory;
		private string _saveDirectory;

		private static readonly JsonSerializerSettings SerializerSettings =
			new()
			{
				Formatting = Formatting.Indented,
				MissingMemberHandling = MissingMemberHandling.Ignore,
				NullValueHandling = NullValueHandling.Include,
				DateParseHandling = DateParseHandling.None
			};

		[VContainer.Inject]
		public JsonSaveRepository() { }

		public JsonSaveRepository(string saveDirectory)
		{
			_injectedSaveDirectory = saveDirectory;
		}

		public int SlotCount => DefaultSlotCount;

		public bool SaveExists(int slotId)
		{
			lock (_ioLock)
			{
				return IsValidSlot(slotId) &&
					(File.Exists(GetSlotPath(slotId)) || File.Exists(GetSlotPath(slotId) + ".bak"));
			}
		}

		public void PrepareForBackgroundAccess()
		{
			lock (_ioLock)
			{
				EnsureSaveDirectoryPath();
			}
		}

		public GameSaveData Load(int slotId)
		{
			return TryLoad(slotId, out GameSaveData data, out _) ? data : null;
		}

		public bool TryLoad(int slotId, out GameSaveData data, out SaveLoadStatus status)
		{
			lock (_ioLock)
			{
				data = null;

				if (!IsValidSlot(slotId))
				{
					status = SaveLoadStatus.Missing;
					return false;
				}

				string path = GetSlotPath(slotId);
				LoadAttempt primary = LoadFile(path);

				// A save from a newer game version is never replaced by an older backup:
				// the next checkpoint would overwrite the newer data.
				if (primary.Status == SaveLoadStatus.NewerThanGame)
				{
					status = SaveLoadStatus.NewerThanGame;
					return false;
				}

				if (primary.Data != null)
				{
					data = primary.Data;
					status = primary.Status;
					return true;
				}

				LoadAttempt backup = LoadFile(path + ".bak");

				if (backup.Data != null)
				{
					data = backup.Data;
					status = backup.Status;
					return true;
				}

				status = backup.Status == SaveLoadStatus.NewerThanGame
					? SaveLoadStatus.NewerThanGame
					: primary.Status == SaveLoadStatus.Corrupted || backup.Status == SaveLoadStatus.Corrupted
						? SaveLoadStatus.Corrupted
						: SaveLoadStatus.Missing;

				return false;
			}
		}

		private static LoadAttempt LoadFile(string path)
		{
			if (!File.Exists(path))
			{
				return new LoadAttempt(null, SaveLoadStatus.Missing);
			}

			try
			{
				string json = File.ReadAllText(path);

				if (string.IsNullOrWhiteSpace(json))
				{
					return new LoadAttempt(null, SaveLoadStatus.Corrupted);
				}

				GameSaveData data = JsonConvert.DeserializeObject<GameSaveData>(json, SerializerSettings);

				if (data == null)
				{
					QuarantineCorruptFile(path);
					return new LoadAttempt(null, SaveLoadStatus.Corrupted);
				}

				if (data.version > GameSaveData.CurrentVersion)
				{
					TLNLogger.LogError(
						$"Save file {path} has data version {data.version}, " +
						$"but this game supports up to {GameSaveData.CurrentVersion}. The file is left untouched."
					);

					return new LoadAttempt(null, SaveLoadStatus.NewerThanGame);
				}

				data.NormalizeAfterLoad();

				return new LoadAttempt(data, SaveLoadStatus.Loaded);
			}
			catch (Exception exception)
			{
				TLNLogger.LogError($"Failed to load save file {path}. {exception}");
				QuarantineCorruptFile(path);

				return new LoadAttempt(null, SaveLoadStatus.Corrupted);
			}
		}

		/// <summary>Copies an unreadable save aside once, so a later save cannot destroy the evidence.</summary>
		private static void QuarantineCorruptFile(string path)
		{
			try
			{
				string corruptPath = path + ".corrupt";

				if (!File.Exists(corruptPath))
				{
					File.Copy(path, corruptPath, false);
				}
			}
			catch (Exception exception)
			{
				TLNLogger.LogWarning($"Could not preserve unreadable save file: {path}. {exception}");
			}
		}

		private readonly struct LoadAttempt
		{
			public GameSaveData Data { get; }
			public SaveLoadStatus Status { get; }

			public LoadAttempt(GameSaveData data, SaveLoadStatus status)
			{
				Data = data;
				Status = status;
			}
		}

		public void Save(GameSaveData data)
		{
			lock (_ioLock)
			{
				if (data == null)
				{
					return;
				}

				if (!IsValidSlot(data.slotId))
				{
					throw new ArgumentOutOfRangeException(nameof(data.slotId), data.slotId, "Invalid save slot.");
				}

				data.NormalizeAfterLoad();

				Directory.CreateDirectory(EnsureSaveDirectoryPath());

				string json = JsonConvert.SerializeObject(data, SerializerSettings);

				string path = GetSlotPath(data.slotId);
				string temporaryPath = path + ".tmp";

				File.WriteAllText(temporaryPath, json);

				if (File.Exists(path))
				{
					File.Replace(temporaryPath, path, path + ".bak");
				}
				else
				{
					File.Move(temporaryPath, path);
				}
			}
		}

		public bool TryGetMostRecentSlot(out int slotId)
		{
			slotId = 0;

			DateTime bestTime = DateTime.MinValue;

			for (int currentSlot = 1; currentSlot <= SlotCount; currentSlot++)
			{
				GameSaveData data = Load(currentSlot);

				if (data == null)
				{
					continue;
				}

				if (!DateTime.TryParse(
						data.savedAtUtc,
						CultureInfo.InvariantCulture,
						DateTimeStyles.RoundtripKind,
						out DateTime savedAtUtc
					))
				{
					continue;
				}

				if (savedAtUtc <= bestTime)
				{
					continue;
				}

				bestTime = savedAtUtc;
				slotId = currentSlot;
			}

			return slotId > 0;
		}

		public bool Delete(int slotId)
		{
			lock (_ioLock)
			{
				if (!IsValidSlot(slotId))
				{
					return false;
				}

				bool deletedSlot = DeleteFileIfExists(GetSlotPath(slotId));
				bool deletedTemporarySlot = DeleteFileIfExists(GetSlotPath(slotId) + ".tmp");
				bool deletedBackupSlot = DeleteFileIfExists(GetSlotPath(slotId) + ".bak");

				return deletedSlot || deletedTemporarySlot || deletedBackupSlot;
			}
		}

		private static bool DeleteFileIfExists(string path)
		{
			if (string.IsNullOrWhiteSpace(path))
			{
				return false;
			}

			if (!File.Exists(path))
			{
				return false;
			}

			try
			{
				File.Delete(path);
				return true;
			}
			catch (Exception exception)
			{
				TLNLogger.LogError($"Failed to delete save file: {path}. {exception}");
				return false;
			}
		}

		private bool IsValidSlot(int slotId)
		{
			return slotId >= 1 && slotId <= SlotCount;
		}

		private string GetSlotPath(int slotId)
		{
			string fileName = string.Format(SaveFileFormat, slotId);

			return Path.Combine(EnsureSaveDirectoryPath(), fileName);
		}

		private string EnsureSaveDirectoryPath()
		{
			if (!string.IsNullOrWhiteSpace(_saveDirectory))
			{
				return _saveDirectory;
			}

			if (!string.IsNullOrWhiteSpace(_injectedSaveDirectory))
			{
				_saveDirectory = _injectedSaveDirectory;
			}
			else
			{
				_saveDirectory = Path.Combine(
					UnityEngine.Application.persistentDataPath,
					SaveFolderName
				);
			}

			return _saveDirectory;
		}
	}
}