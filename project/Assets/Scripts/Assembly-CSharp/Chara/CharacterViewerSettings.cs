using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEngine;

namespace Chara
{
	/// <summary>
	/// Runtime data container used by the character viewer. The original game stores
	/// this information inside ScriptableObject assets; for the tooling project we
	/// rebuild the data at runtime from the extracted XML databases that live in the
	/// unified-astra-data repository.
	/// </summary>
	[Serializable]
	public class CharacterViewerSettings : ScriptableObject
	{
		private const string DefaultDataFolderName = "unified-astra-data";
		private const string PersonFileName = "Person.xml";
		private const string AnimsetFileName = "AnimSet.xml";

		[Tooltip("Display preset identifier. The original tool uses this to bookmark favourite combinations.")]
		public string PresetName = "Default";

		[Range(0, 3)]
		public int AocType;

		[Tooltip("Animation set identifiers applied to the character.")]
		public string[] Animset = Array.Empty<string>();

		public string WeaponName = string.Empty;
		public string DressName = string.Empty;
		public string[] AccessoryNames = Array.Empty<string>();
		public Color[] Colors = Array.Empty<Color>();
		public float[] Scales = Array.Empty<float>();
		public int LightDegree = 250;
		public float AnimSpeed = 1f;
		public Vector3 FreeCameraPos = Vector3.zero;
		public Vector3 FreeCameraRot = Vector3.zero;
		public int CameraType;
		public int EyeTarget;

		[SerializeField] private string m_Comment = string.Empty;
		[SerializeField] private bool m_NeedRefresh;
		[SerializeField] private bool m_HeavyEdit;

		public string Comment
		{
			get => m_Comment;
			set => m_Comment = value ?? string.Empty;
		}

		public bool NeedRefresh
		{
			get => m_NeedRefresh;
			set => m_NeedRefresh = value;
		}

		public bool HeavyEdit
		{
			get => m_HeavyEdit;
			set => m_HeavyEdit = value;
		}

		public static readonly string[] ColorNameList =
		{
			"Hair",
			"Skin",
			"Mask 100",
			"Mask 075",
			"Mask 050",
			"Mask 025"
		};

		public static readonly string[] ScaleNameList =
		{
			"Scale All",
			"Scale Head",
			"Scale Neck",
			"Scale Torso",
			"Scale Shoulders",
			"Scale Arms",
			"Scale Hands",
			"Scale Legs",
			"Scale Feet",
			"Volume Arms",
			"Volume Legs",
			"Volume Bust",
			"Volume Abdomen",
			"Volume Torso"
		};

		public static readonly string[] LookTargetList =
		{
			"None",
			"Main Camera",
			"Custom"
		};

		public static readonly string[] CameraTypeList =
		{
			"Orbit",
			"Free",
			"Locked"
		};

		private static readonly Lazy<IReadOnlyList<CharacterEntry>> s_characterEntries = new Lazy<IReadOnlyList<CharacterEntry>>(LoadCharacterEntries);
		private static readonly Lazy<AnimsetEntry[]> s_animsetRecords = new Lazy<AnimsetEntry[]>(LoadAnimsetRecords);
		private static readonly Lazy<string[]> s_animsetList = new Lazy<string[]>(LoadAnimsetList);

		/// <summary>
		/// Lightweight representation of a character entry from Person.xml.
		/// </summary>
		[Serializable]
		public sealed class CharacterEntry
		{
			public CharacterEntry(string pid, string messageId)
			{
				Pid = pid;
				MessageId = messageId;
			}

			public string Pid { get; }

			/// <summary>
			/// String identifier used by the game's message table.
			/// </summary>
			public string MessageId { get; }

			public override string ToString()
			{
				return string.IsNullOrEmpty(MessageId) ? Pid : $"{Pid} ({MessageId})";
			}
		}

		public static IReadOnlyList<CharacterEntry> CharacterEntries => s_characterEntries.Value;
		public static AnimsetEntry[] AnimsetRecords => s_animsetRecords.Value;
		public static string[] AnimsetList => s_animsetList.Value;

		[Serializable]
		public sealed class AnimsetEntry
		{
			public AnimsetEntry(string name, string[] clips)
			{
				Name = name;
				Clips = clips ?? Array.Empty<string>();
			}

			public string Name { get; }
			public string[] Clips { get; }
		}

		public static CharacterViewerSettings CreateDefault()
		{
			var settings = CreateInstance<CharacterViewerSettings>();
			settings.PresetName = "Default";
			settings.Colors = ColorNameList.Select(_ => Color.white).ToArray();
			settings.Scales = ScaleNameList.Select(_ => 1f).ToArray();
			settings.LightDegree = 250;
			settings.AnimSpeed = 1f;
			settings.CameraType = 0;
			settings.EyeTarget = 1;
			var defaultAnimset = AnimsetList.FirstOrDefault();
			if (!string.IsNullOrEmpty(defaultAnimset))
			{
				settings.Animset = new[] { defaultAnimset };
			}
			return settings;
		}

