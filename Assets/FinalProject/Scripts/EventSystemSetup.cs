using UnityEngine;
using UnityEngine.EventSystems;
#if !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

// Adds the UI input module so menus work with mouse, keyboard and gamepad.
// With the Input System, menu keys follow Settings > Keybinds
// (plus arrow keys, Enter, Esc and the gamepad, which always work).
[DefaultExecutionOrder(-1000)]
[RequireComponent(typeof(EventSystem))]
public class EventSystemSetup : MonoBehaviour
{
#if !ENABLE_LEGACY_INPUT_MANAGER
    InputSystemUIInputModule module;
    InputActionAsset actions;
#endif

    void Awake()
    {
        if (GetComponent<BaseInputModule>() != null) return;

#if ENABLE_LEGACY_INPUT_MANAGER
        // Project Settings > Player > Active Input Handling = "Input Manager (Old)" or "Both"
        gameObject.AddComponent<StandaloneInputModule>();
#else
        module = gameObject.AddComponent<InputSystemUIInputModule>();
        BuildActions();
        GameInput.Changed += BuildActions;
#endif
    }

#if !ENABLE_LEGACY_INPUT_MANAGER
    void OnDestroy()
    {
        GameInput.Changed -= BuildActions;
        if (actions != null) Destroy(actions);
    }

    void BuildActions()
    {
        if (module == null) return;
        InputActionAsset old = actions;
        actions = ScriptableObject.CreateInstance<InputActionAsset>();
        actions.name = "Menu Controls";
        InputActionMap map = actions.AddActionMap("UI");

        InputAction point = map.AddAction("Point", InputActionType.PassThrough, "<Mouse>/position", expectedControlLayout: "Vector2");
        InputAction click = map.AddAction("Click", InputActionType.PassThrough, "<Mouse>/leftButton", expectedControlLayout: "Button");
        InputAction rightClick = map.AddAction("RightClick", InputActionType.PassThrough, "<Mouse>/rightButton", expectedControlLayout: "Button");
        InputAction middleClick = map.AddAction("MiddleClick", InputActionType.PassThrough, "<Mouse>/middleButton", expectedControlLayout: "Button");
        InputAction scroll = map.AddAction("ScrollWheel", InputActionType.PassThrough, "<Mouse>/scroll", expectedControlLayout: "Vector2");

        InputAction navigate = map.AddAction("Navigate", InputActionType.PassThrough, expectedControlLayout: "Vector2");
        navigate.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
        navigate.AddCompositeBinding("2DVector")
            .With("Up", GameInput.Path(GameAction.MoveUp)).With("Down", GameInput.Path(GameAction.MoveDown))
            .With("Left", GameInput.Path(GameAction.MoveLeft)).With("Right", GameInput.Path(GameAction.MoveRight));
        navigate.AddBinding("<Gamepad>/leftStick");
        navigate.AddBinding("<Gamepad>/dpad");

        InputAction submit = map.AddAction("Submit", InputActionType.Button, "<Keyboard>/enter");
        submit.AddBinding("<Keyboard>/numpadEnter");
        submit.AddBinding(GameInput.Path(GameAction.Confirm));
        submit.AddBinding("<Gamepad>/buttonSouth");

        InputAction cancel = map.AddAction("Cancel", InputActionType.Button, "<Keyboard>/escape");
        cancel.AddBinding(GameInput.Path(GameAction.Cancel));
        cancel.AddBinding("<Gamepad>/buttonEast");

        module.enabled = false;
        module.actionsAsset = actions;
        module.point = InputActionReference.Create(point);
        module.leftClick = InputActionReference.Create(click);
        module.rightClick = InputActionReference.Create(rightClick);
        module.middleClick = InputActionReference.Create(middleClick);
        module.scrollWheel = InputActionReference.Create(scroll);
        module.move = InputActionReference.Create(navigate);
        module.submit = InputActionReference.Create(submit);
        module.cancel = InputActionReference.Create(cancel);
        module.enabled = true;
        actions.Enable();

        if (old != null) { old.Disable(); Destroy(old); }
    }
#endif
}
