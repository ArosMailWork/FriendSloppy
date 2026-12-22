using System;
using UnityEngine;
using FriendSloppy.Core;

namespace FriendSloppy.Features.HandItems
{
    [CreateAssetMenu(fileName = "SpawnableSO", menuName = "Spawnable/SpawnableSO")]
    public class SpawnableSO : ScriptableObject
    {
        [UniqueID("spawnables")]
        public int spawnableID;

        public string spawnableName;

        [TextArea(3, 10)]
        public string spawnableDescription;

        public GameObject prefab;
    }
}
