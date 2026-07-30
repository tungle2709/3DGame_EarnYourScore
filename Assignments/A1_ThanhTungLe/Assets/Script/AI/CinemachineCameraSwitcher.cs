using UnityEngine;
using Unity.Cinemachine;

// Cycles through the Cinemachine cameras every time the space bar is pressed
public class CinemachineCameraSwitcher : MonoBehaviour
{
    [Header("Cameras to cycle with the space bar")]
    public CinemachineCamera[] cameras;

    [Header("Priorities")]
    public int activePriority = 20;
    public int inactivePriority = 10;

    private int currentIndex;

    void Start()
    {
        Activate(0);
    }

    void Update()
    {
        if (cameras == null || cameras.Length == 0)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            Activate((currentIndex + 1) % cameras.Length);
        }
    }

    void Activate(int index)
    {
        if (cameras == null || cameras.Length == 0)
        {
            return;
        }

        currentIndex = index;

        // The brain always shows whichever camera has the highest priority
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] != null)
            {
                cameras[i].Priority = (i == currentIndex) ? activePriority : inactivePriority;
            }
        }
    }
}
