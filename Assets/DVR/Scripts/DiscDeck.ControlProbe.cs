#if UNITY_EDITOR || (DEVELOPMENT_BUILD && UNITY_ANDROID)
using System.Collections;
using Oculus.Interaction;
using UnityEngine;
using UnityEngine.UI;

namespace DVR
{
    public sealed partial class DiscDeck
    {
        private bool TryControlRay(Button button, Vector3 localOrigin, out PointableCanvas input, out Pose hitPose)
        {
            var target = scene.station.InverseTransformPoint(button.transform.position);
            var ray = new Ray(scene.station.TransformPoint(localOrigin), scene.station.TransformDirection(target - localOrigin));
            var canvas = button.GetComponentInParent<Canvas>();
            input = canvas.GetComponentInChildren<PointableCanvas>();
            hitPose = default;
            if (input == null || Mathf.Abs(Mathf.Atan2(target.x, target.z) * Mathf.Rad2Deg) > 26
                || Mathf.Abs(Mathf.Atan2(target.y, target.z) * Mathf.Rad2Deg) > 33)
                return false;

            var surface = input.GetComponent<RayInteractable>();
            if (surface == null || !surface.Raycast(ray, out var hit, 3f, false)) return false;
            hitPose = new Pose(hit.Point, Quaternion.LookRotation(ray.direction));
            return true;
        }

        private IEnumerator ClickControlRay(Button button, Vector3 localOrigin)
        {
            const int pointer = -121;
            if (!TryControlRay(button, localOrigin, out var input, out var hit)) yield break;
            input.ProcessPointerEvent(new PointerEvent(pointer, PointerEventType.Hover, hit));
            yield return null;
            input.ProcessPointerEvent(new PointerEvent(pointer, PointerEventType.Select, hit));
            yield return null;
            input.ProcessPointerEvent(new PointerEvent(pointer, PointerEventType.Unselect, hit));
            yield return null;
            if (input.isActiveAndEnabled)
                input.ProcessPointerEvent(new PointerEvent(pointer, PointerEventType.Unhover, hit));
            yield return null;
        }

    }
}
#endif
