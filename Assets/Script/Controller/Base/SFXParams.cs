using System;

[Serializable]
public struct SFXParams
{
    public SFXParams(string n, float v)
    {
        this.name = n;
        this.value = v;
    }

    public string name;
    public float value;
}