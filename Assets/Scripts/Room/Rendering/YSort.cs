using UnityEngine;

namespace Room.Rendering
{
    [ExecuteAlways]
    [RequireComponent(typeof(SpriteRenderer))]
    public class YSort : MonoBehaviour
    {
        [SerializeField] SpriteRenderer sortWith;
        [SerializeField] SpriteRenderer[] alsoBelow;
        [SerializeField] int offset;
        [SerializeField] float precision = 100f;

        SpriteRenderer sr;

        void OnEnable()
        {
            sr = GetComponent<SpriteRenderer>();
        }

        void LateUpdate()
        {
            int order = sortWith != null
                ? Lowest() + offset
                : offset - Mathf.RoundToInt(sr.bounds.min.y * precision);

            if (sr.sortingOrder != order) sr.sortingOrder = order;
        }

        int Lowest()
        {
            int lowest = sortWith.sortingOrder;
            if (alsoBelow == null) return lowest;

            foreach (var other in alsoBelow)
                if (other != null && other.gameObject.activeInHierarchy)
                    lowest = Mathf.Min(lowest, other.sortingOrder);
            return lowest;
        }
    }
}
