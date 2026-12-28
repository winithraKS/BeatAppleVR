using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;

public class ResetScene : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private Transform head;
    [SerializeField] private InputActionProperty toggleButton;

    [Header("UI")]
    [SerializeField] private float threshold = 0.3f; // if press button more than this duration, it will consider a hold. Otherwise, press.
    [SerializeField] private float holdDuration = 5f;
    [SerializeField] private GameObject resetUI;
    [SerializeField] private Image progressBar;

    private float holdTimer = 0f;
    private Coroutine resetCoroutine;

    //private bool allowResetScene = true;
    private string currentScene;
    private float pressStartedAt = 0f;

    private void Start()
    {
        //allowResetScene = true;
        SetHoldTimer(false);
        currentScene = SceneManager.GetActiveScene().name;
    }

    private void OnEnable()
    {
        if (toggleButton.action == null) return;
        toggleButton.action.performed += StartHoldTimer;
        toggleButton.action.canceled += StopHoldTimer;
    }

    private void OnDisable()
    {
        if (toggleButton.action == null) return;
        toggleButton.action.performed -= StartHoldTimer;
        toggleButton.action.canceled -= StopHoldTimer;
    }

    void StartHoldTimer(InputAction.CallbackContext ctx)
    {
        pressStartedAt = Time.time;
        StartCoroutine(WaitForHoldThreshold());
    }
    void StopHoldTimer(InputAction.CallbackContext ctx)
    {
        StopAllCoroutines();
        SetHoldTimer(false);
    }

    IEnumerator WaitForHoldThreshold()
    {
        while (Time.time - pressStartedAt < threshold) yield return null;
        SetHoldTimer(true);
    }

    void SetHoldTimer(bool shouldStart)
    {
        resetUI.SetActive(shouldStart);
        holdTimer = threshold;
        progressBar.fillAmount = 0f;
        if (shouldStart) resetCoroutine = StartCoroutine(ResetSceneCoroutine());
        else if (resetCoroutine!=null) StopCoroutine(resetCoroutine);
    }
    
    IEnumerator ResetSceneCoroutine()
    {
        while (holdTimer < holdDuration)
        {
            holdTimer += Time.deltaTime;
            progressBar.fillAmount = Mathf.Lerp(0f, 1f, holdTimer/holdDuration);
            yield return null;
        }
        SceneManager.LoadScene(currentScene);
    }

    void Update()
    {
        resetUI.transform.position = head.position + 1f * head.forward;
        Vector3 rot = Quaternion.LookRotation(head.forward, head.up).eulerAngles;
        resetUI.transform.rotation = Quaternion.Euler(rot.x, rot.y, 0f);
    }
}
