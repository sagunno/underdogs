using UnityEngine;

public class RunningCameraFollow : MonoBehaviour
{
    [SerializeField] private Transform runner;
    [SerializeField] private float lookAhead = 2f;

    private void LateUpdate()
    {
        if (runner == null)
        {
            return;
        }

        Vector3 position = transform.position;
        position.x = runner.position.x + lookAhead;
        transform.position = position;
    }
}