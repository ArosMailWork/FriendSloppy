using System;
using UnityEngine;

namespace FriendSloppy.Core
{
	[CreateAssetMenu(fileName = "Float Variable", menuName = "Scriptable Variables/Float Variable")]
	public class FloatVariable : ScriptableObject
	{
		public float Value;
	}
}
