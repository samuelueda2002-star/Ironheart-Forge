using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MasterSmith
{
    public sealed class ForgeCursorController : MonoBehaviour
    {
        private const string GloveResourcePath = "MasterSmith/UI/Cursors/LeatherGloveCursor";
        private const string HammerResourcePath = "MasterSmith/UI/Cursors/BlacksmithHammerCursor";

        [SerializeField] private Vector2 cursorSize = new Vector2(72f, 72f);
        [SerializeField] private Vector2 hotspotPivot = new Vector2(0.12f, 0.88f);
        [SerializeField] private float animationSpeed = 24f;

        private UnityEngine.Canvas ownerCanvas;
        private RectTransform canvasRect;
        private RectTransform cursorRect;
        private UnityEngine.UI.Image cursorImage;
        private Sprite gloveSprite;
        private Sprite hammerSprite;
        private PixelButtonJuice hoveredButton;
        private bool pressed;
        private bool ownsSystemCursor;

        public void Configure(UnityEngine.Canvas canvas)
        {
            ownerCanvas = canvas;
            canvasRect = canvas != null ? canvas.transform as RectTransform : null;
            gloveSprite = Resources.Load<Sprite>(GloveResourcePath);
            hammerSprite = Resources.Load<Sprite>(HammerResourcePath);
            BuildCursorVisual();
            ApplyCursorState(true);

            ownsSystemCursor = cursorImage != null && gloveSprite != null && hammerSprite != null;
            if (ownsSystemCursor)
            {
                Cursor.visible = false;
            }
        }

        public void EnterButton(PixelButtonJuice source)
        {
            if (source == null)
            {
                return;
            }

            hoveredButton = source;
            pressed = false;
            ApplyCursorState(false);
        }

        public void ExitButton(PixelButtonJuice source)
        {
            if (hoveredButton != source)
            {
                return;
            }

            hoveredButton = null;
            pressed = false;
            ApplyCursorState(false);
        }

        public void SetPressed(PixelButtonJuice source, bool isPressed)
        {
            if (hoveredButton != source)
            {
                return;
            }

            pressed = isPressed;
            ApplyCursorState(false);
        }

        private void BuildCursorVisual()
        {
            if (ownerCanvas == null)
            {
                return;
            }

            Transform existing = ownerCanvas.transform.Find("ForgeCursor");
            GameObject cursorObject;
            if (existing != null)
            {
                cursorObject = existing.gameObject;
            }
            else
            {
                cursorObject = new GameObject("ForgeCursor", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                cursorObject.transform.SetParent(ownerCanvas.transform, false);
            }

            cursorObject.transform.SetAsLastSibling();
            cursorRect = cursorObject.GetComponent<RectTransform>();
            cursorRect.anchorMin = new Vector2(0.5f, 0.5f);
            cursorRect.anchorMax = new Vector2(0.5f, 0.5f);
            cursorRect.pivot = hotspotPivot;
            cursorRect.sizeDelta = cursorSize;
            cursorRect.localScale = Vector3.one;

            cursorImage = cursorObject.GetComponent<UnityEngine.UI.Image>();
            cursorImage.raycastTarget = false;
            cursorImage.preserveAspect = true;
            cursorImage.color = Color.white;
        }

        private void Update()
        {
            if (cursorRect == null || canvasRect == null)
            {
                return;
            }

            Vector2 screenPoint = Vector2.zero;
            bool hasPointer = false;
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                screenPoint = Mouse.current.position.ReadValue();
                hasPointer = true;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            screenPoint = Input.mousePosition;
            hasPointer = true;
#endif

            Vector2 localPoint;
            Camera eventCamera = ownerCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : ownerCanvas.worldCamera;
            if (hasPointer && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, eventCamera, out localPoint))
            {
                cursorRect.anchoredPosition = new Vector2(Mathf.Round(localPoint.x), Mathf.Round(localPoint.y));
            }

            bool overActiveButton = hoveredButton != null && hoveredButton.IsButtonInteractable;
            float targetAngle = overActiveButton ? (pressed ? 13f : -18f) : 0f;
            float targetScale = pressed && overActiveButton ? 0.88f : 1f;
            float interpolation = 1f - Mathf.Exp(-animationSpeed * Time.unscaledDeltaTime);
            cursorRect.localRotation = Quaternion.Lerp(cursorRect.localRotation, Quaternion.Euler(0f, 0f, targetAngle), interpolation);
            cursorRect.localScale = Vector3.Lerp(cursorRect.localScale, Vector3.one * targetScale, interpolation);
        }

        private void ApplyCursorState(bool instant)
        {
            if (cursorImage == null)
            {
                return;
            }

            bool overActiveButton = hoveredButton != null && hoveredButton.IsButtonInteractable;
            cursorImage.sprite = overActiveButton && hammerSprite != null ? hammerSprite : gloveSprite;
            cursorImage.enabled = cursorImage.sprite != null;

            if (instant && cursorRect != null)
            {
                cursorRect.localRotation = Quaternion.identity;
                cursorRect.localScale = Vector3.one;
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (ownsSystemCursor)
            {
                Cursor.visible = !hasFocus;
            }
        }

        private void OnDisable()
        {
            if (ownsSystemCursor)
            {
                Cursor.visible = true;
            }
        }

        private void OnDestroy()
        {
            if (ownsSystemCursor)
            {
                Cursor.visible = true;
            }
        }
    }
}