		public static string ResolveDataRoot()
		{
			// In the workspace the data repo lives next to the Unity project.
			var assetsPath = Application.dataPath; // .../project/Assets
			var projectRoot = Path.GetFullPath(Path.Combine(assetsPath, ".."));
			var workspaceRoot = Path.GetFullPath(Path.Combine(projectRoot, ".."));
			var candidate = Path.Combine(workspaceRoot, DefaultDataFolderName);
			return Directory.Exists(candidate) ? candidate : workspaceRoot;
		}

		private static IReadOnlyList<CharacterEntry> LoadCharacterEntries()
		{
			try
			{
				var dataRoot = ResolveDataRoot();
				var personPath = Path.Combine(dataRoot, PersonFileName);
				if (!File.Exists(personPath))
				{
					Debug.LogWarning($"CharacterViewerSettings could not locate {personPath}. Character list will be empty.");
					return Array.Empty<CharacterEntry>();
				}

				var document = XDocument.Load(personPath);
				var entries = new List<CharacterEntry>();
				foreach (var node in document.Descendants("Param"))
				{
					var pid = node.Attribute("Pid")?.Value;
					if (string.IsNullOrEmpty(pid))
					{
						continue;
					}

					var messageId = node.Attribute("Name")?.Value ?? string.Empty;
					entries.Add(new CharacterEntry(pid, messageId));
				}

				return entries;
			}
			catch (Exception ex)
			{
				Debug.LogError($"Failed to load Person.xml for CharacterViewerSettings. {ex}");
				return Array.Empty<CharacterEntry>();
			}
		}

		private static string[] LoadAnimsetList()
		{
			return s_animsetRecords.Value.Select(entry => entry.Name).ToArray();
		}

		private static AnimsetEntry[] LoadAnimsetRecords()
		{
			try
			{
				var dataRoot = ResolveDataRoot();
				var animsetPath = Path.Combine(dataRoot, AnimsetFileName);
				if (!File.Exists(animsetPath))
				{
					Debug.LogWarning($"CharacterViewerSettings could not locate {animsetPath}. Animset entries will be empty.");
					return Array.Empty<AnimsetEntry>();
				}

				var document = XDocument.Load(animsetPath);
				var entries = new List<AnimsetEntry>();
				foreach (var node in document.Descendants("Param"))
				{
					var name = node.Attribute("Name")?.Value;
					if (string.IsNullOrEmpty(name))
					{
						continue;
					}

					var clips = node.Attributes()
						.Where(attr => attr.Name != "Name")
						.SelectMany(attr => SplitClipTokens(attr.Value))
						.Where(value => !string.IsNullOrEmpty(value))
						.Distinct(StringComparer.Ordinal)
						.OrderBy(value => value, StringComparer.Ordinal)
						.ToArray();

					entries.Add(new AnimsetEntry(name, clips));
				}

				return entries
					.OrderBy(entry => entry.Name, StringComparer.Ordinal)
					.ToArray();
			}
			catch (Exception ex)
			{
				Debug.LogError($"Failed to load AnimSet.xml for CharacterViewerSettings. {ex}");
				return Array.Empty<AnimsetEntry>();
			}
		}

		private static IEnumerable<string> SplitClipTokens(string raw)
		{
			if (string.IsNullOrWhiteSpace(raw))
			{
				yield break;
			}

			if (raw.IndexOf(';') < 0)
			{
				var single = SanitizeClipName(raw);
				if (!string.IsNullOrEmpty(single))
				{
					yield return single;
				}

				yield break;
			}

			var tokens = raw.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
			foreach (var token in tokens)
			{
				var sanitized = SanitizeClipName(token);
				if (!string.IsNullOrEmpty(sanitized))
				{
					yield return sanitized;
				}
			}
		}

		private static string SanitizeClipName(string raw)
		{
			if (string.IsNullOrWhiteSpace(raw))
			{
				return null;
			}

			var value = raw.Trim();
			if (value.Length == 0 || value == "=")
			{
				return null;
			}

			if (value.StartsWith("=", StringComparison.Ordinal))
			{
				return null;
			}

			if (string.Equals(value, "null", StringComparison.OrdinalIgnoreCase))
			{
				return null;
			}

			value = value.Trim('=').Trim();
			if (value.Length == 0 || value == "=")
			{
				return null;
			}

			return value;
		}
	}
}
