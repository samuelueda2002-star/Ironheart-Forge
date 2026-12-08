using UnityEngine;

namespace MasterSmith
{
    /// <summary>
    /// Primeira etapa da oficina modular: sala vazia, jogador e um único forno.
    /// Objetos são sprites separados; não existem móveis ou NPCs pintados no chão.
    /// A oficina e os assets anteriores são preservados para recuperação.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [DisallowMultipleComponent]
    public sealed class SmithyModularWorkshop : MonoBehaviour
    {
        public const string RoomResource = "MasterSmith/Art/WorkshopEmpty_v1";
        public const string FurnaceResource = "MasterSmith/Art/Props/Furnace_v1";

        [SerializeField] private Sprite furnaceSprite;
        [Tooltip("Posição do contacto frontal com o chão; origem no canto superior esquerdo da sala.")]
        [SerializeField] private Vector2 furnaceAnchor = new Vector2(.31f, .47f);
        [SerializeField, Range(.1f, .6f)] private float furnaceHeightRatio = .42f;

        private SpriteRenderer room;
        private PhysicsMaterial2D runtimeMaterial;

        public static Sprite LoadRoomSprite() => LoadSprite(RoomResource);

        private static Sprite LoadSprite(string path)
        {
            Sprite[] sprites = Resources.LoadAll<Sprite>(path);
            return sprites.Length > 0 ? sprites[0] : null;
        }

        private void Awake() => Rebuild();

