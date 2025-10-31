using Chara;
using UnityEngine;

namespace Combat
{
	/// <summary>
	/// Simplified builder responsible for spawning placeholder characters inside the viewer.
	/// In the retail build this class performs complex asset loading; for the tooling project
	/// we limit the scope to lightweight preview prefabs.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class CharacterBuilder : MonoBehaviour
	{
		[SerializeField] private Transform m_SpawnRoot;
		[SerializeField] private GameObject m_PlaceholderPrefab;

		private Character m_TargetCharacter;
		private GameObject m_RuntimeVisual;

		private void Awake()
		{
			if (m_SpawnRoot == null)
			{
				m_SpawnRoot = transform;
			}

			m_TargetCharacter = GetComponent<Character>();
		}

		public Character Build(CharacterViewerSettings.CharacterEntry entry)
		{
			Clear();

			var parent = m_SpawnRoot != null ? m_SpawnRoot : transform;
			if (m_TargetCharacter == null)
			{
				m_TargetCharacter = parent.GetComponent<Character>();
				if (m_TargetCharacter == null)
				{
					m_TargetCharacter = parent.gameObject.AddComponent<Character>();
				}
			}

			GameObject instance;
			if (m_PlaceholderPrefab != null)
			{
				instance = Instantiate(m_PlaceholderPrefab, parent);
			}
			else
			{
				instance = GameObject.CreatePrimitive(PrimitiveType.Capsule);
			}

			instance.transform.SetParent(parent, false);
			instance.transform.localPosition = Vector3.zero;
			instance.transform.localRotation = Quaternion.identity;
			instance.transform.localScale = Vector3.one;
			instance.name = entry?.Pid ?? "Character";

			var renderer = instance.GetComponentInChildren<Renderer>() ?? instance.GetComponent<Renderer>();
			if (renderer != null && renderer.sharedMaterial == null)
			{
				var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
				renderer.sharedMaterial = new Material(shader)
				{
					color = new Color(0.8f, 0.9f, 1f)
				};
			}

			m_RuntimeVisual = instance;
			m_TargetCharacter.SetVisualRoot(instance.transform, renderer);
			m_TargetCharacter.Initialize(entry);
			m_TargetCharacter.SetUniformScale(1f);
			m_TargetCharacter.SetLocalRotation(Quaternion.identity);
			m_TargetCharacter.SetLocalPosition(Vector3.zero);
			return m_TargetCharacter;
		}

		public void Clear()
		{
			if (m_RuntimeVisual == null)
			{
				return;
			}

			if (Application.isPlaying)
			{
				Destroy(m_RuntimeVisual);
			}
			else
			{
				DestroyImmediate(m_RuntimeVisual);
			}

			m_RuntimeVisual = null;
			if (m_TargetCharacter != null)
			{
				m_TargetCharacter.ResetRuntimeState();
			}
		}
	}
}
