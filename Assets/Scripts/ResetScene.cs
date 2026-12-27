using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ResetScene : MonoBehaviour
{
    [SerializeField] private InputActionProperty toggleButton;
    [SerializeField] private float holdDuration = 1f;

    [Header("UI")]
    [SerializeField] private GameObject resetUI;
    [SerializeField] private Image progressBar;
    private float holdTimer = 0f;
    private Coroutine resetCoroutine;

    private bool allowResetScene = true;

    private void Start()
    {
        allowResetScene = true;
        SetHoldTimer(false);
    }

    private void OnEnable()
    {
        toggleButton.action.performed += StartHoldTimer;
        toggleButton.action.canceled += StopHoldTimer;
    }

    private void OnDisable()
    {
        toggleButton.action.performed -= StartHoldTimer;
        toggleButton.action.canceled -= StopHoldTimer;
    }

    void StartHoldTimer(InputAction.CallbackContext ctx)
    {
        SetHoldTimer(true);
    }
    void StopHoldTimer(InputAction.CallbackContext ctx)
    {
        SetHoldTimer(false);
    }

    void SetHoldTimer(bool shouldStart)
    {
        if (!allowResetScene) return;
        resetUI.SetActive(shouldStart);
        progressBar.fillAmount = 0f;
        holdTimer = 0f;
        if (shouldStart) resetCoroutine = StartCoroutine(ResetSceneCoroutine());
        else if (resetCoroutine!=null) StopCoroutine(resetCoroutine);
    }
    
    IEnumerator ResetSceneCoroutine()
    {
        holdTimer = 0f;
        while (holdTimer < holdDuration)
        {
            holdTimer += Time.deltaTime;
            progressBar.fillAmount = Mathf.Lerp(0f, 1f, holdTimer/holdDuration);
            yield return null;
        }
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    public void ToggleAllowResetScene(bool on)
    {
        if (!on) SetHoldTimer(false);
        allowResetScene = on;
    }
}
