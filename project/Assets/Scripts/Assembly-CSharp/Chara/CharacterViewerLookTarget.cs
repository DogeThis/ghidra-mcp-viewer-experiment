using UnityEngine;

namespace Chara
{
	public sealed class CharacterViewerLookTarget : MonoBehaviour
	{
		public Vector3 TargetVector { get; set; } = Vector3.zero;

		private void Update()
		{
			var mainCamera = Camera.main;
			if (mainCamera == null)
			{
				return;
			}

			var cameraMatrix = mainCamera.cameraToWorldMatrix;
			var worldOffset = cameraMatrix.MultiplyVector(TargetVector);
			transform.position = mainCamera.transform.position + worldOffset;
		}
	}
}
