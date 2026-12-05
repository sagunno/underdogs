using UnityEngine;

public class BattingSpriteAnimation : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private Sprite[] windUpFrames;
    [SerializeField] private Sprite[] releaseFrames;

    [SerializeField, Min(0.01f)] private float idleFrameTime;
    [SerializeField, Min(0.01f)] private float releaseFrameTime;

    private enum Pose { Idle, WindUp, Release }

    private Pose pose;
    private float poseStartedAt;
    private float windUpDuration;

    public void BeginWindUp(float duration)
    {
        pose = Pose.WindUp;
        poseStartedAt = Time.time;
        windUpDuration = Mathf.Max(0.01f, duration);
    }

    public void Release()
    {
        pose = Pose.Release;
        poseStartedAt = Time.time;
        ShowFrame(releaseFrames, 0);
    }

    public void ReturnToIdle()
    {
        pose = Pose.Idle;
        poseStartedAt = Time.time;
    }

    private void LateUpdate()
    {
        if (spriteRenderer == null || Time.timeScale <= 0f)
            return;

        float elapsed = Time.time - poseStartedAt;

        if (pose == Pose.WindUp)
        {
            int count = windUpFrames?.Length ?? 0;
            if (count > 0)
            {
                float progress = Mathf.Clamp01(elapsed / windUpDuration);
                int index = Mathf.Min(Mathf.FloorToInt(progress * count), count - 1);
                ShowFrame(windUpFrames, index);
            }

            return;
        }

        if (pose == Pose.Release)
        {
            int index = Mathf.FloorToInt(elapsed / releaseFrameTime);
            if (index < (releaseFrames?.Length ?? 0))
            {
                ShowFrame(releaseFrames, index);
                return;
            }

            ReturnToIdle();
            elapsed = 0f;
        }

        int idleCount = idleFrames?.Length ?? 0;
        if (idleCount > 0)
        {
            int index = Mathf.FloorToInt(elapsed / idleFrameTime) % idleCount;
            ShowFrame(idleFrames, index);
        }
    }

    private void ShowFrame(Sprite[] frames, int index)
    {
        if (spriteRenderer != null && frames != null &&
            index >= 0 && index < frames.Length && frames[index] != null)
        {
            spriteRenderer.sprite = frames[index];
        }
    }
}