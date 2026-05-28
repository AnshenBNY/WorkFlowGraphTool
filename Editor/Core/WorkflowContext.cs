using System.Collections.Generic;
using UnityEngine;

namespace WorkFlowTool.Core
{
    public sealed class WorkflowContext
    {
        private readonly Dictionary<string, object> values = new Dictionary<string, object>();

        public IReadOnlyList<string> Logs => logs;

        private readonly List<string> logs = new List<string>();

        public void Set<T>(string key, T value)
        {
            values[key] = value;
        }

        public bool TryGet<T>(string key, out T value)
        {
            if (values.TryGetValue(key, out object rawValue) && rawValue is T typedValue)
            {
                value = typedValue;
                return true;
            }

            value = default;
            return false;
        }

        public T GetRequired<T>(string key)
        {
            if (TryGet(key, out T value))
            {
                return value;
            }

            throw new KeyNotFoundException($"Workflow context missing required key: {key}");
        }

        public void Log(string message)
        {
            logs.Add(message);
            Debug.Log($"[WorkFlowTool] {message}");
        }
    }
}