        /// <summary>Recria apenas esta etapa, sem duplicar objetos nem apagar o conteúdo anterior.</summary>
        public void Rebuild()
        {
            room = GetComponent<SpriteRenderer>();
            if (room.sprite == null) return;
            if (runtimeMaterial == null)
                runtimeMaterial = new PhysicsMaterial2D("ModularSmithy_NoFriction") { friction = 0f, bounciness = 0f };

            SmithyWorkshopCollisionMap legacy = GetComponent<SmithyWorkshopCollisionMap>();
            if (legacy != null) legacy.enabled = false;
            Transform oldCollisions = transform.Find("WorkshopCollisions");
            if (oldCollisions != null) oldCollisions.gameObject.SetActive(false);
            foreach (string name in new[] { "AnvilTrigger", "QuenchTubTrigger", "ChestTrigger" })
            {
                Transform zone = FindInScene(name);
                if (zone != null) zone.gameObject.SetActive(false);
            }

            Transform boundaryObject = EnsureChild(transform, "ModularWorkshopBoundary");
            EdgeCollider2D boundary = GetOrAdd<EdgeCollider2D>(boundaryObject.gameObject);
            boundary.sharedMaterial = runtimeMaterial;
            boundary.isTrigger = false;
            boundary.edgeRadius = 0f;
            Vector2[] outline = {
                new Vector2(.491f, .182f), new Vector2(.918f, .564f), new Vector2(.502f, .938f),
                new Vector2(.324f, .784f), new Vector2(.287f, .813f), new Vector2(.210f, .743f),
                new Vector2(.245f, .718f), new Vector2(.081f, .562f), new Vector2(.491f, .182f)
            };
            for (int i = 0; i < outline.Length; i++) outline[i] = RoomPoint(outline[i]);
            boundary.points = outline;

            if (furnaceSprite == null) furnaceSprite = LoadSprite(FurnaceResource);
            if (furnaceSprite == null)
            {
                Transform zone = FindInScene("FurnaceTrigger");
                if (zone != null) zone.gameObject.SetActive(false);
                Debug.LogError("[Ironheart Forge] Sprite modular do forno não encontrado.");
                return;
            }

            Transform props = EnsureChild(transform, "WorkshopProps");
            Transform furnace = EnsureChild(props, "Furnace");
            furnace.localPosition = RoomPoint(furnaceAnchor);
            float scale = room.sprite.bounds.size.y * furnaceHeightRatio / furnaceSprite.bounds.size.y;
            furnace.localScale = Vector3.one * scale;
            SpriteRenderer renderer = GetOrAdd<SpriteRenderer>(furnace.gameObject);
            renderer.sprite = furnaceSprite;
            renderer.sharedMaterial = room.sharedMaterial;
            renderer.sortingLayerID = room.sortingLayerID;
            renderer.sortingOrder = -Mathf.RoundToInt(furnace.position.y * 100f);

            // Colisão apenas na base do forno, não em toda a altura da chaminé.
            Bounds b = furnaceSprite.bounds;
            float left = b.min.x + b.size.x * .03f;
            float right = b.max.x - b.size.x * .03f;
            float center = b.center.x;
            PolygonCollider2D solid = GetOrAdd<PolygonCollider2D>(furnace.gameObject);
            solid.isTrigger = false;
            solid.sharedMaterial = runtimeMaterial;
            solid.pathCount = 1;
            solid.SetPath(0, new[] {
                new Vector2(left, b.min.y + b.size.y * .14f),
                new Vector2(center, b.min.y + b.size.y * .23f),
                new Vector2(right, b.min.y + b.size.y * .14f),
                new Vector2(right, b.min.y + b.size.y * .055f),
                new Vector2(0f, b.min.y),
                new Vector2(left, b.min.y + b.size.y * .055f)
            });

            foreach (IsometricPlayerController player in FindObjectsByType<IsometricPlayerController>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (player.gameObject.scene != gameObject.scene) continue;
                CapsuleCollider2D feet = player.GetComponent<CapsuleCollider2D>();
                feet.direction = CapsuleDirection2D.Horizontal;
                feet.size = new Vector2(.46f, .26f);
                feet.offset = new Vector2(0f, .12f);
                feet.sharedMaterial = runtimeMaterial;
                player.SetDepthReferences(new[] {
                    new IsometricDepthReference { anchor = furnace, spriteRenderer = renderer }
                });
                GetOrAdd<SmithyRoomInteractionSystem>(player.gameObject);
            }

            Transform shopDoor = EnsureChild(transform, "ShopDoorTrigger");
            shopDoor.localPosition = RoomPoint(new Vector2(.275f, .735f));
            GetOrAdd<SmithyInteractionPoint>(shopDoor.gameObject).Configure(
                SmithyRoomAction.EnterShop, "Entrar na loja", new Vector2(1.25f, .8f));

            Physics2D.SyncTransforms();
            Transform furnaceZone = FindInScene("FurnaceTrigger");
            if (furnaceZone != null)
            {
                furnaceZone.gameObject.SetActive(true);
                BoxCollider2D trigger = GetOrAdd<BoxCollider2D>(furnaceZone.gameObject);
                Bounds bounds = solid.bounds;
                furnaceZone.position = new Vector3(bounds.center.x, bounds.center.y, 0f);
                Vector3 zoneScale = furnaceZone.lossyScale;
                trigger.size = new Vector2((bounds.size.x + 1.2f) / Mathf.Abs(zoneScale.x),
                    (bounds.size.y + 1.2f) / Mathf.Abs(zoneScale.y));
                trigger.offset = Vector2.zero;
                trigger.isTrigger = true;
            }
            Physics2D.SyncTransforms();
        }

        private Vector2 RoomPoint(Vector2 normalized)
        {
            Bounds bounds = room.sprite.bounds;
            return new Vector2(bounds.min.x + normalized.x * bounds.size.x,
                bounds.max.y - normalized.y * bounds.size.y);
        }

        public Vector3 GetWorldPoint(Vector2 normalized) => transform.TransformPoint(RoomPoint(normalized));

        private Transform FindInScene(string name)
        {
            foreach (Transform candidate in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (candidate.name == name && candidate.gameObject.scene == gameObject.scene) return candidate;
            return null;
        }

        private static Transform EnsureChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child == null)
            {
                child = new GameObject(name).transform;
                child.SetParent(parent, false);
            }
            child.gameObject.layer = parent.gameObject.layer;
            return child;
        }

        private static T GetOrAdd<T>(GameObject target) where T : Component
        {
            T result = target.GetComponent<T>();
            return result != null ? result : target.AddComponent<T>();
        }

        private void OnDestroy()
        {
            if (runtimeMaterial != null) Destroy(runtimeMaterial);
        }
    }
}
