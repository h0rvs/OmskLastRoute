using UnityEngine;
using UnityEngine.UI;

public class ArcadeScreen : MonoBehaviour
{
    public Camera gameCamera;
    public RectTransform gameScreen;
    public CanvasScaler scaler;

    void LateUpdate()
    {
        if (gameCamera == null || gameScreen == null) return;

        if (scaler != null && scaler.referenceResolution.y > 0f && Screen.height > 0)
        {
            float refAspect = scaler.referenceResolution.x / scaler.referenceResolution.y;
            float winAspect = (float)Screen.width / Screen.height;
            scaler.matchWidthOrHeight = winAspect > refAspect ? 1f : 0f;
        }

        var corners = new Vector3[4];
        gameScreen.GetWorldCorners(corners);

        Canvas canvas = gameScreen.GetComponentInParent<Canvas>();
        Camera uiCam = null;
        if (canvas != null)
        {
            canvas = canvas.rootCanvas;
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) uiCam = canvas.worldCamera;
        }

        Vector2 bl = RectTransformUtility.WorldToScreenPoint(uiCam, corners[0]);
        Vector2 tr = RectTransformUtility.WorldToScreenPoint(uiCam, corners[2]);

        if (tr.x - bl.x > 1f && tr.y - bl.y > 1f)
            gameCamera.pixelRect = new Rect(bl.x, bl.y, tr.x - bl.x, tr.y - bl.y);
    }
}
