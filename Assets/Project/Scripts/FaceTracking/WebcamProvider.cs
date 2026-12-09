using System.Threading;
using UnityEngine;
using UnityEngine.UI;

public class WebcamProvider : MonoBehaviour
{
    [SerializeField] private RawImage preview;
    [SerializeField] private bool logFrameStatusEverySecond = true;
    [SerializeField] private float logIntervalSeconds = 1f;

    public WebCamTexture Webcam { get; private set; }
    public int UpdatedFrameCount { get; private set; }
    public bool DidUpdateFrameThisUpdate { get; private set; }

    float m_NextLogTime;
    bool m_IsShuttingDown;

    private void Start()
    {
        if (m_IsShuttingDown)
            return;

        WebCamDevice[] devices = WebCamTexture.devices;

        if (devices.Length == 0)
        {
            Debug.LogError("WebCam을 찾을 수 없습니다.");
            return;
        }

        

        Webcam = new WebCamTexture(
            devices[0].name,
            1280,
            1280,
            30
        );

        Webcam.Play();

        if (preview != null)
            preview.texture = Webcam;

        Debug.Log($"[WebcamProvider] Started webcam '{devices[0].name}' requested=1280x1280@30.");
        
    }

    private void Update()
    {
        if (Webcam == null)
            return;

        DidUpdateFrameThisUpdate = Webcam.didUpdateThisFrame;
        if (DidUpdateFrameThisUpdate)
            UpdatedFrameCount++;

        if (preview != null && preview.texture != Webcam)
            preview.texture = Webcam;
        
        LogFrameStatusIfDue();
    }

    private void LogFrameStatusIfDue()
    {
        if (!logFrameStatusEverySecond)
            return;

        var interval = Mathf.Max(0.1f, logIntervalSeconds);
        if (Time.unscaledTime < m_NextLogTime)
            return;

        m_NextLogTime = Time.unscaledTime + interval;
        Debug.Log($"[WebcamProvider] UnityFrame={Time.frameCount}, IsPlaying={Webcam.isPlaying}, DidUpdateThisFrame={DidUpdateFrameThisUpdate}, UpdatedFrames={UpdatedFrameCount}, Size={Webcam.width}x{Webcam.height}, Rotation={Webcam.videoRotationAngle}, Mirrored={Webcam.videoVerticallyMirrored}");
    }

    internal async Awaitable ShutdownBeforeSceneLoad(CancellationToken cancellationToken)
    {
        var hadCapture = Webcam != null;
        Shutdown();
        if (hadCapture)
        {
            // Let Unity destroy the stopped texture before starting the scene unload.
            await Awaitable.NextFrameAsync(cancellationToken);
        }
    }

    void Shutdown()
    {
        if (m_IsShuttingDown)
            return;

        m_IsShuttingDown = true;
        try
        {
            if (TryGetComponent<MouthOpenTracker>(out var tracker))
                tracker.Shutdown();
            if (TryGetComponent<FaceDetection>(out var detector))
                detector.Shutdown();
        }
        finally
        {
            var capture = Webcam;
            Webcam = null;
            DidUpdateFrameThisUpdate = false;
            if (capture != null)
            {
                if (preview != null && preview.texture == capture)
                    preview.texture = null;

                BlazeUtils.ClearImageSource();
                capture.Stop();
                Destroy(capture);
            }
        }
    }

    private void OnDestroy() => Shutdown();
}
