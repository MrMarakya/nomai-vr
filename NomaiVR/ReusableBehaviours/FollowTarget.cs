using NomaiVR.Helpers;
using UnityEngine;

namespace NomaiVR.ReusableBehaviours
{
    public class FollowTarget : MonoBehaviour
    {
        public enum UpdateType
        {
            PreCull,
            LateUpdate,
        }
        
        public Transform Target;
        public Vector3 LocalPosition;
        public Quaternion LocalRotation = Quaternion.identity;
        public float PositionSmoothTime;
        public float RotationSmoothTime;
        public bool UseLocalSpace;
        public UpdateType updateType = UpdateType.LateUpdate;
        private Quaternion rotationVelocity;
        private Vector3 positionVelocity;
        private Camera mainCamera;
        private int lastSmoothFrame = -1;

        private void Start()
        {
            if (updateType == UpdateType.PreCull) SetUpPreCull();
        }

        private void OnDestroy()
        {
            if (updateType == UpdateType.PreCull) CleanUpPreCull();
        }

        private void LateUpdate()
        {
            if (updateType != UpdateType.LateUpdate) return;
            UpdateTransform();
        }

        private void HandleCameraPrecull(Camera camera)
        {
            if (!Target || camera != mainCamera) return;

            UpdateTransform();
        }

        private void SetUpPreCull()
        {
            mainCamera = Camera.main;
            Camera.onPreCull += HandleCameraPrecull;
        }

        private void CleanUpPreCull()
        {
            Camera.onPreCull -= HandleCameraPrecull;
        }

        public void UpdateTransform()
        {
            if (!Target) return;

            var smoothPos = PositionSmoothTime > 0f;
            var smoothRot = RotationSmoothTime > 0f;
            if ((smoothPos || smoothRot) && lastSmoothFrame == Time.frameCount)
            {
                return;
            }
            if (smoothPos || smoothRot)
            {
                lastSmoothFrame = Time.frameCount;
            }

            if (UseLocalSpace)
            {
                var targetLocalRotation = Target.localRotation * LocalRotation;
                transform.localRotation = smoothRot
                    ? MathHelper.SmoothDamp(transform.localRotation, targetLocalRotation, ref rotationVelocity, RotationSmoothTime)
                    : targetLocalRotation;

                var targetLocalPosition = Target.localPosition + Target.localRotation * LocalPosition;
                transform.localPosition = smoothPos
                    ? MathHelper.SmoothDamp(transform.localPosition, targetLocalPosition, ref positionVelocity, PositionSmoothTime)
                    : targetLocalPosition;
                return;
            }

            var targetRotation = Target.rotation * LocalRotation;
            transform.rotation = smoothRot
                ? MathHelper.SmoothDamp(transform.rotation, targetRotation, ref rotationVelocity, RotationSmoothTime)
                : targetRotation;

            var targetPosition = Target.TransformPoint(LocalPosition);
            transform.position = smoothPos
                ? MathHelper.SmoothDamp(transform.position, targetPosition, ref positionVelocity, PositionSmoothTime)
                : targetPosition;
        }
    }
}
