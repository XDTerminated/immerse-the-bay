using System;
using OpenBCI.Network.Streams;
using TMPro;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

// Controls the cube game that responds to EMG input for rotation.
// Includes tutorial stages, gameplay, and scoring mechanics.
public class CubeController : MonoBehaviour
{
    public enum CubeState
    {
        Pregame, Intro, TutorialX, TutorialY, Countdown, Playing, Results  
    }

    [Header("EMG Stream")]
    [SerializeField] private GesturePadStream GesturePadStream;
    
    [Header("Game Settings")]
    public bool ScoreActive;
    public int CubeScore;
    public float GameTime = 60f;
    
    [Header("Control Settings")]
    [SerializeField] private float DiscreteRotationSpeed = .5f;
    [Space]
    [SerializeField] private float SnapDistance = 0.01f;
    private bool isRotating;
    
    [Header("Cube Settings")] 
    public Transform Geometry;
    [Space]
    [Tooltip("Is the EMG cube able to rotate on the x axis.")]
    [SerializeField] private bool YAxisEnabled;
    [Tooltip("Is the EMG cube able to rotate on the y axis.")]
    [SerializeField] private bool XAxisEnabled;
    [Space]
    public CubeState CurrentCubeState;
    [Space]
    public Renderer TopFace;
    public Renderer FrontFace;
    public Renderer BackFace;
    public Renderer LeftFace;
    public Renderer RightFace;
    public Renderer BottomFace;
    
    public Transform FakeGlow;
    [Range(-1f, 1f)] public float DirectionDot;
    
    [Tooltip("The Text above the EMG cube.")]
    public TMP_Text DisplayText;
    
    [Header("Start Phase Settings")] 
    public AnimationCurve StartCurve;
    public Vector3 StartPosition;
    public Vector3 TargetPosition;
    
    [Header("Countdown Phase Settings")] 
    [ColorUsage(false, true)] public Color DefaultLight;
    [ColorUsage(false, true)] public Color RedLight;
    [ColorUsage(false, true)] public Color YellowLight;
    [ColorUsage(false, true)] public Color GreenLight;
    
    [Header("Narration")]
    public AudioSource IntroAudioNarration;
    public AudioSource TutorialXAudioNarration;
    public AudioSource TutorialYAudioNarration;
    public AudioSource CountdownAudioNarration;

    private const string IntroText = "In this section, you will use the muscles around your eyes to rotate this cube.";
    private const string TutorialXText = "Use your cheek muscles to rotate the cube left or right.";
    private const string TutorialYText = "Excellent! Try raising both eyebrows to rotate the cube upward. Then, try squinting both eyes to rotate the cube downward.";
    private const string CountdownText = "Finally, rotate the highlighted face towards you to score points. Let's go!";

    private Material topMaterial;
    private Material frontMaterial;
    private Material backMaterial;
    private Material leftMaterial;
    private Material rightMaterial;
    private Material bottomMaterial;
    
    private int faceIndex;
    
    private bool introAudioNarrationWasTriggered;
    private float cubeTimer;
    private float startTimer;
    private float countdownTimer;
    private float resetTimer;
    private bool cubeWasTurned;
    
    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    private void EnableXAxis() => YAxisEnabled = true;
    private void DisableXAxis() => YAxisEnabled = false;
    private void EnableYAxis() => XAxisEnabled = true;
    private void DisableYAxis() => XAxisEnabled = false;
    
    [Header("Keyboard Shortcuts")]
    public InputActionAsset InputAction;
    private InputAction upShortcut;
    private InputAction downShortcut;
    private InputAction leftShortcut;
    private InputAction rightShortcut;
    
    private UnityAction upAction;
    private UnityAction downAction;
    private UnityAction leftAction;
    private UnityAction rightAction;
    [SerializeField] [Range(-.25f, 1f)] private float TimeBetweenActions = .7f;
    private float actionTimer;

    private enum CountDownState
    {
        Off,
        Red,
        Yellow,
        Green,
        Done,
    }

    private CountDownState countDownState;

