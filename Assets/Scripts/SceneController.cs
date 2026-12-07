using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

public class SceneController : MonoBehaviour
{
    [Serializable]
    public class Expression
    {
        public string name;
        public Sprite sprite;
    }

    [Serializable]
    public class Character
    {
        public string id;
        public Image image;
        public bool visibleAtStart;
        public Expression[] expressions;
  
        [NonSerialized] public Vector2 position;
        [NonSerialized] public int motionVersion;
        [NonSerialized] public Character followTarget;
        [NonSerialized] public Vector2 followOffset;
        [NonSerialized] public float rumbleStrength;
    }

    // Assign each character image
    public Character[] characters;
    private void Awake()
    {
        // Hide any extra objects that are set to start hidden.
        if (extras != null)
        {
            foreach (ExtraSceneObject extra in extras)
            {
                if (extra != null && extra.target != null && extra.hiddenAtStart)
                    extra.target.SetActive(false);
            }
        }

        if (characters == null)
            return;

        // Set up every character in the list.
        foreach (Character character in characters)
        {
            // Skip entries that are empty or have no Image assigned.
            if (character == null || character.image == null)
                continue;

            character.position = character.image.rectTransform.anchoredPosition;

            character.image.raycastTarget = false;

            // Show or hide the character at start (could add a fade in animation)
            character.image.gameObject.SetActive(character.visibleAtStart);
        }
    }

    //hai denny im invading ur code :3
    //ts is for the scrolling thing for scene two, very simplalalll
    [Header("Main Background Image")]
    public RawImage background;   
    private float scrollSpeed;

    //this is also for the scrollingggg
    private void Update()
    {
        if (background == null || scrollSpeed == 0f) //balh blah blah
            return;

        Rect uv = background.uvRect;
        uv.x = Mathf.Repeat(uv.x - scrollSpeed * Time.unscaledDeltaTime, 1f);
        background.uvRect = uv;
    }

    // Find a character using its ID.
    private Character FindCharacter(string id)
    {
        if (characters != null)
        {
            foreach (Character character in characters)
            {
                // Return
                if (character != null && character.id == id & character.image != null)
                {
                    return character;
                }
            }
        }
        return null;
    }

    // Stop animation
    private void CancelMotion(Character character)
    {
        character.motionVersion++;
        character.image.rectTransform.anchoredPosition = character.position;
    }

    // Yarn
    // <<char_show SceneController "">>
    [YarnCommand("char_show")]
    public void ShowCharacter(string id)
    {
        Character character = FindCharacter(id);
        if (character == null)
            return;

        character.image.gameObject.SetActive(true);
    }

    // <<char_hide SceneController "">>
    [YarnCommand("char_hide")]
    public void HideCharacter(string id)
    {
        Character character = FindCharacter(id);
        if (character == null)
            return;

        character.followTarget = null;
        character.rumbleStrength = 0f;
        CancelMotion(character);

        character.image.gameObject.SetActive(false);
    }

    // <<char_expression SceneController "">>
    // This is for later //

    [YarnCommand("char_expression")]
    public void ChangeExpression(string id, string expressionName)
    {
        Character character = FindCharacter(id);

        if (character == null)
            return;

        if (character.expressions != null)
        {
            foreach (Expression expression in character.expressions)
            {
                if (expression != null && expression.name == expressionName && expression.sprite != null)
                {
                    // Replace the character's displayed sprite.
                    character.image.sprite = expression.sprite;

                    return;
                }
            }
        }
    }

    // <<char_place SceneController "">>
    [YarnCommand("char_place")]
    public void PlaceCharacter(string id, float x, float y)
    {
        Character character = FindCharacter(id);
        if (character == null)
            return;

        CancelMotion(character);

        // Save the new base position.
        character.position = new Vector2(x, y);

        // Move Image
        character.image.rectTransform.anchoredPosition =
            character.position;
    }

    // <<char_move SceneController "">>
    [YarnCommand("char_move")]
    public IEnumerator MoveCharacter(
        string id,
        float x,
        float y,
        float seconds,
        bool wait = true)
    {
        Character character = FindCharacter(id);
        if (character == null)
            yield break;

        CancelMotion(character);
        Coroutine motion = StartCoroutine(
            Animate(character, new Vector2(x, y), seconds, 0, 0)
        );

        // Wait for the animation if wait is true.
        if (wait)
            yield return motion;
    }

