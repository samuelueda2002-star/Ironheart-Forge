using UnityEngine;

namespace MasterSmith
{
    /// <summary>
    /// Colisões da oficina desenhadas no plano do chão, não na silhueta dos objetos.
    /// As coordenadas da ilustração são normalizadas e acompanham a escala do cenário.
    /// Os colliders criados são sólidos; as zonas existentes continuam a ser triggers.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [DisallowMultipleComponent]
    public sealed class SmithyWorkshopCollisionMap : MonoBehaviour
    {
        private const string CollisionRootName = "WorkshopCollisions";
        private PhysicsMaterial2D runtimeMaterial;
        private SpriteRenderer background;
        private Transform collisionRoot;

        private void Awake()
        {
            Rebuild();
        }

        /// <summary>Atualiza apenas os colliders geridos por este mapa, sem criar duplicados.</summary>
        public void Rebuild()
        {
            background = GetComponent<SpriteRenderer>();
            if (background.sprite == null) return;
            if (runtimeMaterial == null)
            {
                runtimeMaterial = new PhysicsMaterial2D("Smithy_NoFriction")
                {
                    friction = 0f,
                    bounciness = 0f
                };
            }
            collisionRoot = transform.Find(CollisionRootName);
            if (collisionRoot == null)
            {
                collisionRoot = new GameObject(CollisionRootName).transform;
                collisionRoot.SetParent(transform, false);
            }

            // Contorno fechado do chão. Uma borda bloqueia a saída sem preencher o interior.
            Transform boundaryObject = GetOrCreate("WorkshopBoundary");
            EdgeCollider2D boundary = GetOrAdd<EdgeCollider2D>(boundaryObject.gameObject);
            boundary.isTrigger = false;
            // A cápsula dos pés e a margem do controlador já dão espessura à barreira.
            boundary.edgeRadius = 0f;
            boundary.sharedMaterial = runtimeMaterial;
            boundary.points = Points(127, 619, 1035, 223, 1905, 641, 1047, 1081,
                663, 891, 574, 935, 441, 867, 454, 810, 127, 619);

            // Bases dos móveis e elementos decorativos: mantêm livres os corredores.
            AddFootprint("Furnace", 548, 402, 651, 355, 790, 421, 684, 512, 560, 455);
            AddFootprint("Bellows", 456, 455, 551, 416, 600, 464, 582, 522, 505, 546, 456, 513);
            AddFootprint("FirewoodFront", 553, 535, 613, 548, 655, 574, 602, 604, 541, 575);
            AddFootprint("FirewoodBack", 803, 382, 852, 380, 896, 407, 842, 447, 808, 430);
            AddFootprint("CoalBack", 851, 326, 934, 310, 985, 352, 999, 395, 911, 402, 864, 365);
            AddFootprint("RearCrates", 958, 270, 1064, 235, 1198, 293, 1198, 337, 1081, 382, 966, 331);
            AddFootprint("RearCoalChest", 1256, 359, 1347, 327, 1410, 376, 1389, 431, 1300, 439, 1244, 408);
            AddFootprint("LeftStorage", 133, 570, 248, 524, 345, 566, 453, 644,
                447, 732, 324, 690, 255, 641, 167, 651, 131, 617);
            AddFootprint("LeftSack", 397, 572, 428, 556, 458, 581, 452, 617, 414, 624, 388, 603);
            AddFootprint("QuenchTubLeft", 459, 716, 504, 692, 552, 719, 559, 763, 510, 795, 456, 768);
            AddFootprint("QuenchTubBack", 1181, 326, 1225, 310, 1268, 339, 1268, 375, 1226, 399, 1180, 370);
            AddFootprint("RearSack", 1128, 345, 1162, 326, 1190, 349, 1189, 384, 1151, 398, 1119, 374);
            AddFootprint("QuenchTub", 1352, 429, 1398, 411, 1439, 435, 1438, 469, 1396, 490, 1349, 469);
            AddFootprint("AnvilCenter", 868, 632, 941, 608, 1002, 653, 995, 700, 927, 735, 850, 695);
            AddFootprint("Anvil", 1132, 580, 1207, 550, 1287, 582, 1298, 626, 1224, 656, 1120, 618);
            AddFootprint("WorkbenchBack", 1420, 500, 1490, 465, 1641, 535, 1609, 584, 1454, 539);
            AddFootprint("WorkbenchFront", 1130, 902, 1228, 849, 1360, 903, 1290, 957, 1215, 994, 1124, 943);
            AddFootprint("ChestLeft", 710, 880, 794, 843, 894, 887, 894, 936, 801, 982, 711, 936);
            AddFootprint("Chest", 1341, 807, 1420, 776, 1488, 818, 1487, 865, 1406, 904, 1342, 863);
            AddFootprint("WeaponRack", 1482, 794, 1645, 708, 1690, 733, 1500, 839);
            AddFootprint("ForegroundStorage", 907, 981, 1010, 946, 1167, 974, 1179, 1030, 1056, 1092, 920, 1037);
            AddFootprint("SmithBack", 1042, 324, 1071, 309, 1105, 326, 1103, 349, 1070, 360, 1040, 346);
            AddFootprint("SmithAtAnvil", 1252, 584, 1282, 568, 1313, 589, 1311, 610, 1274, 623, 1249, 606);
            AddFootprint("SmithRight", 1710, 656, 1742, 644, 1775, 662, 1770, 688, 1735, 699, 1708, 680);

            ConfigurePlayerFootprint();
            Physics2D.SyncTransforms();
            ConfigureInteractionZone("FurnaceTrigger", "Furnace");
            ConfigureInteractionZone("AnvilTrigger", "Anvil");
            ConfigureInteractionZone("QuenchTubTrigger", "QuenchTub");
            ConfigureInteractionZone("ChestTrigger", "Chest");
            Transform anchor = FindInScene("WorkbenchDepthAnchor");
            if (anchor != null) anchor.position = collisionRoot.Find("WorkbenchBack").GetComponent<Collider2D>().bounds.center;
            Physics2D.SyncTransforms();
        }

