using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class TouchControlsUI : MonoBehaviour
{
    [Header("Control References")]
    [SerializeField] private GameObject joystickContainer;
    [SerializeField] private Image joystickBackground;
    [SerializeField] private Image joystickHandle;
    [SerializeField] private Button jumpButton;
    [SerializeField] private Button dashButton;
    [SerializeField] private Button attackButton;
    [SerializeField] private Button magicButton;

    [Header("Settings")]
    [SerializeField] private float joystickRadius = 50f;
    [SerializeField] private bool showOnMobileOnly = true;

    private Vector2 joystickInput = Vector2.zero;
    private bool isJoystickActive = false;
    private Vector2 joystickOrigin;
    private bool jumpQueued = false;
    private bool dashQueued = false;
    private bool attackQueued = false;
    private bool magicQueued = false;

    public static TouchControlsUI Instance { get; private set; }

    public Vector2 JoystickInput => joystickInput;
    public bool JumpPressed => jumpQueued;
    public bool DashPressed => dashQueued;
    public bool AttackPressed => attackQueued;
    public bool MagicPressed => magicQueued;
    public bool HasAnyButtonPress => jumpQueued || dashQueued || attackQueued || magicQueued;
    public bool HasAnyInput => HasAnyButtonPress || Mathf.Abs(joystickInput.x) > 0.01f;

    void Awake()
    {
        Instance = this;

        if (showOnMobileOnly)
        {
#if UNITY_STANDALONE || UNITY_EDITOR
            gameObject.SetActive(false);
            return;
#endif
        }
    }

    void Start()
    {
        if (jumpButton != null)
        {
            AddButtonListener(jumpButton, () => jumpQueued = true, null);
        }
        if (dashButton != null)
        {
            AddButtonListener(dashButton, () => dashQueued = true, null);
        }
        if (attackButton != null)
        {
            AddButtonListener(attackButton, () => attackQueued = true, null);
        }
        if (magicButton != null)
        {
            AddButtonListener(magicButton, () => magicQueued = true, null);
        }

        if (joystickBackground != null)
        {
            EventTrigger trigger = joystickBackground.gameObject.AddComponent<EventTrigger>();

            EventTrigger.Entry pointerDown = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            pointerDown.callback.AddListener((data) => OnJoystickPointerDown((PointerEventData)data));
            trigger.triggers.Add(pointerDown);

            EventTrigger.Entry drag = new EventTrigger.Entry { eventID = EventTriggerType.Drag };
            drag.callback.AddListener((data) => OnJoystickDrag((PointerEventData)data));
            trigger.triggers.Add(drag);

            EventTrigger.Entry pointerUp = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            pointerUp.callback.AddListener((data) => OnJoystickPointerUp((PointerEventData)data));
            trigger.triggers.Add(pointerUp);
        }
    }

    private void AddButtonListener(Button button, System.Action onPress, System.Action onRelease)
    {
        EventTrigger trigger = button.gameObject.AddComponent<EventTrigger>();

        EventTrigger.Entry pointerDown = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
        pointerDown.callback.AddListener((data) => onPress?.Invoke());
        trigger.triggers.Add(pointerDown);

        if (onRelease != null)
        {
            EventTrigger.Entry pointerUp = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            pointerUp.callback.AddListener((data) => onRelease?.Invoke());
            trigger.triggers.Add(pointerUp);
        }
    }

    public bool ConsumeJumpPressed()
    {
        if (!jumpQueued) return false;
        jumpQueued = false;
        return true;
    }

    public bool ConsumeDashPressed()
    {
        if (!dashQueued) return false;
        dashQueued = false;
        return true;
    }

    public bool ConsumeAttackPressed()
    {
        if (!attackQueued) return false;
        attackQueued = false;
        return true;
    }

    public bool ConsumeMagicPressed()
    {
        if (!magicQueued) return false;
        magicQueued = false;
        return true;
    }

    private void OnJoystickPointerDown(PointerEventData eventData)
    {
        isJoystickActive = true;
        joystickOrigin = eventData.position;
    }

    private void OnJoystickDrag(PointerEventData eventData)
    {
        if (!isJoystickActive) return;

        Vector2 direction = eventData.position - joystickOrigin;
        float distance = Vector2.Distance(eventData.position, joystickOrigin);

        if (distance > joystickRadius)
        {
            direction = direction.normalized * joystickRadius;
        }

        joystickInput = direction / joystickRadius;

        if (joystickHandle != null)
        {
            joystickHandle.rectTransform.anchoredPosition = direction;
        }
    }

    private void OnJoystickPointerUp(PointerEventData eventData)
    {
        isJoystickActive = false;
        joystickInput = Vector2.zero;

        if (joystickHandle != null)
        {
            joystickHandle.rectTransform.anchoredPosition = Vector2.zero;
        }
    }

    public static TouchControlsUI CreateRuntimeUI()
    {
        GameObject go = new GameObject("TouchControlsUI");
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        go.AddComponent<UnityEngine.UI.CanvasScaler>();
        go.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        TouchControlsUI controls = go.AddComponent<TouchControlsUI>();

        return controls;
    }
}
