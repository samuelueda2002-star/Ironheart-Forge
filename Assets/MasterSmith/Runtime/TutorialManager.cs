using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MasterSmith
{
    [DisallowMultipleComponent]
    public sealed class TutorialManager : MonoBehaviour
    {
        [Header("Pedido e estações")]
        [SerializeField] private RecipeDataSO tutorialRecipe;
        [SerializeField] private MaterialCrateStation crate;
        [SerializeField] private ForgeFurnaceStation furnace;
        [SerializeField] private AnvilStation anvil;
        [SerializeField] private QuenchTankStation tank;
        [SerializeField] private AssemblyStation assembly;
        [SerializeField] private DeliveryStation delivery;

        [Header("Interface")]
        [SerializeField] private Transform tutorialArrow;
        [SerializeField] private GameObject tutorialPanel;
        [SerializeField] private TMP_Text stepText;
        [SerializeField] private TMP_Text instructionText;
        [SerializeField] private TMP_Text controlsText;
        [SerializeField] private Button skipButton;

        public int CurrentStep { get; private set; }
        public bool IsTutorialActive => CurrentStep != 0;

        private OrderManager orders;
        private ForgeableItem workpiece;
        private Vector3 arrowAnchor;
        private InputAction skipShortcut;

        // Start roda depois do OnEnable do gerenciador persistente e antes da geração em Update.
        private void Start()
        {
            orders = OrderManager.Instance;
            if (orders == null || tutorialRecipe == null || crate == null || furnace == null ||
                anvil == null || tank == null || assembly == null || delivery == null ||
                tutorialPanel == null || tutorialArrow == null || stepText == null ||
                instructionText == null || controlsText == null || skipButton == null ||
                !orders.BeginTutorialOrder(tutorialRecipe))
            {
                Debug.LogError("Confira a receita, as seis estações e a interface do tutorial no Inspector.", this);
                SetVisible(false);
                return;
            }

            crate.ItemDispensed += OnItemDispensed;
            delivery.ItemDelivered += OnDelivered;
            skipButton.onClick.AddListener(SkipTutorial);
            skipShortcut = new InputAction("Pular tutorial", InputActionType.Button, "<Keyboard>/f1");
            skipShortcut.performed += OnShortcut;
            skipShortcut.Enable();
            SetVisible(true);
            ShowStep(1);
        }

        private void OnItemDispensed(ForgeableItem item)
        {
            if (CurrentStep != 1 || item.recipeData != tutorialRecipe ||
                item.metalData != tutorialRecipe.requiredMetal || item.currentStage != ForgeStage.Raw) return;
            workpiece = item;
            // Acompanha a peça, mesmo se ela passar das mãos de um jogador para o outro.
            item.StageChanged += OnStageChanged;
            item.ItemDestroyed += OnPieceLost;
            ShowStep(2);
        }

        private void OnStageChanged(ForgeableItem item, ForgeStage stage)
        {
            if (item != workpiece) return;
            if (stage == ForgeStage.Burned)
            {
                RestartPiece("A barra queimou. Descarte a sucata e pegue outra na caixa.");
                return;
            }

            // As estações mudam o estágio enquanto a peça ainda está no respectivo slot.
            switch (CurrentStep)
            {
                case 2 when stage == ForgeStage.Heated && furnace.CurrentItem == item:
                    ShowStep(3);
                    break;
                case 3 when stage == ForgeStage.Forged && anvil.CurrentItem == item:
                    ShowStep(4);
                    break;
                case 4 when stage == ForgeStage.Quenched && tank.CurrentItem == item:
                    ShowStep(5);
                    break;
                case 5 when stage == ForgeStage.Assembled && assembly.CurrentItem == item:
                    orders.SetTutorialDeliveryItem(item);
                    ShowStep(6);
                    break;
            }
        }

        private void OnPieceLost(ForgeableItem item)
        {
            if (ReferenceEquals(item, workpiece)) RestartPiece("A peça foi perdida. Pegue outra barra na caixa.");
        }

        private void RestartPiece(string message)
        {
            ReleasePiece();
            if (orders != null) orders.SetTutorialDeliveryItem(null);
            ShowStep(1);
            instructionText.text = message;
        }

        private void ReleasePiece()
        {
            if (ReferenceEquals(workpiece, null)) return;
            workpiece.StageChanged -= OnStageChanged;
            workpiece.ItemDestroyed -= OnPieceLost;
            workpiece = null;
        }

        private void ShowStep(int step)
        {
            CurrentStep = step;
            stepText.text = $"Primeira espada  ·  Passo {step}/6";
            const string grab = "Pegar ou depositar: E / Enter no teclado · Botão sul no controle";
            const string action = "Ação: F / Ctrl direito no teclado · Botão oeste no controle";
            WorkstationBase target;
            switch (step)
            {
                case 1:
                    target = crate;
                    instructionText.text = "Pegue uma barra de ferro na caixa [Grab].";
                    controlsText.text = grab;
                    break;
                case 2:
                    target = furnace;
                    instructionText.text = "Coloque na fornalha e acione o fole até a faixa ideal [Action].";
                    controlsText.text = $"{action} · {tutorialRecipe.requiredMetal.minIdealTemp:0}–{tutorialRecipe.requiredMetal.maxIdealTemp:0} °C";
                    break;
                case 3:
                    target = anvil;
                    instructionText.text = "Leve à bigorna e acerte o ritmo das marteladas.";
                    controlsText.text = $"Acerte {tutorialRecipe.requiredHammerHits} vezes no centro com F / Ctrl direito / botão oeste. Se esfriar, reaqueça.";
                    break;
                case 4:
                    target = tank;
                    instructionText.text = "Mergulhe no tanque de água e solte no tempo certo.";
                    controlsText.text = $"Segure F / Ctrl direito / botão oeste por {tutorialRecipe.idealQuenchTime:0.##} s e solte.";
                    break;
                case 5:
                    target = assembly;
                    instructionText.text = "Monte o cabo e a guarda na bancada.";
                    controlsText.text = "Deposite a lâmina e pressione F / Ctrl direito / botão oeste três vezes.";
                    break;
                default:
                    target = delivery;
                    instructionText.text = "Entregue a espada no balcão de Entregas!";
                    controlsText.text = grab;
                    break;
            }
            var artwork = target.GetComponentInChildren<SpriteRenderer>();
            arrowAnchor = artwork != null
                ? new Vector3(artwork.bounds.center.x, artwork.bounds.max.y, target.transform.position.z)
                : target.transform.position;
            // Deixa o ponteiro de ritmo e as barras da estação visíveis sob a seta.
            var gauge = target.GetComponentInChildren<StationWorldUI>(true);
            if (gauge != null) arrowAnchor.y = Mathf.Max(arrowAnchor.y, gauge.transform.position.y + .28f);
            arrowAnchor.y += .27f;
            tutorialArrow.position = arrowAnchor;
        }

        private void LateUpdate()
        {
            if (!IsTutorialActive) return;
            // Só a seta é animada por quadro. O texto muda junto com os eventos da peça.
            float lift = .08f * (1f + Mathf.Sin(Time.unscaledTime * 4f));
            tutorialArrow.position = arrowAnchor + Vector3.up * lift;
        }

        private void OnDelivered(ForgeableItem item)
        {
            if (CurrentStep == 6 && item == workpiece) Finish();
        }

        private void OnShortcut(InputAction.CallbackContext context) => SkipTutorial();
        public void SkipTutorial() => Finish();
        private void OnDisable() => Finish();

        private void Finish()
        {
            if (!IsTutorialActive) return;
            CurrentStep = 0;
            if (crate != null) crate.ItemDispensed -= OnItemDispensed;
            if (delivery != null) delivery.ItemDelivered -= OnDelivered;
            if (skipButton != null) skipButton.onClick.RemoveListener(SkipTutorial);
            skipShortcut.performed -= OnShortcut;
            skipShortcut.Disable();
            ReleasePiece();
            SetVisible(false);
            if (orders != null) orders.EndTutorialOrder();
        }

        private void SetVisible(bool visible)
        {
            if (tutorialArrow != null) tutorialArrow.gameObject.SetActive(visible);
            if (tutorialPanel != null) tutorialPanel.SetActive(visible);
        }

        // F1 pode encerrar o tutorial dentro do próprio callback do Input System.
        private void OnDestroy() => skipShortcut?.Dispose();
    }
}
