using UnityEngine;
using UnityEngine.XR;

namespace NomaiVR.Helpers
{
    internal static class CameraHelper
    {
        private static float fovFactor = 1.0f;

        public static Camera GetActiveMainCamera()
        {
            var activeCam = Locator.GetActiveCamera();
            if (activeCam != null && activeCam.mainCamera != null)
            {
                return activeCam.mainCamera;
            }
            return Camera.main;
        }

        public static Camera GetPlayerMainCamera()
        {
            var playerCam = Locator.GetPlayerCamera();
            if (playerCam != null && playerCam.mainCamera != null)
            {
                return playerCam.mainCamera;
            }
            return Camera.main;
        }

        public static bool IsOnScreen(Vector3 position)
        {
            var camera = GetActiveMainCamera();
            if (camera == null)
            {
                camera = Camera.current;
            }
            if (camera == null)
            {
                return false;
            }
            var screenPoint = camera.WorldToViewportPoint(position);
            return screenPoint.z > 0 && screenPoint.x > 0 && screenPoint.x < 1 && screenPoint.y > 0 && screenPoint.y < 1;
        }

        public static void SetFieldOfViewFactor(float fovFactor, bool applyChange = false)
        {
            CameraHelper.fovFactor = fovFactor;
            XRDevice.fovZoomFactor = applyChange ? fovFactor : 1;
        }

        public static float GetFieldOfViewFactor() => fovFactor;

        public static float GetScaledFieldOfView(Camera camera)
        {
            return camera.fieldOfView / fovFactor;
        }
    }
}
