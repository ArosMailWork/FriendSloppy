using System;
using UnityEngine;

namespace FriendSloppy.Core
{
    [AttributeUsage(AttributeTargets.Field)]
    public class UniqueIDAttribute : PropertyAttribute
    {
        public string GroupName { get; private set; }
        public UniqueIDAttribute(string groupName = "")
        {
            this.GroupName = groupName;
        }
    }
}