    // <<char_hop SceneController "">>
    [YarnCommand("char_hop")]
    public IEnumerator HopCharacter(
        string id,
        float height,
        float seconds,
        bool wait = true)
    {
        Character character = FindCharacter(id);
        if (character == null)
            yield break;

        CancelMotion(character);
        Coroutine motion = StartCoroutine(Animate(character, character.position, seconds, 1, height));

        if (wait)
            yield return motion;
    }

    // <<char_shake SceneController "">>
    [YarnCommand("char_shake")]
    public IEnumerator ShakeCharacter(
        string id,
        float strength,
        float seconds,
        bool wait = true)
    {
        Character character = FindCharacter(id);

        if (character == null)
            yield break;

        CancelMotion(character);

        Coroutine motion = StartCoroutine(Animate(character, character.position, seconds, 2, strength));

        if (wait)
            yield return motion;
    }

    //haii again denny :3
    // <<bg_scroll SceneController 0.15>>
    [YarnCommand("bg_scroll")]
    public void ScrollBackground(float speed)
    {
        scrollSpeed = speed;
    }

    // <<bg_stop SceneController>>
    [YarnCommand("bg_stop")]
    public void StopBackground()
    {
        scrollSpeed = 0f;
    }

    // bg swapping
    [Serializable]
    public class BackgroundImage
    {
        public string id;
        public Texture texture;
    }

    [Header("Background swapping")]
    public BackgroundImage[] backgrounds;

    //sagun bg swappperrrr
    // <<bg_change SceneController (insert bg name))>>
    // swaps the bg art. keeps scroll speed (nichie!!), restarts the position!!!!
    [YarnCommand("bg_change")]
    public void ChangeBackground(string id)
    {
        if (background == null || backgrounds == null)
            return;

        foreach (BackgroundImage entry in backgrounds)
        {
            if (entry != null && entry.id == id && entry.texture != null)
            {
                background.texture = entry.texture;
                background.uvRect = new Rect(0f, 0f, 1f, 1f);
                return;
            }
        }

        Debug.LogWarning("bg_change: no background with id '" + id + "' in the SceneController list.");
    }

    //sagunsss overlay controlll
    // front overlay controlly (for example the blanket on top of spots bed)
    // ---------- Extra Scene Control ----------
    // A list of extra UI objects (overlays, borders, blankets...) that yarn can show or hide..
    [Serializable]
    public class ExtraSceneObject
    {
        public string id;                // the name used in yarn
        public GameObject target;        // the UI object to show / hide
        public bool hiddenAtStart;       // tick to hide it when the scene begins
        public bool fade;                // tick to fade in / out instead of popping
        public float fadeSeconds = 1f;   // default fade time (yarn can override it)

        [NonSerialized] public int fadeVersion;
    }

    [Header("Extra Scene Control")]
    public ExtraSceneObject[] extras;

    [Header("Old Front Control (still works as id \"Front\")")]
    public GameObject frontImage;   // the overlay object that sits in front of the characters!!

    // Find an extra object using its ID, similar to expression sheet and or movement sheet
    private ExtraSceneObject FindExtra(string id)
    {
        if (extras != null)
        {
            foreach (ExtraSceneObject extra in extras)
            {
                if (extra != null && extra.target != null && extra.id == id)
                    return extra;
            }
        }

        // the old Front Image slot keeps working so older scenes need no relinking!! me lazysss
        if (id == "Front" && frontImage != null)
        {
            ExtraSceneObject front = new ExtraSceneObject();
            front.id = "Front";
            front.target = frontImage;
            return front;
        }

        Debug.LogWarning("Extra scene object not found: " + id, this);
        return null;
    }

    // <<extra_show SceneController DreamBorder>>
    // uses the fade box and time set on the list entry.
    // Optional: <<extra_show SceneController DreamBorder 2>> overrides the fade time.!!!
    // Add false at the end to not wait: <<extra_show SceneController DreamBorder 2 false>>
    [YarnCommand("extra_show")]
    public IEnumerator ShowExtra(string id, float seconds = -1f, bool wait = true)
    {
        return SetExtraVisible(id, true, seconds, wait);
    }

    // <<extra_hide SceneController DreamBorder>>!!!
    [YarnCommand("extra_hide")]
    public IEnumerator HideExtra(string id, float seconds = -1f, bool wait = true)
    {
        return SetExtraVisible(id, false, seconds, wait);
    }

