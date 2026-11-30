using UnityEngine;

namespace TDTS.UI
{
    public static class EnsureExtensions
    {
        /// <summary>
        /// The component if the object has one, otherwise a new one. Use this instead of
        /// GetComponent&lt;T&gt;() ?? AddComponent&lt;T&gt;(): Unity's missing components aren't real nulls, so ?? never adds one.
        /// </summary>
        public static T Ensure<T>(this GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }
    }
}
