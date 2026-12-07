using UnityEngine;

public class Jostle : MonoBehaviour
{
    [SerializeField] private float angle = 4f;
    [SerializeField, Min(0.01f)] private float stepTime = 0.3f;

    private float baseZ;
    private float timer;
    private bool tiltLeft;

    private void Start()
    {
        baseZ = transform.localEulerAngles.z;
        timer = Random.Range(0f, stepTime);
        tiltLeft = Random.value < 0.5f;
        Apply();
    }

    private void Update()
    {
        timer += Time.deltaTime;

        if (timer < stepTime)
            return;

        timer -= stepTime;
        tiltLeft = !tiltLeft;
        Apply();
    }

    private void Apply()
    {
        transform.localRotation = Quaternion.Euler(0f, 0f, baseZ + (tiltLeft ? angle : -angle));
    }
}
