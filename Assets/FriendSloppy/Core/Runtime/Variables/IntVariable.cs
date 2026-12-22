using System;
using UnityEngine;

namespace FriendSloppy.Core
{
	[CreateAssetMenu(fileName = "Int Variable", menuName = "Scriptable Variables/Int Variable")]
	public class IntVariable : ScriptableObject
	{
		public int Value;
	}
}
