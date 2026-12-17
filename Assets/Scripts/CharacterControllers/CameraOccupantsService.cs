using System;
using System.Collections.Generic;
using UnityEngine;

public class CameraOccupantsService : MonoBehaviour
{
    [SerializeField] private CameraData cameraData;

    public event Action<int> OnCameraChanged;

    private void Awake()
    {
        ClearAllCameras();
    }

    public bool AddToCamera(int cameraIndex, AnimatronicId id)
    {
        if (!IsValidCamera(cameraIndex))
            return false;

        List<AnimatronicId> list = cameraData.cameras[cameraIndex].animatronics;
        if (list.Contains(id))
            return false;

        list.Add(id);
        OnCameraChanged?.Invoke(cameraIndex);
        return true;
    }

    public bool RemoveFromCamera(int cameraIndex, AnimatronicId id)
    {
        if (!IsValidCamera(cameraIndex))
            return false;

        if (!cameraData.cameras[cameraIndex].animatronics.Remove(id))
            return false;

        OnCameraChanged?.Invoke(cameraIndex);
        return true;
    }

    public void MoveBetweenCameras(AnimatronicId id, int fromCameraIndex, int toCameraIndex)
    {
        bool removed = RemoveFromCamera(fromCameraIndex, id);
        bool added = AddToCamera(toCameraIndex, id);

        if (!removed && !added)
            return;
    }

    public void ClearCamera(int cameraIndex)
    {
        if (!IsValidCamera(cameraIndex))
            return;

        List<AnimatronicId> list = cameraData.cameras[cameraIndex].animatronics;
        if (list.Count == 0)
            return;

        list.Clear();
        OnCameraChanged?.Invoke(cameraIndex);
    }

    public void ClearAllCameras()
    {
        if (cameraData == null || cameraData.cameras == null)
            return;

        for (int i = 0; i < cameraData.cameras.Count; i++)
            ClearCamera(i);
    }

    private bool IsValidCamera(int cameraIndex)
    {
        return cameraData != null
               && cameraData.cameras != null
               && cameraIndex >= 0
               && cameraIndex < cameraData.cameras.Count
               && cameraData.cameras[cameraIndex].animatronics != null;
    }
}