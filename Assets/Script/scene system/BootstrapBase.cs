using Cysharp.Threading.Tasks;
using UnityEngine;

// Base ScriptableObject to allow Inspector assignment
public abstract class BootstrapBase : ScriptableObject
{
    public abstract UniTask Load();
}