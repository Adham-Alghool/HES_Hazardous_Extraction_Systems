using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

public class HUDManager : MonoBehaviour
{
    [Header("DATA_CARTRIDGE")]
    [SerializeField] HUDData hudData;

    [Header("HUD TEXT FIELDS")]
    [SerializeField] TextMeshPro SpeedIndicator;
    [SerializeField] TextMeshPro EngineIndicator;

    [Header("BOUNDS")]
    [SerializeField] Transform bottomLeftCorner;
    [SerializeField] Transform topRightCorner;

    [Header("MATERIALS")]
    [SerializeField] Material HUDSymbolMat;
    [SerializeField] Material HUDTextMat;

    private GameManager gameManager;

    float ArrowLoadingBarTimer = 0f;
    int ArrowLoadingBarCount = 0;

    Camera mainCam;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        gameManager = GameManager.Instance;
        mainCam = Camera.main;
    }

    private void OnEnable()
    {
        PlayershipMovement.onIdle += ShowIdle;
        PlayershipMovement.whileSpooling += ShowSpool;
        PlayershipMovement.whileBurning += ShowBurn;
        PlayershipMovement.whileHalting += ShowHalting;
        PlayershipMovement.finishedHalting += ClearHaltArrows;

        RenderPipelineManager.beginCameraRendering += UpdateMaterialPositionValues; // Values need to change before anything renders.
    }

    // Update is called once per frame
    void Update()
    {
        float speed = Mathf.Round(gameManager.speed/10)*10;
        SpeedIndicator.text = speed + " M/S";
    }

    void ShowIdle()
    {
        EngineIndicator.text = "IDLE";
    }

    void ShowSpool(float progress)
    {
        EngineIndicator.text = ArrowProgressBar(progress, hudData.maxArrows, "SPOOLING");
    }

    void ShowBurn()
    {
        EngineIndicator.text = "BURNING";
    }

    void ShowHalting(float disposeOfMe) // Pass this float in so our event thing stays happy. We COULD use it for a progress bar tho.
    {
        EngineIndicator.text = ArrowLoadingBar("HALTING", hudData.maxArrows, hudData.arrowLoadingBarUpdateRate);
    }

    void ClearHaltArrows()
    {
        ArrowLoadingBarCount = 0;
    }

    string ArrowProgressBar(float progressNormalized, int maxIncrements, string Message) // This is used to show a progress bar. Good for stuff like spooling the engine.
    {
        int incrementsToUse = Mathf.FloorToInt(progressNormalized * maxIncrements);

        string startOfMessage = "";
        string endOfMessage = new string('*', incrementsToUse);

        return startOfMessage + Message + endOfMessage;
    }
    string ArrowLoadingBar(string message, int maxArrows, float updateRate)
    {
        ArrowLoadingBarTimer += Time.deltaTime;

        if (ArrowLoadingBarTimer >= updateRate)
        {
            ArrowLoadingBarTimer = 0f;
            ArrowLoadingBarCount++;

            if (ArrowLoadingBarCount > maxArrows) ArrowLoadingBarCount = 0;
        }

        string left = "";
        string right = new string('*', ArrowLoadingBarCount);
        return left + message + right;
    }

    void UpdateMaterialPositionValues(ScriptableRenderContext context, Camera camera)
    {
        if (camera != mainCam) return; // the Scene view camera fires this too

        HUDSymbolMat.SetVector("_BottomLeft", camera.WorldToViewportPoint(bottomLeftCorner.position));
        HUDSymbolMat.SetVector("_TopRight", camera.WorldToViewportPoint(topRightCorner.position));
        HUDTextMat.SetVector("_BottomLeft", camera.WorldToViewportPoint(bottomLeftCorner.position));
        HUDTextMat.SetVector("_TopRight", camera.WorldToViewportPoint(topRightCorner.position));
    }

    private void OnDisable()
    {
        PlayershipMovement.onIdle -= ShowIdle;
        PlayershipMovement.whileSpooling -= ShowSpool;
        PlayershipMovement.whileBurning -= ShowBurn;
        PlayershipMovement.whileHalting -= ShowHalting;
        PlayershipMovement.finishedHalting -= ClearHaltArrows;

        RenderPipelineManager.beginCameraRendering -= UpdateMaterialPositionValues;
    }
}
