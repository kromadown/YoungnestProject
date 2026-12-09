using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Room.Rendering
{
    [RequireComponent(typeof(Camera))]
    public class CameraFocus : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] float duration = 0.6f;

        Camera cam;
        UIDocument phoneDocument;
        Coroutine moving;
        Vector3 returnPosition;
        float returnSize;

        public bool IsFocusing { get; private set; }

        void Awake()
        {
            cam = GetComponent<Camera>();
        }

        public void FocusOn(Vector3 point, float size)
        {
            if (!IsFocusing)
            {
                returnPosition = transform.position;
                returnSize = cam.orthographicSize;
            }

            IsFocusing = true;
            float shift = (0.5f - VisibleCenterX()) * 2f * size * cam.aspect;
            MoveTo(new Vector3(point.x + shift, point.y, returnPosition.z), size, false);
        }

        public void Release()
        {
            if (!IsFocusing) return;

            MoveTo(returnPosition, returnSize, true);
        }

        float VisibleCenterX()
        {
            if (Screen.height > Screen.width) return 0.5f;

            if (phoneDocument == null)
            {
                var phone = FindFirstObjectByType<Phone.PhoneUIController>();
                if (phone != null) phoneDocument = phone.GetComponent<UIDocument>();
            }
            if (phoneDocument == null || phoneDocument.rootVisualElement == null) return 0.5f;

            var root = phoneDocument.rootVisualElement;
            var frame = root.Q<VisualElement>("PhoneFrame");
            if (frame == null || frame.resolvedStyle.display == DisplayStyle.None) return 0.5f;

            float width = root.worldBound.width;
            float left = frame.worldBound.xMin;
            if (width <= 0f || float.IsNaN(left) || left <= 0f) return 0.5f;

            return Mathf.Clamp01(left / width) * 0.5f;
        }

        void MoveTo(Vector3 position, float size, bool releaseAtEnd)
        {
            if (moving != null) StopCoroutine(moving);
            moving = StartCoroutine(Move(position, size, releaseAtEnd));
        }

        IEnumerator Move(Vector3 position, float size, bool releaseAtEnd)
        {
            Vector3 startPosition = transform.position;
            float startSize = cam.orthographicSize;

            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / duration);
                transform.position = Vector3.Lerp(startPosition, position, k);
                cam.orthographicSize = Mathf.Lerp(startSize, size, k);
                yield return null;
            }

            transform.position = position;
            cam.orthographicSize = size;
            moving = null;
            if (releaseAtEnd) IsFocusing = false;
        }
    }
}
