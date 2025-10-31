using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Viewer;
using Combat;

namespace Chara
{
	public sealed class CharacterViewer : MonoBehaviour
	{
		private const float DefaultSpawnDistance = 3f;
		private const float RotationSpeed = 120f;
		private const float ZoomSpeed = 0.5f;
		private const float MinZoom = 0.75f;
		private const float MaxZoom = 6f;

		[HideInInspector]
		public CharacterViewerSettings EditorSetting;

		[Header("Window Layout")]
		[Min(200)]
		public int LeftWindowSize = 450;

		[Min(200)]
		public int RightWindowSize = 320;

		[Tooltip("Offsets applied when nudging the character position.")]
		public float PositionSlip;

		private CharacterBuilder m_Builder;
		private Combat.Character m_CurrentCharacter;
		private readonly List<CharacterViewerSettings.CharacterEntry> m_Characters = new List<CharacterViewerSettings.CharacterEntry>();
		private Vector2 m_ListScroll;
		private Vector2 m_DetailScroll;
		private Quaternion m_ViewRotation = Quaternion.identity;
		private float m_CurrentDistance = DefaultSpawnDistance;
		private int m_SelectedCharacterIndex;
		private bool m_IsDragging;
		private Vector2 m_LastMousePosition;
		private static readonly GUIContent s_charactersTitle = new GUIContent("Characters");
		private static readonly GUIContent s_settingsTitle = new GUIContent("Settings");
		private ViewerSetting m_InspectorMenu;
		private int m_CurrentCameraIndex;
		private int m_CurrentLookTargetIndex;
		private int m_CurrentAnimIndex;
		private int m_CurrentAnimClipIndex;
		private string m_CurrentAnimationName = string.Empty;
		private readonly Dictionary<string, string[]> m_AnimsetClipCache = new Dictionary<string, string[]>(StringComparer.Ordinal);

		public static CharacterViewer Instance { get; private set; }

		private void Awake()
		{
			if (Instance != null && Instance != this)
			{
				Debug.LogWarning("Multiple CharacterViewer instances detected. Destroying duplicate.");
				Destroy(gameObject);
				return;
			}

			Instance = this;

			EnsureEditorSettingConsistency();
			PopulateCharacterList();
		}

		private IEnumerator Start()
		{
			yield return null;

			m_Builder = GetComponentInChildren<CharacterBuilder>(true);
			if (m_Builder == null)
			{
				Debug.LogWarning("CharacterViewer requires a CharacterBuilder component under the viewer root.");
			}

			if (m_Characters.Count > 0)
			{
				LoadCharacter(0);
			}
		}

		private void Update()
		{
			UpdateInput();
		}

		private void OnDisable()
		{
			if (m_Builder != null)
			{
				m_Builder.Clear();
			}

			m_CurrentCharacter = null;
			m_InspectorMenu = null;
		}

