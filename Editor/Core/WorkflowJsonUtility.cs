using UnityEngine;

namespace WorkFlowTool.Core
{
    public static class WorkflowJsonUtility
    {
        public static T FromJsonOrDefault<T>(string json) where T : new()
        {
            if (string.IsNullOrEmpty(json))
            {
                return new T();
            }

            try
            {
                T value = JsonUtility.FromJson<T>(json);
                return value == null ? new T() : value;
            }
            catch
            {
                return new T();
            }
        }
    }
}
