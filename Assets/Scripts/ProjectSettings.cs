using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ProjectSettings : MonoBehaviour
{
    [Header("Performance Settings")]
    public bool highPriority = true;
    public int targetFrameRate = 75;

    private void Start()
    {
        if (highPriority)
        {
            Application.runInBackground = true;
        }

        Application.targetFrameRate = targetFrameRate;
    }
}