        private void ConfigurePlayerFootprint()
        {
            foreach (IsometricPlayerController player in FindObjectsByType<IsometricPlayerController>(FindObjectsSortMode.None))
            {
                if (player.gameObject.scene != gameObject.scene) continue;
                CapsuleCollider2D feet = player.GetComponent<CapsuleCollider2D>();
                feet.direction = CapsuleDirection2D.Horizontal;
                feet.size = new Vector2(0.46f, 0.26f);
                feet.offset = new Vector2(0f, 0.12f);
                feet.isTrigger = false;
                feet.sharedMaterial = runtimeMaterial;
                Rigidbody2D body = player.GetComponent<Rigidbody2D>();
                body.gravityScale = 0f;
                body.freezeRotation = true;
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            }
        }

        private void ConfigureInteractionZone(string triggerName, string obstacleName)
        {
            Transform zone = FindInScene(triggerName);
            if (zone == null) return;
            BoxCollider2D trigger = zone.GetComponent<BoxCollider2D>();
            if (trigger == null) return;
            Bounds bounds = collisionRoot.Find(obstacleName).GetComponent<Collider2D>().bounds;
            if (obstacleName == "Furnace")
                bounds.Encapsulate(collisionRoot.Find("Bellows").GetComponent<Collider2D>().bounds);
            zone.position = new Vector3(bounds.center.x, bounds.center.y, zone.position.z);
            Vector3 scale = zone.lossyScale;
            // A margem exterior permite alcançar E sem entrar no collider sólido do móvel.
            trigger.size = new Vector2((bounds.size.x + 1f) / Mathf.Abs(scale.x),
                (bounds.size.y + 1f) / Mathf.Abs(scale.y));
            trigger.offset = Vector2.zero;
            trigger.isTrigger = true;
        }

        private void AddFootprint(string name, params float[] imageCoordinates)
        {
            Transform item = GetOrCreate(name);
            PolygonCollider2D collider = GetOrAdd<PolygonCollider2D>(item.gameObject);
            collider.isTrigger = false;
            collider.sharedMaterial = runtimeMaterial;
            collider.pathCount = 1;
            collider.SetPath(0, Points(imageCoordinates));
        }

        private Vector2[] Points(params float[] imageCoordinates)
        {
            Bounds localBounds = background.sprite.bounds;
            Vector2[] points = new Vector2[imageCoordinates.Length / 2];
            for (int i = 0; i < points.Length; i++)
            {
                // Coordenadas medidas na prévia 2048x1143, com origem no canto superior esquerdo.
                float u = imageCoordinates[i * 2] / 2048f;
                float v = imageCoordinates[i * 2 + 1] / 1143f;
                points[i] = new Vector2(localBounds.min.x + u * localBounds.size.x,
                    localBounds.max.y - v * localBounds.size.y);
            }
            return points;
        }

        private Transform GetOrCreate(string name)
        {
            Transform item = collisionRoot.Find(name);
            if (item == null)
            {
                item = new GameObject(name).transform;
                item.SetParent(collisionRoot, false);
            }
            item.gameObject.layer = gameObject.layer;
            return item;
        }

        private Transform FindInScene(string name)
        {
            foreach (Transform candidate in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (candidate.name == name && candidate.gameObject.scene == gameObject.scene) return candidate;
            return null;
        }

        private static T GetOrAdd<T>(GameObject target) where T : Component
        {
            T component = target.GetComponent<T>();
            return component != null ? component : target.AddComponent<T>();
        }

        private void OnDestroy()
        {
            if (runtimeMaterial != null) Destroy(runtimeMaterial);
        }
    }
}
