using System;
using System.Collections.Generic;
using UnityEngine;

namespace Viewer
{
	public enum DisplayType
	{
		Column,
		Selecter,
		Table,
		Color,
		CheckBox,
		Button,
		Header,
		Text,
		Slider,
		Axis
	}

	public abstract class IMenuElement
	{
		public virtual string Name { get; protected set; }
		public virtual DisplayType DispType => DisplayType.Text;
		public virtual float Height => 0f;
		public virtual bool HasCallback => false;

		public virtual void Draw()
		{
		}
	}

	public sealed class ViewerSetting : IMenuElement
	{
		private readonly DisplayType m_DisplayType;
		private readonly List<IMenuElement> m_Items;

		public ViewerSetting(DisplayType type, string name, List<IMenuElement> menuItems)
		{
			m_DisplayType = type;
			Name = name;
			m_Items = menuItems ?? new List<IMenuElement>();
		}

		public IReadOnlyList<IMenuElement> Items => m_Items;

		public override DisplayType DispType => m_DisplayType;

		public override void Draw()
		{
			foreach (var item in m_Items)
			{
				item?.Draw();
			}
		}
	}

	public sealed class MenuHeader : IMenuElement
	{
		private readonly bool m_Selectable;

		public MenuHeader(string name, bool selectable = false)
		{
			Name = name;
			m_Selectable = selectable;
		}

		public override DisplayType DispType => DisplayType.Header;

		public override float Height => 22f;

		public override void Draw()
		{
			var style = new GUIStyle(GUI.skin.label)
			{
				fontStyle = FontStyle.Bold
			};
			GUILayout.Label(Name ?? string.Empty, style);
			if (m_Selectable)
			{
				GUILayout.Space(4f);
			}
		}
	}

	public sealed class MenuLabel : IMenuElement
	{
		private readonly Func<string> m_Getter;

		public MenuLabel(Func<string> getter)
		{
			m_Getter = getter ?? (() => string.Empty);
		}

		public override DisplayType DispType => DisplayType.Text;

		public override float Height => 18f;

		public override void Draw()
		{
			GUILayout.Label(m_Getter(), GUI.skin.label);
		}
	}

	public sealed class MenuFunction : IMenuElement
	{
		private readonly Action<string> m_Callback;

		public MenuFunction(string name, Action<string> callback, string value = "")
		{
			Name = name;
			m_Callback = callback;
			Value = value ?? string.Empty;
		}

		public string Value { get; set; }

		public override DisplayType DispType => DisplayType.Button;

		public override bool HasCallback => m_Callback != null;

		public override float Height => 26f;

		public override void Draw()
		{
			if (GUILayout.Button(Name ?? string.Empty, GUILayout.Height(Height)))
			{
				m_Callback?.Invoke(Value);
			}
		}
	}

	public sealed class MenuSelectBox : IMenuElement
	{
		private readonly string[] m_Choices;
		private readonly Action<string> m_Callback;
		private int m_SelectedIndex;

		public MenuSelectBox(string name, string[] choices, Action<string> callback, int defaultIndex = 0)
		{
			Name = name;
			m_Choices = choices ?? Array.Empty<string>();
			m_Callback = callback;
			m_SelectedIndex = Mathf.Clamp(defaultIndex, 0, Math.Max(0, m_Choices.Length - 1));
		}

		public override DisplayType DispType => DisplayType.Selecter;

		public override float Height => 40f;

		public override void Draw()
		{
			using (new GUILayout.VerticalScope(GUILayout.Height(Height)))
			{
				GUILayout.Label(Name ?? string.Empty, GUI.skin.label);
				using (new GUILayout.HorizontalScope())
				{
					if (GUILayout.Button("<", GUILayout.Width(24f)))
					{
						SetIndex(m_SelectedIndex - 1);
					}

					var label = m_Choices.Length > 0 && m_SelectedIndex >= 0 && m_SelectedIndex < m_Choices.Length
						? m_Choices[m_SelectedIndex]
						: "(None)";
					GUILayout.Label(label, GUI.skin.box, GUILayout.ExpandWidth(true));

					if (GUILayout.Button(">", GUILayout.Width(24f)))
					{
						SetIndex(m_SelectedIndex + 1);
					}
				}
			}
		}

		private void SetIndex(int index)
		{
			if (m_Choices.Length == 0)
			{
				m_SelectedIndex = -1;
				m_Callback?.Invoke(string.Empty);
				return;
			}

			var clamped = (index % m_Choices.Length + m_Choices.Length) % m_Choices.Length;
			if (clamped == m_SelectedIndex)
			{
				return;
			}

			m_SelectedIndex = clamped;
			m_Callback?.Invoke(m_Choices[m_SelectedIndex]);
		}
	}

	public sealed class MenuSlider : IMenuElement
	{
		private readonly Func<float> m_Getter;
		private readonly Action<float> m_Setter;
		private readonly float m_Min;
		private readonly float m_Max;
		private readonly string m_Format;

		public MenuSlider(string name, float min, float max, Func<float> getter, Action<float> setter, string labelFormat = "{0:F2}")
		{
			Name = name;
			m_Min = min;
			m_Max = max;
			m_Getter = getter ?? (() => 0f);
			m_Setter = setter ?? (_ => { });
			m_Format = labelFormat ?? "{0:F2}";
		}

		public override DisplayType DispType => DisplayType.Slider;

		public override float Height => 40f;

		public override void Draw()
		{
			using (new GUILayout.VerticalScope(GUILayout.Height(Height)))
			{
				var value = Mathf.Clamp(m_Getter(), m_Min, m_Max);
				GUILayout.Label($"{Name}: {string.Format(m_Format, value)}", GUI.skin.label);
				var newValue = GUILayout.HorizontalSlider(value, m_Min, m_Max);
				if (!Mathf.Approximately(newValue, value))
				{
					m_Setter(newValue);
				}
			}
		}
	}

	public sealed class MenuColorPicker : IMenuElement
	{
		private readonly Func<Color> m_Getter;
		private readonly Action<Color> m_Setter;

		public MenuColorPicker(string name, Func<Color> getter, Action<Color> setter)
		{
			Name = name;
			m_Getter = getter ?? (() => Color.white);
			m_Setter = setter ?? (_ => { });
		}

		public override DisplayType DispType => DisplayType.Color;

		public override float Height => 70f;

		public override void Draw()
		{
			var color = m_Getter();
			GUILayout.Label(Name ?? string.Empty, GUI.skin.label);
			color.r = GUILayout.HorizontalSlider(color.r, 0f, 1f);
			color.g = GUILayout.HorizontalSlider(color.g, 0f, 1f);
			color.b = GUILayout.HorizontalSlider(color.b, 0f, 1f);
			color.a = GUILayout.HorizontalSlider(color.a, 0f, 1f);
			m_Setter(color);
		}
	}
}
