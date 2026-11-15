using UnityEngine;

public class CatchGamePlayer : MonoBehaviour
{
    [Header("Game Manager")]
    public CatchGameManager gameManager;

    [Header("Movement")]
    public float maxSpeed;
    public float acceleration;
    public float braking;
    public float friction;
    public float moveLimit;

    [Header("Catching")]
    public Transform catchPoint;
    public float catchRadius = 1f;

    private float currentSpeed;
    private Vector3 startingPosition;

    void Awake()
    {
        startingPosition = transform.position;
    }

    void Update()
    {
        if (gameManager == null || !gameManager.IsPlaying)
        {
            currentSpeed = 0f;
            return;
        }

        float input = 0f;

        if (Input.GetKey(KeyCode.A) ||
            Input.GetKey(KeyCode.LeftArrow))
        {
            input -= 1f;
        }

        if (Input.GetKey(KeyCode.D) ||
            Input.GetKey(KeyCode.RightArrow))
        {
            input += 1f;
        }

        float changeRate = acceleration;

        if (input == 0f)
        {
            changeRate = friction;
        }
        else if (currentSpeed * input < 0f)
        {
            changeRate = braking;
        }

        currentSpeed = Mathf.MoveTowards(
            currentSpeed,
            input * maxSpeed,
            changeRate * Time.deltaTime
        );

        Vector3 position = transform.position;

        position.x += currentSpeed * Time.deltaTime;

        position.x = Mathf.Clamp(
            position.x,
            -moveLimit,
            moveLimit
        );

        if ((position.x >= moveLimit && currentSpeed > 0f) ||
            (position.x <= -moveLimit && currentSpeed < 0f))
        {
            currentSpeed = 0f;
        }

        transform.position = position;
    }

    public bool TryCatch(CatchGameBall ball)
    {
        if (gameManager == null ||
            !gameManager.IsPlaying ||
            catchPoint == null ||
            ball == null)
        {
            return false;
        }

        float distance = Vector2.Distance(
            catchPoint.position,
            ball.transform.position
        );

        return distance <= catchRadius;
    }

    public void ResetPlayer()
    {
        currentSpeed = 0f;
        transform.position = startingPosition;
    }

    void OnDisable()
    {
        currentSpeed = 0f;
    }

    void OnDrawGizmosSelected()
    {
        if (catchPoint == null)
        {
            return;
        }

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(catchPoint.position, catchRadius);
    }
}