		private void OnGUI()
		{
			GUILayout.BeginHorizontal(GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
			DrawCharacterList();
			DrawInspector();
			GUILayout.EndHorizontal();
		}

		private void UpdateInput()
		{
			if (m_CurrentCharacter == null)
			{
				return;
			}

			var deltaScroll = Input.mouseScrollDelta.y;
			if (Mathf.Abs(deltaScroll) > Mathf.Epsilon)
			{
				m_CurrentDistance = Mathf.Clamp(m_CurrentDistance - deltaScroll * ZoomSpeed, MinZoom, MaxZoom);
				UpdateCharacterPosition();
			}

			if (Input.GetMouseButtonDown(0))
			{
				m_IsDragging = true;
				m_LastMousePosition = Input.mousePosition;
			}

			if (Input.GetMouseButtonUp(0))
			{
				m_IsDragging = false;
			}

			if (m_IsDragging)
			{
				var mousePos = Input.mousePosition;
				var diff = new Vector2(mousePos.x, mousePos.y) - m_LastMousePosition;
				m_LastMousePosition = new Vector2(mousePos.x, mousePos.y);
				var deltaYaw = diff.x * RotationSpeed * Time.deltaTime;
				m_ViewRotation = Quaternion.Euler(0f, deltaYaw, 0f) * m_ViewRotation;
				m_CurrentCharacter.SetLocalRotation(m_ViewRotation);
			}
		}

		private void DrawCharacterList()
		{
			GUILayout.BeginVertical(GUILayout.Width(LeftWindowSize));
			GUILayout.Label(s_charactersTitle, GUI.skin.box);
			m_ListScroll = GUILayout.BeginScrollView(m_ListScroll, false, true);

			for (var i = 0; i < m_Characters.Count; i++)
			{
				var entry = m_Characters[i];
				var label = entry.ToString();
				var isActive = i == m_SelectedCharacterIndex;
				var newActive = GUILayout.Toggle(isActive, label, "Button");
				if (newActive && !isActive)
				{
					LoadCharacter(i);
				}
			}

			if (m_Characters.Count == 0)
			{
				GUILayout.Label("Person.xml not found – character database is empty.");
			}

			GUILayout.EndScrollView();
			GUILayout.EndVertical();
		}

		private void DrawInspector()
		{
			GUILayout.BeginVertical(GUILayout.Width(RightWindowSize));
			GUILayout.Label(s_settingsTitle, GUI.skin.box);
			m_DetailScroll = GUILayout.BeginScrollView(m_DetailScroll, false, true);

			if (m_CurrentCharacter == null)
			{
				GUILayout.Label("Select a character on the left to spawn it inside the viewer.");
			}
			else
			{
				m_InspectorMenu?.Draw();
			}

			GUILayout.EndScrollView();
			GUILayout.EndVertical();
		}

		private void PopulateCharacterList()
		{
			m_Characters.Clear();
			m_Characters.AddRange(CharacterViewerSettings.CharacterEntries);
			m_Characters.Sort((a, b) => string.CompareOrdinal(a.Pid, b.Pid));
		}

		private void LoadCharacter(int index)
		{
			if (index < 0 || index >= m_Characters.Count)
			{
				return;
			}

			m_SelectedCharacterIndex = index;
			if (m_Builder == null)
			{
				m_Builder = GetComponentInChildren<CharacterBuilder>(true);
			}

			if (m_Builder == null)
			{
				Debug.LogError("CharacterViewer cannot spawn characters because the CharacterBuilder component is missing.");
				return;
			}

			var entry = m_Characters[index];
			EnsureEditorSettingConsistency();
			m_CurrentCharacter = m_Builder.Build(entry);
			ApplyScaleFromSettings();
			m_ViewRotation = Quaternion.identity;
			m_CurrentDistance = DefaultSpawnDistance;
			UpdateCharacterPosition();
			ApplyTintFromSettings();
			SetAnimationClip(m_CurrentAnimClipIndex);
			BuildInspectorMenu();
		}

		private void UpdateCharacterPosition()
		{
			if (m_CurrentCharacter == null)
			{
				return;
			}

			m_CurrentCharacter.SetLocalPosition(new Vector3(0f, 0f, -m_CurrentDistance - PositionSlip));
		}

		private void BuildInspectorMenu()
		{
			EnsureEditorSettingConsistency();

			if (m_CurrentCharacter == null)
			{
				m_InspectorMenu = null;
				return;
			}

			var items = new List<IMenuElement>
			{
				new MenuHeader("Character"),
				new MenuLabel(() =>
				{
					var pid = m_SelectedCharacterIndex >= 0 && m_SelectedCharacterIndex < m_Characters.Count
						? m_Characters[m_SelectedCharacterIndex].Pid
						: "(None)";
					return $"PID: {pid}";
				}),
				new MenuFunction("Reload Character", _ => ReloadCharacter())
			};

			items.Add(new MenuHeader("Transform"));
			items.Add(new MenuSlider("Overall Scale", 0.25f, 2.5f,
				() => EditorSetting.Scales[0],
				value => SetEditorScale(0, value)));
			items.Add(new MenuSlider("Position Slip", -2f, 2f,
				() => PositionSlip,
				SetPositionSlip));
			items.Add(new MenuLabel(() => $"Distance: {m_CurrentDistance:F2}m"));
			items.Add(new MenuFunction("Reset View", _ => ResetView()));

			items.Add(new MenuHeader("Playback"));
			items.Add(new MenuSlider("Anim Speed", 0.1f, 3f,
				() => EditorSetting.AnimSpeed,
				value => EditorSetting.AnimSpeed = value));
			items.Add(new MenuSlider("Light Degree", 0f, 360f,
				() => EditorSetting.LightDegree,
				value => EditorSetting.LightDegree = Mathf.RoundToInt(value)));

			var animList = CharacterViewerSettings.AnimsetList ?? Array.Empty<string>();
			if (animList.Length > 0)
			{
				items.Add(new MenuHeader("Animation"));
				items.Add(new MenuSelectBox("Anim Set", animList,
					choice => SetAnimationSet(Array.IndexOf(animList, choice)),
					Mathf.Clamp(m_CurrentAnimIndex, 0, Math.Max(0, animList.Length - 1))));

				var clipOptions = GetAnimationClipsForSet(GetCurrentAnimationSet());
				if (clipOptions.Length > 0)
				{
					items.Add(new MenuSelectBox("Animation Clip", clipOptions,
						choice =>
						{
							var clipIndex = Array.IndexOf(clipOptions, choice);
							if (clipIndex < 0)
							{
								clipIndex = 0;
							}

							SetAnimationClip(clipIndex);
						},
						Mathf.Clamp(m_CurrentAnimClipIndex, 0, clipOptions.Length - 1)));
				}

				items.Add(new MenuFunction("Play Animation", _ => SetAnimationClip(m_CurrentAnimClipIndex)));
				items.Add(new MenuLabel(() => $"Current Anim: {(!string.IsNullOrEmpty(m_CurrentAnimationName) ? m_CurrentAnimationName : "(None)")}"));
			}
			else if (!string.IsNullOrEmpty(m_CurrentAnimationName))
			{
				items.Add(new MenuHeader("Animation"));
				items.Add(new MenuLabel(() => $"Current Anim: {m_CurrentAnimationName}"));
			}

			var cameraList = CharacterViewerSettings.CameraTypeList ?? Array.Empty<string>();
			if (cameraList.Length > 0)
			{
				items.Add(new MenuSelectBox("Camera Type", cameraList,
					choice => SetCameraType(Array.IndexOf(cameraList, choice)),
					m_CurrentCameraIndex));
			}

			var lookTargets = CharacterViewerSettings.LookTargetList ?? Array.Empty<string>();
			if (lookTargets.Length > 0)
			{
				items.Add(new MenuSelectBox("Look Target", lookTargets,
					choice => SetLookTarget(Array.IndexOf(lookTargets, choice)),
					m_CurrentLookTargetIndex));
			}

			var colorNames = CharacterViewerSettings.ColorNameList ?? Array.Empty<string>();
			if (colorNames.Length > 0)
			{
				items.Add(new MenuHeader("Colors"));
				for (int i = 0; i < colorNames.Length; i++)
				{
					var index = i;
					var name = colorNames[i];
					items.Add(new MenuColorPicker(name,
						() => EditorSetting.Colors[index],
						value => SetEditorColor(index, value)));
				}
			}

			var scaleNames = CharacterViewerSettings.ScaleNameList ?? Array.Empty<string>();
			if (scaleNames.Length > 1)
			{
				items.Add(new MenuHeader("Body Scales"));
				for (int i = 1; i < scaleNames.Length; i++)
				{
					var index = i;
					var name = scaleNames[i];
					items.Add(new MenuSlider(name, 0.5f, 2.5f,
						() => EditorSetting.Scales[index],
						value => SetEditorScale(index, value)));
				}
			}

			m_InspectorMenu = new ViewerSetting(DisplayType.Column, "Inspector", items);
		}

		private void ResetView()
		{
			m_ViewRotation = Quaternion.identity;
			m_CurrentDistance = DefaultSpawnDistance;
			if (m_CurrentCharacter != null)
			{
				m_CurrentCharacter.SetLocalRotation(m_ViewRotation);
			}

			UpdateCharacterPosition();
		}

		private void EnsureEditorSettingConsistency()
		{
			if (EditorSetting == null)
			{
				EditorSetting = CharacterViewerSettings.CreateDefault();
			}

			var colorNames = CharacterViewerSettings.ColorNameList ?? Array.Empty<string>();
			var existingColors = EditorSetting.Colors ?? Array.Empty<Color>();
			if (existingColors.Length != colorNames.Length)
			{
				var colors = new Color[colorNames.Length];
				for (int i = 0; i < colors.Length; i++)
				{
					colors[i] = i < existingColors.Length ? existingColors[i] : Color.white;
				}

				EditorSetting.Colors = colors;
			}

			var scaleNames = CharacterViewerSettings.ScaleNameList ?? Array.Empty<string>();
			var existingScales = EditorSetting.Scales ?? Array.Empty<float>();
			if (existingScales.Length != scaleNames.Length)
			{
				var scales = new float[scaleNames.Length];
				for (int i = 0; i < scales.Length; i++)
				{
					var value = i < existingScales.Length ? existingScales[i] : 1f;
					scales[i] = Mathf.Approximately(value, 0f) ? 1f : value;
				}

				EditorSetting.Scales = scales;
			}

			var animList = CharacterViewerSettings.AnimsetList ?? Array.Empty<string>();
			if (EditorSetting.Animset == null || EditorSetting.Animset.Length == 0)
			{
				EditorSetting.Animset = animList.Length > 0 ? new[] { animList[0] } : Array.Empty<string>();
			}

				if (animList.Length > 0)
				{
					var currentSet = EditorSetting.Animset.Length > 0 ? EditorSetting.Animset[0] : animList[0];
					var index = Array.IndexOf(animList, currentSet);
					if (index < 0)
					{
						index = 0;
						EditorSetting.Animset = new[] { animList[0] };
						currentSet = animList[0];
					}

					m_CurrentAnimIndex = index;
					var clips = GetAnimationClipsForSet(currentSet);
					if (clips.Length > 0)
					{
						var clipName = !string.IsNullOrEmpty(m_CurrentAnimationName) ? m_CurrentAnimationName : clips[0];
						var clipIndex = Array.IndexOf(clips, clipName);
						if (clipIndex < 0)
						{
							clipIndex = 0;
							clipName = clips[0];
						}

						m_CurrentAnimClipIndex = clipIndex;
						m_CurrentAnimationName = clipName;
					}
					else
					{
						m_CurrentAnimClipIndex = 0;
						m_CurrentAnimationName = string.Empty;
					}
				}
				else
				{
					m_CurrentAnimIndex = 0;
					m_CurrentAnimClipIndex = 0;
					m_CurrentAnimationName = string.Empty;
				}

			var cameraList = CharacterViewerSettings.CameraTypeList ?? Array.Empty<string>();
			if (cameraList.Length == 0)
			{
				EditorSetting.CameraType = 0;
				m_CurrentCameraIndex = 0;
			}
			else
			{
				EditorSetting.CameraType = Mathf.Clamp(EditorSetting.CameraType, 0, cameraList.Length - 1);
				m_CurrentCameraIndex = EditorSetting.CameraType;
			}

			var lookTargets = CharacterViewerSettings.LookTargetList ?? Array.Empty<string>();
			if (lookTargets.Length == 0)
			{
				EditorSetting.EyeTarget = 0;
				m_CurrentLookTargetIndex = 0;
			}
			else
			{
				EditorSetting.EyeTarget = Mathf.Clamp(EditorSetting.EyeTarget, 0, lookTargets.Length - 1);
				m_CurrentLookTargetIndex = EditorSetting.EyeTarget;
			}
		}

		private void ApplyTintFromSettings()
		{
			if (m_CurrentCharacter == null || EditorSetting?.Colors == null || EditorSetting.Colors.Length == 0)
			{
				return;
			}

			if (m_CurrentCharacter.TryGetRenderer(out var renderer) && renderer.sharedMaterial != null)
			{
				renderer.sharedMaterial.color = EditorSetting.Colors[0];
			}
		}

		private void ApplyScaleFromSettings()
		{
			if (m_CurrentCharacter == null || EditorSetting?.Scales == null || EditorSetting.Scales.Length == 0)
			{
				return;
			}

			var scale = Mathf.Clamp(EditorSetting.Scales[0], 0.25f, 3f);
			m_CurrentCharacter.SetUniformScale(scale);
		}

		private void SetEditorColor(int index, Color value)
		{
			EnsureEditorSettingConsistency();
			if (index < 0 || index >= EditorSetting.Colors.Length)
			{
				return;
			}

			EditorSetting.Colors[index] = value;
			if (index == 0)
			{
				ApplyTintFromSettings();
			}
		}

		private void SetEditorScale(int index, float value)
		{
			EnsureEditorSettingConsistency();
			if (index < 0 || index >= EditorSetting.Scales.Length)
			{
				return;
			}

			var clamped = Mathf.Clamp(value, 0.25f, 3f);
			EditorSetting.Scales[index] = clamped;
			if (index == 0 && m_CurrentCharacter != null)
			{
				m_CurrentCharacter.SetUniformScale(clamped);
			}
		}

		private void SetPositionSlip(float value)
		{
			PositionSlip = value;
			UpdateCharacterPosition();
		}

		private void ReloadCharacter()
		{
			if (m_SelectedCharacterIndex >= 0)
			{
				LoadCharacter(m_SelectedCharacterIndex);
			}
		}

		private void SetAnimationSet(int index)
		{
			EnsureEditorSettingConsistency();
			var animList = CharacterViewerSettings.AnimsetList ?? Array.Empty<string>();
			if (animList.Length == 0)
			{
				m_CurrentAnimIndex = 0;
				m_CurrentAnimClipIndex = 0;
				m_CurrentAnimationName = string.Empty;
				return;
			}

			index = Mathf.Clamp(index, 0, animList.Length - 1);
			m_CurrentAnimIndex = index;
			var selected = animList[index];

			if (EditorSetting.Animset == null || EditorSetting.Animset.Length == 0)
			{
				EditorSetting.Animset = new[] { selected };
			}
			else
			{
				EditorSetting.Animset[0] = selected;
			}

			SetAnimationClip(0);
			BuildInspectorMenu();
		}

		private void PlayAnimation(string animName)
		{
			m_CurrentAnimationName = string.IsNullOrEmpty(animName) ? string.Empty : animName;
			var label = string.IsNullOrEmpty(m_CurrentAnimationName) ? "(None)" : m_CurrentAnimationName;
			Debug.Log($"CharacterViewer PlayAnimation (stub): {label}");
		}

		private void SetAnimationClip(int index)
		{
			var setName = GetCurrentAnimationSet();
			var clips = GetAnimationClipsForSet(setName);
			if (clips.Length == 0)
			{
				m_CurrentAnimClipIndex = 0;
				m_CurrentAnimationName = string.Empty;
				return;
			}

			index = Mathf.Clamp(index, 0, clips.Length - 1);
			m_CurrentAnimClipIndex = index;
			m_CurrentAnimationName = clips[index];
			PlayAnimation(m_CurrentAnimationName);
		}

		private string GetCurrentAnimationSet()
		{
			if (EditorSetting?.Animset != null && EditorSetting.Animset.Length > 0)
			{
				return EditorSetting.Animset[0];
			}

			return string.Empty;
		}

		private string[] GetAnimationClipsForSet(string setName)
		{
			if (string.IsNullOrEmpty(setName))
			{
				return Array.Empty<string>();
			}

			if (m_AnimsetClipCache.TryGetValue(setName, out var cached))
			{
				return cached;
			}

			var record = CharacterViewerSettings.AnimsetRecords.FirstOrDefault(entry => string.Equals(entry.Name, setName, StringComparison.Ordinal));
			var clips = record?.Clips ?? Array.Empty<string>();
			m_AnimsetClipCache[setName] = clips;
			return clips;
		}

		private void SetCameraType(int index)
		{
			var cameraList = CharacterViewerSettings.CameraTypeList ?? Array.Empty<string>();
			if (cameraList.Length == 0)
			{
				m_CurrentCameraIndex = 0;
				return;
			}

			index = Mathf.Clamp(index, 0, cameraList.Length - 1);
			m_CurrentCameraIndex = index;
			EditorSetting.CameraType = index;
		}

		private void SetLookTarget(int index)
		{
			var lookTargets = CharacterViewerSettings.LookTargetList ?? Array.Empty<string>();
			if (lookTargets.Length == 0)
			{
				m_CurrentLookTargetIndex = 0;
				return;
			}

			index = Mathf.Clamp(index, 0, lookTargets.Length - 1);
			m_CurrentLookTargetIndex = index;
			EditorSetting.EyeTarget = index;
		}
	}
}