    private void Start()
    {
        topMaterial = TopFace.material;
        frontMaterial = FrontFace.material;
        backMaterial = BackFace.material;
        leftMaterial = LeftFace.material;
        rightMaterial = RightFace.material;
        bottomMaterial = BottomFace.material;

        upAction += TurnCubeUp;
        downAction += TurnCubeDown;
        leftAction += TurnCubeLeft;
        rightAction += TurnCubeRight;
        
        InitKeyboardShortcuts();
    
        TurnOffGlow();
        DisableXAxis();
        DisableYAxis();
        CurrentCubeState = CubeState.Pregame;
        countDownState = CountDownState.Off;
    }
    
    private void Update()
    {
        UpdateActions();
        UpdateCubeUsingDiscreteControls();

        switch (CurrentCubeState)
        {
            case CubeState.Pregame:
                PregameUpdate();
                break;
            case CubeState.Intro:
                PregameUpdate();
                break;
            case CubeState.TutorialX:
                XAxisEnabled = true;
                YAxisEnabled = false;
                ScoreActive = false;
                break;
            case CubeState.TutorialY:
                XAxisEnabled = false;
                YAxisEnabled = true;
                ScoreActive = false;
                break;
            case CubeState.Countdown:
                CountdownUpdate();
                XAxisEnabled = false;
                YAxisEnabled = false;
                ScoreActive = false;
                break;
            case CubeState.Playing:
                XAxisEnabled = true;
                YAxisEnabled = true;
                ScoreActive = true;
                PlayingUpdate();
                break;
            case CubeState.Results:
                DisplayText.text = "Total Score: " + CubeScore;
                resetTimer += Time.deltaTime;
                if (resetTimer > 5f)
                {
                    resetTimer = 0f;
                    cubeTimer = 0f;
                    countdownTimer = 0f;
                    CubeScore = 0;
                    TurnOffGlow();
                    bottomMaterial.SetColor(EmissionColor, DefaultLight);
                    Geometry.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
                    FakeGlow.localRotation = Quaternion.Euler(0, 0, 0f);
                    CurrentCubeState = CubeState.Countdown;
                }
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }

        //Is highlighted face shining toward the player?
        var squaredDistance = (Vector3.back - FakeGlow.forward).sqrMagnitude;
        var faceNotAligned = squaredDistance > SnapDistance;
        if (faceNotAligned)
        {
            return;
        }
        
        cubeWasTurned = false;

        //If face is aligned, move to the next state, score points, or end the game.
        switch (CurrentCubeState)
        {
            case CubeState.Pregame:
            case CubeState.Intro:
                break;
            case CubeState.TutorialX:
                DisplayText.text = TutorialYText;
                TutorialXAudioNarration.Stop();
                TutorialYAudioNarration.Play();
                GameAudioManager.Instance.PlayHighConfirmSoundShort();
                CurrentCubeState = CubeState.TutorialY;
                TurnOffGlow();
                bottomMaterial.EnableKeyword("_EMISSION");
                FakeGlow.localRotation = Quaternion.Euler(180, 0, 0);
                faceIndex = 5;
                break;
            case CubeState.TutorialY:
                DisplayText.text = CountdownText;
                TutorialYAudioNarration.Stop();
                CountdownAudioNarration.Play();
                GameAudioManager.Instance.PlayHighConfirmSoundShort();
                bottomMaterial.SetColor(EmissionColor, DefaultLight);
                bottomMaterial.DisableKeyword("_EMISSION");
                faceIndex = 1; //The current face is the bottom face
                CubeScore = 0;
                CurrentCubeState = CubeState.Countdown;
                break;
            case CubeState.Countdown:
                break;
            case CubeState.Playing:
                CubeScore++;
                GameAudioManager.Instance.PlayHighConfirmSoundShort();
                ShuffleGlowSide();
                EnableXAxis();
                EnableYAxis();
                break;
            case CubeState.Results:
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }
    
    private void ShuffleGlowSide()
    {
        TurnOffGlow();
    
        faceIndex += Random.Range(1, 5);
        faceIndex %= 6;
    
        switch (faceIndex)
        {
            case 0:
                // Top
                topMaterial.EnableKeyword("_EMISSION");
                FakeGlow.localRotation = Quaternion.Euler(0, 0, 0);
                break;
            case 1:
                // Bottom
                bottomMaterial.EnableKeyword("_EMISSION");
                FakeGlow.localRotation = Quaternion.Euler(0, 180, 0);
                break;
            case 2:
                // Left
                leftMaterial.EnableKeyword("_EMISSION");
                FakeGlow.localRotation = Quaternion.Euler(0, 90, 0);
                break;
            case 3:
                // Right
                rightMaterial.EnableKeyword("_EMISSION");
                FakeGlow.localRotation = Quaternion.Euler(0, -90, 0);
                break;
            case 4:
                // Front
                frontMaterial.EnableKeyword("_EMISSION");
                FakeGlow.localRotation = Quaternion.Euler(90, 0, 0);
                break;
            case 5:
                // Back
                backMaterial.EnableKeyword("_EMISSION");
                FakeGlow.localRotation = Quaternion.Euler(-90, 0, 0);
                break;
        }
    }
    
    private void TurnOffGlow()
    {
        topMaterial.DisableKeyword("_EMISSION");
        bottomMaterial.DisableKeyword("_EMISSION");
        leftMaterial.DisableKeyword("_EMISSION");
        rightMaterial.DisableKeyword("_EMISSION");
        frontMaterial.DisableKeyword("_EMISSION");
        backMaterial.DisableKeyword("_EMISSION");
    }
    
    private void PregameUpdate()
    {
        startTimer += Time.deltaTime;
        transform.position = Vector3.Lerp(StartPosition, TargetPosition, StartCurve.Evaluate(startTimer));
        switch (startTimer)
        {
            case >= 1 and < 6.5f:
                CurrentCubeState = CubeState.Intro;
                DisplayText.text = IntroText;
                if (introAudioNarrationWasTriggered) return;
                IntroAudioNarration.Play();
                introAudioNarrationWasTriggered = true;
                break;
            case >= 6.5f:
                CurrentCubeState = CubeState.TutorialX;
                DisplayText.text = TutorialXText;
                TutorialXAudioNarration.Play();
                topMaterial.EnableKeyword("_EMISSION");
                FakeGlow.localRotation = Quaternion.Euler(0, 0, 0);
                break;
        }
    }
    
    private void CountdownUpdate()
    {
        countdownTimer += Time.deltaTime;
        if (countdownTimer is >= 3 and < 4)
        {
            if (countDownState == CountDownState.Red) return;
            countDownState = CountDownState.Red;
            bottomMaterial.EnableKeyword("_EMISSION");
            bottomMaterial.SetColor(EmissionColor, RedLight);
            GameAudioManager.Instance.PlayLowConfirmSound();
        }
        else if (countdownTimer is >= 4 and < 5)
        {
            if (countDownState == CountDownState.Yellow) return;
            countDownState = CountDownState.Yellow;
            bottomMaterial.SetColor(EmissionColor, YellowLight);
            
            GameAudioManager.Instance.PlayLowConfirmSound();
        }
        else if (countdownTimer is >= 5 and < 6)
        {
            if (countDownState == CountDownState.Green) return;
            countDownState = CountDownState.Green;
            bottomMaterial.SetColor(EmissionColor, GreenLight);
            if (!GameAudioManager.Instance.LowConfirmSound.isPlaying) return;
            GameAudioManager.Instance.LowConfirmSound.Stop();
            GameAudioManager.Instance.PlayLowConfirmSound();
        }
        else if(countdownTimer >= 6)
        {
            countDownState = CountDownState.Done;
            GameAudioManager.Instance.PlaySuccessSound();
            CurrentCubeState = CubeState.Playing;
            EnableXAxis();
            EnableYAxis();
            
            bottomMaterial.SetColor(EmissionColor, DefaultLight);
            bottomMaterial.DisableKeyword("_EMISSION");
            
            ShuffleGlowSide();
        }
    }
    
    private void PlayingUpdate()
    {
        if (!ScoreActive) return;
        cubeTimer += Time.deltaTime;
        DisplayText.text = "<color=#22ACDD>Time</color>\n" + TimeSpan.FromSeconds(GameTime - cubeTimer).ToString(@"mm\:ss") + "\n<color=#22ACDD>Score</color>\n" + CubeScore;
        
        if (cubeTimer >= GameTime)
        {
            CurrentCubeState = CubeState.Results;
        }
    }

    private void UpdateCubeUsingDiscreteControls()
    {
        Transform transform1;
        (transform1 = transform).rotation = Quaternion.Lerp(transform.rotation, Quaternion.identity, DiscreteRotationSpeed);
        
        isRotating = transform1.rotation != Quaternion.identity;
        
        if (!cubeWasTurned) return;
        GameAudioManager.Instance.PlayLowConfirmSoundShort();
        cubeWasTurned = false;
    }

    // Processes GesturePad input and triggers corresponding actions with cooldown timer
    private void UpdateActions()
    {
        if (Time.time < actionTimer + TimeBetweenActions)
        {
            return;
        }

        var gesturePad = GesturePadStream.GesturePad;
        if (gesturePad.UpTrigger) upAction.Invoke();
        if (gesturePad.DownTrigger) downAction.Invoke();
        if (gesturePad.LeftTrigger) leftAction.Invoke();
        if (gesturePad.RightTrigger) rightAction.Invoke();
        if (gesturePad.UpTrigger || gesturePad.DownTrigger || gesturePad.LeftTrigger || gesturePad.RightTrigger)
        {
            ResetTimerValues();
        }
    }
    
    private void ResetTimerValues()
    {
        actionTimer = Time.time;
    }

    private void TurnCubeUp()
    {
        if (isRotating) return;
        if (!YAxisEnabled) return;
        TurnCube(Quaternion.Euler(-90f, 0f, 0f));
    }
    
    private void TurnCubeDown()
    {
        if(isRotating) return;
        if (!YAxisEnabled) return;
        TurnCube(Quaternion.Euler(90f, 0f, 0f));
    }
    
    private void TurnCubeLeft()
    {
        if(isRotating) return;
        if (!XAxisEnabled) return;
        TurnCube(Quaternion.Euler(0f, -90f, 0f));
    }
    
    private void TurnCubeRight()
    {
        if(isRotating) return;
        if (!XAxisEnabled) return;
        TurnCube(Quaternion.Euler(0f, 90f, 0f));
    }

    private void TurnCube(Quaternion rotation)
    {
        Geometry.parent = null;
        transform.rotation = rotation;
        Geometry.parent = transform;
        cubeWasTurned = true;
    }

    private void InitKeyboardShortcuts()
    {
        Assert.IsNotNull(InputAction);
        upShortcut = InputAction.FindAction("CubeUp");
        upShortcut.Enable();
        upShortcut.performed += UpShortcutPressed;
        
        downShortcut = InputAction.FindAction("CubeDown");
        downShortcut.Enable();
        downShortcut.performed += DownShortcutPressed;
        
        leftShortcut = InputAction.FindAction("CubeLeft");
        leftShortcut.Enable();
        leftShortcut.performed += LeftShortcutPressed;
        
        rightShortcut = InputAction.FindAction("CubeRight");
        rightShortcut.Enable();
        rightShortcut.performed += RightShortcutPressed;
    }

    private void UpShortcutPressed(InputAction.CallbackContext obj)
    {
        TurnCubeUp();
    }
    
    private void DownShortcutPressed(InputAction.CallbackContext obj)
    {
        TurnCubeDown();
    }
    
    private void LeftShortcutPressed(InputAction.CallbackContext obj)
    {
        TurnCubeLeft();
    }

    private void RightShortcutPressed(InputAction.CallbackContext obj)
    {
        TurnCubeRight();
    }
}
