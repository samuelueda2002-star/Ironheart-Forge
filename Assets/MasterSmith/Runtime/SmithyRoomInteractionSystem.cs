using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace MasterSmith
{
    /// <summary>
    /// Interações da loja e passagens entre salas. Consulta apenas triggers tocados pelos pés;
    /// respeita os bloqueios das interações de forja já existentes.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(IsometricPlayerController), typeof(CapsuleCollider2D))]
    public sealed class SmithyRoomInteractionSystem : MonoBehaviour
    {
        public const string ShopScene = "Shop";
        public const string WorkshopScene = "Workshop";
        private static string arrivalScene;
        private static bool travelInProgress;

        private readonly Collider2D[] overlaps = new Collider2D[32];
        private IsometricPlayerController player;
        private CapsuleCollider2D feet;
        private ContactFilter2D filter;
        private Canvas canvas;
        private RectTransform prompt;
        private TMPro.TextMeshProUGUI label;
        private CanvasGroup fade;
        private SmithyInteractionPoint nearest;
        private RectTransform destinationMarker;
        private SmithyInteractionPoint doorway;
        private bool ownsMovementLock;

        public SmithyInteractionPoint NearestPoint => nearest;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTravel() { arrivalScene = null; travelInProgress = false; }

        private void Awake()
        {
            player = GetComponent<IsometricPlayerController>();
            feet = GetComponent<CapsuleCollider2D>();
            filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(Physics2D.GetLayerCollisionMask(gameObject.layer));
        }

        private void Start()
        {
            canvas = MasterSmithUI.CreateCanvas("RoomInteractionCanvas");
            canvas.sortingOrder = 80;
            label = MasterSmithUI.CreateText("InteractionPrompt", canvas.transform,
                Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, Vector2.zero,
                string.Empty, 25f, MasterSmithTheme.Cream, TMPro.TextAlignmentOptions.Center);
            prompt = label.rectTransform;
            prompt.sizeDelta = new Vector2(540f, 65f);
            label.fontStyle = TMPro.FontStyles.Bold;
            label.outlineWidth = .2f;
            prompt.gameObject.SetActive(false);

            foreach (SmithyInteractionPoint point in FindObjectsByType<SmithyInteractionPoint>())
            {
                if (point.gameObject.scene != gameObject.scene || point.Action == SmithyRoomAction.ServeOrders) continue;
                doorway = point;
                var marker = MasterSmithUI.CreateText("DoorwayMarker", canvas.transform,
                    Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, Vector2.zero,
                    point.Action == SmithyRoomAction.EnterShop ? "LOJA  →" : "←  OFICINA",
                    24f, MasterSmithTheme.Gold, TMPro.TextAlignmentOptions.Center);
                marker.fontStyle = TMPro.FontStyles.Bold;
                marker.outlineWidth = .2f;
                destinationMarker = marker.rectTransform;
                destinationMarker.sizeDelta = new Vector2(300f, 60f);
                break;
            }

            var overlay = MasterSmithUI.CreatePanel("TravelFade", canvas.transform, Vector2.zero,
                Vector2.one, Vector2.zero, Vector2.zero, Color.black);
            fade = overlay.AddComponent<CanvasGroup>();
            fade.alpha = 0f;
            fade.blocksRaycasts = false;

            if (gameObject.scene.name == WorkshopScene)
            {
                string accepted = string.Empty;
                foreach (SmithyCustomerOrder order in SmithyShopOrders.Orders)
                    if (order.Accepted) accepted += order.Quantity + "x " + order.Item + "\n";
                if (!string.IsNullOrEmpty(accepted))
                    MasterSmithUI.CreateText("WorkshopAcceptedOrders", canvas.transform,
                        new Vector2(.73f, .79f), new Vector2(.97f, .95f), Vector2.zero, Vector2.zero,
                        "PEDIDOS ACEITOS\n" + accepted, 22f, MasterSmithTheme.Cream, TMPro.TextAlignmentOptions.Right);
            }

            // Ao regressar, nasce dentro da área caminhável, afastado da zona de saída.
            if (arrivalScene == gameObject.scene.name)
            {
                if (gameObject.scene.name == WorkshopScene)
                {
                    var room = FindAnyObjectByType<SmithyModularWorkshop>();
                    if (room != null) Teleport(room.GetWorldPoint(new Vector2(.325f, .665f)));
                }
                else
                {
                    var shop = FindAnyObjectByType<ShopSceneController>();
                    if (shop != null) Teleport(shop.GetWorldPoint(new Vector2(.31f, .60f)));
                }
                arrivalScene = null;
                travelInProgress = false;
            }
        }

        private void Teleport(Vector3 position)
        {
            var body = GetComponent<Rigidbody2D>();
            body.position = position;
            body.linearVelocity = Vector2.zero;
            transform.position = position;
            Physics2D.SyncTransforms();
        }

        private void Update()
        {
            nearest = null;
            if (!player.IsMovementLocked && !travelInProgress)
            {
                int count = feet.Overlap(filter, overlaps);
                float bestDistance = float.PositiveInfinity;
                for (int i = 0; i < count; i++)
                {
                    if (!overlaps[i].TryGetComponent(out SmithyInteractionPoint candidate)) continue;
                    float distance = ((Vector2)candidate.transform.position - (Vector2)feet.bounds.center).sqrMagnitude;
                    if (distance >= bestDistance) continue;
                    bestDistance = distance;
                    nearest = candidate;
                }
            }
            if (prompt == null) return;
            prompt.gameObject.SetActive(nearest != null);
            if (nearest != null)
            {
                label.text = "[E] " + nearest.Caption;
                if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                    Interact(nearest);
            }
        }

        private void LateUpdate()
        {
            if (canvas == null || Camera.main == null) return;
            if (nearest != null) PlaceLabel(prompt, nearest.transform.position + Vector3.up * .9f);
            if (doorway != null && destinationMarker != null)
                PlaceLabel(destinationMarker, doorway.transform.position - Vector3.up * .5f);
        }

        private void PlaceLabel(RectTransform target, Vector3 worldPosition)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform,
                Camera.main.WorldToScreenPoint(worldPosition), null, out Vector2 local);
            target.anchoredPosition = local;
        }

        public void Interact(SmithyInteractionPoint point)
        {
            if (point == null || point != nearest || player.IsMovementLocked || travelInProgress) return;
            if (point.Action == SmithyRoomAction.ServeOrders)
                FindAnyObjectByType<ShopSceneController>()?.OpenOrders();
            else StartCoroutine(Travel(point.Action == SmithyRoomAction.EnterShop ? ShopScene : WorkshopScene));
        }

        private IEnumerator Travel(string destination)
        {
            // Se a cena faltar no build, não deixa o jogador preso nem inicia uma transição inválida.
            if (!Application.CanStreamedLevelBeLoaded(destination))
            {
                Debug.LogError("[Ironheart Forge] Cena não incluída no build: " + destination);
                yield break;
            }
            travelInProgress = true;
            ownsMovementLock = true;
            player.SetMovementLocked(true);
            prompt.gameObject.SetActive(false);
            fade.blocksRaycasts = true;
            float elapsed = 0f;
            while (elapsed < .22f)
            {
                elapsed += Time.unscaledDeltaTime;
                fade.alpha = Mathf.Clamp01(elapsed / .22f);
                yield return null;
            }
            arrivalScene = destination;
            SceneManager.LoadSceneAsync(destination, LoadSceneMode.Single);
        }

        private void OnDestroy()
        {
            if (ownsMovementLock && player != null) player.SetMovementLocked(false);
            if (canvas != null) Destroy(canvas.gameObject);
        }
    }
}
