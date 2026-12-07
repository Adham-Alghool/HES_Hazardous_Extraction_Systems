using System;

[Flags]
public enum HES_Layers
{
    None = 0,
    Mineable = 1,
    RadarSensitive = 2 // Can the radar detect / lock it?
}