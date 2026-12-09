using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class GrimoireBook : MonoBehaviour
    {
        enum PageKind
        {
            Summary,
            Manual,
            Recipe,
            Catalog
        }

        class PageEntry
        {
            public PageKind kind;
            public ReactionRecipe recipe;
            public int catalogStart;
            public GrimoireManualTopic manualTopic;
        }

        const int ManualPageCount = 5;

        [Header("Referências")]
        [SerializeField] GrimoireManager manager;
        [SerializeField] AlchemyDatabase database;
        [SerializeField] SymbolTemplate symbolTemplate;
        [SerializeField] TMP_FontAsset font;

        [Header("Livro")]
        [SerializeField] Transform pagePivot;
        [SerializeField] Transform pageContentRoot;
        [SerializeField] GrimoirePageGrab nextPageGrab;
        [SerializeField] GrimoirePageGrab previousPageGrab;
        [SerializeField] Transform leftHand;
        [SerializeField] Transform rightHand;
        [SerializeField] Transform leftFingertip;
        [SerializeField] Transform rightFingertip;

        [Header("Materiais")]
        [SerializeField] Material iconMaterial;
        [SerializeField] Material goldMaterial;
        [SerializeField] Material hintMaterial;

        [Header("Página")]
        [SerializeField, Min(0.08f)] float pageWidth = 0.25f;
        [SerializeField, Min(0.08f)] float pageHeight = 0.34f;
        [SerializeField, Min(0.5f)] float gazeSeconds = 3f;
        [SerializeField, Min(1f)] float gazeMaxDistance = 4f;
        [SerializeField, Min(0f)] float fingerOffset = 0.07f;
        [SerializeField] Color inkColor = new Color(0.07f, 0.04f, 0.015f);
        [SerializeField] Color mutedInkColor = new Color(0.20f, 0.13f, 0.07f);
        [SerializeField] Color goldColor = new Color(0.82f, 0.60f, 0.18f);

        [Header("Tipografia")]
        [SerializeField, Min(0.01f)] float titleFontSize = 0.105f;
        [SerializeField, Min(0.01f)] float bodyFontSize = 0.060f;
        [SerializeField, Min(0.01f)] float smallFontSize = 0.050f;
        [SerializeField, Min(0.01f)] float catalogFontSize = 0.058f;

        [Header("Animação")]
        [SerializeField, Min(0.05f)] float flipDuration = 0.38f;

        readonly List<PageEntry> pages = new List<PageEntry>();
        readonly List<ReactionRecipe> recipes = new List<ReactionRecipe>();
        List<GrimoireCatalogEntry> catalog = new List<GrimoireCatalogEntry>();

        Camera viewCamera;
        GrimoireGazeReticle reticle;
        GrimoireHintPanel hintPanel;
        GameObject reticleRoot;
        GameObject hintRoot;
        GrimoireGazeTarget gazeTarget;
        float gazeHold;
        float nextGazeTime;
        bool gazeArmed = true;
        bool turning;
        bool ready;
        int currentPage;
        object hintOwner;

        public GrimoireManager Manager => manager;
        public AlchemyDatabase Database => database;
        public SymbolTemplate SymbolTemplate => symbolTemplate;
        public TMP_FontAsset Font => font;
        public Material IconMaterial => iconMaterial;
        public Material GoldMaterial => goldMaterial;
        public float PageWidth => pageWidth;
        public float PageHeight => pageHeight;
        public float TitleFontSize => titleFontSize;
        public float BodyFontSize => bodyFontSize;
        public float SmallFontSize => smallFontSize;
        public float CatalogFontSize => catalogFontSize;
        public Color InkColor => inkColor;
        public Color MutedInkColor => mutedInkColor;
        public Color GoldColor => goldColor;
        public bool IsPageTurning => turning;
        public int CurrentPage => currentPage;
        public int PageCount => pages.Count;
        public int ManualStart => 1;
        public int ManualPages => ManualPageCount;
        public int RecipeStart => 1 + ManualPageCount;
        public int CatalogStart => RecipeStart + recipes.Count;
        public IReadOnlyList<ReactionRecipe> Recipes => recipes;
        public IReadOnlyList<GrimoireCatalogEntry> Catalog => catalog;

        void Start()
        {
            if (manager == null)
                manager = GrimoireManager.Instance;
            if (database == null && manager != null)
                database = manager.Database;
            if (font == null)
                font = TMP_Settings.defaultFontAsset;
            if (viewCamera == null)
                viewCamera = Camera.main;

            if (manager != null)
                manager.Changed += OnGrimoireChanged;

            if (pagePivot == null || pageContentRoot == null)
            {
                Debug.LogError("[Fulliron] GrimoireBook: pagePivot/pageContentRoot não configurados.", this);
                return;
            }

            if (nextPageGrab != null)
                nextPageGrab.Configure(this, false);
            if (previousPageGrab != null)
                previousPageGrab.Configure(this, true);

            BuildReticle();
            BuildHint();

            RebuildPages();
            BuildPage(0);
            ready = true;
        }

        void OnDestroy()
        {
            if (manager != null)
                manager.Changed -= OnGrimoireChanged;

            if (reticleRoot != null)
                Destroy(reticleRoot);
            if (hintRoot != null)
                Destroy(hintRoot);
        }

        void OnGrimoireChanged()
        {
            if (!ready)
                return;

            StopAllCoroutines();
            turning = false;
            HideGaze();
            HideHint();

            if (pagePivot != null)
            {
                pagePivot.gameObject.SetActive(true);
                pagePivot.localRotation = Quaternion.identity;
            }

            RebuildPages();
            BuildPage(Mathf.Clamp(currentPage, 0, pages.Count - 1));
        }

        void BuildReticle()
        {
            reticleRoot = new GameObject("GrimoireGazeReticle");
            reticle = reticleRoot.AddComponent<GrimoireGazeReticle>();
            reticle.Build(viewCamera);
        }

        void BuildHint()
        {
            hintRoot = new GameObject("GrimoireHintPanel");
            hintPanel = hintRoot.AddComponent<GrimoireHintPanel>();
            hintPanel.Build(font, hintMaterial, new Color(0.98f, 0.90f, 0.74f));
        }

        void RebuildPages()
        {
            var newRecipes = new List<ReactionRecipe>();
            var newCatalog = manager != null ? manager.GetCatalogEntries() : new List<GrimoireCatalogEntry>();

            if (database != null && database.reactionRecipes != null)
            {
                for (int i = 0; i < database.reactionRecipes.Count; i++)
                {
                    var recipe = database.reactionRecipes[i];
                    if (recipe != null && recipe.id != "arvore")
                        newRecipes.Add(recipe);
                }

                for (int i = 0; i < database.reactionRecipes.Count; i++)
                {
                    var recipe = database.reactionRecipes[i];
                    if (recipe != null && recipe.id == "arvore")
                    {
                        newRecipes.Insert(0, recipe);
                        break;
                    }
                }
            }

            var newPages = new List<PageEntry>
            {
                new PageEntry { kind = PageKind.Summary },
                new PageEntry { kind = PageKind.Manual, manualTopic = GrimoireManualTopic.Intro },
                new PageEntry { kind = PageKind.Manual, manualTopic = GrimoireManualTopic.Calcinatio },
                new PageEntry { kind = PageKind.Manual, manualTopic = GrimoireManualTopic.Dissolutio },
                new PageEntry { kind = PageKind.Manual, manualTopic = GrimoireManualTopic.Sublimatio },
                new PageEntry { kind = PageKind.Manual, manualTopic = GrimoireManualTopic.SymbolTable }
            };

            for (int i = 0; i < newRecipes.Count; i++)
                newPages.Add(new PageEntry { kind = PageKind.Recipe, recipe = newRecipes[i] });

            int catalogPages = Mathf.Max(1, Mathf.CeilToInt(newCatalog.Count / 2f));
            for (int i = 0; i < catalogPages; i++)
                newPages.Add(new PageEntry { kind = PageKind.Catalog, catalogStart = i * 2 });

            pages.Clear();
            pages.AddRange(newPages);
            recipes.Clear();
            recipes.AddRange(newRecipes);
            catalog = newCatalog;
        }

        void BuildPage(int index)
        {
            if (pages.Count == 0)
                return;

            currentPage = Mathf.Clamp(index, 0, pages.Count - 1);
            HideHint();
            HideGaze();

            for (int i = pageContentRoot.childCount - 1; i >= 0; i--)
            {
                var child = pageContentRoot.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }

            var page = pages[currentPage];
            switch (page.kind)
            {
                case PageKind.Summary:
                    GrimoirePageFactory.BuildSummary(this, pageContentRoot);
                    break;
                case PageKind.Manual:
                    GrimoirePageFactory.BuildManual(this, pageContentRoot, page.manualTopic);
                    break;
                case PageKind.Recipe:
                    GrimoirePageFactory.BuildRecipe(this, pageContentRoot, page.recipe);
                    break;
                case PageKind.Catalog:
                    GrimoirePageFactory.BuildCatalog(this, pageContentRoot, page.catalogStart);
                    break;
            }

            GrimoirePageFactory.BuildNavigation(this, pageContentRoot);
        }

        public void TurnNext()
        {
            if (turning || pages.Count <= 1)
                return;
            StartFlip((currentPage + 1) % pages.Count, 1);
        }

        public void TurnPrevious()
        {
            if (turning || pages.Count <= 1)
                return;
            StartFlip((currentPage - 1 + pages.Count) % pages.Count, -1);
        }

        public void GoToPage(int index)
        {
            if (turning || pages.Count == 0)
                return;

            int target = ((index % pages.Count) + pages.Count) % pages.Count;
            if (target == currentPage)
                return;

            int direction = target > currentPage ? 1 : -1;
            StartFlip(target, direction);
        }

        public void PerformGazeAction(GrimoireGazeTarget target)
        {
            if (target == null)
                return;

            switch (target.Action)
            {
                case GrimoireGazeAction.NextPage:
                    TurnNext();
                    break;
                case GrimoireGazeAction.PreviousPage:
                    TurnPrevious();
                    break;
                case GrimoireGazeAction.GoToPage:
                    GoToPage(target.PageIndex);
                    break;
                case GrimoireGazeAction.Summary:
                    GoToPage(0);
                    break;
            }
        }

        void StartFlip(int target, int direction)
        {
            if (turning)
                return;
            StartCoroutine(FlipRoutine(target, direction));
        }

        IEnumerator FlipRoutine(int target, int direction)
        {
            turning = true;
            HideGaze();
            HideHint();

            if (direction > 0)
            {
                float start = pagePivot.localEulerAngles.z;
                if (start > 180f)
                    start -= 360f;
                yield return RotatePivot(start, 179f, flipDuration);

                pagePivot.gameObject.SetActive(false);
                pagePivot.localRotation = Quaternion.identity;
                BuildPage(target);
                pagePivot.gameObject.SetActive(true);
                pagePivot.localRotation = Quaternion.Euler(0f, 0f, 16f);
                yield return RotatePivot(16f, 0f, 0.14f);
            }
            else
            {
                pagePivot.gameObject.SetActive(false);
                pagePivot.localRotation = Quaternion.Euler(0f, 0f, 179f);
                BuildPage(target);
                pagePivot.gameObject.SetActive(true);
                yield return RotatePivot(179f, 0f, flipDuration);
            }

            pagePivot.localRotation = Quaternion.identity;
            turning = false;
        }

        IEnumerator RotatePivot(float from, float to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smooth = Mathf.SmoothStep(0f, 1f, t);
                pagePivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(from, to, smooth));
                yield return null;
            }

            pagePivot.localRotation = Quaternion.Euler(0f, 0f, to);
        }

        public void SetPagePull(bool previous, float pull)
        {
            if (turning || pagePivot == null)
                return;

            if (!previous)
                pagePivot.localRotation = Quaternion.Euler(0f, 0f, 38f * Mathf.Clamp01(pull));
        }

        public void ReleasePagePull(bool previous, bool commit)
        {
            if (commit)
            {
                if (previous)
                    TurnPrevious();
                else
                    TurnNext();
                return;
            }

            if (!previous && !turning && pagePivot != null)
                pagePivot.localRotation = Quaternion.identity;
        }

        void Update()
        {
            if (!ready || turning)
            {
                HideGaze();
                return;
            }

            if (viewCamera == null)
                viewCamera = Camera.main;
            if (viewCamera == null)
                return;

            var ray = new Ray(viewCamera.transform.position, viewCamera.transform.forward);
            bool hasHit = Physics.Raycast(ray, out var hit, gazeMaxDistance, ~0, QueryTriggerInteraction.Ignore);
            var target = hasHit && hit.collider != null
                ? hit.collider.GetComponentInParent<GrimoireGazeTarget>()
                : null;
            if (target != null && target.Book != this)
                target = null;

            if (!gazeArmed)
            {
                HideGaze();
                if (target == null)
                    gazeArmed = true;
                return;
            }

            if (Time.unscaledTime < nextGazeTime)
            {
                HideGaze();
                return;
            }

            if (target == null)
            {
                HideGaze();
                return;
            }

            if (target != gazeTarget)
            {
                gazeTarget = target;
                gazeHold = 0f;
            }

            gazeHold += Time.unscaledDeltaTime;
            float fill = Mathf.Clamp01(gazeHold / gazeSeconds);
            reticle.Show(hit.point, fill, hit.distance);

            if (gazeHold >= gazeSeconds)
            {
                gazeHold = 0f;
                nextGazeTime = Time.unscaledTime + 0.35f;
                gazeArmed = false;
                var activated = target;
                HideGaze();
                activated.Activate();
            }
        }

        void HideGaze()
        {
            gazeTarget = null;
            gazeHold = 0f;
            if (reticle != null)
                reticle.Hide();
        }

        public bool IsHandNear(Vector3 point, float radius)
        {
            return IsPointNear(leftFingertip, point, radius)
                || IsPointNear(rightFingertip, point, radius)
                || IsHandRootNear(leftHand, point, radius)
                || IsHandRootNear(rightHand, point, radius);
        }

        static bool IsPointNear(Transform t, Vector3 point, float radius)
        {
            return t != null && (t.position - point).sqrMagnitude <= radius * radius;
        }

        bool IsHandRootNear(Transform hand, Vector3 point, float radius)
        {
            if (hand == null)
                return false;

            Vector3 finger = hand.position + hand.forward * fingerOffset;
            return (finger - point).sqrMagnitude <= radius * radius;
        }

        public void ShowHint(object owner, string message, Vector3 anchor)
        {
            if (hintPanel == null || string.IsNullOrWhiteSpace(message))
                return;

            if (viewCamera == null)
                viewCamera = Camera.main;

            hintOwner = owner;
            Vector3 toCamera = viewCamera != null
                ? (viewCamera.transform.position - anchor).normalized
                : Vector3.up;
            Vector3 position = anchor + toCamera * 0.07f + Vector3.up * 0.02f;
            hintPanel.Show(message, position);
        }

        public void HideHint(object owner)
        {
            if (hintOwner != owner || hintPanel == null)
                return;

            hintOwner = null;
            hintPanel.Hide();
        }

        void HideHint()
        {
            hintOwner = null;
            if (hintPanel != null)
                hintPanel.Hide();
        }

        public bool IsRequirementKnown(ReactionRequirement requirement)
        {
            if (requirement == null || manager == null)
                return false;

            var component = manager.ResolveRequirementComponent(requirement);
            if (component != null)
                return manager.IsComponentDiscovered(component);

            return !string.IsNullOrWhiteSpace(requirement.requiredComponentId)
                && manager.IsComponentIdDiscovered(requirement.requiredComponentId);
        }

        public AlchemicalComponent ResolveRequirement(ReactionRequirement requirement)
        {
            return manager != null ? manager.ResolveRequirementComponent(requirement) : null;
        }

        public string RequirementHint(ReactionRequirement requirement)
        {
            var component = ResolveRequirement(requirement);
            if (manager == null)
                return null;
            return manager.GetComponentHint(component);
        }

        public AlchemicalComponent ResultComponent(ReactionRecipe recipe)
        {
            if (recipe == null)
                return null;
            if (recipe.result != null)
                return recipe.result;
            if (database != null && !string.IsNullOrWhiteSpace(recipe.resultComponentId))
                return database.FindComponent(recipe.resultComponentId);
            return null;
        }

        public string ResultDescription(ReactionRecipe recipe)
        {
            if (recipe == null)
                return null;

            var component = ResultComponent(recipe);
            if (component != null && !string.IsNullOrWhiteSpace(component.Description))
                return component.Description;

            return recipe.resultDescription;
        }

        public int RecipePageIndex(ReactionRecipe recipe)
        {
            int index = recipes.IndexOf(recipe);
            return index >= 0 ? RecipeStart + index : 0;
        }

        public Vector2 AnchorPosition(AlchemicalElement element)
        {
            if (symbolTemplate != null && symbolTemplate.anchors != null && symbolTemplate.anchorElements != null)
            {
                for (int i = 0; i < symbolTemplate.anchors.Length && i < symbolTemplate.anchorElements.Length; i++)
                {
                    if (symbolTemplate.anchorElements[i] == element)
                        return symbolTemplate.anchors[i];
                }
            }

            switch (element)
            {
                case AlchemicalElement.Aqua: return new Vector2(0.10f, 0.16f);
                case AlchemicalElement.Ignis: return new Vector2(0.90f, 0.16f);
                case AlchemicalElement.Terra: return new Vector2(0.10f, 0.84f);
                case AlchemicalElement.Aer: return new Vector2(0.90f, 0.84f);
                default: return new Vector2(0.5f, 0.5f);
            }
        }

        public static string ElementLabel(AlchemicalElement element)
        {
            switch (element)
            {
                case AlchemicalElement.Aqua: return "AQUA";
                case AlchemicalElement.Ignis: return "IGNIS";
                case AlchemicalElement.Terra: return "TERRA";
                case AlchemicalElement.Aer: return "AER";
                default: return "?";
            }
        }
    }
}
