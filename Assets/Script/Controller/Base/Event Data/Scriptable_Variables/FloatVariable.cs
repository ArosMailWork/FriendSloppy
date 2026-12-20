using System;
using UnityEngine;

namespace SkyBrave_Toolkit.Scripts.Scriptable_Variables
{
	[CreateAssetMenu(fileName = "Float Variable", menuName = "Scriptable Variables/Float Variable")]
	public class FloatVariable : ScriptableObject
	{
		public float Value;
	}
}
