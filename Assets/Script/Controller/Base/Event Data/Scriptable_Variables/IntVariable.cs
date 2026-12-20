using System;
using UnityEngine;

namespace SkyBrave_Toolkit.Scripts.Scriptable_Variables
{
	[CreateAssetMenu(fileName = "Int Variable", menuName = "Scriptable Variables/Int Variable")]
	public class IntVariable : ScriptableObject
	{
		public int Value;
	}
}
