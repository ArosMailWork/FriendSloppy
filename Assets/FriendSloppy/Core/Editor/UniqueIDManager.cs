using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace FriendSloppy.Core
{
    public static class UniqueIDManager
    {
        private static readonly Dictionary<string, HashSet<int>> _usedIds = new Dictionary<string, HashSet<int>>();

        public static void AssignUniqueIDs() => AssignMissingUniqueIDs();

        public static void AssignMissingUniqueIDs()
        {
            _usedIds.Clear();
            IEnumerable<ScriptableObject> scriptableObjects = GetAllScriptableObjects();
            int assignedCount = 0;
            int duplicateCount = 0;

            foreach (ScriptableObject scriptableObject in scriptableObjects)
            {
                duplicateCount += ReserveExistingIDs(scriptableObject);
            }

            foreach (ScriptableObject scriptableObject in scriptableObjects)
            {
                if (AssignUniqueIDToObject(scriptableObject))
                {
                    assignedCount++;
                }
            }

            if (duplicateCount > 0)
            {
                Debug.LogError($"UniqueIDManager: Found {duplicateCount} duplicate existing IDs. Existing IDs were not changed.");
            }

            Debug.Log($"UniqueIDManager: Assigned missing unique IDs to {assignedCount} ScriptableObjects");
        }

        public static bool AssignUniqueIDToObject(ScriptableObject scriptableObject)
        {
            if (scriptableObject == null) return false;

            FieldInfo[] fields = scriptableObject.GetType()
                .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            bool assigned = false;

            foreach (FieldInfo field in fields)
            {
                UniqueIDAttribute attribute = field.GetCustomAttribute<UniqueIDAttribute>();
                if (attribute == null || field.FieldType != typeof(int)) continue;

                string groupName = string.IsNullOrEmpty(attribute.GroupName) ? "default" : attribute.GroupName;
                HashSet<int> groupIds = GetOrCreateGroup(groupName);
                int currentValue = (int)field.GetValue(scriptableObject);

                if (currentValue <= 0)
                {
                    int nextId = GetNextUniqueID(groupName);
                    field.SetValue(scriptableObject, nextId);
                    Debug.Log($"Assigned unique ID {nextId} to {scriptableObject.name}.{field.Name} (Group: {groupName})");
                    assigned = true;
                }
                else
                {
                    groupIds.Add(currentValue);
                }
            }

            return assigned;
        }

        public static bool ValidateUniqueIDs()
        {
            _usedIds.Clear();
            bool hasDuplicate = false;

            foreach (ScriptableObject scriptableObject in GetAllScriptableObjects())
            {
                if (scriptableObject == null) continue;

                FieldInfo[] fields = scriptableObject.GetType()
                    .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                foreach (FieldInfo field in fields)
                {
                    UniqueIDAttribute attribute = field.GetCustomAttribute<UniqueIDAttribute>();
                    if (attribute == null || field.FieldType != typeof(int)) continue;

                    string groupName = string.IsNullOrEmpty(attribute.GroupName) ? "default" : attribute.GroupName;
                    HashSet<int> groupIds = GetOrCreateGroup(groupName);
                    int value = (int)field.GetValue(scriptableObject);

                    if (value <= 0) continue;

                    if (!groupIds.Add(value))
                    {
                        Debug.LogError($"Duplicate ID found: {scriptableObject.name}.{field.Name} has ID {value} (Group: {groupName})");
                        hasDuplicate = true;
                    }
                }
            }

            if (!hasDuplicate)
            {
                Debug.Log("UniqueIDManager: All IDs are unique!");
            }

            return !hasDuplicate;
        }

        private static int GetNextUniqueID(string groupName)
        {
            HashSet<int> groupIds = GetOrCreateGroup(groupName);
            int nextId = 1;
            while (groupIds.Contains(nextId))
            {
                nextId++;
            }

            groupIds.Add(nextId);
            return nextId;
        }

        public static HashSet<int> GetUsedIDs(string groupName = "default") =>
            _usedIds.TryGetValue(groupName, out HashSet<int> groupIds)
                ? new HashSet<int>(groupIds)
                : new HashSet<int>();

        private static int ReserveExistingIDs(ScriptableObject scriptableObject)
        {
            if (scriptableObject == null) return 0;

            FieldInfo[] fields = scriptableObject.GetType()
                .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            int duplicateCount = 0;

            foreach (FieldInfo field in fields)
            {
                UniqueIDAttribute attribute = field.GetCustomAttribute<UniqueIDAttribute>();
                if (attribute == null || field.FieldType != typeof(int)) continue;

                string groupName = string.IsNullOrEmpty(attribute.GroupName) ? "default" : attribute.GroupName;
                HashSet<int> groupIds = GetOrCreateGroup(groupName);
                int value = (int)field.GetValue(scriptableObject);

                if (value > 0 && !groupIds.Add(value))
                {
                    Debug.LogError($"Duplicate existing ID found: {scriptableObject.name}.{field.Name} has ID {value} (Group: {groupName}). Existing IDs were not changed.");
                    duplicateCount++;
                }
            }

            return duplicateCount;
        }

        private static HashSet<int> GetOrCreateGroup(string groupName)
        {
            if (!_usedIds.TryGetValue(groupName, out HashSet<int> groupIds))
            {
                groupIds = new HashSet<int>();
                _usedIds[groupName] = groupIds;
            }

            return groupIds;
        }

        private static IEnumerable<ScriptableObject> GetAllScriptableObjects() =>
            Resources.FindObjectsOfTypeAll<ScriptableObject>();
    }
}