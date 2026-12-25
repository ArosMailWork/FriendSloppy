// Npc feature: a place the heretic hunter patrols to. Spread them over every floor; without any he picks random points.
using System.Collections.Generic;
using UnityEngine;

namespace FriendSloppy.Features.Npc
{
    public class NpcPatrolPoint : MonoBehaviour
    {
        public static readonly List<NpcPatrolPoint> All = new List<NpcPatrolPoint>();

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);
    }
}
