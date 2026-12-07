using System.Collections;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public enum DodoriaDialogueSpeaker
{
    Goku,
    Dodoria,
    Narrator
}

public struct DodoriaDialogueLine
{
    public DodoriaDialogueSpeaker Speaker;
    public string Text;

    public DodoriaDialogueLine(DodoriaDialogueSpeaker speaker, string text)
    {
        Speaker = speaker;
        Text = text;
    }
}

/// <summary>Small Level 02 dialogue presenter built from the supplied Goku and Dodoria frames.</summary>
public class DodoriaDialogueUI2D : MonoBehaviour
{
    private const float TypewriterCharactersPerSecond = 42f;
    private const string GokuFramePath = "Pics/DodoriaDialogue/goku_chat_ui";
    private const string DodoriaFramePath = "Pics/DodoriaDialogue/dodoria_chat_ui";

    private Canvas dialogueCanvas;
    private Image frameImage;
    private Text dialogueText;
    private Image narrationBackground;
    private Text narrationText;
    private Sprite gokuFrame;
    private Sprite dodoriaFrame;
    private bool isPlaying;

    private void Awake()
    {
        CreateDialogueCanvas();
    }

    private void CreateDialogueCanvas()
    {
        GameObject canvasObject = new GameObject("DodoriaDialogueCanvas");
        canvasObject.transform.SetParent(transform, false);

        dialogueCanvas = canvasObject.AddComponent<Canvas>();
        dialogueCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        dialogueCanvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        RectTransform frameRect = UIHelper2D.CreateRect(canvasObject.transform, "DialogueFrame",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1774f, 887f));
        frameRect.pivot = new Vector2(0.5f, 0f);
        frameImage = frameRect.gameObject.AddComponent<Image>();
        frameImage.preserveAspect = true;
        frameImage.raycastTarget = false;

        dialogueText = UIHelper2D.CreateText(frameRect, "DialogueText", "", 28,
            TextAnchor.MiddleLeft, new Vector2(0.275f, 0.285f), new Vector2(0.905f, 0.515f),
            Vector2.zero, Vector2.zero, new Color(0.13f, 0.11f, 0.12f, 1f), false, true);
        dialogueText.horizontalOverflow = HorizontalWrapMode.Wrap;
        dialogueText.verticalOverflow = VerticalWrapMode.Truncate;
        dialogueText.resizeTextForBestFit = true;
        dialogueText.resizeTextMinSize = 20;
        dialogueText.resizeTextMaxSize = 28;
        dialogueText.raycastTarget = false;

        RectTransform narrationRect = UIHelper2D.CreateRect(canvasObject.transform, "NarrationPanel",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 260f));
        narrationBackground = narrationRect.gameObject.AddComponent<Image>();
        narrationBackground.sprite = UIHelper2D.GetWhiteSprite();
        narrationBackground.color = new Color(0.025f, 0.035f, 0.06f, 0.88f);
        narrationBackground.raycastTarget = false;
        narrationText = UIHelper2D.CreateText(narrationRect, "NarrationText", "", 34,
            TextAnchor.MiddleCenter, new Vector2(0.06f, 0.1f), new Vector2(0.94f, 0.9f),
            Vector2.zero, Vector2.zero, Color.white, true, true);
        narrationText.fontStyle = FontStyle.BoldAndItalic;
        narrationText.resizeTextForBestFit = true;
        narrationText.resizeTextMinSize = 24;
        narrationText.resizeTextMaxSize = 34;
        narrationText.horizontalOverflow = HorizontalWrapMode.Wrap;
        narrationText.verticalOverflow = VerticalWrapMode.Truncate;
        narrationText.raycastTarget = false;
        narrationRect.gameObject.SetActive(false);

        gokuFrame = Resources.Load<Sprite>(GokuFramePath);
        dodoriaFrame = Resources.Load<Sprite>(DodoriaFramePath);
        dialogueCanvas.enabled = false;
    }

    public IEnumerator PlaySequence(DodoriaDialogueLine[] lines, bool keepPlayerLocked = false)
    {
        if (isPlaying || lines == null || lines.Length == 0 || dialogueCanvas == null)
            yield break;

        isPlaying = true;
        PlayerController2D player = PlayerHealth2D.FindController();
        if (player != null)
            player.SetDialogueLocked(true);

        dialogueCanvas.enabled = true;
        bool interrupted = false;
        foreach (DodoriaDialogueLine line in lines)
        {
            bool isNarration = line.Speaker == DodoriaDialogueSpeaker.Narrator;
            bool isGokuSpeaking = line.Speaker == DodoriaDialogueSpeaker.Goku;
            frameImage.transform.parent.gameObject.SetActive(!isNarration);
            narrationBackground.gameObject.SetActive(isNarration);
            frameImage.sprite = isGokuSpeaking ? gokuFrame : dodoriaFrame;
            RectTransform textRect = dialogueText.rectTransform;
            textRect.anchorMin = isGokuSpeaking ? new Vector2(0.275f, 0.285f) : new Vector2(0.08f, 0.285f);
            textRect.anchorMax = isGokuSpeaking ? new Vector2(0.905f, 0.515f) : new Vector2(0.725f, 0.515f);
            dialogueText.alignment = isGokuSpeaking ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            Text activeText = isNarration ? narrationText : dialogueText;
            activeText.text = "";

            int shownCharacters = 0;
            float revealProgress = 0f;
            while (shownCharacters < line.Text.Length)
            {
                PlayerHealth2D health = PlayerHealth2D.FindPlayer();
                if (health != null && health.IsDead)
                {
                    interrupted = true;
                    break;
                }

                if (WasAdvancePressed())
                {
                    activeText.text = line.Text;
                    shownCharacters = line.Text.Length;
                    break;
                }

                revealProgress += Time.unscaledDeltaTime * TypewriterCharactersPerSecond;
                int targetCharacters = Mathf.Min(line.Text.Length, Mathf.FloorToInt(revealProgress));
                if (targetCharacters > shownCharacters)
                {
                    shownCharacters = targetCharacters;
                    activeText.text = line.Text.Substring(0, shownCharacters);
                }
                yield return null;
            }

            if (interrupted)
                break;

            while (WasAdvanceHeld())
                yield return null;

            bool advance = false;
            while (!advance)
            {
                PlayerHealth2D health = PlayerHealth2D.FindPlayer();
                if (health != null && health.IsDead)
                {
                    interrupted = true;
                    break;
                }
                advance = WasAdvancePressed();
                if (!advance)
                    yield return null;
            }

            if (interrupted)
                break;
        }

        dialogueText.text = "";
        narrationText.text = "";
        frameImage.transform.parent.gameObject.SetActive(true);
        narrationBackground.gameObject.SetActive(false);
        dialogueCanvas.enabled = false;
        if (player != null && !keepPlayerLocked)
            player.SetDialogueLocked(false);
        isPlaying = false;
    }

    private static bool WasAdvancePressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        return keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return);
#else
        return false;
#endif
    }

    private static bool WasAdvanceHeld()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        return keyboard != null && (keyboard.eKey.isPressed || keyboard.enterKey.isPressed);
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.Return);
#else
        return false;
#endif
    }
}