    // this is technicaly old but it lowkey still works and im too lazy to relink stuff LOLLL
    [YarnCommand("front_show")]
    public IEnumerator ShowFront()
    {
        return SetExtraVisible("Front", true, -1f, true);
    }

    [YarnCommand("front_hide")]
    public IEnumerator HideFront()
    {
        return SetExtraVisible("Front", false, -1f, true);
    }

    private IEnumerator SetExtraVisible(string id, bool visible, float seconds, bool wait)
    {
        ExtraSceneObject extra = FindExtra(id);
        if (extra == null)
            yield break;

        GameObject target = extra.target;
        CanvasGroup group = target.GetComponent<CanvasGroup>();
        float duration = seconds >= 0f ? seconds : extra.fadeSeconds;

        // a newer command cancels any fade still running on this object.
        extra.fadeVersion++;

        // no fade: just appear or disappear.
        if (!extra.fade || duration <= 0f)
        {
            if (group != null)
                group.alpha = 1f;

            target.SetActive(visible);
            yield break;
        }

        // fading out something that is already hidden.
        if (!visible && !target.activeSelf)
            yield break;

        if (group == null)
            group = target.AddComponent<CanvasGroup>();

        group.blocksRaycasts = false;

        // Fade in starts from invisible. Fade out starts from wherever it is now.
        group.alpha = target.activeSelf ? group.alpha : 0f;
        target.SetActive(true);

        Coroutine fade = StartCoroutine(RunExtraFade(extra, group, visible ? 1f : 0f, duration, extra.fadeVersion));

        if (wait)
            yield return fade;
    }

    private IEnumerator RunExtraFade(ExtraSceneObject extra, CanvasGroup group, float targetAlpha, float seconds, int version)
    {
        float start = group.alpha;
        float elapsed = 0f;

        while (elapsed < seconds)
        {
            // stop if a newer command started on this object...
            if (version != extra.fadeVersion)
                yield break;

            group.alpha = Mathf.Lerp(start, targetAlpha, elapsed / seconds);
            elapsed += Time.unscaledDeltaTime;

            yield return null;
        }

        if (version != extra.fadeVersion)
            yield break;

        group.alpha = targetAlpha;

        // fully faded out: switch it off and reset the alpha for next time.
        if (targetAlpha <= 0f)
        {
            extra.target.SetActive(false);
            group.alpha = 1f;
        }
    }

    // saguns black out fade :3
    [Header("Blackout fade")]
    public CanvasGroup blackout;   // the canvasGroup on the black image
    private int blackoutVersion;

    // <<fade_out SceneController 1>> /// the number is the time it takes in seconds
    // Fades the screen OUT to black. Add false at the end to not wait.
    [YarnCommand("fade_out")]
    public IEnumerator FadeOut(float seconds, bool wait = true)
    {
        return FadeBlackout(1f, seconds, wait);
    }

    // <<fade_in SceneController 1>>
    // Fades the screen IN from black (the scene becomes visible). Add false at the end to not wait.
    [YarnCommand("fade_in")]
    public IEnumerator FadeIn(float seconds, bool wait = true)
    {
        return FadeBlackout(0f, seconds, wait);
    }

    private IEnumerator FadeBlackout(float target, float seconds, bool wait)
    {
        if (blackout == null)
            yield break;

        blackoutVersion++;
        blackout.blocksRaycasts = false;

        Coroutine fade = StartCoroutine(RunBlackoutFade(target, seconds, blackoutVersion));

        if (wait)
            yield return fade;
    }

    private IEnumerator RunBlackoutFade(float target, float seconds, int version)
    {
        float start = blackout.alpha;
        float elapsed = 0f;

        while (elapsed < seconds)
        {
            // Stop if a newer fade started
            if (version != blackoutVersion)
                yield break;

            blackout.alpha = Mathf.Lerp(start, target, elapsed / seconds);
            elapsed += Time.unscaledDeltaTime;

            yield return null;
        }

        if (version == blackoutVersion)
            blackout.alpha = target;
    }


