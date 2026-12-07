using UnityEngine;
using UnityEngine.UI;

// Floats over the nearest thing you can use: [button] Talk / Search / Enter.
public class InteractionPromptUI : MonoBehaviour
{
    public static InteractionPromptUI Instance { get; private set; }

    public RectTransform root;
    public InputPrompt prompt;
    public Text verbText;

    Interactable target;

    void Awake()
    {
        Instance = this;
        if (root == null) root = transform as RectTransform;
        if (root != null) root.gameObject.SetActive(false);
    }

    public static void Show(Interactable i)
    {
        if (Instance == null) return;
        Instance.target = i;
        if (Instance.root != null && Instance.root.gameObject.activeSelf != (i != null)) Instance.root.gameObject.SetActive(i != null);
        if (i != null && Instance.verbText != null) Instance.verbText.text = i.verb;
    }

    void LateUpdate()
    {
        if (target == null || root == null || Camera.main == null) return;
        if (!target.CanInteract || DialogueBox.IsOpen) { root.gameObject.SetActive(false); target = null; return; }
        Vector3 p = Camera.main.WorldToScreenPoint(target.PromptPoint);
        root.position = new Vector3(p.x, p.y + Mathf.Sin(Time.unscaledTime * 4f) * 4f, 0f);
    }
}
