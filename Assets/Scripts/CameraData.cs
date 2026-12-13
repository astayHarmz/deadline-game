using System;
using System.Collections.Generic;
using UnityEngine;

public enum AnimatronicId
{
    Octopus = 0,
    Ariki_Passive = 1,
    Ariki_Active = 2,
    Savva = 3,
    Octopus_Window = 4,
    Ariki_Start = 5,
    Octopus_Start = 6,
    Savva_Active = 7
}

[Serializable]
public class CameraEntry
{
    public string cameraName;
    public List<AnimatronicId> animatronics = new List<AnimatronicId>();
}

[CreateAssetMenu(fileName = "CameraData", menuName = "Camera Data")]
public class CameraData : ScriptableObject
{
    public List<CameraEntry> cameras = new List<CameraEntry>();
}