    // Shared animation code used by move, hop, and shake
    // 0 = slide, 1 = hop, 2 = shake
    //  Amount controls hop height or shake strength
    private IEnumerator Animate(
        Character character,
        Vector2 destination,
        float seconds,
        int type,
        float amount)
    {
        int version = character.motionVersion;
        
        Vector2 start = character.position;

        float elapsed = 0f;

        while (elapsed < seconds)
        {
            // Stop if another movement or if the character's Image was destroyed
            if (character.motionVersion != version ||
                character.image == null)
            {
                yield break;
            }

            // Convert elapsed time into progress from 0 to 1.
            float progress = Mathf.Clamp01(elapsed / seconds);

            Vector2 offset = Vector2.zero;

            // SLIDE: this section changes the character's base position.
            if (type == 0)
            {
                float smoothProgress =
                    Mathf.SmoothStep(0f, 1f, progress);

                character.position =
                    Vector2.Lerp(start, destination, smoothProgress);
            }

            // HOP: this section adds temporary vertical movement.
            else if (type == 1)
            {
                offset.y =
                    Mathf.Sin(progress * Mathf.PI) * amount;
            }

            // SHAKE: this section adds temporary horizontal movement.
            else if (type == 2)
            {
                offset.x =
                    Mathf.Sin(progress * Mathf.PI * 10f)
                    * amount
                    * (1f - progress);
            }

            character.image.rectTransform.anchoredPosition = character.position + offset;

            // Add the time since the previous frame.
            // Unscaled time when timeScale is zero.
            elapsed += Time.unscaledDeltaTime;

            yield return null;
        }

        // Check before final position.
        if (character.motionVersion != version || character.image == null)
        {
            yield break;
        }

        if (type == 0)
            character.position = destination;

        // Remove any remaining hop or shake offset
        character.image.rectTransform.anchoredPosition = character.position;
    }

    // <<char_attach SceneController bat Benji 80 40>>!!
    // Glues one character image to another so for example appending like a bat to benji LOLLL
    // Optional last number = rumble strength in pixels: <<char_attach SceneController bat Benji 80 40 5>>
    [YarnCommand("char_attach")]
    public void AttachCharacter(string id, string targetId, float offsetX, float offsetY, float rumble = 0f)
    {
        Character character = FindCharacter(id);
        Character target = FindCharacter(targetId);
        if (character == null || target == null)
            return;

        CancelMotion(character);
        character.followTarget = target;
        character.followOffset = new Vector2(offsetX, offsetY);
        character.rumbleStrength = rumble;
    }

    // <<char_detach SceneController bat>> stops following (it stays where it is)
    [YarnCommand("char_detach")]
    public void DetachCharacter(string id)
    {
        Character character = FindCharacter(id);
        if (character == null)
            return;

        character.followTarget = null;
        character.rumbleStrength = 0f;
        character.position = character.image.rectTransform.anchoredPosition;
    }

    // <<char_rumble SceneController bat 5>> sets the rumble while attached. 0 = stop.
    [YarnCommand("char_rumble")]
    public void RumbleCharacter(string id, float strength)
    {
        Character character = FindCharacter(id);
        if (character == null)
            return;

        character.rumbleStrength = strength;
    }

    // Attached characters copy their target's position after all the animations ran this frame!!!
    private void LateUpdate()
    {
        if (characters == null)
            return;

        foreach (Character character in characters)
        {
            if (character == null || character.image == null ||
                character.followTarget == null || character.followTarget.image == null)
                continue;

            Vector2 rumble = Vector2.zero;

            if (character.rumbleStrength > 0f)
            {
                float time = Time.unscaledTime;
                rumble = new Vector2(Mathf.Sin(time * 70f), Mathf.Cos(time * 53f)) * character.rumbleStrength;
            }

            character.image.rectTransform.anchoredPosition =
                character.followTarget.image.rectTransform.anchoredPosition + character.followOffset + rumble;
        }
    }

    // CLEANUP: stops all motions when the controller is disabled
    private void OnDisable()
    {
        StopAllCoroutines();

        if (characters == null)
            return;

        foreach (Character character in characters)
        {
            if (character != null && character.image != null)
                CancelMotion(character);
        }
    }

    // <<char_scale SceneController Spot 1.3>>!!!
    // hai sagunn here!!! thjis scales the character so we can do certain things (like for example i scale all of them in scene 6) may be redundant but idk i wanted to add it for convenience /continuity
    [YarnCommand("char_scale")]
    public void ScaleCharacter(string id, float scale)
    {
        Character character = FindCharacter(id);
        if (character == null)
            return;

        character.image.rectTransform.localScale = new Vector3(scale, scale, 1f);
    }
}