using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MasterSmith
{
    /// <summary>
    /// Loja modular ligada à oficina: sala, balcão e cliente são assets independentes.
    /// O atendimento aceita encomendas; a produção/entrega pode subscrever OrderAccepted.
    /// </summary>
    public sealed class ShopSceneController : MonoBehaviour
    {
        public const string RoomResource = "MasterSmith/Art/ShopRoom_v1";
        public const string CounterResource = "MasterSmith/Art/Props/ShopCounter_v1";
        public const string CustomerResource = "MasterSmith/Art/Characters/ShopCustomer_v1";

        [SerializeField] private Vector2 counterAnchor = new Vector2(.57f, .59f);
        [SerializeField, Range(.1f, .5f)] private float counterWidthRatio = .30f;
        private SpriteRenderer room;
        private SpriteRenderer counter;
        private SpriteRenderer customer;
        private IsometricPlayerController player;
        private GameObject ordersPanel;
        private Canvas shopCanvas;
        private TMPro.TextMeshProUGUI orderText;
        private TMPro.TextMeshProUGUI acceptedText;
        private TMPro.TextMeshProUGUI summaryText;
        private TMPro.TextMeshProUGUI acceptLabel;
        private UnityEngine.UI.Button acceptButton;
        private int currentOrder = -1;
        private bool ownsMovementLock;
        private PhysicsMaterial2D noFriction;

        public event Action<SmithyCustomerOrder> OrderAccepted;
        public bool IsServing => ordersPanel != null && ordersPanel.activeSelf;

        private void Awake()
        {
            EnsureCamera();
            MasterSmithUI.EnsureEventSystem();
            MasterSmithAudio.EnsureMusic();
            BuildRoom();
            BuildUI();
        }

        private void Start()
        {
            player = FindAnyObjectByType<IsometricPlayerController>();
            if (player == null || counter == null || customer == null) return;
            Vector2[] basePoints = counter.GetComponent<PolygonCollider2D>().GetPath(0);
            var counterDepth = counter.gameObject.AddComponent<SmithySlopedPropDepth>();
            counterDepth.Configure(player, (basePoints[0] + basePoints[1]) * .5f,
                (basePoints[2] + basePoints[3]) * .5f);
            player.SetDepthReferences(new[] {
                new IsometricDepthReference { anchor = counterDepth.Anchor, spriteRenderer = counter }
            });
            customer.gameObject.AddComponent<SmithyShopCustomerDepth>().Configure(customer, counter);
            RefreshOrders();
        }

        private static Sprite LoadSprite(string path)
        {
            Sprite[] sprites = Resources.LoadAll<Sprite>(path);
            return sprites.Length > 0 ? sprites[0] : null;
        }

        private void BuildRoom()
        {
            Sprite background = LoadSprite(RoomResource);
            Sprite counterSprite = LoadSprite(CounterResource);
            Sprite customerSprite = LoadSprite(CustomerResource);
            if (background == null || counterSprite == null || customerSprite == null)
            {
                Debug.LogError("[Ironheart Forge] Os sprites da loja não foram importados.");
                return;
            }
            noFriction = new PhysicsMaterial2D("Shop_NoFriction") { friction = 0f, bounciness = 0f };
            var roomObject = new GameObject("ShopBackground");
            room = roomObject.AddComponent<SpriteRenderer>();
            room.sprite = background;
            room.sortingOrder = short.MinValue;
            float visibleHeight = Camera.main.orthographicSize * 2f;
            float scale = Mathf.Min(visibleHeight * Camera.main.aspect / background.bounds.size.x,
                visibleHeight / background.bounds.size.y) * .94f;
            room.transform.localScale = Vector3.one * scale;

            // Delimita o chão pela base das paredes, não pela altura dos sprites.
            var boundaryObject = new GameObject("ShopBoundary");
            boundaryObject.transform.SetParent(room.transform, false);
            var boundary = boundaryObject.AddComponent<EdgeCollider2D>();
            boundary.sharedMaterial = noFriction;
            Vector2[] outline = {
                new Vector2(.491f, .182f), new Vector2(.918f, .564f), new Vector2(.502f, .938f),
                new Vector2(.324f, .784f), new Vector2(.287f, .813f), new Vector2(.210f, .743f),
                new Vector2(.245f, .718f), new Vector2(.081f, .562f), new Vector2(.491f, .182f)
            };
            for (int i = 0; i < outline.Length; i++) outline[i] = RoomPoint(outline[i]);
            boundary.points = outline;

            counter = CreateProp("ShopCounter", counterSprite, counterAnchor,
                background.bounds.size.x * counterWidthRatio / counterSprite.bounds.size.x);
            // O losango representa apenas o contacto da base de madeira com o chão.
            var solid = counter.gameObject.AddComponent<PolygonCollider2D>();
            solid.sharedMaterial = noFriction;
            Bounds b = counterSprite.bounds;
            solid.SetPath(0, new[] {
                new Vector2(b.min.x, b.min.y + b.size.y * .50f),
                new Vector2(b.min.x + b.size.x * .20f, b.min.y + b.size.y * .66f),
                new Vector2(b.max.x, b.min.y + b.size.y * .16f),
                new Vector2(b.max.x - b.size.x * .22f, b.min.y)
            });
            customer = CreateProp("ShopCustomer", customerSprite, new Vector2(.59f, .38f),
                2.1f / (customerSprite.bounds.size.y * scale));
            var customerFeet = customer.gameObject.AddComponent<CircleCollider2D>();
            customerFeet.radius = .28f / Mathf.Abs(customer.transform.lossyScale.x);
            customerFeet.sharedMaterial = noFriction;

            CreatePoint("WorkshopDoorTrigger", new Vector2(.20f, .53f),
                SmithyRoomAction.ReturnToWorkshop, "Voltar à oficina", new Vector2(1.25f, .8f));
            CreatePoint("CounterServiceTrigger", new Vector2(.465f, .555f),
                SmithyRoomAction.ServeOrders, "Atender pedidos", new Vector2(1.65f, 1.35f));
            Physics2D.SyncTransforms();
        }

        private SpriteRenderer CreateProp(string name, Sprite sprite, Vector2 anchor, float scale)
        {
            var prop = new GameObject(name);
            prop.transform.SetParent(room.transform, false);
            prop.transform.localPosition = RoomPoint(anchor);
            prop.transform.localScale = Vector3.one * scale;
            var renderer = prop.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = room.sharedMaterial;
            renderer.sortingLayerID = room.sortingLayerID;
            renderer.sortingOrder = -Mathf.RoundToInt(prop.transform.position.y * 100f);
            return renderer;
        }

        private void CreatePoint(string name, Vector2 anchor, SmithyRoomAction action, string caption, Vector2 size)
        {
            var point = new GameObject(name);
            point.transform.SetParent(room.transform, false);
            point.transform.localPosition = RoomPoint(anchor);
            point.AddComponent<SmithyInteractionPoint>().Configure(action, caption, size / room.transform.localScale.x);
        }

        private Vector2 RoomPoint(Vector2 point)
        {
            Bounds b = room.sprite.bounds;
            return new Vector2(b.min.x + point.x * b.size.x, b.max.y - point.y * b.size.y);
        }
        public Vector3 GetWorldPoint(Vector2 point) => room.transform.TransformPoint(RoomPoint(point));

        private void BuildUI()
        {
            shopCanvas = MasterSmithUI.CreateCanvas("ShopCanvas");
            shopCanvas.sortingOrder = 10;
            MasterSmithUI.CreateText("ShopTitle", shopCanvas.transform,
                new Vector2(.25f, .92f), new Vector2(.75f, .98f), Vector2.zero, Vector2.zero,
                "IRONHEART FORGE • LOJA", 31f, MasterSmithTheme.Gold, TMPro.TextAlignmentOptions.Center)
                .fontStyle = TMPro.FontStyles.Bold;
            summaryText = MasterSmithUI.CreateText("AcceptedSummary", shopCanvas.transform,
                new Vector2(.64f, .03f), new Vector2(.97f, .15f), Vector2.zero, Vector2.zero,
                string.Empty, 22f, MasterSmithTheme.Cream, TMPro.TextAlignmentOptions.Right);
            MasterSmithUI.CreateText("ShopInstructions", shopCanvas.transform,
                new Vector2(.03f, .03f), new Vector2(.55f, .09f), Vector2.zero, Vector2.zero,
                "WASD / SETAS: mover    E: interagir", 22f, MasterSmithTheme.Cream);

            ordersPanel = MasterSmithUI.CreatePanel("CustomerOrdersPanel", shopCanvas.transform,
                new Vector2(.29f, .21f), new Vector2(.71f, .80f), Vector2.zero, Vector2.zero,
                new Color32(38, 25, 23, 253));
            MasterSmithUI.CreateText("OrdersTitle", ordersPanel.transform,
                new Vector2(.08f, .83f), new Vector2(.92f, .97f), Vector2.zero, Vector2.zero,
                "BALCÃO DE PEDIDOS", 32f, MasterSmithTheme.Gold, TMPro.TextAlignmentOptions.Center)
                .fontStyle = TMPro.FontStyles.Bold;
            orderText = MasterSmithUI.CreateText("CustomerRequest", ordersPanel.transform,
                new Vector2(.08f, .55f), new Vector2(.92f, .83f), Vector2.zero, Vector2.zero,
                string.Empty, 27f, MasterSmithTheme.Cream, TMPro.TextAlignmentOptions.Center);
            acceptedText = MasterSmithUI.CreateText("AcceptedOrders", ordersPanel.transform,
                new Vector2(.09f, .28f), new Vector2(.91f, .55f), Vector2.zero, Vector2.zero,
                string.Empty, 22f, MasterSmithTheme.Muted);
            acceptButton = MasterSmithUI.CreateButton("AcceptOrderButton", ordersPanel.transform,
                new Vector2(.07f, .08f), new Vector2(.59f, .21f), Vector2.zero, Vector2.zero,
                "ACEITAR PEDIDO", MasterSmithTheme.Ember, out acceptLabel);
            acceptLabel.fontSize = 22f;
            acceptButton.onClick.AddListener(AcceptCurrentOrder);
            var close = MasterSmithUI.CreateButton("CloseOrdersButton", ordersPanel.transform,
                new Vector2(.63f, .08f), new Vector2(.93f, .21f), Vector2.zero, Vector2.zero,
                "FECHAR", MasterSmithTheme.PanelLight, out var closeLabel);
            closeLabel.fontSize = 22f;
            close.onClick.AddListener(CloseOrders);
            ordersPanel.SetActive(false);
        }

        public void OpenOrders()
        {
            if (ordersPanel == null || player == null || player.IsMovementLocked) return;
            ownsMovementLock = true;
            player.SetMovementLocked(true);
            RefreshOrders();
            ordersPanel.SetActive(true);
        }

        public void CloseOrders()
        {
            if (ordersPanel != null) ordersPanel.SetActive(false);
            if (ownsMovementLock && player != null) player.SetMovementLocked(false);
            ownsMovementLock = false;
        }

        public void AcceptCurrentOrder()
        {
            if (!IsServing || !SmithyShopOrders.Accept(currentOrder)) return;
            SmithyCustomerOrder accepted = SmithyShopOrders.Orders[currentOrder];
            RefreshOrders();
            OrderAccepted?.Invoke(accepted);
        }

        private void RefreshOrders()
        {
            currentOrder = -1;
            int acceptedCount = 0;
            string acceptedList = "ACEITOS — aguardam produção\n";
            for (int i = 0; i < SmithyShopOrders.Orders.Count; i++)
            {
                SmithyCustomerOrder order = SmithyShopOrders.Orders[i];
                if (order.Accepted) { acceptedCount++; acceptedList += "• " + order.Quantity + "x " + order.Item + "\n"; }
                else if (currentOrder < 0) currentOrder = i;
            }
            if (currentOrder >= 0)
            {
                SmithyCustomerOrder next = SmithyShopOrders.Orders[currentOrder];
                orderText.text = next.Customer + "\nPedido: " + next.Quantity + "x " + next.Item;
            }
            else orderText.text = "Todos os pedidos foram recebidos.\nVolte à oficina para preparar as peças.";
            acceptedText.text = acceptedCount == 0 ? "Aceite uma encomenda para iniciar o atendimento.\nPedidos de demonstração." : acceptedList;
            summaryText.text = "Pedidos aceitos: " + acceptedCount + " / " + SmithyShopOrders.Orders.Count;
            acceptButton.interactable = currentOrder >= 0;
            acceptLabel.text = currentOrder >= 0 ? "ACEITAR PEDIDO" : "PEDIDOS RECEBIDOS";
        }

        private void Update()
        {
            if (IsServing && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) CloseOrders();
        }

        private void OnDestroy()
        {
            CloseOrders();
            if (noFriction != null) Destroy(noFriction);
        }

        private static void EnsureCamera()
        {
            if (Camera.main != null) return;
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.backgroundColor = Color.black;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            // O único AudioListener permanece no objeto de música entre as duas salas.
        }
    }
}
