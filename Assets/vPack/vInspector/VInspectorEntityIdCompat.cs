#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;


namespace VInspector.Libs
{
    // InstanceID / EntityId compatibility layer.
    //
    // Unity 6.3 switched the Editor internals (TreeView ids, ProjectBrowser, SceneHierarchy,
    // selection) from int instance ids to EntityId, and Unity 6.5 turned the remaining int APIs,
    // plus every EntityId <-> int cast, into compile errors.
    //
    // The package keeps working with int ids internally. Every place that crosses into Unity
    // goes through these helpers, so the same source compiles on Unity 2021/2022/2023, 6.0-6.2,
    // 6.3/6.4 and 6.5+.
    //
    // ToIid() keeps exactly what Unity's own (now obsolete) EntityId -> int operator returns:
    // the low 32 bits of the raw value. ToEntityId() is Unity's int -> EntityId operator, which
    // 6.5 still allows (warning only), so an int produced by ToIid() round-trips back to the
    // same EntityId.
    public static partial class VUtils
    {

        // Lets "item.id.ToIid()" compile whether the id is an int (older Unity) or an EntityId (6.3+).
        public static int ToIid(this int iid) => iid;

        public static int GetIid(this Object o)
        {
#if UNITY_6000_3_OR_NEWER
            return o.GetEntityId().ToIid();
#else
            return o.GetInstanceID();
#endif
        }


#if UNITY_6000_2_OR_NEWER

        public static int ToIid(this EntityId entityId)
        {
#if UNITY_6000_5_OR_NEWER
            return unchecked((int)(uint)EntityId.ToULong(entityId));
#else
            return (int)entityId;
#endif
        }

        public static EntityId ToEntityId(this int iid)
        {
#pragma warning disable CS0618
            return (EntityId)iid;
#pragma warning restore CS0618
        }

#endif


        // Reads an id that Unity hands out as either int (before 6.3) or EntityId (6.3+).
        public static int ToIidAny(object id)
        {
            if (id is int i) return i;
#if UNITY_6000_2_OR_NEWER
            if (id is EntityId e) return e.ToIid();
#endif
            return 0;
        }

        // Reads a list of ids (List<int> before 6.3, List<EntityId> from 6.3) as List<int>.
        // A List<int> is returned as is, so callers keep seeing the live Unity list on old versions.
        public static List<int> ToIidList(object ids)
        {
            if (ids == null) return null;
            if (ids is List<int> intList) return intList;
            if (ids is IEnumerable<int> ints) return ints.ToList();
#if UNITY_6000_2_OR_NEWER
            if (ids is IEnumerable<EntityId> entityIds) return entityIds.Select(r => r.ToIid()).ToList();
#endif
            var result = new List<int>();
            if (ids is IEnumerable enumerable)
                foreach (var r in enumerable)
                    result.Add(ToIidAny(r));
            return result;
        }


        // Mirrors a change made to an int copy (from ToIidList) back into Unity's own id list.
        // Before 6.3 the copy IS the Unity list, so there is nothing left to do.
        public static void AddIidToUnityList(object unityList, List<int> intCopy, int iid)
        {
            if (ReferenceEquals(unityList, intCopy)) return;
#if UNITY_6000_2_OR_NEWER
            if (unityList is List<EntityId> entityIds) entityIds.Add(iid.ToEntityId());
#endif
        }

        public static void RemoveIidFromUnityList(object unityList, List<int> intCopy, int iid)
        {
            if (ReferenceEquals(unityList, intCopy)) return;
#if UNITY_6000_2_OR_NEWER
            if (unityList is List<EntityId> entityIds) entityIds.Remove(iid.ToEntityId());
#endif
        }


        // Arguments for reflected Unity internals, which take EntityId from 6.3 on.
        public static object IidArg(int iid)
        {
#if UNITY_6000_3_OR_NEWER
            return iid.ToEntityId();
#else
            return iid;
#endif
        }

        public static object IidArrayArg(IEnumerable<int> iids)
        {
#if UNITY_6000_3_OR_NEWER
            return iids.Select(r => r.ToEntityId()).ToArray();
#else
            return iids.ToArray();
#endif
        }

        public static object IidListArg(IEnumerable<int> iids)
        {
#if UNITY_6000_3_OR_NEWER
            return iids.Select(r => r.ToEntityId()).ToList();
#else
            return iids.ToList();
#endif
        }


        public static Object IidToObject(int iid)
        {
#if UNITY_6000_3_OR_NEWER
            return EditorUtility.EntityIdToObject(iid.ToEntityId());
#else
            return EditorUtility.InstanceIDToObject(iid);
#endif
        }

        public static Object IidToObject_Resources(int iid)
        {
#if UNITY_6000_3_OR_NEWER
            return Resources.EntityIdToObject(iid.ToEntityId());
#else
            return Resources.InstanceIDToObject(iid);
#endif
        }

        public static string IidToAssetPath(int iid)
        {
#if UNITY_6000_3_OR_NEWER
            return AssetDatabase.GetAssetPath(iid.ToEntityId());
#else
            return AssetDatabase.GetAssetPath(iid);
#endif
        }


        public static bool SelectionContainsIid(int iid)
        {
#if UNITY_6000_3_OR_NEWER
            return Selection.Contains(iid.ToEntityId());
#else
            return Selection.Contains(iid);
#endif
        }

        public static int[] SelectionIids
        {
            get
            {
#if UNITY_6000_3_OR_NEWER
                return Selection.entityIds.Select(r => r.ToIid()).ToArray();
#else
                return Selection.instanceIDs;
#endif
            }
        }


        // Scene handle as int. Hierarchy tree items use the scene handle as the scene row id.
        public static int GetHandleIid(this Scene scene)
        {
#if UNITY_6000_5_OR_NEWER
            return unchecked((int)(uint)scene.handle.GetRawData());
#else
            return scene.handle;
#endif
        }


        public static int GlobalObjectIdToIid(GlobalObjectId globalObjectId)
        {
#if UNITY_6000_3_OR_NEWER
            return GlobalObjectId.GlobalObjectIdentifierToEntityIdSlow(globalObjectId).ToIid();
#else
            return GlobalObjectId.GlobalObjectIdentifierToInstanceIDSlow(globalObjectId);
#endif
        }

        public static void GlobalObjectIdsToIids(GlobalObjectId[] identifiers, int[] outputIids)
        {
#if UNITY_6000_3_OR_NEWER
            var outputEntityIds = new EntityId[outputIids.Length];

            GlobalObjectId.GlobalObjectIdentifiersToEntityIdsSlow(identifiers, outputEntityIds);

            for (int i = 0; i < outputEntityIds.Length; i++)
                outputIids[i] = outputEntityIds[i].ToIid();
#else
            GlobalObjectId.GlobalObjectIdentifiersToInstanceIDsSlow(identifiers, outputIids);
#endif
        }

        public static void IidsToGlobalObjectIds(int[] iids, GlobalObjectId[] outputIdentifiers)
        {
#if UNITY_6000_3_OR_NEWER
            GlobalObjectId.GetGlobalObjectIdsSlow(iids.Select(r => r.ToEntityId()).ToArray(), outputIdentifiers);
#else
            GlobalObjectId.GetGlobalObjectIdsSlow(iids, outputIdentifiers);
#endif
        }

    }
}
#endif
