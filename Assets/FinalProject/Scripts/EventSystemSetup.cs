using UnityEngine;
using UnityEngine.EventSystems;

// Adds the right UI input module for whichever input setting the project uses,
// so menus work with mouse + keyboard (arrows, Enter, Escape) either way.
[DefaultExecutionOrder(-1000)]
[RequireComponent(typeof(EventSystem))]
public class EventSystemSetup : MonoBehaviour
{
    void Awake()
    {
        if (GetComponent<BaseInputModule>() != null) return;

#if ENABLE_LEGACY_INPUT_MANAGER
        // Project Settings > Player > Active Input Handling = "Input Manager (Old)" or "Both"
        gameObject.AddComponent<StandaloneInputModule>();
#else
        // Active Input Handling = "Input System Package (New)" (Unity 6 default)
        var module = gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        module.AssignDefaultActions();
#endif
    }
}
