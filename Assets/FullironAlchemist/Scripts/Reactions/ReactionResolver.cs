using System.Collections.Generic;

namespace Fulliron.Alchemy
{
    public static class ReactionResolver
    {
        public static ReactionResult Resolve(AlchemyDatabase database, ReactionRequest request)
        {
            if (database == null)
                return Failure(DefectType.WrongComponent, null, "Banco de dados de alquimia ausente.");

            if (request == null)
                return Failure(DefectType.WrongComponent, null, "Requisição de reação vazia.");

            if (database.reactionRecipes == null || database.reactionRecipes.Count == 0)
                return Failure(DefectType.WrongComponent, null, "O banco não tem receitas de reação.");

            ReactionRecipe best = null;
            ReactionRecipe closest = null;
            ReactionRecipe wrongPlacement = null;
            int closestScore = -1;

            for (int i = 0; i < database.reactionRecipes.Count; i++)
            {
                var recipe = database.reactionRecipes[i];
                if (recipe == null)
                    continue;

                if (!string.IsNullOrEmpty(recipe.symbolId) && recipe.symbolId != request.symbolId)
                    continue;

                int score = CountSatisfied(recipe, request);
                if (score > closestScore)
                {
                    closestScore = score;
                    closest = recipe;
                }

                if (!Matches(recipe, request) && DefectClassifier.CanSatisfyIgnoringAnchors(recipe, request))
                {
                    if (wrongPlacement == null ||
                        recipe.priority > wrongPlacement.priority ||
                        (recipe.priority == wrongPlacement.priority &&
                         recipe.requirements.Count > wrongPlacement.requirements.Count))
                    {
                        wrongPlacement = recipe;
                    }
                }

                if (!Matches(recipe, request))
                    continue;
                if (best == null || recipe.priority > best.priority)
                    best = recipe;
            }

            if (best == null)
            {
                var failureRecipe = wrongPlacement ?? closest;
                DefectType defect = wrongPlacement != null
                    ? DefectType.WrongPlacement
                    : DefectClassifier.Analyze(failureRecipe, request);
                var failure = Failure(defect, failureRecipe, null);
                failure.matchedAnchors = CollectMatchedAnchors(failureRecipe, request);
                return failure;
            }

            var success = ReactionResult.Success(best, "A reação se completou.");
            success.matchedAnchors = CollectMatchedAnchors(best, request);
            return success;
        }

        static ReactionResult Failure(DefectType defect, ReactionRecipe recipe, string message)
        {
            var profile = recipe != null && recipe.failureProfile != null
                ? recipe.failureProfile.Clone()
                : new FailureProfile();

            var fallback = FailureProfile.CreateDefault(defect, message);

            profile.defectType = defect;
            if (profile.failureEffectPrefab == null)
            {
                if (profile.anomalyType == AnomalyType.None)
                    profile.anomalyType = fallback.anomalyType;
                if (profile.cleanupType == CleanupType.None)
                    profile.cleanupType = fallback.cleanupType;
            }
            if (string.IsNullOrWhiteSpace(profile.failureMessage))
                profile.failureMessage = fallback.failureMessage;
            if (!string.IsNullOrWhiteSpace(message))
                profile.failureMessage = message;

            var result = ReactionResult.Fail(recipe, profile.failureMessage, profile);
            result.defect = defect;
            return result;
        }

        static bool Matches(ReactionRecipe recipe, ReactionRequest request)
        {
            if (recipe.requirements == null)
                return false;

            for (int i = 0; i < recipe.requirements.Count; i++)
            {
                var requirement = recipe.requirements[i];
                if (requirement == null)
                    return false;

                Placement placement = FindPlacement(request, requirement.anchorElement);
                if (placement == null || !RequirementSatisfied(requirement, placement.item))
                    return false;
            }

            return true;
        }

        static int CountSatisfied(ReactionRecipe recipe, ReactionRequest request)
        {
            if (recipe.requirements == null)
                return 0;

            int count = 0;
            for (int i = 0; i < recipe.requirements.Count; i++)
            {
                var requirement = recipe.requirements[i];
                if (requirement == null)
                    continue;

                Placement placement = FindPlacement(request, requirement.anchorElement);
                if (placement != null && RequirementSatisfied(requirement, placement.item))
                    count++;
            }

            return count;
        }

        static bool RequirementSatisfied(ReactionRequirement requirement, AlchemicalItem item)
        {
            return requirement != null && requirement.Matches(item);
        }

        static List<AlchemicalElement> CollectMatchedAnchors(ReactionRecipe recipe, ReactionRequest request)
        {
            var anchors = new List<AlchemicalElement>();
            if (recipe == null || recipe.requirements == null)
                return anchors;

            for (int i = 0; i < recipe.requirements.Count; i++)
            {
                var requirement = recipe.requirements[i];
                if (requirement == null)
                    continue;

                Placement placement = FindPlacement(request, requirement.anchorElement);
                if (placement != null && requirement.Matches(placement.item) && !anchors.Contains(requirement.anchorElement))
                    anchors.Add(requirement.anchorElement);
            }

            return anchors;
        }

        static Placement FindPlacement(ReactionRequest request, AlchemicalElement element)
        {
            if (request.placements == null)
                return null;

            for (int i = 0; i < request.placements.Count; i++)
            {
                var placement = request.placements[i];
                if (placement != null && placement.anchorElement == element)
                    return placement;
            }

            return null;
        }
    }
}
