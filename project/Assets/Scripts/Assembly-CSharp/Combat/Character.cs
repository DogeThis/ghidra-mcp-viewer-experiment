using UnityEngine;
using Chara;

namespace Combat
{
	/// <summary>
	/// Minimal runtime character wrapper used by the tooling viewer. The original
	/// game contains a substantially more complex combat character implementation;
	/// here we focus on providing enough structure for previewing models and basic
	/// manipulations (scale, rotation, tint).
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class Character : MonoBehaviour
	{
		private Renderer m_Renderer;
		private Transform m_VisualRoot;

		public CharacterViewerSettings.CharacterEntry Entry { get; private set; }
		public float Scale { get; private set; } = 1f;

		public void Initialize(CharacterViewerSettings.CharacterEntry entry)
		{
			Entry = entry;
			Scale = transform.localScale.x;
		}

		public void SetVisualRoot(Transform visualRoot, Renderer renderer)
		{
			m_VisualRoot = visualRoot;
			m_Renderer = renderer ?? visualRoot?.GetComponentInChildren<Renderer>(true);
			if (m_VisualRoot != null)
			{
				m_VisualRoot.localPosition = Vector3.zero;
				m_VisualRoot.localRotation = Quaternion.identity;
				m_VisualRoot.localScale = Vector3.one;
			}
		}

		public void ResetRuntimeState()
		{
			Entry = null;
			m_Renderer = null;
			m_VisualRoot = null;
			Scale = 1f;
			transform.localScale = Vector3.one;
			transform.localPosition = Vector3.zero;
			transform.localRotation = Quaternion.identity;
		}

		public void SetUniformScale(float value)
		{
			Scale = Mathf.Max(0.05f, value);
			transform.localScale = Vector3.one * Scale;
		}

		public void SetLocalRotation(Quaternion rotation)
		{
			transform.localRotation = rotation;
		}

		public void SetLocalPosition(Vector3 position)
		{
			transform.localPosition = position;
		}

		public bool TryGetRenderer(out Renderer renderer)
		{
			renderer = m_Renderer;
			return renderer != null;
		}
	}
}
